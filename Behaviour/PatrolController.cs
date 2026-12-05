using BehaviorDesigner.Runtime;
using Opsive.DeathmatchAIKit.AI;
using Opsive.ThirdPersonController.Abilities;
using Opsive.ThirdPersonController.Wrappers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace KopliSoft.Behaviour
{
    [System.Serializable]
    public class TrackEvent : UnityEvent<string, string>
    {
    }

    /// <summary>
    /// An NPC's patrol: plans A..H (waypoint lists for the behaviour tree's "Waypoints"), single waypoints, waiting.
    /// Saves where the NPC stands and which plan it follows (by hierarchy path); after loading it is put back and resumes
    /// the plan, after DayNightCycle has applied the clock's plan, so a story plan wins.
    /// </summary>
    [RequireComponent(typeof(CharacterHealth))]
    public class PatrolController : MonoBehaviour, IDataPersistence
    {
        public static TrackEvent trackEvent = new TrackEvent();

        public List<GameObject> planA;
        public List<GameObject> planB;
        public List<GameObject> planC;
        public List<GameObject> planD;
        public List<GameObject> planE;
        public List<GameObject> planF;
        public List<GameObject> planG;
        public List<GameObject> planH;
        public GameObject waitingPoint;

        [SerializeField]
        protected string flowchartName;
        [SerializeField]
        private Fungus.Flowchart flowchart;
        [SerializeField]
        protected GameObject trackedTarget;
        [SerializeField]
        private string characterName;

        private CharacterHealth health;
        private BehaviorTree behaviorTree;
        private DeathmatchAgent deathmatchAgent;
        private NavMeshAgent navMeshAgent;
        private Opsive.ThirdPersonController.Wrappers.Inventory inventory;
        private RigidbodyCharacterController characterController;
        private SpeedChange speedChange;

        private bool trackedTargetFound;
        private int disableBehaviorCounter = 0;

        // The plan being followed, for the save game (see NpcSaveData.plan).
        private string currentPlan = "";

        // Asleep (NpcSleep): far from the camera, the NPC stands still and costs almost nothing.
        private bool asleep;
        private bool wasStopped;
        private readonly List<UnityEngine.Behaviour> sleptComponents = new List<UnityEngine.Behaviour>();

        // Awake, not Start: DayNightCycle may call FollowPlan* in the same frame the NPC is activated,
        // before Start has run.
        void Awake()
        {
            health = GetComponent(typeof(CharacterHealth)) as CharacterHealth;
            behaviorTree = GetComponent<BehaviorTree>();
            deathmatchAgent = GetComponent<DeathmatchAgent>();
            navMeshAgent = GetComponent<NavMeshAgent>();
            characterController = GetComponent<RigidbodyCharacterController>();
            speedChange = GetComponent<SpeedChange>();
            inventory = GetComponent<Opsive.ThirdPersonController.Wrappers.Inventory>();
        }

        void Start()
        {
            if (flowchart == null && flowchartName != null && flowchartName.Trim().Length != 0)
            {
                flowchart = GameObject.Find("/Fungus/Flowcharts/" + flowchartName).GetComponent<Fungus.Flowchart>();
            }

            trackEvent.AddListener(TrackTargetsInLayers);
        }

        void Update()
        {
            if (flowchart != null && !trackedTargetFound && behaviorTree.GetVariable("Target").GetValue() == trackedTarget)
            {
                trackedTargetFound = true;
                flowchart.ExecuteBlock("Main");
            }
        }

        public void FollowPlanA()
        {
            FollowPlan(planA, "A");
        }

        public void FollowPlanB()
        {
            FollowPlan(planB, "B");
        }

        public void FollowPlanC()
        {
            FollowPlan(planC, "C");
        }

        public void FollowPlanD()
        {
            FollowPlan(planD, "D");
            Run();
        }

        public void FollowPlanE()
        {
            FollowPlan(planE, "E");
        }

        public void FollowPlanF()
        {
            FollowPlan(planF, "F");
        }

        public void FollowPlanG()
        {
            FollowPlan(planG, "G");
        }

        public void FollowPlanH()
        {
            FollowPlan(planH, "H");
        }

        public void WaitAtPlace()
        {
            WaitAt(transform.position);
        }

        private void WaitAt(Vector3 position)
        {
            waitingPoint.transform.position = position;
            GoToWaypoint(waitingPoint);
            currentPlan = WaitPlan;
        }

        public void CheckAlarm(GameObject alarmSource)
        {
            if (planA != null && planA.Count > 0)
            {
                behaviorTree.SetVariableValue("Waypoints", planA);
                currentPlan = "A";
            }
            
            health.Damage(0, Vector3.zero, Vector3.zero, alarmSource);
        }

        public void GoToWaypoint(GameObject waypoint)
        {
            currentPlan = waypoint == waitingPoint ? WaitPlan : WaypointPlan + PathOf(waypoint.transform);
            DisableBehavior();
            List<GameObject> gameObjects = new List<GameObject>
            {
                waypoint
            };
            StartCoroutine(SetWaypoints(gameObjects));
        }

        public void TeleportToWaypoint(GameObject waypoint)
        {
            GoToWaypoint(waypoint);
            navMeshAgent.Warp(waypoint.transform.position);
        }

        public void Teleport(GameObject waypoint)
        {
            KopliSoft.Game.CharacterPlacement.Place(gameObject, waypoint.transform.position, waypoint.transform.rotation);
        }

        private void FollowPlan(List<GameObject> plan, string name)
        {
            currentPlan = name;
            DisableBehavior();
            StartCoroutine(SetWaypoints(plan));
        }

        IEnumerator SetWaypoints(List<GameObject> plan)
        {
            while (behaviorTree.ExecutionStatus == BehaviorDesigner.Runtime.Tasks.TaskStatus.Running)
            {
                yield return new WaitForSeconds(.1f);
            }
            
            behaviorTree.SetVariableValue("Waypoints", plan);
            if (asleep)
            {
                // Nobody sees it walk to the new route: put it where it would arrive, so it is there when Anna comes.
                JumpToNearest(plan);
            }

            EnableBehavior();
        }

        public void EnableBehavior()
        {
            disableBehaviorCounter--;
            if (disableBehaviorCounter == 0)
            {
                behaviorTree.EnableBehavior();
            }
        }

        public void DisableBehavior()
        {
            if (disableBehaviorCounter == 0)
            {
                behaviorTree.DisableBehavior();
            }
            disableBehaviorCounter++;
        }

        public bool IsAsleep { get { return asleep; } }

        /// <summary>
        /// Stops the NPC's AI, movement and animation (NpcSleep, when it is far from the camera). Route changes while
        /// asleep move it straight onto the new route. Wake() restores everything.
        /// </summary>
        public void Sleep()
        {
            if (asleep)
            {
                return;
            }
            asleep = true;
            DisableBehavior();
            if (navMeshAgent != null && navMeshAgent.isOnNavMesh)
            {
                wasStopped = navMeshAgent.isStopped;
                navMeshAgent.isStopped = true;
            }
            var animator = GetComponent<Animator>();
            if (animator != null)
            {
                animator.keepAnimatorStateOnDisable = true;
            }
            SleepComponent(GetComponent<Opsive.ThirdPersonController.NavMeshAgentBridge>());
            SleepComponent(GetComponent<Opsive.ThirdPersonController.CharacterIK>());
            SleepComponent(animator);
            if (characterController != null)
            {
                characterController.StopMovement();
            }
        }

        public void Wake()
        {
            if (!asleep)
            {
                return;
            }
            asleep = false;
            foreach (var component in sleptComponents)
            {
                if (component != null)
                {
                    component.enabled = true;
                }
            }
            sleptComponents.Clear();
            if (navMeshAgent != null && navMeshAgent.isOnNavMesh)
            {
                navMeshAgent.Warp(transform.position);
                navMeshAgent.isStopped = wasStopped;
            }
            EnableBehavior();
        }

        private void SleepComponent(UnityEngine.Behaviour component)
        {
            if (component != null && component.enabled)
            {
                component.enabled = false;
                sleptComponents.Add(component);
            }
        }

        // Places the NPC at the waypoint of the plan nearest to it: the one the patrol would walk to first.
        private void JumpToNearest(List<GameObject> plan)
        {
            GameObject nearest = null;
            var best = float.MaxValue;
            foreach (var waypoint in plan)
            {
                if (waypoint == null)
                {
                    continue;
                }
                var distance = (waypoint.transform.position - transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = waypoint;
                }
            }
            if (nearest == null)
            {
                return;
            }
            var position = nearest.transform.position;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(position, out hit, 2f, NavMesh.AllAreas))
            {
                position = hit.position;
            }
            KopliSoft.Game.CharacterPlacement.Place(gameObject, position, nearest.transform.rotation);
        }

        // ---- Save game -----------------------------------------------------------------------------------------

        private const string WaitPlan = "Wait";
        private const string WaypointPlan = "Waypoint:";

        private string SaveKey { get { return PathOf(transform); } }

        private static string PathOf(Transform t)
        {
            var path = "/" + t.name;
            for (var parent = t.parent; parent != null; parent = parent.parent)
            {
                path = "/" + parent.name + path;
            }
            return path;
        }

        public void SaveData(ref GameData data)
        {
            if (data.npcs == null)
            {
                data.npcs = new Dictionary<string, NpcSaveData>();
            }
            data.npcs[SaveKey] = new NpcSaveData
            {
                position = transform.position,
                rotation = transform.rotation,
                plan = currentPlan,
                waitPosition = waitingPoint != null ? waitingPoint.transform.position : Vector3.zero
            };
        }

        public void LoadData(GameData data)
        {
            NpcSaveData saved;
            if (data.npcs == null || !data.npcs.TryGetValue(SaveKey, out saved) || saved == null)
            {
                // Not in this save (an older save, or an NPC added since): it starts where the scene puts it.
                return;
            }
            KopliSoft.Game.CharacterPlacement.Place(gameObject, saved.position, saved.rotation);
            if (health != null && health.CurrentHealth <= 0)
            {
                return;
            }
            // One frame later: DayNightCycle applies the clock's plan (A or B) while the game loads; the saved plan wins.
            StartCoroutine(RestorePlan(saved));
        }

        private IEnumerator RestorePlan(NpcSaveData saved)
        {
            yield return null;
            var plan = saved.plan ?? "";
            if (plan == currentPlan && plan != WaitPlan && !plan.StartsWith(WaypointPlan))
            {
                yield break;
            }
            switch (plan)
            {
                case "A": FollowPlanA(); break;
                case "B": FollowPlanB(); break;
                case "C": FollowPlanC(); break;
                case "D": FollowPlanD(); break;
                case "E": FollowPlanE(); break;
                case "F": FollowPlanF(); break;
                case "G": FollowPlanG(); break;
                case "H": FollowPlanH(); break;
                case WaitPlan:
                    if (waitingPoint != null)
                    {
                        WaitAt(saved.waitPosition);
                    }
                    break;
                default:
                    if (plan.StartsWith(WaypointPlan))
                    {
                        var waypoint = FindByPath(plan.Substring(WaypointPlan.Length));
                        if (waypoint != null)
                        {
                            GoToWaypoint(waypoint);
                        }
                        else
                        {
                            Debug.LogWarning("PatrolController: saved waypoint '" + plan + "' not found", this);
                        }
                    }
                    break;
            }
        }

        // A scene object by its hierarchy path, inactive ones included.
        private static GameObject FindByPath(string path)
        {
            var parts = path.TrimStart('/').Split(new[] { '/' }, 2);
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects())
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
            return null;
        }

        public void TrackTargetsInLayers(string layersCsv)
        {
            string[] layers = layersCsv.Split(',');
            deathmatchAgent.TargetLayerMask = LayerMask.GetMask(layers);
        }

        private void TrackTargetsInLayers(string characterName, string layersCsv)
        {
            if (characterName.Equals(this.characterName))
            {
                TrackTargetsInLayers(layersCsv);
            }
        }

        public void SendTrackTargetsInLayersEvent(string characterName, string layersCsv)
        {
            trackEvent.Invoke(characterName, layersCsv);
        }

        public void Run()
        {
            characterController.TryStartAbility(speedChange);
        }

        public void Walk()
        {
            characterController.TryStopAbility(speedChange);
        }
    }
}

