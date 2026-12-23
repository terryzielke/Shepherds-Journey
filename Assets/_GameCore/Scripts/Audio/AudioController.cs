using System;
using UnityEngine;
using UnityEngine.Audio;

namespace ShepherdsJourney.Core
{
    // HOW OTHER SCRIPTS USE THE AUDIOCONTROLLER
    //
    //     using ShepherdsJourney.Core;
    //
    //     AudioController.Instance.SetVolume(AudioChannel.Music, 0.5f);
    //     float volume = AudioController.Instance.GetVolume(AudioChannel.Music);
    //
    // You never need to put an AudioController in your scene. It creates itself on Play.
    //
    // IMPORTANT: every AudioSource must have its Output set to the Music or SFX group of
    // GameAudioMixer. Otherwise its sound skips the mixer and ignores the volume settings.

    /**
     * This script applies volume settings to the audio mixer and remembers them
     * between play sessions. It does not play sounds or know about any UI.
     */
    [DisallowMultipleComponent]
    public class AudioController : Singleton<AudioController>
    {
        private const string MixerResourceName = "GameAudioMixer";
        private const float DefaultVolume = 0.5f;
        private const float SilentDecibels = -80f;
        private const float SilentThreshold = 0.0001f;
        private AudioMixer _mixer;
        private float[] _volumes;

        /*
         * Creates the audio mixer before the first scene loads, so that any AudioSources in the scene can use it.
         */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (IsInitialized) return;

            GameObject controllerObject = new GameObject("AudioController");
            controllerObject.AddComponent<AudioController>();
        }

        /**
         * Overrides the Awake method to load the audio mixer and volume settings.
         */
        protected override void Awake()
        {
            base.Awake();

            if (Instance != this) return;

            _mixer = Resources.Load<AudioMixer>(MixerResourceName);

            if(_mixer == null)
            {
                Debug.LogError($"AudioController could not find the audio mixer resource '{MixerResourceName}'.");
                return;
            }

            LoadVolumes();
        }

        /**
         * Applies the volume settings to the audio mixer when the scene starts.
         */
        private void Start()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel)))
            {
                ApplyVolume(channel);
            }
        }

        /**
         * Returns a channel's volume.
         */
        public float GetVolume(AudioChannel channel)
        {
            return _volumes[(int)channel];
        }

        /**
         * Changes a channel's volume right away and stores it in PlayerPrefs.
         */
        public void SetVolume(AudioChannel channel, float volume)
        {
            _volumes[(int)channel] = volume;
            ApplyVolume(channel);
            PlayerPrefs.SetFloat(GetParameterName(channel), _volumes[(int)channel]);
        }

        /**
         * Writes the settings to disk. Call this when the player finishes changing them, not on
         * every change, because writing to disk is slow.
         */
        public void SaveVolumes()
        {
            PlayerPrefs.Save();
        }

        /**
         * Reads every channel's saved volume, or uses the default if nothing was saved.
         */
        private void LoadVolumes()
        {
            Array channels = Enum.GetValues(typeof(AudioChannel));
            _volumes = new float[channels.Length];

            foreach (AudioChannel channel in channels)
            {
                float savedVolume = PlayerPrefs.GetFloat(GetParameterName(channel), DefaultVolume);
                _volumes[(int)channel] = Mathf.Clamp01(savedVolume);
            }
        }

        /**
         * Sends a channel's volume to the audio mixer, converting it to decibels first.
         */
        private void ApplyVolume(AudioChannel channel)
        {
            if(_mixer == null) return;

            string parameterName = GetParameterName(channel);

            if(!_mixer.SetFloat(parameterName, VolumeToDecibels(_volumes[(int)channel])))
            {
                Debug.LogError($"AudioController could not set the volume for channel '{channel}' because the mixer has no parameter named '{parameterName}'.");
            }
        }

        /**
         * Converts a 0 to 1 volume into decibels, the unit the mixer uses.
         */
        private static float VolumeToDecibels(float volume)
        {
            if (volume < SilentThreshold) return SilentDecibels;
            return Mathf.Log10(volume) * 20f;
        }

        /**
         * Returns the name of the parameter in the audio mixer that controls a channel's volume.
         */
        private static string GetParameterName(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Master: return "MasterVolume";
                case AudioChannel.Music: return "MusicVolume";
                case AudioChannel.SFX: return "SFXVolume";
                default:
                    Debug.LogError($"AudioController has no parameter name for channel '{channel}'.");
                    return null;
            }
        }
    }
}
