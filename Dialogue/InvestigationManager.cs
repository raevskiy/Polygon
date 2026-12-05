using System;
using System.Collections;
using Ink.Runtime;
using KopliSoft.Controls;
using KopliSoft.Investigation;
using KopliSoft.SceneControl;
using KopliSoft.Vehicles;
using UnityEngine;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Owns the chapter's case file and ink story, and persists both in the save game.
    /// One per chapter scene.
    /// </summary>
    public class InvestigationManager : MonoBehaviour, IDataPersistence
    {
        [Tooltip("case_*.json of the chapter")]
        [SerializeField]
        private TextAsset caseJson;
        [Tooltip("archive_*.json of the chapter: the newspapers of the library (optional). Every article can be written down.")]
        [SerializeField]
        private TextAsset archiveJson;
        [Tooltip("Compiled master ink file of the chapter (the .json next to the .ink)")]
        [SerializeField]
        private TextAsset inkJson;
        [Tooltip("Ink function called every morning (DayNightCycle.NewDay), if the story has it")]
        [SerializeField]
        private string newDayFunction = "on_new_day";
        [Tooltip("Ink knot played every morning after the new day function, once the screen is clear and no dialogue runs (empty: none)")]
        [SerializeField]
        private string morningKnot = "morning";

        public static InvestigationManager Instance { get; private set; }

        /// <summary>Raised after a saved game has been loaded into the case file and the story.</summary>
        public event Action StateLoaded;

        public CaseFile CaseFile { get; private set; }
        /// <summary>The chapter's newspaper archive, or null.</summary>
        public NewspaperArchive Archive { get; private set; }
        private bool morningPending;
        public Story Story { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Found multiple investigation managers in the scene");
            }
            Instance = this;

            var definition = CaseDefinition.FromJson(caseJson.text);
            if (archiveJson != null)
            {
                // Before a saved game is restored, so the clippings in it are kept.
                Archive = NewspaperArchive.FromJson(archiveJson.text);
                definition.AddNotes(Archive.ClippingNotes());
            }
            CaseFile = new CaseFile(definition);
            CaseFile.NoteAdded += note => Debug.Log("Note written down: " + note.id);
            CaseFile.ConclusionReached += conclusion => Debug.Log("Conclusion reached: " + conclusion.id);
            CaseFile.TaskStarted += task => Debug.Log("Task started: " + task.id);
            CaseFile.TaskCompleted += task => Debug.Log("Task completed: " + task.id);

            Story = new Story(inkJson.text);
            Story.onError += (message, type) =>
            {
                if (type == Ink.ErrorType.Error)
                {
                    Debug.LogError("Ink: " + message);
                }
                else
                {
                    Debug.LogWarning("Ink: " + message);
                }
            };
            InkCaseBindings.Bind(Story, CaseFile, Debug.LogWarning);
            FungusBridge.Bind(Story);
            // World state changes, e.g. ~ airship_event("landing_complete").
            Story.BindExternalFunction("airship_event", (string name) =>
            {
                // After a change_scenery in the same knot, the airship should change while the screen is black too.
                KopliSoft.SceneControl.ScreenFader.RunBehindFade(() =>
                {
                    var airship = AirshipState.Instance;
                    if (airship == null || !airship.HandleEvent(name))
                    {
                        Debug.LogWarning("Ink: airship_event('" + name + "') " + (airship == null ? "has no AirshipState in the scene" : "is unknown"));
                    }
                });
            }, false);
            // The library's newspaper archive: ~ read_newspapers("1936-08-29") opens the reader at that day once the conversation
            // has ended, ~ read_newspapers("") where the player stopped reading.
            Story.BindExternalFunction("read_newspapers", (string date) => NewspaperReaderWindow.Request(date), false);
            // Texts name keys through the player's current bindings, e.g. {key_name("Notebook")}.
            Story.BindExternalFunction("key_name", (string action) =>
            {
                var name = GameInput.DisplayName(action);
                if (name == null)
                {
                    Debug.LogWarning("Ink: unknown input action '" + action + "'");
                }
                return (object)(name ?? action);
            }, true);
            // is_demo(): true in the demo build (GameEdition), which keeps the player out of the town.
            Story.BindExternalFunction("is_demo", () => (object)GameEdition.IsDemo, true);
            // day(), hour(), minute(), now(), spend_time(minutes): the game's time (GameClock).
            InkClockBindings.Bind(Story, CurrentClock, minutes =>
            {
                if (GameClock.Instance != null)
                {
                    GameClock.Instance.Spend(minutes);
                }
            });
            DayNightCycle.NewDay += OnNewDay;
        }

        void OnDestroy()
        {
            DayNightCycle.NewDay -= OnNewDay;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private StoryClock CurrentClock()
        {
            if (GameClock.Instance != null)
            {
                return GameClock.Instance.Clock;
            }
            Debug.LogWarning("Ink: the time functions have no GameClock in the scene");
            return new StoryClock(7, 21);
        }

        private void OnNewDay()
        {
            if (!string.IsNullOrEmpty(newDayFunction) && Story.HasFunction(newDayFunction))
            {
                try
                {
                    Story.EvaluateFunction(newDayFunction);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            // Several mornings passed in one jump show the knot once, for the day it is by then.
            if (!morningPending && !string.IsNullOrEmpty(morningKnot) && Story.KnotContainerWithName(morningKnot) != null)
            {
                morningPending = true;
                StartCoroutine(PlayMorningWhenFree());
            }
        }

        // The morning comes behind the sleep fade (and maybe a fade of on_new_day's changes) or during a conversation.
        private IEnumerator PlayMorningWhenFree()
        {
            InkDialogueRunner runner;
            while (ScreenFader.IsFading || (runner = InkDialogueRunner.Instance) == null || runner.IsRunning)
            {
                yield return null;
            }
            morningPending = false;
            runner.StartDialogue(morningKnot, null, null);
        }

        public void LoadData(GameData data)
        {
            if (data.investigation != null && data.investigation.caseId == CaseFile.Definition.id)
            {
                CaseFile.RestoreState(data.investigation);
            }
            if (!string.IsNullOrEmpty(data.inkState))
            {
                Story.state.LoadJson(data.inkState);
            }
            if (StateLoaded != null)
            {
                StateLoaded();
            }
        }

        public void SaveData(ref GameData data)
        {
            data.investigation = CaseFile.CaptureState();
            data.inkState = Story.state.ToJson();
        }
    }
}
