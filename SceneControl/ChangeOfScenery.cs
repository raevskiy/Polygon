using KopliSoft.Behaviour;
using Opsive.ThirdPersonController;
using System.Collections;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    public class ChangeOfScenery : MonoBehaviour
    {

        [SerializeField]
        private string sceneToLoad;
        [SerializeField]
        private string sceneToUnload;

        [SerializeField]
        private GameObject[] objectsToDeactivate;
        [SerializeField]
        private GameObject[] objectsToActivate;
        [SerializeField]
        private GameObject[] charactersToTeleport;
        [SerializeField]
        private GameObject[] teleports;
        [Tooltip("Moves the clock forward to this time of day in hours, e.g. 7.98 to sleep until 7:58 (next day if needed). -1: no change")]
        [SerializeField]
        private float time = -1f;
        [Tooltip("Fade to black around the change, when it concerns the player")]
        [SerializeField]
        private bool fadeScreen = true;


        [SerializeField]
        private bool switchOnTriggerEnter;
        [SerializeField]
        private LayerMask triggerLayerMask = (1 << LayerManager.Enemy) | (1 << LayerManager.Player);

        private SceneController sceneController;
        private GameObject collidedGameObject;

        void Start()
        {
            sceneController = FindObjectOfType<SceneController>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (switchOnTriggerEnter && triggerLayerMask == (triggerLayerMask | (1 << other.gameObject.layer)))
            {
                collidedGameObject = other.gameObject;
                Switch();
            }
        }

        public void Switch()
        {
            if (fadeScreen && ConcernsPlayer())
            {
                ScreenFader.Run(Apply);
            }
            else
            {
                Apply();
            }
        }

        private bool ConcernsPlayer()
        {
            if (switchOnTriggerEnter)
            {
                return IsPlayer(collidedGameObject);
            }
            // A change that teleports nobody still changes what the player sees.
            if (charactersToTeleport.Length == 0)
            {
                return true;
            }
            foreach (GameObject character in charactersToTeleport)
            {
                if (IsPlayer(character))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsPlayer(GameObject character)
        {
            return character != null && character.layer == LayerManager.Player;
        }

        private void Apply()
        {
            if (time >= 0)
            {
                if (GameClock.Instance != null)
                {
                    GameClock.Instance.SkipTo(time);
                }
                else
                {
                    Debug.LogError(name + ": ChangeOfScenery sets the time, but there is no GameClock in the scene", this);
                }
            }

            Deactivate();
            Activate();
            Teleport();
        }

        private void Deactivate()
        {
            if (sceneToUnload != null)
            {
                sceneController.RemoveSeamlessScene(sceneToUnload);
            }

            foreach (GameObject gameObject in objectsToDeactivate)
            {
                if (gameObject != null)
                {
                    SeamlessSceneLoader loader = gameObject.GetComponentInChildren<SeamlessSceneLoader>();
                    if (loader != null)
                    {
                        loader.Unload();
                    }

                    gameObject.SetActive(false);
                }
            }
        }

        private void Activate()
        {
            if (sceneToLoad != null)
            {
                sceneController.AddSeamlessScene(sceneToLoad);
            }

            foreach (GameObject gameObject in objectsToActivate)
            {
                if (gameObject != null)
                {
                    gameObject.SetActive(true);
                }
            }
        }

        private void Teleport()
        {
            if (switchOnTriggerEnter)
            {
                Teleport(collidedGameObject, teleports[0]);
            }
            else
            {
                for (int i = 0; i < charactersToTeleport.Length; i++)
                {
                    Teleport(charactersToTeleport[i], teleports[i]);
                }
            }
        }

        private void Teleport(GameObject character, GameObject teleport)
        {
            // An empty slot used to throw a NullReferenceException that Fungus' InvokeMethod reported without any context.
            if (character == null || teleport == null)
            {
                Debug.LogError(name + ": ChangeOfScenery has an empty " + (character == null ? "Characters To Teleport" : "Teleports") +
                    " slot, nothing is teleported", this);
                return;
            }
            PatrolController patrolController = character.GetComponent<PatrolController>();
            if (patrolController != null && patrolController.enabled)
            {
                patrolController.TeleportToWaypoint(teleport);
            }
            else
            {
                character.transform.position = teleport.transform.position;
                character.transform.rotation = teleport.transform.rotation;
            }
        }
    }
}
