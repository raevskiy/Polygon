using System.Linq;
using KopliSoft.SceneControl;
using UnityEditor;

namespace KopliSoft.EditorTools
{
    /// <summary>
    /// Menu Polygon → Demo Build: switches the scripting define POLYGON_DEMO (GameEdition.IsDemo) for the standalone
    /// build, which is also what Play mode uses on desktop. Unity recompiles the scripts after the switch.
    /// </summary>
    public static class DemoBuildToggle
    {
        private const string MenuPath = "Polygon/Demo Build";
        private const BuildTargetGroup Group = BuildTargetGroup.Standalone;

        [MenuItem(MenuPath, false, 1)]
        private static void Toggle()
        {
            var symbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(Group)
                .Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            if (!symbols.Remove(GameEdition.DemoDefine))
            {
                symbols.Add(GameEdition.DemoDefine);
            }
            PlayerSettings.SetScriptingDefineSymbolsForGroup(Group, string.Join(";", symbols));
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, GameEdition.IsDemo);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
