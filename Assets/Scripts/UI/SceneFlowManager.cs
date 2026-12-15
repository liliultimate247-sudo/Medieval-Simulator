using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Handles scene transitions across MainMenu, MainGame, PauseMenu (additive), and DeathScreen.
    /// </summary>
    public static class SceneFlowManager
    {
        public const string MainMenuScene = "MainMenu";
        public const string MainGameScene = "MainGame";
        public const string PauseMenuScene = "PauseMenu";
        public const string DeathScreenScene = "DeathScreen";

        public static bool IsPauseMenuOpen => SceneManager.GetSceneByName(PauseMenuScene).isLoaded;

        public static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(MainMenuScene);
        }

        public static void LoadMainGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainGameScene);
        }

        public static void TogglePauseMenu()
        {
            if (IsPauseMenuOpen)
            {
                ClosePauseMenu();
            }
            else
            {
                OpenPauseMenu();
            }
        }

        public static void OpenPauseMenu()
        {
            if (IsPauseMenuOpen) return;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(PauseMenuScene, LoadSceneMode.Additive);
        }

        public static void ClosePauseMenu()
        {
            if (IsPauseMenuOpen)
            {
                SceneManager.UnloadSceneAsync(PauseMenuScene);
            }

            Time.timeScale = 1f;
            if (!InventoryUI.IsInventoryOpen && !WorldMapUI.IsWorldMapOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public static void LoadDeathScreen()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(DeathScreenScene);
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
