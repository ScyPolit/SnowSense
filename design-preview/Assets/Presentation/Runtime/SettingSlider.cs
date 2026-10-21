using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    [RequireComponent(typeof(Slider))]
    public sealed class SettingSlider : MonoBehaviour
    {
        public string field;
        private Slider slider;
        private PresentationRoot root;
        private void Awake()
        {
            slider = GetComponent<Slider>();
            root = GetComponentInParent<PresentationRoot>(true);
            slider.onValueChanged.AddListener(Changed);
        }
        private void Changed(float value)
        {
            if (root && (field == "steerSensitivity" || field == "hapticIntensity" || field == "masterVolume"))
                root.RequestCommand("update_settings", "{\"" + field + "\":" + Mathf.Clamp01(value).ToString("0.000", CultureInfo.InvariantCulture) + "}");
        }
        private void OnDestroy() { if (slider) slider.onValueChanged.RemoveListener(Changed); }
    }
}
