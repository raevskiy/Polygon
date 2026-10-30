using System;
using AC.LSky;
using KopliSoft.Behaviour;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// What changes between day and night: the day and night scene objects and the NPCs' patrols (plan A by day, plan B
    /// by night). LSkyTOD says when. Also counts the days. Replaces the Fungus "Day" and "Night" flowcharts.
    /// </summary>
    public class DayNightCycle : MonoBehaviour, IDataPersistence
    {
        [SerializeField] private GameObject dayScene;
        [SerializeField] private GameObject nightScene;
        [SerializeField] private PatrolController[] patrols;

        /// <summary>Raised each morning, after the day scene is on.</summary>
        public static event Action NewDay;

        public int DaysCounter { get; private set; }

        private LSkyTOD timeOfDay;

        void Awake()
        {
            timeOfDay = FindObjectOfType<LSkyTOD>();
            if (timeOfDay == null)
            {
                Debug.LogError("DayNightCycle: no LSkyTOD in the scene", this);
                return;
            }
            timeOfDay.DayChanged += OnDayChanged;
        }

        void OnDestroy()
        {
            if (timeOfDay != null)
            {
                timeOfDay.DayChanged -= OnDayChanged;
            }
        }

        private void OnDayChanged(bool day)
        {
            if (day)
            {
                StartDay();
            }
            else
            {
                StartNight();
            }
        }

        private void StartDay()
        {
            SetActive(nightScene, false);
            SetActive(dayScene, true);
            foreach (var patrol in patrols)
            {
                if (patrol != null)
                {
                    patrol.FollowPlanA();
                }
            }
            DaysCounter++;
            if (NewDay != null)
            {
                NewDay();
            }
        }

        private void StartNight()
        {
            SetActive(dayScene, false);
            SetActive(nightScene, true);
            foreach (var patrol in patrols)
            {
                if (patrol != null)
                {
                    patrol.FollowPlanB();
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

        public void LoadData(GameData data)
        {
            DaysCounter = data.daysCounter;
        }

        public void SaveData(ref GameData data)
        {
            data.daysCounter = DaysCounter;
        }
    }
}
