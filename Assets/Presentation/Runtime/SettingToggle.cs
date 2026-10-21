using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    [RequireComponent(typeof(Toggle))]
    public sealed class SettingToggle:MonoBehaviour
    {
        public string field;
        public RectTransform knob;
        private Toggle toggle;private PresentationRoot root;
        private void Awake(){toggle=GetComponent<Toggle>();root=GetComponentInParent<PresentationRoot>(true);toggle.onValueChanged.AddListener(Changed);}
        private void Changed(bool value){if(!root)return;root.Feedback("ui-toggle");root.RequestCommand("set_preference","{\"field\":\""+field+"\",\"type\":\"bool\",\"boolean\":"+(value?"true":"false")+"}");}
        public void Refresh(PreferenceValues preferences){if(!toggle)toggle=GetComponent<Toggle>();bool on=preferences.BoolValue(field);toggle.SetIsOnWithoutNotify(on);if(knob)knob.anchoredPosition=new Vector2(on?14:-14,0);}
        private void OnDestroy(){if(toggle)toggle.onValueChanged.RemoveListener(Changed);}
    }
}
