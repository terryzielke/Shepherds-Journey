using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShepherdsJourney.Core
{
    // HOW OTHER SCRIPTS USE THE GAMECONTROLLER
    //
    // 1. Add this line at the top of your script:
    //        using ShepherdsJourney.Core;
    //
    // 2. Ask it to do something:
    //        GameController.Instance.TogglePause();
    //        GameController.Instance.ReturnToMainMenu();
    //
    // 3. React when the state changes (subscribe in OnEnable, ALWAYS unsubscribe in OnDisable):
    //        private void OnEnable()  { GameController.StateChanged += HandleStateChanged; }
    //        private void OnDisable() { GameController.StateChanged -= HandleStateChanged; }
    //
    //        private void HandleStateChanged(GameState oldState, GameState newState)
    //        {
    //            pausePanel.SetActive(newState == GameState.Paused);
    //        }
    //
    // 4. Read the current state at any time:
    //        if (GameController.Instance.CurrentState == GameState.Playing) { ... }
    //
    // You never need to put a GameController in your scene. One is created automatically when
    // you press Play (see Bootstrap below).

    /**
     * The single "brain" that knows what state the whole game is in (main menu, playing, paused,
     * game over). It persists across scene loads and announces every state change through the
     * StateChanged event, so other systems can react without the GameController knowing they exist.
     *
     * It deliberately does NOT read input, draw UI, or play audio. Those systems listen to it instead.
     */
    [DisallowMultipleComponent]
    public class GameController : Singleton<GameController>
    {
        // A const rather than an Inspector field, because the GameController is created by code.
        // This must match the main menu scene's name in the build scene list.
        private const string MainMenuSceneName = "MainMenu";

        // Raised every time the game state changes. Listeners receive two values: the state we
        // left (first) and the state we entered (second).
        public static event Action<GameState, GameState> StateChanged;

        // The state the game is in right now. Anyone can read it, but only the GameController can
        // change it ("private set"), and only through ChangeState.
        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        // True while the game is paused.
        public bool IsPaused => CurrentState == GameState.Paused;

        // ------------------------------------------------------------------------------------
        // Automatic setup
        // ------------------------------------------------------------------------------------

        /**
         * Clears the static event at the very start of Play mode.
         * This prevents a bug where the event would still have listeners from the last time you pressed Play.
         */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            StateChanged = null;
        }

        /**
         * Creates a GameController in the scene if one doesn't already exist. This is called
         * automatically when you press Play, so you never need to put a GameController in your scene.
         */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            // If a GameController already exists, do nothing.
            if (IsInitialized) return;

            // AddComponent runs Awake immediately, which registers the singleton and calls DontDestroyOnLoad.
            GameObject controllerObject = new GameObject("GameController");
            controllerObject.AddComponent<GameController>();
        }

        // ------------------------------------------------------------------------------------
        // Unity lifecycle
        // ------------------------------------------------------------------------------------

        protected override void Awake()
        {
            // Always first. Does the singleton setup.
            base.Awake();
            // Duplicates get destroyed, so skip setup.
            if (Instance != this) return;

            // Listen for every scene load, so the state is always correct.
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        protected override void OnDestroy()
        {
            // Unsubscribe from the scene load event, so we don't leak memory if the GameController is destroyed.
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            // Call the base class's OnDestroy, which clears the singleton if this is the instance.
            base.OnDestroy();
        }

        // ------------------------------------------------------------------------------------
        // State
        // ------------------------------------------------------------------------------------

        /**
         * The one and only way to change the game state. It updates CurrentState, sets the right
         * time scale, and then raises StateChanged with the old and new states.
         */
        public void ChangeState(GameState newState)
        {
            if (newState == CurrentState) return;

            GameState previousState = CurrentState;
            CurrentState = newState;

            ApplyTimeScale(newState);

            // "?." will only call Invoke if at least one listener is subscribed.
            StateChanged?.Invoke(previousState, newState);
        }

        /**
         * Pauses the game during gameplay. You can't call the main menu or game over states.
         */
        public void Pause()
        {
            if (CurrentState == GameState.Playing)
            {
                ChangeState(GameState.Paused);
            }
        }

        /**
         * Resumes the game from a paused state. You can't call this from the main menu or game over states.
         */
        public void Resume()
        {
            if (CurrentState == GameState.Paused)
            {
                ChangeState(GameState.Playing);
            }
        }

        /**
         * Pauses the game if it's playing, or resumes it if it's paused. You can't call this from the main menu or game over states.
         */
        public void TogglePause()
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        /**
         * Sets how fast time runs based on the current state.
         */
        private static void ApplyTimeScale(GameState state)
        {
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
        }

        // ------------------------------------------------------------------------------------
        // Scenes
        // ------------------------------------------------------------------------------------

        /**
         * Loads a scene by name, replacing the current one. Logs a clear error and does nothing
         * if the scene name is empty or the scene isn't in the build scene list.
         */
        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError($"[GameController] LoadScene was called with an empty scene name.", this);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[GameController] Cannot Load scene '{sceneName}'. Check the name, and make sure the scene is in the build scene list (File > Build Profiles).", this);
                return;
            }

            SceneManager.LoadScene(sceneName);
        }

        /**
         * Loads the main menu scene.
         */
        public void ReturnToMainMenu()
        {
            LoadScene(MainMenuSceneName);
        }

        /**
         * Quits the game. In Unity editor it stops Play mode.
         */
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /**
         * Runs after every scene load and picks the matching state: MainMenu in the menu scene,
         * Playing in every other scene. This is also what makes everyone's demo scenes start in
         * Playing automatically.
         */
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;

            GameState stateForScene = scene.name == MainMenuSceneName ? GameState.MainMenu : GameState.Playing;

            ChangeState(stateForScene);

            // Reset time, so a new scene can never start frozen.
            ApplyTimeScale(CurrentState);
        }
    }
}