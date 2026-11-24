using System;
using Ink.Runtime;
using KopliSoft.SceneControl;
using UnityEngine;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Shows or hides scene objects by a boolean ink variable, so world changes made in dialogue survive saving and loading,
    /// e.g. an object that disappears once a conversation sets "item_taken". Applied on start, after a game is loaded and
    /// whenever the variable changes. Put it on an object that stays active, not on the targets themselves.
    /// With the fade on, a change made in a conversation is shown after the conversation ends.
    /// </summary>
    public class InkVariableObjects : MonoBehaviour
    {
        [Tooltip("A boolean global variable of the chapter's ink story")]
        [SerializeField]
        private string variable;
        [SerializeField]
        private GameObject[] activeWhenTrue = new GameObject[0];
        [SerializeField]
        private GameObject[] activeWhenFalse = new GameObject[0];
        [Tooltip("Hide a change during play behind a fade to black (ScreenFader)")]
        [SerializeField]
        private bool fadeScreen = true;

        private InvestigationManager manager;
        private bool waitingForDialogue;

        void Start()
        {
            manager = InvestigationManager.Instance;
            if (manager == null)
            {
                Debug.LogError("InkVariableObjects: no InvestigationManager in the scene", this);
                return;
            }
            if (!manager.Story.variablesState.GlobalVariableExistsWithName(variable))
            {
                Debug.LogError("InkVariableObjects: the ink story has no variable '" + variable + "'", this);
                manager = null;
                return;
            }
            manager.Story.ObserveVariable(variable, OnVariableChanged);
            manager.StateLoaded += ApplyCurrent;
            ApplyCurrent();
        }

        void OnDestroy()
        {
            InkDialogueRunner.DialogueEnded -= OnDialogueEnded;
            if (manager != null)
            {
                manager.Story.RemoveVariableObserver(OnVariableChanged, variable);
                manager.StateLoaded -= ApplyCurrent;
            }
        }

        private void OnVariableChanged(string name, object value)
        {
            if (!fadeScreen)
            {
                Apply(ToBool(value));
                return;
            }
            // A change made in a conversation happens after it, so the last lines are read before the screen goes black.
            // Ink may set the variable while the line before the assignment is still on screen.
            var runner = InkDialogueRunner.Instance;
            if (runner != null && runner.IsRunning)
            {
                if (!waitingForDialogue)
                {
                    waitingForDialogue = true;
                    InkDialogueRunner.DialogueEnded += OnDialogueEnded;
                }
                return;
            }
            ScreenFader.Run(ApplyCurrent);
        }

        private void OnDialogueEnded(string knot)
        {
            InkDialogueRunner.DialogueEnded -= OnDialogueEnded;
            waitingForDialogue = false;
            ScreenFader.Run(ApplyCurrent);
        }

        private void ApplyCurrent()
        {
            Apply(ToBool(manager.Story.variablesState[variable]));
        }

        private void Apply(bool on)
        {
            SetActive(activeWhenTrue, on);
            SetActive(activeWhenFalse, !on);
        }

        private static void SetActive(GameObject[] targets, bool active)
        {
            foreach (var target in targets)
            {
                if (target != null)
                {
                    target.SetActive(active);
                }
            }
        }

        private static bool ToBool(object value)
        {
            return value != null && Convert.ToBoolean(value);
        }
    }
}
