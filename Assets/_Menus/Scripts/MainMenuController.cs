using ShepherdsJourney.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShepherdsJourney.Menus
{
    // WHY THIS SCRIPT ASKS THE GAMECONTROLLER TO LOAD SCENES AND QUIT
    //
    // The GameController owns scene loading and quitting for the whole game. If this menu did
    // those jobs itself, any later change (a loading screen, a fade, saving before quitting)
    // would have to be made in two places. So the menu only shows and hides its own panels,
    // and hands every "big" action to the GameController.
    //
    // The GameController never needs to be placed in the menu scene. It creates itself before
    // the first scene loads, so GameController.Instance is always safe to use here.

    /**
     * Runs the Main Menu at play time. The menu buttons call the public methods on this
     * component (Start Game, Options, Credits, Quit, Back).
     *
     * The menu has three panels: the main panel, the Options panel, and the Credits panel.
     * Only one of them is visible at a time.
     */
    [DisallowMultipleComponent]
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scenes")]
        [Tooltip("Name of the scene that Start Game loads. The scene must be in the build scene list " +
                 "(File > Build Profiles), or Unity cannot load it.")]
        [SerializeField] private string gameSceneName = "MainLevel";

        [Header("Panels")]
        [Tooltip("The panel with the title and the main buttons.")]
        [SerializeField] private GameObject mainPanel;

        [Tooltip("The panel shown when the player presses Options.")]
        [SerializeField] private GameObject optionsPanel;

        [Tooltip("The panel shown when the player presses Credits.")]
        [SerializeField] private GameObject creditsPanel;

        private void Start()
        {
            // Free the cursor when the main menu is open.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ShowOnly(mainPanel);
        }

        // ------------------------------------------------------------------------------------
        // Button methods (hook these up to the menu buttons' OnClick events)
        // ------------------------------------------------------------------------------------

        /*
         * Loads the game scene. The Start Game button calls this.
         */
        public void StartGame()
        {
            GameController.Instance.LoadScene(gameSceneName);
        }

        /*
         * Shows the Options panel and hides the others. The Options button calls this.
         */
        public void OpenOptions()
        {
            ShowOnly(optionsPanel);
        }

        /*
         * Shows the Credits panel and hides the others. The Credits button calls this.
         */
        public void OpenCredits()
        {
            ShowOnly(creditsPanel);
        }

        /*
         * Goes back to the main panel. The Back buttons on the Options and Credits panels call this.
         */
        public void ClosePanels()
        {
            ShowOnly(mainPanel);
        }

        /*
         * Quits the game. The Quit button calls this.
         */
        public void Quit()
        {
            GameController.Instance.QuitGame();
        }

        // ------------------------------------------------------------------------------------
        // Panel helpers
        // ------------------------------------------------------------------------------------

        /*
         * Turns on selected panel, turns off every other panel.
         */
        private void ShowOnly(GameObject panelToShow)
        {
            SetPanelActive(mainPanel, mainPanel == panelToShow);
            SetPanelActive(optionsPanel, optionsPanel == panelToShow);
            SetPanelActive(creditsPanel, creditsPanel == panelToShow);

            SelectFirstSelectable(panelToShow);
        }

        /*
         * Turns a panel on or off. Skips it if the reference was never set,
         * so a missing panel can't throw an error.
         */
        private static void SetPanelActive(GameObject panel, bool active)
        {
            if (panel != null)
            {
                panel.SetActive(active);
            }
        }

        /*
         * Selects the first button (or other Selectable) inside a panel.
         * Why: gamepad and keyboard players move around a menu from the selected button.
         * If nothing is selected, they can't use the menu at all.
         */
        private static void SelectFirstSelectable(GameObject panel)
        {
            if (panel == null || EventSystem.current == null) return;

            Selectable first = panel.GetComponentInChildren<Selectable>();
            if (first != null)
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            }
        }
    }
}
