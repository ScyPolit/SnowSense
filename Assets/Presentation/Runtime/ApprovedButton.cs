using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace SnowSense.Presentation
{
    public sealed class ApprovedButton:MonoBehaviour,IPointerEnterHandler
    {
        public string command,payload="{}",group,key,setting,settingValue;public Sprite on,off,onHover,offHover;public Image image;public bool disabled;
        public void Refresh(SettingsState s){var b=GetComponent<Button>();var color=b.targetGraphic.color;color.a=b.interactable?1:.45f;b.targetGraphic.color=color;if(!image)return;bool selected=setting=="bodySource"?s.bodyControl==settingValue:s.comfortLevel==(settingValue=="low"?0:settingValue=="high"?2:1);image.sprite=selected?on:off;var sprites=b.spriteState;sprites.highlightedSprite=sprites.pressedSprite=sprites.selectedSprite=selected?onHover:offHover;b.spriteState=sprites;}
        void Awake(){GetComponent<Button>().onClick.AddListener(()=>{if(disabled)return;var root=GetComponentInParent<PresentationRoot>();root.Feedback(command is "return_to_menu" or "back_from_settings"?"ui-back":"ui-confirm");if(!string.IsNullOrEmpty(group))root.SelectLocalTab(group,key);else root.RequestCommand(command,payload);});}
        public void OnPointerEnter(PointerEventData e)=>GetComponentInParent<PresentationRoot>().Feedback("ui-focus");
    }
}
