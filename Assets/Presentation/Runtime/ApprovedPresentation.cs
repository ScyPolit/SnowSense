using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    public sealed class ApprovedPresentation:MonoBehaviour
    {
        [Serializable]public sealed class Anchor{public RectTransform rect;public float x;public bool right;}
        [Serializable]public sealed class PaintedVariant {public string key;public GameObject view;public BrowserText[] labels;public ApprovedToggle[] toggles;public ApprovedRange[] ranges;public ApprovedButton[] buttons;public Anchor[] anchors;}
        public TextAsset document;public Sprite[] paint;public Texture2D[] fontAtlases;public Material paintMaterial;public PaintedVariant[] variants;
        public static ApprovedPresentation Current{get;private set;}
        BrowserDocument parsed;Dictionary<string,BrowserFontData> fonts;Dictionary<string,Texture2D> atlases;
        public BrowserDocument Document=>parsed??=JsonUtility.FromJson<BrowserDocument>(document.text);
        void OnEnable(){Current=this;}void OnDisable(){if(Current==this)Current=null;}
        public BrowserFontData Font(string key){if(fonts==null){fonts=new();foreach(var f in Document.fonts)fonts[f.id]=f;}return fonts.GetValueOrDefault(key);}
        public Texture2D Atlas(string key,int index){if(atlases==null){atlases=new();foreach(var t in fontAtlases)atlases[t.name]=t;}return atlases.GetValueOrDefault((Font(key).atlasId??key)+"-"+index);}
        public bool HudVisible(string key,SettingsState s)=>key switch {"head"=>s.hudMode||s.hudKeys,"speed"=>s.hudSpeed||s.hudTime,"coach"=>s.hudCoach||s.hudKeys||s.hudSubtitles,"data"=>s.hudGates||s.hudNext||s.hudPoleContact||s.hudBody||s.hudPoleForce,_=>s.hudTutorial};
        public void Render(ViewState state,string category,string display,string follow)
        {
            if(variants==null)return;
            int captionLines=CaptionLines(state.subtitle);
            for(int i=0;i<variants.Length;i++){
                var view=variants[i];var d=Document.variants[i];bool active=d.screen==state.screen;
                if(!string.IsNullOrEmpty(d.cluster)){
                    int mask=0;if(d.fields!=null)for(int j=0;j<d.fields.Length;j++)if(state.settings.BoolValue(d.fields[j]))mask|=1<<j;
                    active&=d.cluster=="tutorial"?state.mode=="tutorial"&&state.settings.hudTutorial&&!string.IsNullOrWhiteSpace(state.hint):d.mask==mask;
                    if(d.cluster=="coach"&&(mask&4)!=0){active&=d.caption==!string.IsNullOrWhiteSpace(state.subtitle);if(d.caption)active&=Mathf.Max(1,d.captionLines)==captionLines;}
                    var rt=(RectTransform)view.view.transform;bool right=d.cluster is "speed" or "data",bottom=d.cluster is "coach" or "data";float scale=state.settings.uiScale/100;
                    float margin=1672*(state.settings.edgeMargin-4)/100;var p=new Vector2(d.rect.x+(right?-margin:margin),d.rect.y);
                    // Original preview changes horizontal cqw margin only; top/bottom remain six percent.
                    if(right)p.x+=d.rect.width*(1-scale);if(bottom)p.y+=d.rect.height*(1-scale);rt.anchoredPosition=new Vector2(p.x,-p.y);rt.localScale=Vector3.one*scale;
                }else{
                    if(!string.IsNullOrEmpty(d.mode))active&=d.mode==state.mode;
                    if(d.screen=="calibration")active&=d.step==(state.heightReady?2:state.directionReady?1:0);
                    if(d.screen=="equipment")active&=d.equipment==state.settings.equipmentId;
                    if(d.screen=="settings")active&=d.category==category&&(d.category!="display"||(string.IsNullOrEmpty(d.display)?"basic":d.display)==display);
                    if(d.screen=="settings"&&d.category=="following")active&=d.follow==follow;
                }
                if(view.view.activeSelf!=active)view.view.SetActive(active);if(!active)continue;
                if(string.IsNullOrEmpty(d.cluster)&&view.anchors!=null){float margin=1672*(state.settings.edgeMargin-4)/100;foreach(var a in view.anchors){var p=a.rect.anchoredPosition;p.x=a.x+(a.right?-margin:margin);a.rect.anchoredPosition=p;}}
                for(int j=0;j<view.labels.Length;j++){
                    var live=d.live[j];view.labels[j].Set(Value(live.key,state));
                    if(live.key=="speed_unit"){var number=Array.Find(d.live,l=>l.key=="speed");var f=Font(number.fontId);f.Prepare();float width=0;foreach(char c in Value("speed",state))if(f.lookup.TryGetValue(c,out var glyph))width+=glyph.advance+f.spacing;var rt=(RectTransform)view.labels[j].transform;var p=rt.anchoredPosition;p.x=number.rect.x+number.rect.width-width-16.72f-live.rect.width-d.rect.x;rt.anchoredPosition=p;}
                }
                foreach(var t in view.toggles)t.Refresh(state.settings);foreach(var r in view.ranges)r.Refresh(state.settings);foreach(var b in view.buttons)b.Refresh(state.settings);
            }
        }
        int CaptionLines(string text){if(string.IsNullOrWhiteSpace(text))return 0;var d=Array.Find(Document.variants,v=>v.cluster=="coach"&&v.caption);var live=Array.Find(d.live,l=>l.key=="subtitle");var f=Font(live.fontId);f.Prepare();float width=0;int lines=1;foreach(char c in text){if(c=='\n'){lines++;width=0;continue;}if(!f.lookup.TryGetValue(c,out var glyph))continue;if(width+glyph.advance>live.rect.width+.1f){lines++;width=0;}width+=glyph.advance+f.spacing;}return Mathf.Clamp(lines,1,8);}
        static string Value(string key,ViewState s)
        {
            if(key.StartsWith("setting:")){var field=key[8..];float n=s.settings.NumberValue(field);return field=="poleStrength"?n.ToString("0.00",CultureInfo.InvariantCulture)+"×":field=="edgeMargin"?n.ToString("0")+" %":field=="uiScale"?n.ToString("0")+"%":Mathf.RoundToInt(n*100)+"%";}
            return key switch {
                "mode"=>PresentationRoot.ModeName(s.mode),"speed_unit"=>"km/h","speed"=>Mathf.Max(0,s.speedKmh).ToString("0"),"elapsed"=>PresentationRoot.FormatTime(s.elapsedSeconds),
                "gates_passed"=>s.gatesPassed.ToString("00"),"gates_total"=>"/ "+s.gatesTotal,"gates"=>$"{s.gatesPassed:00} / {s.gatesTotal:00}",
                "coach_status"=>!s.settings.voiceEnabled?"已关闭":s.coachState switch {"idle"=>"待命","listening"=>"正在听","speaking"=>"播报中","thinking"=>"思考中","connecting"=>"连接中","transcribing"=>"识别中","cancelled"=>"已中断","error"=>"连接错误",_=>"离线"},
                "subtitle"=>s.subtitle,"hint"=>s.hint,"body_source"=>"身体倾角 · "+(s.settings.bodyControl=="headset"?"头显姿态":s.settings.bodyControl=="none"?"无":"摇杆"),
                "pole_contact"=>$"左杖 {(s.leftPoleContact?"触雪":"悬空")} · 右杖 {(s.rightPoleContact?"触雪":"悬空")}","next_gate"=>s.nextGateOrder>s.gatesTotal?"前往终点":$"下一旗门 {Mathf.Max(1,s.nextGateOrder):00}",
                "pole_force"=>$"{(s.poleLongitudinal<0?"后":"前")} {Mathf.RoundToInt(Mathf.Abs(s.poleLongitudinal)/3*100)}%　{(s.poleLateral<0?"左":"右")} {Mathf.RoundToInt(Mathf.Abs(s.poleLateral)/3*100)}%　阻 {Mathf.RoundToInt(s.poleBrake*100)}%",
                "left_length"=>$"{s.leftPoleLength:0.00} m","right_length"=>$"{s.rightPoleLength:0.00} m","eye_height"=>$"{s.measuredEyeHeight:0.00} m",
                "result_time"=>s.result==null?"—":PresentationRoot.FormatTime(s.result.elapsedSeconds+s.result.penaltySeconds),"result_gates_short"=>s.result==null?"—":$"{s.result.gatesPassed} / {s.result.gatesTotal}","result_penalty_short"=>s.result==null?"—":$"+ {s.result.penaltySeconds:0.0} s","result_kind_short"=>s.result?.isPractice==true?"练习成绩":"本地记录","result_summary"=>s.result?.coachSummary??"等待本次教练复盘",
                "device:0"=>s.headTracking,"device:1"=>s.leftTracking,"device:2"=>s.rightTracking,_=>""};
        }
    }
}
