using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace SnowSense.Presentation
{
    public sealed class ApprovedRange:MonoBehaviour
    {
        public string field;public Image image;public Sprite[] frames;public Slider slider;public float step=.01f;
        void Awake(){slider.onValueChanged.AddListener(n=>{n=Mathf.Round(n/step)*step;GetComponentInParent<PresentationRoot>().RequestCommand("set_preference","{\"field\":\""+field+"\",\"number\":"+n.ToString("0.000",CultureInfo.InvariantCulture)+"}");});}
        public void Refresh(SettingsState s){slider.SetValueWithoutNotify(s.NumberValue(field));image.sprite=frames[Mathf.Clamp(Mathf.RoundToInt(slider.normalizedValue*100),0,100)];}
    }

}
