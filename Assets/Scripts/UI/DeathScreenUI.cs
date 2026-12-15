using UnityEngine;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Controls the Death Screen UI (Play Again / Return to Main Menu).
    /// </summary>
    public class DeathScreenUI : MonoBehaviour
    {
        public void OnPlayAgainClicked()
        {
            SceneFlowManager.LoadMainGame();
        }

        public void OnMainMenuClicked()
        {
            SceneFlowManager.LoadMainMenu();
        }

        public void OnQuitClicked()
        {
            SceneFlowManager.QuitGame();
        }
    }
}
