using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace SnowSense.Presentation
{
    public sealed class ApprovedToggle:MonoBehaviour,IPointerClickHandler,ISubmitHandler
    {
        public string field;public Sprite on,off;public Image image;PresentationRoot root;bool value;
        public void Refresh(SettingsState s){value=s.BoolValue(field);image.sprite=value?on:off;}
        public void OnPointerClick(PointerEventData e){root??=GetComponentInParent<PresentationRoot>();root.Feedback("ui-toggle");root.RequestCommand("set_preference","{\"field\":\""+field+"\",\"type\":\"bool\",\"boolean\":"+(!value?"true":"false")+"}");}
        public void OnSubmit(BaseEventData e)=>OnPointerClick(null);
    }

}
