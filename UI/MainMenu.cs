using KopliSoft.SceneControl;
using UnityEngine;
using UnityEngine.UI;

namespace KopliSoft.UI
{
    /// <summary>
    /// The title menu's "New Game" and "Continue" buttons. Records the choice for the chapter scene (GameSession),
    /// then starts the game the way the old "Start" button did (StartOptions: fade out, load the chapter).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField]
        private StartOptions startOptions;
        [Tooltip("Greyed out while there is no saved game")]
        [SerializeField]
        private Button continueButton;

        void OnEnable()
        {
            if (continueButton != null)
            {
                continueButton.interactable = GameSession.HasSavedGame();
            }
        }

        public void NewGame()
        {
            GameSession.Choose(StartMode.NewGame);
            startOptions.StartButtonClicked();
        }

        public void Continue()
        {
            GameSession.Choose(StartMode.Continue);
            startOptions.StartButtonClicked();
        }
    }
}
