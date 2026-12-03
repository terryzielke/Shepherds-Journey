using ShepherdsJourney.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShepherdsJourney.Menus
{
    // WHY THIS SCRIPT DOES NOT TRACK "IS PAUSED" ITSELF
    //
    // The GameController is the one source of truth for the game state. This script only:
    //   - asks the GameController to pause or resume when the pause button is pressed, and
    //   - shows or hides the panel when the GameController says the state changed.

    /**
     * Runs the in-game pause menu. Listens for the pause button (Escape on keyboard, Start on
     * gamepad by default), asks the GameController to toggle pause, and shows or hides the pause
     * panel whenever the GameController's state changes. While paused, it also frees the mouse
     * cursor so the player can click the menu, and puts the cursor back the way it was on resume.
     * The pause menu buttons call the public methods on this component.
     */
    [DisallowMultipleComponent]
    public class PauseController : MonoBehaviour
    {
        [Header("Panels")]
        [Tooltip("The panel shown when the player presses the pause button.")]
        [SerializeField] private GameObject pausePanel;

        [Header("Input")]
        [Tooltip("The Input Action that triggers the pause menu. The default is the Pause action in the Player Input component.")]
        [SerializeField] private InputAction pauseAction = new InputAction("Pause", InputActionType.Button);

        // The cursor settings from just before the game was paused. Restored on resume.
        private CursorLockMode cursorLockBeforePause;
        private bool cursorVisibleBeforePause;

        // True while we are holding saved cursor settings that still need to be restored.
        private bool hasSavedCursor;

        // ------------------------------------------------------------------------------------
        // Unity lifecycle
        // ------------------------------------------------------------------------------------

        /**
         * Unity calls Reset when you first add this component in the editor, or when you click
         * "Reset" in its menu. It fills in the default pause bindings, so the component works
         * straight away without any setup.
         */
        private void Reset()
        {
            pauseAction = new InputAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
        }

        private void Awake()
        {
            if(pausePanel == null)
            {
                Debug.LogError("[PauseController] No pause panel is set on PauseController.", this);
                return;
            }
            
            if(pausePanel == gameObject)
            {
                Debug.LogError("[PauseController] The pause panel is set to the same GameObject as PauseController. This will cause an infinite loop.", this);
                return;
            }

            // Always start with the pause panel hidden.
            pausePanel.SetActive(false);
        }

        private void OnEnable()
        {
            pauseAction.performed += HandlePausePerformed;
            pauseAction.Enable();

            GameController.StateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            pauseAction.performed -= HandlePausePerformed;
            pauseAction.Disable();

            GameController.StateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            if(GameController.TryGetInstance(out GameController controller) && controller.IsPaused)
            {
                ShowPauseMenu();
            }
        }

        // ------------------------------------------------------------------------------------
        // Button methods (hook these up to the pause menu buttons' OnClick events)
        // ------------------------------------------------------------------------------------

        /**
         * Resumes the game. The Resume button calls this.
         */
        public void Resume()
        {
            GameController.Instance.Resume();
        }

        /**
         * Returns to the main menu. The Main Menu button calls this.
         */
        public void ReturnToMainMenu()
        {
            GameController.Instance.ReturnToMainMenu();
        }

        /**
         * Quits the game. The Quit button calls this.
         */
        public void QuitGame()
        {
            GameController.Instance.QuitGame();
        }

        // ------------------------------------------------------------------------------------
        // Event handlers
        // ------------------------------------------------------------------------------------

        /**
         * Runs when the pause button is pressed. Asks the GameController to toggle pause.
         */
        private void HandlePausePerformed(InputAction.CallbackContext context)
        {
            GameController.Instance.TogglePause();
        }

        /**
         * Runs when the GameController's state changes. Shows or hides the pause panel, and saves
         * or restores the cursor settings.
         */
        private void HandleStateChanged(GameState previousState, GameState newState)
        {
            if(newState == GameState.Paused)
            {
                ShowPauseMenu();
            }
            else if(previousState == GameState.Paused)
            {
                // Only put the gameplay cursor back if we are returning to gameplay.
                HidePauseMenu(restoreCursor: newState == GameState.Playing);
            }
        }

        // ------------------------------------------------------------------------------------
        // Showing and hiding
        // ------------------------------------------------------------------------------------

        /**
         * Turns the panel on, frees the cursor, and selects the first button for gamepad players.
         */
        private void ShowPauseMenu()
        {
            // Save only once. If we saved again while already paused, we would save the "unlocked" settings and lose the gameplay ones.
            if (!hasSavedCursor)
            {
                cursorLockBeforePause = Cursor.lockState;
                cursorVisibleBeforePause = Cursor.visible;
                hasSavedCursor = true;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SetPanelActive(true);
            SelectFirstSelectable();
        }

        /**
         * Turn the panel off, clears the UI selection, and restores the saved cursor settings
         */
        private void HidePauseMenu(bool restoreCursor)
        {
            SetPanelActive(false);

            // Clear the selection so a hidden button doesn't stay selected.
            if(EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if(hasSavedCursor && restoreCursor)
            {
                Cursor.lockState = cursorLockBeforePause;
                Cursor.visible = cursorVisibleBeforePause;
            }

            hasSavedCursor = false;
        }

        /**
         * Turns the pause panel on or off.
         */
        private void SetPanelActive(bool active)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(active);
            }
        }

        /**
         * Selects the first button inside the pause panel for consol players.
         */
        private void SelectFirstSelectable()
        {
            if (pausePanel == null || EventSystem.current == null) return;

            Selectable first = pausePanel.GetComponentInChildren<Selectable>();
            if(first != null)
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            }
        }
    }
}