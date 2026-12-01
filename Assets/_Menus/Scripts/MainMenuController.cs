using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShepherdsJourney.Menus
{
    /*
     * Runs the Main Menu at play time. The menu buttons call the public methods on this
     * component (Start Game, Options, Credits, Quit, Back).
     *
     * The menu has three "panels"
     *   - the main panel,
     *   - the Options panel,
     *   - the Credits panel.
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
            ShowOnly(mainPanel);
        }

        /*
         * Loads the game scene. The Start Game button calls this.
         */
        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(gameSceneName))
            {
                Debug.LogError("[MainMenu] No game scene name is set on MainMenuController.", this);
                return;
            }

            // Check first, so a missing scene gives a clear message.
            if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                Debug.LogError($"[MainMenu] Cannot load scene '{gameSceneName}'. Check the name, and make sure the scene is in the build scene list (File > Build Profiles).", this);
                return;
            }

            SceneManager.LoadScene(gameSceneName);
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
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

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
            if (panel == null || EventSystem.current == null)
            {
                return;
            }

            Selectable first = panel.GetComponentInChildren<Selectable>();
            if (first != null)
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            }
        }
    }
}
