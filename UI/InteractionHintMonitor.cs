using System.Collections.Generic;
using System.Reflection;
using KopliSoft.Controls;
using KopliSoft.Interaction;
using MalbersAnimations;
using Opsive.ThirdPersonController;
using Opsive.ThirdPersonController.Abilities;
using UnityEngine;
using UnityEngine.UI;

namespace KopliSoft.UI
{
    /// <summary>
    /// Shows what the player can do right now as text with the actual key, e.g. "[F] Talk" or "[M] Mount",
    /// instead of Opsive's AbilityIndicatorMonitor pictures ("Press Action to interact").
    /// Listens to the same Opsive events: an ability that has an Indicator sprite raises OnControllerAbilityChange when it
    /// can or can no longer start. The verb comes from the interactable (BaseInteractable.Hint), otherwise from the ability's
    /// input name; the key from GameInput.
    /// Riding is Malbers', not Opsive's: near a horse the Rider's mount input is shown ("[M]  Mount"), on a line of its
    /// own below the Opsive hint when both are possible (e.g. "[F]  Search" and "[M]  Mount").
    /// Put it on a UI object under the HUD canvas (a Text is created if none is assigned) and disable the old monitor.
    /// </summary>
    public class InteractionHintMonitor : MonoBehaviour
    {
        [Tooltip("The character to monitor. Empty: the one the camera attaches to")]
        [SerializeField] private GameObject character;
        [Tooltip("Where the hint is written. Empty: a Text is added to this object")]
        [SerializeField] private Text label;
        [Tooltip("{0} = key, {1} = verb")]
        [SerializeField] private string format = "[{0}]  {1}";

        // Opsive input names (Input Manager axes) and our actions bound to the same keys.
        private static readonly Dictionary<string, GameAction> Actions = new Dictionary<string, GameAction>
        {
            { "Action", GameAction.Interact },
            { "Mount", GameAction.Mount },
        };

        // Opsive keeps these private; read once per type.
        private static readonly FieldInfo IndicatorField = typeof(Ability).GetField("m_Indicator", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo InteractableField = typeof(Opsive.ThirdPersonController.Abilities.Interact)
            .GetField("m_Interactable", BindingFlags.Instance | BindingFlags.NonPublic);

        private bool dead;
        private MalbersAnimations.HAP.Rider rider;
        private bool canMount;
        private bool uiVisible = true;

        private void Awake()
        {
            if (label == null)
            {
                label = GetComponent<Text>();
            }
            if (label == null)
            {
                label = gameObject.AddComponent<Text>();
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = 24;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
                gameObject.AddComponent<Shadow>();
            }
            label.enabled = false;

            EventHandler.RegisterEvent<bool>("OnShowUI", ShowUI);
            EventHandler.RegisterEvent("OnEventHandlerClear", EventHandlerClear);
            if (character == null)
            {
                EventHandler.RegisterEvent<GameObject>("OnCameraAttachCharacter", AttachCharacter);
            }
            GameInput.BindingsChanged += Refresh;
        }

        private void Start()
        {
            if (character != null)
            {
                var assigned = character;
                character = null;
                AttachCharacter(assigned);
            }
        }

        private void AttachCharacter(GameObject attached)
        {
            if (character == attached)
            {
                return;
            }
            if (character != null)
            {
                EventHandler.UnregisterEvent<Sprite>(character, "OnControllerAbilityChange", AbilityChange);
                EventHandler.UnregisterEvent(character, "OnDeath", OnDeath);
            }
            character = attached;
            rider = null;
            canMount = false;
            dead = false;
            Refresh();
            if (character == null)
            {
                return;
            }
            rider = character.GetComponentInChildren<MalbersAnimations.HAP.Rider>();
            EventHandler.RegisterEvent<Sprite>(character, "OnControllerAbilityChange", AbilityChange);
            EventHandler.RegisterEvent(character, "OnDeath", OnDeath);
            var controller = character.GetComponent<RigidbodyCharacterController>();
            if (controller != null)
            {
                foreach (var ability in controller.Abilities)
                {
                    ability.ForceUpdateIndicators();
                }
            }
        }

        // Malbers raises no event the rider can rely on (its OnCanMount is wired in the Inspector), so ask every frame.
        private void Update()
        {
            var now = rider != null && rider.isActiveAndEnabled && rider.MountInput.active && rider.CanMount;
            if (now != canMount)
            {
                canMount = now;
                Refresh();
            }
        }

        // Opsive sends the indicator sprite of an ability that can start now, or null when that ability no longer can.
        // A null says nothing about the other abilities (walking out of one zone while still in another), so every event
        // rebuilds the hint from all abilities that can start.
        private void AbilityChange(Sprite indicator)
        {
            if (this == null)
            {
                return;
            }
            Refresh();
        }

        // Abilities Opsive would show an indicator for right now.
        private List<Ability> StartableAbilities()
        {
            var result = new List<Ability>();
            var controller = character != null ? character.GetComponent<RigidbodyCharacterController>() : null;
            if (controller == null || IndicatorField == null || dead)
            {
                return result;
            }
            foreach (var ability in controller.Abilities)
            {
                if (ability != null && ability.enabled && (Sprite)IndicatorField.GetValue(ability) != null
                    && ability.StartType != Ability.AbilityStartType.Automatic && ability.StartType != Ability.AbilityStartType.Manual
                    && !ability.IsActive && ability.CanStartAbility())
                {
                    result.Add(ability);
                }
            }
            return result;
        }

        private void Refresh()
        {
            if (label == null)
            {
                return;
            }
            var lines = new List<string>(2);
            var mountShown = false;
            foreach (var ability in StartableAbilities())
            {
                var line = string.Format(format, KeyOf(ability.InputName), VerbOf(ability));
                if (!lines.Contains(line))
                {
                    lines.Add(line);
                }
                mountShown |= ability.InputName == "Mount";
            }
            if (canMount && !mountShown)
            {
                var input = rider.MountInput;
                lines.Add(string.Format(format, input.type == InputType.Key ? GameInput.DisplayName(input.key) : KeyOf(input.input), "Mount"));
            }
            label.text = string.Join("\n", lines);
            label.enabled = uiVisible && lines.Count > 0;
        }

        private static string KeyOf(string inputName)
        {
            GameAction action;
            return inputName != null && Actions.TryGetValue(inputName, out action) ? GameInput.DisplayName(action) : inputName;
        }

        private static string VerbOf(Ability ability)
        {
            if (ability is Opsive.ThirdPersonController.Abilities.Interact && InteractableField != null)
            {
                var interactable = InteractableField.GetValue(ability) as BaseInteractable;
                if (interactable != null)
                {
                    return interactable.Hint;
                }
            }
            return ability.InputName == "Action" ? "Interact" : ability.InputName;
        }

        private void ShowUI(bool show)
        {
            uiVisible = show;
            Refresh();
        }

        private void OnDeath()
        {
            dead = true;
            Refresh();
        }

        private void EventHandlerClear()
        {
            EventHandler.UnregisterEvent<GameObject>("OnCameraAttachCharacter", AttachCharacter);
            EventHandler.UnregisterEvent<bool>("OnShowUI", ShowUI);
            EventHandler.UnregisterEvent("OnEventHandlerClear", EventHandlerClear);
        }

        private void OnDestroy()
        {
            EventHandlerClear();
            GameInput.BindingsChanged -= Refresh;
            if (character != null)
            {
                EventHandler.UnregisterEvent<Sprite>(character, "OnControllerAbilityChange", AbilityChange);
                EventHandler.UnregisterEvent(character, "OnDeath", OnDeath);
            }
        }
    }
}
