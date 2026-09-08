using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Drives master volume from the slider on the controls card. Sits on the Slider itself so the
    /// scene builder only has to add the component.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Slider))]
    public class MasterVolumeSlider : MonoBehaviour
    {
        private Slider slider;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.SetValueWithoutNotify(AudioListener.volume);
            slider.onValueChanged.AddListener(Apply);
        }

        private void OnDestroy()
        {
            if (slider != null)
            {
                slider.onValueChanged.RemoveListener(Apply);
            }
        }

        private static void Apply(float value)
        {
            if (AudioDirector.Instance != null)
            {
                AudioDirector.Instance.MasterVolume = value;
            }
            else
            {
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }
    }
}
