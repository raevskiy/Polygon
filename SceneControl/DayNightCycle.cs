using System;
using KopliSoft.Behaviour;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// What changes between day and night: the day and night scene objects and the NPCs' patrols (plan A by day, plan B
    /// by night). GameClock says when; after a new or loaded game it shows the state of the clock's time.
    /// Replaces the Fungus "Day" and "Night" flowcharts.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private GameObject dayScene;
        [SerializeField] private GameObject nightScene;
        [SerializeField] private PatrolController[] patrols;

        /// <summary>Raised each morning the clock passes, after the day scene is on.</summary>
        public static event Action NewDay;

        public static DayNightCycle Instance { get; private set; }

        // What is shown now. The scene is set up for the day, and the patrols start on plan A.
        private bool showingDay = true;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Found multiple day night cycles in the scene");
            }
            Instance = this;
            GameClock.DayStarted += OnDayStarted;
            GameClock.NightStarted += ShowNight;
            GameClock.TimeSet += ShowClockTime;
        }

        void Start()
        {
            if (GameClock.Instance == null)
            {
                Debug.LogError("DayNightCycle: no GameClock in the scene", this);
                return;
            }
            ShowClockTime();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            GameClock.DayStarted -= OnDayStarted;
            GameClock.NightStarted -= ShowNight;
            GameClock.TimeSet -= ShowClockTime;
        }

        private void OnDayStarted()
        {
            ShowDay();
            if (NewDay != null)
            {
                NewDay();
            }
        }

        // A new or loaded game: show day or night without raising a morning.
        private void ShowClockTime()
        {
            var clock = GameClock.Instance;
            if (clock == null)
            {
                return;
            }
            if (clock.Clock.IsDaytime)
            {
                ShowDay();
            }
            else
            {
                ShowNight();
            }
        }

        private void ShowDay()
        {
            SetActive(nightScene, false);
            SetActive(dayScene, true);
            if (!showingDay)
            {
                showingDay = true;
                foreach (var patrol in patrols)
                {
                    if (patrol != null)
                    {
                        patrol.FollowPlanA();
                    }
                }
            }
        }

        private void ShowNight()
        {
            SetActive(dayScene, false);
            SetActive(nightScene, true);
            if (showingDay)
            {
                showingDay = false;
                foreach (var patrol in patrols)
                {
                    if (patrol != null)
                    {
                        patrol.FollowPlanB();
                    }
                }
            }
        }

        private void SetActive(GameObject target, bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
            else
            {
                Debug.LogWarning("DayNightCycle: a scene reference is not set (Polygon → Time → Set Up Day Night Cycle)", this);
            }
        }
    }
}
