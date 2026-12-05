using UnityEngine;

namespace KopliSoft.Game
{
    /// <summary>
    /// The one character the player controls (Anna; there is no character switching). Lives on the "Characters" object,
    /// which characters are parented to after leaving the airship or dying. Locks the cursor when the chapter starts
    /// (UIController unlocks it while UI is open).
    /// Replaces the old CharacterSwitch (same script asset, so the scene component stays).
    /// </summary>
    public class PlayerCharacter : MonoBehaviour
    {
        /// <summary>The tag of the player character (Fungus flowcharts compare it as the "Interviewer").</summary>
        public const string Tag = "Protagonist";

        private static GameObject current;
        private static PlayerCharacter instance;

        /// <summary>The player character, or null if it is not in the loaded scenes.</summary>
        public static GameObject Current
        {
            get
            {
                if (current == null)
                {
                    current = GameObject.FindWithTag(Tag);
                }
                return current;
            }
        }

        /// <summary>The "Characters" object (this component's), or null.</summary>
        public static Transform Container { get { return instance != null ? instance.transform : null; } }

        /// <summary>True if the transform is the player character or a part of it.</summary>
        public static bool IsPlayer(Transform transform)
        {
            var player = Current;
            return player != null && transform != null && transform.IsChildOf(player.transform);
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError("Found multiple PlayerCharacter components in the scene", this);
            }
            instance = this;
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
