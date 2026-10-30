using System.Collections;
using KopliSoft.Dialogue;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// Starts the chapter as chosen in the title menu: a new game, or the saved one. Then plays the intro knot.
    /// Replaces the Fungus "Intro" flowchart that asked New Game / Continue inside the chapter.
    /// </summary>
    public class ChapterStart : MonoBehaviour
    {
        [Tooltip("Ink knot played once the game is set up")]
        [SerializeField]
        private string introKnot = "chapter1_intro";
        [Tooltip("Used when this scene is played directly in the Editor, without the title menu")]
        [SerializeField]
        private StartMode startModeWithoutMenu = StartMode.NewGame;

        IEnumerator Start()
        {
            // One frame later, like the Fungus "Game Started" event: DataPersistanceManager collects the savable objects in its Start.
            yield return null;

            var mode = GameSession.ModeChosen ? GameSession.Mode : startModeWithoutMenu;
            var persistence = DataPersistanceManager.instance;
            if (persistence == null)
            {
                Debug.LogError("ChapterStart: no DataPersistanceManager in the scene", this);
            }
            else if (mode == StartMode.Continue && GameSession.HasSavedGame())
            {
                // The remaining Fungus flowcharts restore their own variables on this message (as before).
                Fungus.Flowchart.BroadcastFungusMessage("Load");
                persistence.LoadGame();
            }
            else
            {
                persistence.NewGame();
            }

            var runner = InkDialogueRunner.Instance;
            if (!string.IsNullOrEmpty(introKnot) && runner != null)
            {
                runner.StartDialogue(introKnot, null, null);
            }
        }
    }
}
