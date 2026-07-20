using UnityEngine.SceneManagement;

namespace TilePuzzle
{
    public static class SceneNavigator
    {
        private const string MainMenuSceneName = "MainMenuScene";
        private const string GameSceneName = "GameScene";

        public static void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuSceneName);
        }

        public static void LoadGame()
        {
            SceneManager.LoadScene(GameSceneName);
        }
    }
}
