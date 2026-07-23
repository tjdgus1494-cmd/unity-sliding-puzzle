using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TilePuzzle
{
    public enum MainMenuReturnTarget
    {
        Home,
        GameSetup
    }

    /// <summary>
    /// One-shot navigation state used when a scene change must return to a
    /// specific screen inside MainMenuScene.
    /// </summary>
    public static class BackNavigationSession
    {
        private static MainMenuReturnTarget target = MainMenuReturnTarget.Home;
        private static bool hasPendingTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            target = MainMenuReturnTarget.Home;
            hasPendingTarget = false;
        }

        public static void RequestMainMenu(MainMenuReturnTarget returnTarget)
        {
            target = returnTarget;
            hasPendingTarget = true;
        }

        public static MainMenuReturnTarget ConsumeMainMenuTarget()
        {
            MainMenuReturnTarget result = hasPendingTarget
                ? target
                : MainMenuReturnTarget.Home;
            target = MainMenuReturnTarget.Home;
            hasPendingTarget = false;
            return result;
        }
    }

    /// <summary>Shared Escape / Android system-back input.</summary>
    public static class BackNavigationInput
    {
        public static bool WasPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null
                   && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }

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
