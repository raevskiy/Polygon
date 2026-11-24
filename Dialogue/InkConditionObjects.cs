using System;
using KopliSoft.SceneControl;
using UnityEngine;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Shows or hides scene objects by an ink function without parameters that returns true or false, e.g. one that says
    /// whether a shop is open: === function bakery_open() ... ~ return hour() >= 8 and hour() < 18.
    /// Unlike InkVariableObjects it can combine the time and the story. Checked on start, after loading, every game minute
    /// and after each conversation, never during one. Put it on an object that stays active, not on the targets.
    /// </summary>
    public class InkConditionObjects : MonoBehaviour
    {
        [Tooltip("An ink function of the chapter's story, without parameters, that returns true or false")]
        [SerializeField]
        private string function;
        [SerializeField]
        private GameObject[] activeWhenTrue = new GameObject[0];
        [SerializeField]
        private GameObject[] activeWhenFalse = new GameObject[0];
        [Tooltip("Hide a change during play behind a fade to black (ScreenFader)")]
        [SerializeField]
        private bool fadeScreen = false;

        private InvestigationManager manager;
        private bool? shown;

        void Start()
        {
            manager = InvestigationManager.Instance;
            if (manager == null)
            {
                Debug.LogError("InkConditionObjects: no InvestigationManager in the scene", this);
                return;
            }
            if (!manager.Story.HasFunction(function))
            {
                Debug.LogError("InkConditionObjects: the ink story has no function '" + function + "'", this);
                manager = null;
                return;
            }
            manager.StateLoaded += ApplyAtOnce;
            GameClock.TimeSet += ApplyAtOnce;
            GameClock.MinuteChanged += Check;
            InkDialogueRunner.DialogueEnded += OnDialogueEnded;
            ApplyAtOnce();
        }

        void OnDestroy()
        {
            if (manager != null)
            {
                manager.StateLoaded -= ApplyAtOnce;
            }
            GameClock.TimeSet -= ApplyAtOnce;
            GameClock.MinuteChanged -= Check;
            InkDialogueRunner.DialogueEnded -= OnDialogueEnded;
        }

        private void OnDialogueEnded(string knot)
        {
            Check();
        }

        // A change during play.
        private void Check()
        {
            bool on;
            if (!TryEvaluate(out on) || on == shown)
            {
                return;
            }
            shown = on;
            if (fadeScreen)
            {
                ScreenFader.Run(() => Apply(on));
            }
            else
            {
                Apply(on);
            }
        }

        // A new or loaded game: no fade.
        private void ApplyAtOnce()
        {
            bool on;
            if (TryEvaluate(out on))
            {
                shown = on;
                Apply(on);
            }
        }

        private bool TryEvaluate(out bool on)
        {
            on = false;
            var runner = InkDialogueRunner.Instance;
            if (runner != null && runner.IsRunning)
            {
                return false;
            }
            try
            {
                var value = manager.Story.EvaluateFunction(function);
                on = value != null && Convert.ToBoolean(value);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                return false;
            }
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
    }
}
