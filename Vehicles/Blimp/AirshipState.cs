using KopliSoft.Dialogue;
using KopliSoft.SceneControl;
using UnityEngine;

namespace KopliSoft.Vehicles
{
    /// <summary>
    /// State of the airship during the chapter: landed, moored after the first night, the captain inside or out,
    /// talking to the captain unlocked. Switches the matching scene objects and keeps the state in the save game.
    /// Replaces the airship's Fungus state flowchart.
    /// Also plays the landing (the Animator state "Landing" on this object) and resumes it when a game saved during the
    /// landing is loaded: the animation is the only thing that moves the airship down, and its end event completes it.
    /// Changed by ink (airship_event), the morning (DayNightCycle.NewDay) and the Fungus message "ProtagonistExitsAirship".
    /// </summary>
    public class AirshipState : MonoBehaviour, IDataPersistence
    {
        [Header("Moored after the first night")]
        [SerializeField] private GameObject moving;
        [SerializeField] private GameObject anchored;

        [Header("The captain leaves the airship with the player")]
        [SerializeField] private GameObject captainInside;
        [SerializeField] private GameObject captainOutside;

        [Header("Landing complete")]
        [SerializeField] private GameObject machineNoise;
        [SerializeField] private GameObject landingNoise;
        [SerializeField] private GameObject exitControlCar;
        [SerializeField] private GameObject captainApproachedTrigger;

        [Header("Talking to the captain unlocked")]
        [SerializeField] private GameObject sleepTrigger;
        [SerializeField] private GameObject captainDialog;

        public static AirshipState Instance { get; private set; }

        private const string LandingAnimation = "Landing";
        private Animator animator;

        private AirshipSaveData state = new AirshipSaveData();

        public bool Moored { get { return state.moored; } }
        public bool CaptainInside { get { return state.captainInside; } }
        public bool LandingComplete { get { return state.landingComplete; } }
        public bool TalkingToCaptainUnlocked { get { return state.talkingToCaptainUnlocked; } }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Found multiple airship states in the scene");
            }
            Instance = this;
            animator = GetComponent<Animator>();
            FungusMessageRelay.MessageSent += OnFungusMessage;
            DayNightCycle.NewDay += Moor;
        }

        void OnDestroy()
        {
            FungusMessageRelay.MessageSent -= OnFungusMessage;
            DayNightCycle.NewDay -= Moor;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Events from ink: ~ airship_event("landing_complete"). Returns false for unknown events.
        /// </summary>
        public bool HandleEvent(string name)
        {
            switch (name)
            {
                case "landing_start": StartLanding(); return true;
                case "landing_complete": CompleteLanding(); return true;
                case "unlock_captain": UnlockTalkingToCaptain(); return true;
                case "moor": Moor(); return true;
                case "captain_disembarks": CaptainDisembarks(); return true;
                default: return false;
            }
        }

        private void OnFungusMessage(string message)
        {
            if (message == "ProtagonistExitsAirship")
            {
                CaptainDisembarks();
            }
        }

        /// <summary>The airship starts landing (ink, after the landing is approved).</summary>
        public void StartLanding()
        {
            state.landingStarted = true;
            PlayLanding(0f);
        }

        private void PlayLanding(float progress)
        {
            if (animator == null)
            {
                Debug.LogError("AirshipState: no Animator on the airship, it cannot land", this);
                return;
            }
            // The Animator is disabled in the scene until Anna approaches the captain (AnimatorTrigger on
            // Triggers/Captain Approached); after loading that has not happened, and Play on a disabled Animator does nothing.
            var justEnabled = !animator.enabled;
            animator.enabled = true;
            if (justEnabled)
            {
                // Initialise it now: a Play with a start time on an Animator enabled in the same frame may start from 0.
                animator.Update(0f);
            }
            animator.Play(LandingAnimation, 0, progress);
            if (progress > 0f)
            {
                // Apply the resumed pose at once, so the airship is where the save put it before anyone stands on it.
                animator.Update(0f);
            }
        }

        // How far the landing animation has played, 0..1 (0 if it is not playing).
        private float LandingProgress()
        {
            if (animator == null || !animator.isActiveAndEnabled)
            {
                return state.landingProgress;
            }
            var current = animator.GetCurrentAnimatorStateInfo(0);
            return current.IsName(LandingAnimation) ? Mathf.Clamp01(current.normalizedTime) : 0f;
        }

        /// <summary>The landing animation has finished.</summary>
        public void CompleteLanding()
        {
            state.landingComplete = true;
            ApplyLanding();
            SetActive(landingNoise, true);
        }

        /// <summary>The first night has passed: the airship stops moving and is anchored.</summary>
        public void Moor()
        {
            state.moored = true;
            ApplyMoored();
        }

        /// <summary>The player leaves the airship; the captain comes along.</summary>
        public void CaptainDisembarks()
        {
            state.captainInside = false;
            ApplyCaptainOutside();
        }

        /// <summary>A story event unlocks sleeping aboard and talking to the captain.</summary>
        public void UnlockTalkingToCaptain()
        {
            state.talkingToCaptainUnlocked = true;
            ApplyTalkingToCaptain();
        }

        public void LoadData(GameData data)
        {
            if (data.airship == null)
            {
                return;
            }
            state = data.airship;
            // Only what has happened is applied; the scene's initial setup covers the rest, as with the old flowchart.
            if (state.moored)
            {
                ApplyMoored();
            }
            if (!state.captainInside)
            {
                ApplyCaptainOutside();
            }
            if (state.landingComplete)
            {
                ApplyLanding();
            }
            if (state.talkingToCaptainUnlocked)
            {
                ApplyTalkingToCaptain();
            }
            if (state.landingStarted && !state.landingComplete)
            {
                // Saved during the landing: carry on from there; the animation's end event completes it.
                PlayLanding(state.landingProgress);
            }
        }

        public void SaveData(ref GameData data)
        {
            data.airship = new AirshipSaveData
            {
                moored = state.moored,
                captainInside = state.captainInside,
                landingComplete = state.landingComplete,
                landingStarted = state.landingStarted,
                landingProgress = state.landingStarted && !state.landingComplete ? LandingProgress() : 0f,
                talkingToCaptainUnlocked = state.talkingToCaptainUnlocked
            };
        }

        private void ApplyMoored()
        {
            SetActive(moving, false);
            SetActive(anchored, true);
        }

        private void ApplyCaptainOutside()
        {
            SetActive(captainInside, false);
            SetActive(captainOutside, true);
        }

        private void ApplyLanding()
        {
            SetActive(machineNoise, false);
            SetActive(exitControlCar, true);
            SetActive(captainApproachedTrigger, false);
        }

        private void ApplyTalkingToCaptain()
        {
            SetActive(sleepTrigger, true);
            SetActive(captainDialog, true);
        }

        private void SetActive(GameObject target, bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
            else
            {
                Debug.LogWarning("AirshipState: a scene reference is not set (Polygon → Investigation → Set Up Airship State)", this);
            }
        }
    }
}
