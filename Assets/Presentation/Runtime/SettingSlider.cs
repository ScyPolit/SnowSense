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
            if(root && field is "musicVolume" or "ambienceVolume" or "sfxVolume" or "coachVolume" or "uiScale" or "edgeMargin") {
                root.RequestCommand("set_preference","{\"field\":\""+field+"\",\"number\":"+value.ToString("0.000",CultureInfo.InvariantCulture)+"}");return;
            }
            if(root && field=="poleStrength") {
                root.RequestCommand("update_settings", "{\"poleStrength\":" + Mathf.Clamp(value,.5f,2).ToString("0.000",CultureInfo.InvariantCulture) + "}");
                return;
            }
            if (root && (field == "steerSensitivity" || field == "hapticIntensity" || field == "masterVolume"))
                root.RequestCommand("update_settings", "{\"" + field + "\":" + Mathf.Clamp01(value).ToString("0.000", CultureInfo.InvariantCulture) + "}");
        }
        private void OnDestroy() { if (slider) slider.onValueChanged.RemoveListener(Changed); }
    }
}
