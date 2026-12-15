using UnityEditor;
using UnityEditor.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Ensures pressing Play in the Unity Editor always starts from MainMenu.unity
    /// instead of jumping straight into the currently open scene.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetup
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

        static PlayModeStartSceneSetup()
        {
            ApplyStartScene();
        }

        [MenuItem("Medieval Simulator/Set MainMenu as Play Start Scene")]
        public static void ApplyStartScene()
        {
            SceneAsset startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
            if (startScene != null)
            {
                EditorSceneManager.playModeStartScene = startScene;
            }
        }
    }
}
