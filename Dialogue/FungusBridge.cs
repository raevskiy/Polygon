using Fungus;
using Ink.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Lets ink read and set boolean variables of Fungus flowcharts while content is split between both systems,
    /// e.g. an ink conversation setting a flag that a Fungus flowchart still checks.
    /// Declared as EXTERNAL in case_functions.ink.
    /// </summary>
    public static class FungusBridge
    {
        public static void Bind(Story story)
        {
            story.BindExternalFunction("fungus_set_bool", (string flowchart, string variable, bool value) => SetBool(flowchart, variable, value), false);
            story.BindExternalFunction("fungus_bool", (string flowchart, string variable) => (object)GetBool(flowchart, variable), true);
            story.BindExternalFunction("fungus_message", (string message) => Flowchart.BroadcastFungusMessage(message), false);
            story.BindExternalFunction("set_active", (string path, bool active) => SetActive(path, active), false);
            story.BindExternalFunction("play_animation", (string path, string state) => PlayAnimation(path, state), false);
            story.BindExternalFunction("change_scenery", (string path) => ChangeScenery(path), false);
            story.BindExternalFunction("npc_teleport", (string npcPath, string waypointPath) => NpcTeleport(npcPath, waypointPath), false);
            story.BindExternalFunction("npc_face", (string npcPath, string targetPath) => NpcFace(npcPath, targetPath), false);
            story.BindExternalFunction("can_see",(string observerPath, string targetPath, float maxDistance) => (object)CanSee(observerPath, targetPath, maxDistance), true);
        }

        /// <summary>
        /// During a conversation, turns the NPC (its ConversationInteractable) towards the object at targetPath;
        /// an empty targetPath turns it back to the interviewer.
        /// </summary>
        public static void NpcFace(string npcPath, string targetPath)
        {
            var npc = FindByPath(npcPath);
            var conversation = npc != null ? npc.GetComponentInChildren<KopliSoft.Interaction.ConversationInteractable>(true) : null;
            if (conversation == null)
            {
                Debug.LogWarning("Ink: no ConversationInteractable at or under '" + npcPath + "'");
                return;
            }
            if (string.IsNullOrEmpty(targetPath))
            {
                conversation.Face(null);
                return;
            }
            var target = FindByPath(targetPath);
            if (target != null)
            {
                conversation.Face(target.transform);
            }
        }

        /// <summary>
        /// True if the target is within maxDistance metres of the observer and nothing solid stands between the observer's
        /// eyes and the target (the player does not block the view). Both are hierarchy paths; inactive objects are not seen.
        /// </summary>
        public static bool CanSee(string observerPath, string targetPath, float maxDistance)
        {
            var observer = FindByPath(observerPath);
            var target = FindByPath(targetPath);
            if (observer == null || target == null || !observer.activeInHierarchy || !target.activeInHierarchy)
            {
                return false;
            }
            if (Vector3.Distance(observer.transform.position, target.transform.position) > maxDistance)
            {
                return false;
            }
            var eyes = observer.transform.position + Vector3.up * 1.6f;
            var toTarget = Centre(target) - eyes;
            foreach (var hit in Physics.RaycastAll(eyes, toTarget.normalized, toTarget.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var hitTransform = hit.collider.transform;
                if (!hitTransform.IsChildOf(observer.transform) && !hitTransform.IsChildOf(target.transform) && !IsPlayer(hitTransform))
                {
                    return false;
                }
            }
            return true;
        }

        // The middle of the object's solid colliders, or a metre above its origin.
        private static Vector3 Centre(GameObject target)
        {
            Bounds? bounds = null;
            foreach (var collider in target.GetComponentsInChildren<Collider>())
            {
                if (collider.isTrigger || !collider.enabled)
                {
                    continue;
                }
                if (bounds.HasValue)
                {
                    var b = bounds.Value;
                    b.Encapsulate(collider.bounds);
                    bounds = b;
                }
                else
                {
                    bounds = collider.bounds;
                }
            }
            return bounds.HasValue ? bounds.Value.center : target.transform.position + Vector3.up;
        }

        private static bool IsPlayer(Transform transform)
        {
            return KopliSoft.Game.PlayerCharacter.IsPlayer(transform);
        }

        /// <summary>
        /// Runs the ChangeOfScenery (teleport, scene streaming, time of day) on the object at the path.
        /// </summary>
        public static void ChangeScenery(string path)
        {
            var found = FindByPath(path);
            var scenery = found != null ? found.GetComponent<KopliSoft.SceneControl.ChangeOfScenery>() : null;
            if (scenery == null)
            {
                Debug.LogWarning("Ink: no ChangeOfScenery at '" + path + "'");
                return;
            }
            scenery.Switch();
        }

        /// <summary>
        /// Moves an NPC (PatrolController) to a waypoint object.
        /// </summary>
        public static void NpcTeleport(string npcPath, string waypointPath)
        {
            var npc = FindByPath(npcPath);
            var patrol = npc != null ? npc.GetComponent<KopliSoft.Behaviour.PatrolController>() : null;
            var waypoint = FindByPath(waypointPath);
            if (patrol == null || waypoint == null)
            {
                Debug.LogWarning("Ink: npc_teleport needs a PatrolController at '" + npcPath + "' and a waypoint at '" + waypointPath + "'");
                return;
            }
            // Called right after change_scenery, the NPC should move while the screen is black too.
            KopliSoft.SceneControl.ScreenFader.RunBehindFade(() => patrol.Teleport(waypoint));
        }

        /// <summary>
        /// Activates or deactivates a scene object by its hierarchy path, e.g. "/NPC/Cap/Dialog". Finds inactive objects too.
        /// </summary>
        public static void SetActive(string path, bool active)
        {
            var found = FindByPath(path);
            if (found != null)
            {
                found.SetActive(active);
            }
        }

        /// <summary>
        /// Plays an Animator state from its start, like Fungus' PlayAnimState, e.g. ("/Vehicles/Airship", "Landing").
        /// </summary>
        public static void PlayAnimation(string path, string state)
        {
            var found = FindByPath(path);
            var animator = found != null ? found.GetComponent<Animator>() : null;
            if (animator == null)
            {
                Debug.LogWarning("Ink: no Animator at '" + path + "'");
                return;
            }
            animator.Play(state, -1, 0f);
        }

        // A scene object by its hierarchy path in any loaded scene, inactive ones included.
        private static GameObject FindByPath(string path)
        {
            var parts = path.TrimStart('/').Split(new[] { '/' }, 2);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                foreach (var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                {
                    if (root.name == parts[0])
                    {
                        var found = parts.Length == 1 ? root.transform : root.transform.Find(parts[1]);
                        if (found != null)
                        {
                            return found.gameObject;
                        }
                    }
                }
            }
            Debug.LogWarning("Ink: no scene object at '" + path + "'");
            return null;
        }

        public static void SetBool(string flowchartName, string variable, bool value)
        {
            var flowchart = Find(flowchartName, variable);
            if (flowchart != null)
            {
                flowchart.SetBooleanVariable(variable, value);
            }
        }

        public static bool GetBool(string flowchartName, string variable)
        {
            var flowchart = Find(flowchartName, variable);
            return flowchart != null && flowchart.GetBooleanVariable(variable);
        }

        private static Flowchart Find(string flowchartName, string variable)
        {
            foreach (var flowchart in Flowchart.CachedFlowcharts)
            {
                if (flowchart != null && flowchart.name.Trim() == flowchartName && flowchart.HasVariable(variable))
                {
                    return flowchart;
                }
            }
            // Inactive flowcharts are not in the cache.
            foreach (var flowchart in UnityEngine.Object.FindObjectsOfType<Flowchart>(true))
            {
                if (flowchart.name.Trim() == flowchartName && flowchart.HasVariable(variable))
                {
                    return flowchart;
                }
            }
            Debug.LogWarning("Ink: no Fungus flowchart '" + flowchartName + "' with variable '" + variable + "'");
            return null;
        }
    }
}
