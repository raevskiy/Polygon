using KopliSoft.Behaviour;
using KopliSoft.Interaction;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// Puts NPCs (PatrolController) to sleep when they are far from the camera and out of view, and wakes them when the
    /// camera comes near or sees them. A sleeping NPC has its behaviour tree, movement, IK and animation switched off
    /// (PatrolController.Sleep); a route change while it sleeps puts it straight onto the new route.
    /// One per scene, e.g. on SceneController.
    /// </summary>
    public class NpcSleep : MonoBehaviour
    {
        [Tooltip("NPCs to manage. Empty: every PatrolController in the loaded scenes when the game starts")]
        [SerializeField] private PatrolController[] npcs;
        [Tooltip("Closer than this (metres from the camera) an NPC is always awake")]
        [SerializeField] private float nearRadius = 40f;
        [Tooltip("Closer than this an NPC is awake if the camera sees it")]
        [SerializeField] private float viewRadius = 120f;
        [Tooltip("An NPC falls asleep only this many metres beyond the radius it woke at, so it does not flicker at the edge")]
        [SerializeField] private float margin = 10f;
        [Tooltip("Seconds between checks")]
        [SerializeField] private float interval = 0.5f;

        private readonly Plane[] frustum = new Plane[6];
        private float nextCheck;

        private void Start()
        {
            if (npcs == null || npcs.Length == 0)
            {
                npcs = FindObjectsOfType<PatrolController>(true);
            }
        }

        private void Update()
        {
            if (Time.time < nextCheck)
            {
                return;
            }
            nextCheck = Time.time + interval;

            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }
            GeometryUtility.CalculateFrustumPlanes(camera, frustum);
            var eye = camera.transform.position;
            foreach (var npc in npcs)
            {
                if (npc == null || !npc.isActiveAndEnabled || IsExempt(npc))
                {
                    continue;
                }
                var distance = Vector3.Distance(eye, npc.transform.position);
                var seen = GeometryUtility.TestPlanesAABB(frustum, new Bounds(npc.transform.position + Vector3.up, new Vector3(1f, 2f, 1f)));
                if (npc.IsAsleep)
                {
                    if (distance < nearRadius || seen && distance < viewRadius)
                    {
                        npc.Wake();
                    }
                }
                else if (distance > nearRadius + margin && (!seen || distance > viewRadius + margin))
                {
                    npc.Sleep();
                }
            }
        }

        // Never put to sleep: the player character, characters set up to be player-controlled (a ControllerHandler, left
        // from the old character switching), the dead and NPCs in a conversation.
        private static bool IsExempt(PatrolController npc)
        {
            if (npc.gameObject == KopliSoft.Game.PlayerCharacter.Current || npc.GetComponent<Opsive.ThirdPersonController.ControllerHandler>() != null)
            {
                return true;
            }
            var health = npc.GetComponent<Opsive.ThirdPersonController.Health>();
            if (health != null && health.CurrentHealth <= 0)
            {
                return true;
            }
            var conversation = npc.GetComponentInChildren<ConversationInteractable>();
            return conversation != null && conversation.IsInProgress();
        }
    }
}
