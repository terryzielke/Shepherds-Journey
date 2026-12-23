namespace ShepherdsJourney.Core
{
    /**
     * The volume channels the player can adjust. Each one matches a group in GameAudioMixer.
     *
     * Master - everything. Music and SFX both pass through it.
     * Music  - background music.
     * SFX    - sound effects.
     *
     * Add new channels to the END of this list. Unity saves enum choices in prefabs as numbers,
     * so changing the order would make existing sliders control the wrong channel.
     */
    public enum AudioChannel
    {
        Master,
        Music,
        SFX
    }
}