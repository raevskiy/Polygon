using KopliSoft.SceneControl;
using KopliSoft.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace KopliSoft.EditorTools
{
    /// <summary>
    /// One-click setup of the New Game / Continue start: the title menu buttons, and the chapter's start component.
    /// Safe to rerun, undoable. Save the scene afterwards.
    /// </summary>
    public static class StartMenuSetup
    {
        private const string StartButtonPath = "/Menu UI/MenuPanel/MenuButtons/StartButton";
        private const string ContinueButtonName = "ContinueButton";

        [MenuItem("Polygon/Start Menu/Set Up Title Menu (New Game + Continue)")]
        public static void SetUpTitleMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var startButtonObject = InvestigationSetup.FindInScene(scene, StartButtonPath);
            var startOptions = Object.FindObjectOfType<StartOptions>(true);
            if (startButtonObject == null || startOptions == null)
            {
                EditorUtility.DisplayDialog("Title menu", "Open the Title scene first (" + StartButtonPath + " and StartOptions not found).", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Set up title menu");
            var report = new System.Text.StringBuilder();
            var mainMenu = InvestigationSetup.Ensure<MainMenu>(startOptions.gameObject, report);
            InvestigationSetup.SetReference(mainMenu, "startOptions", startOptions);

            // The old Start button becomes "New Game".
            var newGameButton = startButtonObject.GetComponent<Button>();
            Rewire(newGameButton, mainMenu.NewGame);
            SetLabel(startButtonObject, "New Game");
            report.AppendLine("Start button → \"New Game\" (MainMenu.NewGame)");

            // "Continue" is a copy of it, right below (the MenuButtons layout group arranges them).
            var parent = startButtonObject.transform.parent;
            var continueTransform = parent.Find(ContinueButtonName);
            if (continueTransform == null)
            {
                var copy = Object.Instantiate(startButtonObject, parent);
                copy.name = ContinueButtonName;
                Undo.RegisterCreatedObjectUndo(copy, "Create Continue button");
                copy.transform.SetSiblingIndex(startButtonObject.transform.GetSiblingIndex() + 1);
                continueTransform = copy.transform;
                report.AppendLine("Created " + ContinueButtonName + " below it");
            }
            var continueButton = continueTransform.GetComponent<Button>();
            Rewire(continueButton, mainMenu.Continue);
            SetLabel(continueTransform.gameObject, "Continue");
            InvestigationSetup.SetReference(mainMenu, "continueButton", continueButton);
            report.AppendLine("\"Continue\" (MainMenu.Continue), greyed out while there is no saved game");

            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine("Done. Save the Title scene.");
            Debug.Log("[Title menu]\n" + report, mainMenu);
            EditorUtility.DisplayDialog("Title menu", report.ToString(), "OK");
            Selection.activeGameObject = continueTransform.gameObject;
        }

        [MenuItem("Polygon/Start Menu/Set Up Chapter Start")]
        public static void SetUpChapterStart()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var persistence = Object.FindObjectOfType<DataPersistanceManager>(true);
            if (persistence == null)
            {
                EditorUtility.DisplayDialog("Chapter start", "Open a chapter scene first (no DataPersistanceManager found).", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Set up chapter start");
            var report = new System.Text.StringBuilder();
            InvestigationSetup.Ensure<ChapterStart>(persistence.gameObject, report);
            report.AppendLine("ChapterStart is on " + persistence.name + " (next to DataPersistanceManager).");

            // The old in-game New Game / Continue question.
            foreach (var flowchart in Object.FindObjectsOfType<Fungus.Flowchart>(true))
            {
                if (flowchart.name == "Intro" && flowchart.gameObject.scene == scene)
                {
                    report.AppendLine(FungusCleanup.Remove(flowchart.gameObject)
                        ? "Removed the Fungus \"Intro\" flowchart."
                        : "Kept the Fungus \"Intro\" flowchart: remove it, or New Game / Continue is asked twice.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine("Done. Save the scene.");
            Debug.Log("[Chapter start]\n" + report, persistence);
            EditorUtility.DisplayDialog("Chapter start", report.ToString(), "OK");
        }

        // Replaces whatever the button did (StartOptions.StartButtonClicked) with one MainMenu method.
        private static void Rewire(Button button, UnityEngine.Events.UnityAction action)
        {
            Undo.RecordObject(button, "Rewire button");
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, i);
            }
            UnityEventTools.AddPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }

        private static void SetLabel(GameObject button, string label)
        {
            var text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                Undo.RecordObject(text, "Set button label");
                text.text = label;
                EditorUtility.SetDirty(text);
            }
        }
    }
}
