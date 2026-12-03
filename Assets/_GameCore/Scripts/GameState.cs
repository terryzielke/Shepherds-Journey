namespace ShepherdsJourney.Core
{
    /**
     * Every big-picture state the game can be in. The GameController holds exactly one of
     * these at a time, and tells other systems whenever it changes.
     *
     * MainMenu  - the player is in the main menu scene.
     * Playing   - normal gameplay. Time runs at normal speed.
     * Paused    - gameplay is frozen (time scale 0) while the pause menu is open.
     * GameOver  - the run has ended. Time keeps running so end-screen animations can play.
     *
     * To add a new state later (for example Loading or Cutscene), add it to this list and then
     * decide in GameController.ApplyTimeScale how time should behave in that state.
     */
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver
    }
}