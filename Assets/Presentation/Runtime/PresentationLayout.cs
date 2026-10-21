using System;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    public sealed partial class PresentationRoot
    {
        [Serializable] public sealed class Visibility {public string field;public GameObject view;}
        [Serializable] public sealed class LocalPanel {public string group,key;public GameObject view;}
        [Serializable] public sealed class Corner {public RectTransform rect;public bool right,bottom;}
        public Visibility[] hudVisibility=Array.Empty<Visibility>();
        public LocalPanel[] localPanels=Array.Empty<LocalPanel>();
        public Corner[] hudCorners=Array.Empty<Corner>();
        public SettingToggle[] preferenceToggles=Array.Empty<SettingToggle>();
        public SettingSlider[] preferenceSliders=Array.Empty<SettingSlider>();
        public MenuTab[] menuTabs=Array.Empty<MenuTab>();
        public CommandButton resetCategoryButton;
        private string settingsCategory="display",displayTab="basic",followTab="menus";
        public string SettingsCategory=>settingsCategory;
        public void SelectLocalTab(string group,string key)
        {
            if(group=="settings" && (Array.Exists(localPanels,p=>p.group==group&&p.key==key)||(approved&&Array.IndexOf(new[]{"display","audio","controls","comfort","coach","devices","following"},key)>=0)))settingsCategory=key;
            if(group=="display" && (key=="basic"||key=="help"))displayTab=key;
            if(group=="follow" && (key=="menus"||key=="activity"))followTab=key;
            Render();
        }
        private void RenderUnifiedLayout()
        {
            if(approved){approved.Render(state,settingsCategory,displayTab,followTab);return;}
            foreach(var item in hudVisibility)if(item.view)SetVisible(item.view,state.settings.BoolValue(item.field));
            SetVisible(tutorialHint,state.mode=="tutorial"&&state.settings.hudTutorial&&!string.IsNullOrWhiteSpace(state.hint));
            SetVisible(subtitlePanel,state.settings.hudSubtitles&&!string.IsNullOrWhiteSpace(state.subtitle));
            // Containers collapse when all of their independent contents are hidden.
            foreach(var item in hudCorners) {
                if(!item.rect)continue;
                bool visible=false;for(int i=0;i<item.rect.childCount;i++)if(item.rect.GetChild(i).gameObject.activeSelf)visible=true;
                item.rect.gameObject.SetActive(visible);
                var marginX=1600*state.settings.edgeMargin/100;var marginY=900*state.settings.edgeMargin/100;
                item.rect.anchoredPosition=new Vector2(item.right?-marginX:marginX,item.bottom?marginY:-marginY);
                item.rect.localScale=Vector3.one*(Mathf.Clamp(state.settings.uiScale,80,120)/100);
            }
            foreach(var item in localPanels) {
                var current=item.group switch {"settings"=>settingsCategory,"display"=>displayTab,"calibration"=>state.heightReady?"ready":state.directionReady?"height":"direction","equipment"=>state.settings.equipmentId,"mode"=>state.mode,_=>""};
                SetVisible(item.view,item.key==current);
            }
            foreach(var toggle in preferenceToggles)if(toggle)toggle.Refresh(state.settings);
            foreach(var slider in preferenceSliders)if(slider)slider.GetComponent<Slider>().SetValueWithoutNotify(state.settings.NumberValue(slider.field));
            foreach(var tab in menuTabs)if(tab)tab.Refresh(tab.group=="settings"?settingsCategory:displayTab);
            if(resetCategoryButton){resetCategoryButton.payload="{\"field\":\""+settingsCategory+"\"}";resetCategoryButton.gameObject.SetActive(settingsCategory!="devices");}
        }
    }
}
