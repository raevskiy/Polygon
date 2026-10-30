using System.IO;
using UnityEngine;

namespace KopliSoft.SceneControl
{
    public enum StartMode
    {
        NewGame,
        Continue
    }

    /// <summary>
    /// What the player chose in the title menu, carried over to the chapter scene, and where the save game lives.
    /// </summary>
    public static class GameSession
    {
        // The one save slot. DataPersistanceManager writes it, the title menu checks it.
        public const string SaveFileName = "data.game";

        public static StartMode Mode { get; private set; }

        // False when a chapter scene is played directly in the Editor, without the title menu.
        public static bool ModeChosen { get; private set; }

        public static string SaveFilePath
        {
            get { return Path.Combine(Application.persistentDataPath, SaveFileName); }
        }

        public static bool HasSavedGame()
        {
            return File.Exists(SaveFilePath);
        }

        public static void Choose(StartMode mode)
        {
            Mode = mode;
            ModeChosen = true;
        }
    }
}
