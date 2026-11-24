using System.Collections.Generic;
using System.Linq;
using Fungus;
using KopliSoft.Behaviour;
using KopliSoft.SceneControl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KopliSoft.EditorTools
{
    /// <summary>
    /// Moves the references of the Fungus "Day" and "Night" flowcharts into a DayNightCycle on /Time.
    /// Safe to rerun while the flowcharts exist, undoable. Save the scene afterwards, then remove the flowcharts.
    /// </summary>
    public static class DayNightSetup
    {
        private const string TimePath = "/Time";

        [MenuItem("Polygon/Time/Set Up Day Night Cycle")]
        public static void SetUp()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var time = InvestigationSetup.FindInScene(scene, TimePath);
            var flowcharts = Object.FindObjectsOfType<Flowchart>(true);
            var day = flowcharts.FirstOrDefault(f => f.gameObject.name == "Day");
            var night = flowcharts.FirstOrDefault(f => f.gameObject.name == "Night");
            if (time == null || day == null || night == null)
            {
                EditorUtility.DisplayDialog("Day night cycle", "Open the Chapter1 scene first (" + TimePath + " and the Fungus flowcharts Day and Night not found).", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Set up day night cycle");
            var report = new System.Text.StringBuilder();
            var cycle = InvestigationSetup.Ensure<DayNightCycle>(time, report);

            foreach (var command in day.GetComponents<SetActive>())
            {
                var serialized = new SerializedObject(command);
                var target = serialized.FindProperty("_targetGameObject.gameObjectVal").objectReferenceValue as GameObject;
                var active = serialized.FindProperty("activeState.booleanVal").boolValue;
                InvestigationSetup.SetReference(cycle, active ? "dayScene" : "nightScene", target);
                report.AppendLine((active ? "Day scene: " : "Night scene: ") + (target != null ? target.name : "NOT SET"));
            }

            var dayPatrols = Patrols(day, report);
            var nightPatrols = Patrols(night, report);
            foreach (var missing in dayPatrols.Except(nightPatrols).Concat(nightPatrols.Except(dayPatrols)))
            {
                report.AppendLine("WARNING: " + missing.name + " is only in one of the flowcharts.");
            }

            var cycleObject = new SerializedObject(cycle);
            var patrols = cycleObject.FindProperty("patrols");
            patrols.arraySize = dayPatrols.Count;
            for (int i = 0; i < dayPatrols.Count; i++)
            {
                patrols.GetArrayElementAtIndex(i).objectReferenceValue = dayPatrols[i];
            }
            cycleObject.ApplyModifiedProperties();
            report.AppendLine(dayPatrols.Count + " patrols");

            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine();
            report.AppendLine("Save the scene. Then select the Day and Night flowcharts and use Polygon → Investigation → Remove Fungus Flowchart From Selected.");
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Day night cycle", report.ToString(), "OK");
        }

        /// <summary>Adds the GameClock to /Time, taking the length of a day from the sky (LSkyTOD's Day In Seconds). Undoable.</summary>
        [MenuItem("Polygon/Time/Add Game Clock")]
        public static void AddGameClock()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var time = InvestigationSetup.FindInScene(scene, TimePath);
            if (time == null)
            {
                EditorUtility.DisplayDialog("Game clock", "Open the Chapter1 scene first (" + TimePath + " not found).", "OK");
                return;
            }
            Undo.SetCurrentGroupName("Add game clock");
            var report = new System.Text.StringBuilder();
            var clock = InvestigationSetup.Ensure<GameClock>(time, report);
            var sky = Object.FindObjectOfType<AC.LSky.LSkyTOD>(true);
            if (sky != null && sky.dayInSeconds > 0)
            {
                var serialized = new SerializedObject(clock);
                serialized.FindProperty("realMinutesPerDay").floatValue = sky.dayInSeconds / 60f;
                serialized.ApplyModifiedProperties();
                report.AppendLine("A day takes " + sky.dayInSeconds / 60f + " real minutes, as on " + sky.name + ".");
            }
            else
            {
                report.AppendLine("WARNING: no LSkyTOD found; the sky will not follow the clock.");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine("Save the scene.");
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Game clock", report.ToString(), "OK");
        }

        private static List<PatrolController> Patrols(Flowchart flowchart, System.Text.StringBuilder report)
        {
            var result = new List<PatrolController>();
            foreach (var command in flowchart.GetComponents<InvokeMethod>())
            {
                var target = command.TargetObject;
                var patrol = target != null ? target.GetComponent<PatrolController>() : null;
                if (patrol == null)
                {
                    report.AppendLine("WARNING: " + flowchart.gameObject.name + " calls an object without a PatrolController: " + (target != null ? target.name : "none"));
                    continue;
                }
                result.Add(patrol);
            }
            return result;
        }
    }
}
