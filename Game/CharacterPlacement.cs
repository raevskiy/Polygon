using UnityEngine;
using UnityEngine.AI;

namespace KopliSoft.Game
{
    /// <summary>
    /// Puts an Opsive character (player or NPC) somewhere at once: transform, Rigidbody, NavMeshAgent and Opsive's
    /// moving platform memory, so nothing pulls it back or shifts it on the next physics step.
    /// </summary>
    public static class CharacterPlacement
    {
        private static readonly System.Reflection.FieldInfo PlatformField = typeof(Opsive.ThirdPersonController.RigidbodyCharacterController)
            .GetField("m_Platform", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        public static void Place(GameObject character, Vector3 position, Quaternion rotation)
        {
            var controller = character.GetComponent<Opsive.ThirdPersonController.RigidbodyCharacterController>();
            if (controller != null)
            {
                controller.SetPosition(position);
                controller.SetRotation(rotation);
                controller.StopMovement();
            }
            else
            {
                character.transform.SetPositionAndRotation(position, rotation);
            }
            ForgetMovingPlatform(character);
            var agent = character.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.Warp(position);
            }
        }

        /// <summary>
        /// Opsive's controller moves a character standing on a MovingPlatform (the airship) by however far the platform
        /// has moved since the last physics step. When loading or teleporting moves both, it would add the whole jump to
        /// the character. Forgetting the platform makes the next ground check pick it up again where it is now.
        /// Also syncs the Rigidbody to the transform.
        /// </summary>
        public static void ForgetMovingPlatform(GameObject character)
        {
            var controller = character.GetComponent<Opsive.ThirdPersonController.RigidbodyCharacterController>();
            if (controller != null && PlatformField != null)
            {
                PlatformField.SetValue(controller, null);
            }
            var body = character.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.position = character.transform.position;
                body.rotation = character.transform.rotation;
                body.velocity = Vector3.zero;
            }
        }
    }
}
