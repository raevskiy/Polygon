using Opsive.ThirdPersonController;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KopliSoft.Interaction
{
    public abstract class BaseInteractable : MonoBehaviour, IInteractable
    {
        [Tooltip("The ID of the Interactable. Used for ability filtering by the character. -1 indicates no ID")]
        [SerializeField]
        protected int m_ID = -1;
        [Tooltip("The layer of objects that can perform the interaction")]
        [SerializeField]
        protected LayerMask m_InteractorLayer;
        [Tooltip("The offset that the interactor should move to when interacting. A value of -1 means no movement on that axis")]
        [SerializeField]
        protected Vector3 m_TargetInteractorOffset = new Vector3(-1, -1, -1);
        [Tooltip("What the interaction hint says, e.g. \"Talk\" (shown as \"[F] Talk\"). Empty: the default of this kind of interactable")]
        [SerializeField]
        protected string m_Hint;

        protected Transform m_Interactor;
        protected Transform m_Transform;
        protected GameObject m_InteractorGameObject;

        // The interactor's colliders inside the trigger: a character has several (capsule, body parts), and it has left
        // only when all of them have.
        private readonly HashSet<Collider> interactorColliders = new HashSet<Collider>();

        // The trigger colliders on this object. Unity also sends this object the trigger events of every other collider
        // under the same Rigidbody (e.g. a horse's mount triggers, when this sits on the horse), so an event only counts if
        // the interactor really touches one of these.
        private Collider[] ownTriggers;

        // The interactables each interactor is inside, the latest last. Opsive's Interact ability holds only one, so
        // leaving one of two overlapping triggers (a horse's saddlebags next to a person) hands it the other again.
        private static readonly Dictionary<GameObject, List<BaseInteractable>> InRange = new Dictionary<GameObject, List<BaseInteractable>>();

        public abstract bool CanInteract();
        public abstract void Interact();

        /// <summary>
        /// The verb of the interaction hint (KopliSoft.UI.InteractionHintMonitor).
        /// </summary>
        public string Hint { get { return string.IsNullOrEmpty(m_Hint) ? DefaultHint : m_Hint; } }

        protected virtual string DefaultHint { get { return "Interact"; } }

        private void Awake()
        {
            m_Transform = transform;
            // Activate when an object with the specified interactor layer is within the trigger.
            enabled = false;
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (!Utility.InLayerMask(other.gameObject.layer, m_InteractorLayer.value) || !Touches(other))
            {
                return;
            }
            var interactor = InteractorOf(other);
            if (m_Interactor == null)
            {
                m_Interactor = interactor;
                m_InteractorGameObject = interactor.gameObject;
                interactorColliders.Clear();
                enabled = true;
                List<BaseInteractable> inRange;
                if (!InRange.TryGetValue(m_InteractorGameObject, out inRange))
                {
                    InRange[m_InteractorGameObject] = inRange = new List<BaseInteractable>();
                }
                inRange.Remove(this);
                inRange.Add(this);
                EventHandler.ExecuteEvent<IInteractable>(m_InteractorGameObject, "OnInteractableHasInteractable", this);
            }
            if (interactor == m_Interactor)
            {
                interactorColliders.Add(other);
            }
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            if (m_Interactor == null || !interactorColliders.Contains(other) || Touches(other))
            {
                // Still inside: the exit came from another trigger of the same Rigidbody.
                return;
            }
            interactorColliders.Remove(other);
            // Colliders switched off inside the trigger never send an exit.
            interactorColliders.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
            if (interactorColliders.Count == 0)
            {
                Leave();
            }
        }

        // Enabled only while an interactor is inside. An exit that came while the colliders still touched (ignored above)
        // gets no second event, so check now and then whether the interactor is really still here.
        private void FixedUpdate()
        {
            if (m_Interactor == null || Time.frameCount % 10 != 0)
            {
                return;
            }
            interactorColliders.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy || !Touches(c));
            if (interactorColliders.Count == 0)
            {
                Leave();
            }
        }

        /// <summary>The interactor has left the trigger (or the interactable was switched off); m_Interactor is already null.</summary>
        protected virtual void OnInteractorLeft(Transform interactor)
        {
        }

        // Does the collider overlap one of this object's own triggers? Without own triggers every event counts, as before.
        private bool Touches(Collider other)
        {
            if (ownTriggers == null)
            {
                var triggers = new List<Collider>();
                foreach (var own in GetComponents<Collider>())
                {
                    if (own.isTrigger)
                    {
                        triggers.Add(own);
                    }
                }
                ownTriggers = triggers.ToArray();
            }
            if (ownTriggers.Length == 0 || other == null)
            {
                return ownTriggers.Length == 0;
            }
            foreach (var own in ownTriggers)
            {
                Vector3 direction;
                float distance;
                if (own != null && own.enabled && Physics.ComputePenetration(own, own.transform.position, own.transform.rotation,
                    other, other.transform.position, other.transform.rotation, out direction, out distance))
                {
                    return true;
                }
            }
            return false;
        }

        // The character a collider belongs to: Opsive's character root (where its abilities listen), not a body part.
        private static Transform InteractorOf(Collider other)
        {
            var controller = other.GetComponentInParent<RigidbodyCharacterController>();
            if (controller != null)
            {
                return controller.transform;
            }
            return other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        }

        private void Leave()
        {
            var interactor = m_Interactor;
            var interactorObject = m_InteractorGameObject;
            m_Interactor = null;
            interactorColliders.Clear();
            enabled = false;
            BaseInteractable next = null;
            List<BaseInteractable> inRange;
            if (InRange.TryGetValue(interactorObject, out inRange))
            {
                inRange.Remove(this);
                inRange.RemoveAll(i => i == null || i.m_Interactor == null);
                if (inRange.Count > 0)
                {
                    next = inRange[inRange.Count - 1];
                }
                else
                {
                    InRange.Remove(interactorObject);
                }
            }
            if (interactorObject != null)
            {
                EventHandler.ExecuteEvent<IInteractable>(interactorObject, "OnInteractableHasInteractable", next);
            }
            OnInteractorLeft(interactor);
        }

        // Switched off while the interactor is inside (e.g. by InkVariableObjects): no trigger exit comes.
        private void OnDisable()
        {
            if (m_Interactor != null && !gameObject.activeInHierarchy)
            {
                Leave();
            }
        }

        private void OnDestroy()
        {
            if (m_Interactor != null)
            {
                Leave();
            }
        }

        public int GetInteractableID()
        {
            return m_ID;
        }

        public void SetInteractableID(int id)
        {
            this.m_ID = id;
        }

        public void SetInteractorLayer(string[] layerNames)
        {
            m_InteractorLayer = LayerMask.GetMask(layerNames);
        }

        public bool RequiresTargetInteractorPosition()
        {
            return m_TargetInteractorOffset.x != -1 || m_TargetInteractorOffset.y != -1 || m_TargetInteractorOffset.z != -1;
        }

        public Quaternion GetTargetInteractorRotation()
        {
            // The character should be facing the opposite direction the interactable object is facing.
            return Quaternion.LookRotation(-m_Transform.forward);
        }

        public Vector3 GetTargetInteractorPosition(Transform interactorTransform)
        {
            // Ignore the axis if the offset has a -1 value.
            var position = m_Transform.InverseTransformPoint(interactorTransform.position);
            if (m_TargetInteractorOffset.x != -1)
            {
                position.x = m_TargetInteractorOffset.x;
            }
            if (m_TargetInteractorOffset.y != -1)
            {
                position.y = m_TargetInteractorOffset.y;
            }
            if (m_TargetInteractorOffset.z != -1)
            {
                position.z = m_TargetInteractorOffset.z;
            }
            return m_Transform.TransformPoint(position);
        }

        protected bool IsInCriminalMode()
        {
            Criminal criminal = m_Interactor.GetComponent<Criminal>();
            return criminal != null && criminal.IsInCriminalMode();
        }
    }
}
