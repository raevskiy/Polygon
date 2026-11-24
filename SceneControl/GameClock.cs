using System;
using AC.LSky;
using KopliSoft.Investigation;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// The game's time (a <see cref="StoryClock"/>): lets it flow, saves it, and shows it on the sky (LSkyTOD, which no
    /// longer keeps time of its own). Everything that changes with the time listens to this: DayNightCycle, the story
    /// (ink day(), hour(), now(), spend_time()), objects shown at certain times. One per chapter scene.
    /// A new game starts at GameData's day and time.
    /// </summary>
    public class GameClock : MonoBehaviour, IDataPersistence
    {
        [SerializeField] private float morningHour = 7f;
        [SerializeField] private float eveningHour = 21f;
        [Tooltip("Real minutes a whole game day takes while the time flows")]
        [SerializeField] private float realMinutesPerDay = 15f;
        [Tooltip("Off: the time moves only through actions (spending time, sleeping)")]
        [SerializeField] private bool timeFlows = true;

        public static GameClock Instance { get; private set; }

        /// <summary>Raised when the clock passes the morning hour (the date has already changed at midnight).</summary>
        public static event Action DayStarted;
        /// <summary>Raised when the clock passes the evening hour.</summary>
        public static event Action NightStarted;
        /// <summary>Raised when the clock is set without passing through the time: a new game or a loaded one.</summary>
        public static event Action TimeSet;
        /// <summary>Raised when the clock shows a new minute, however it got there.</summary>
        public static event Action MinuteChanged;

        public StoryClock Clock { get; private set; }

        private LSkyTOD sky;
        private int pendingMinutes;
        private long shownMinute = -1;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Found multiple game clocks in the scene");
            }
            Instance = this;

            Clock = new StoryClock(morningHour, eveningHour);
            var newGame = new GameData();
            Clock.Set(newGame.daysCounter, newGame.timeOfDay);
            Clock.DayStarted += () => Raise(DayStarted);
            Clock.NightStarted += () => Raise(NightStarted);

            sky = FindObjectOfType<LSkyTOD>();
            if (sky == null)
            {
                Debug.LogWarning("GameClock: no LSkyTOD in the scene, the sky will not follow the time", this);
            }
            else
            {
                sky.playTime = false;
            }
        }

        void Start()
        {
            ShowTime();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            // spend_time from ink arrives while the story runs; a morning on the way runs ink functions, so it waits until here.
            if (pendingMinutes > 0)
            {
                var minutes = pendingMinutes;
                pendingMinutes = 0;
                Clock.Advance(minutes);
            }
            if (timeFlows && realMinutesPerDay > 0)
            {
                Clock.Advance(Time.deltaTime * StoryClock.MinutesPerDay / (realMinutesPerDay * 60f));
            }
            ShowTime();
        }

        /// <summary>Spends game time, e.g. a long conversation. Applied on the next frame.</summary>
        public void Spend(int minutes)
        {
            if (minutes > 0)
            {
                pendingMinutes += minutes;
            }
        }

        /// <summary>Moves forward to the next time the clock shows this time of day (in hours), e.g. 8 to sleep until 8:00.</summary>
        public void SkipTo(float timeOfDay)
        {
            Clock.AdvanceTo(timeOfDay);
            ShowTime();
        }

        private void ShowTime()
        {
            // Once per game minute (about twice a real second), like LSkyTOD's own once-a-second steps before.
            var minute = (long)Math.Floor(Clock.TotalMinutes);
            if (minute == shownMinute)
            {
                return;
            }
            shownMinute = minute;
            if (sky != null)
            {
                sky.SetTime((float)Clock.TimeOfDay);
            }
            Raise(MinuteChanged);
        }

        private static void Raise(Action action)
        {
            if (action != null)
            {
                action();
            }
        }

        public void LoadData(GameData data)
        {
            Clock.Set(data.daysCounter, Mathf.Repeat(data.timeOfDay, 24f));
            ShowTime();
            Raise(TimeSet);
        }

        public void SaveData(ref GameData data)
        {
            data.daysCounter = Clock.Day;
            data.timeOfDay = (float)Clock.TimeOfDay;
        }
    }
}
