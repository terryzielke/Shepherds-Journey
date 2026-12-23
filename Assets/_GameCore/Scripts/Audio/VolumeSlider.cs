using UnityEngine;
using UnityEngine.UI;

namespace ShepherdsJourney.Core
{
    /**
     * Connects the UI Slider on this GameObject to one volume channel. Choose the channel in
     * the Inspector. The slider's OnValueChanged list can stay empty, because this script
     * subscribes through code.
     */
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour
    {
        [Tooltip("The volume channel this slider controls.")]
        [SerializeField] private AudioChannel channel;

        private Slider _slider;

        /**
         * Sets the range here so a wrong Inspector value can't break the volume conversion.
         */
        private void Awake()
        {
            _slider = GetComponent<Slider>();

            _slider.minValue = 0f;
            _slider.maxValue = 1f;
            _slider.wholeNumbers = false;
        }

        /**
         * Subscribes to the slider's onValueChanged event and sets the slider's handle to the current volume.
         */
        private void OnEnable()
        {
            _slider.SetValueWithoutNotify(AudioController.Instance.GetVolume(channel));
            _slider.onValueChanged.AddListener(HandleValueChanged);
        }

        /**
         * Unsubscribes from the slider's onValueChanged event and saves the volume settings to disk.
         */
        private void OnDisable()
        {
            _slider.onValueChanged.RemoveListener(HandleValueChanged);

            if (AudioController.TryGetInstance(out AudioController audioController))
            {
                audioController.SaveVolumes();
            }
        }

        /**
         * Runs every time the player moves the slider.
         */
        private void HandleValueChanged(float value)
        {
            AudioController.Instance.SetVolume(channel, value);
        }
    }
}