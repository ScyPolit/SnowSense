#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowSense.Coach;
using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Core
{
    public sealed class UiAudioAcceptance:MonoBehaviour
    {
        [Serializable] sealed class Check {public string name;public bool passed;public string detail;}
        [Serializable] sealed class Report {public string version;public string kind="Actual Unity desktop UI, preference, camera anchoring and audio integration; physical PICO acceptance is separate";public bool passed;public List<Check> checks=new();}
        private readonly Report report=new();private string directory,originalSettings;private AppController app;private PresentationRoot ui;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--ui-audio-acceptance")>=0)new GameObject("Explicit unified UI audio acceptance").AddComponent<UiAudioAcceptance>();}
        void CheckThat(string name,bool okay,string detail=""){report.checks.Add(new Check{name=name,passed=okay,detail=detail});Debug.Log("[UI audio acceptance] "+name+": "+okay+" "+detail);}
        void Command(string command,string payload="{}")=>ui.RequestCommand(command,payload);
        void Bool(string field,bool value)=>Command("set_preference","{\"field\":\""+field+"\",\"type\":\"bool\",\"boolean\":"+(value?"true":"false")+"}");
        IEnumerator Start()
        {
            report.version=Application.version;
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"--evidence-directory");directory=at>=0?args[at+1]:Path.Combine(Application.persistentDataPath,"ui-audio-acceptance");Directory.CreateDirectory(directory);
            var manager=UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;if(manager!=null&&manager.activeLoader!=null){manager.StopSubsystems();manager.DeinitializeLoader();}
            var xr=FindFirstObjectByType<XRDeviceBridge>();if(xr){if(xr.poseDriver)xr.poseDriver.enabled=false;Destroy(xr);}
            yield return new WaitForSecondsRealtime(.5f);app=FindFirstObjectByType<AppController>();ui=FindFirstObjectByType<PresentationRoot>();var director=FindFirstObjectByType<SnowAudioDirector>();var input=FindFirstObjectByType<SkiInputReader>();var binding=FindFirstObjectByType<WorldPresentationBinding>();
            if(!app||!ui||!director||!binding){CheckThat("scene_references",false);Finish();yield break;}originalSettings=JsonUtility.ToJson(app.State.settings);if(input)input.probeEnabled=true;
            // The real bridge is destroyed above so desktop tests never invent physical tracking.
            // This disabled bridge only observes UI input gating and supplies explicit ray test poses.
            var testDevices=new GameObject("Explicit UI input test bridge").AddComponent<XRDeviceBridge>();testDevices.enabled=false;testDevices.presentation=ui;binding.devices=testDevices;
            CheckThat("all_ten_screens",ui.screens.Length==10&&ui.screens.Select(s=>s.key).Distinct().Count()==10);
            CheckThat("twelve_independent_hud_groups",PreferenceValues.DisplayFields.Length==12&&PreferenceValues.DisplayFields.All(k=>ui.approved.Document.variants.SelectMany(v=>v.controls).Any(c=>c.data.setting==k)));
            CheckThat("seventeen_audio_assets",director.clips.Length==17&&director.clips.All(c=>c&&c.length>0));
            var legacy=AppSettings.Read("{\"poleStrength\":1.6,\"masterVolume\":0.6,\"bodyControl\":1}");
            CheckThat("old_settings_preserve_values_and_receive_defaults",Mathf.Approximately(legacy.poleStrength,1.6f)&&legacy.bodyControl==BodyControlSource.Headset&&legacy.musicEnabled&&legacy.hudSpeed&&Mathf.Approximately(legacy.musicVolume,.35f));
            var roundTrip=AppSettings.Read(JsonUtility.ToJson(legacy));CheckThat("inherited_preference_values_round_trip",roundTrip.hudSpeed&&Mathf.Approximately(roundTrip.masterVolume,.6f)&&Mathf.Approximately(roundTrip.uiScale,100));
            foreach(var screen in ui.screens){Command("navigate","{\"screen\":\""+(screen.key=="settings"?"settings":"main_menu")+"\"}");}
            Command("return_to_menu");Capture("main-menu");
            Command("navigate","{\"screen\":\"mode_select\"}");Capture("modes");Command("preview_mode","{\"mode\":\"competition\"}");CheckThat("mode_preview_stays_on_page",app.State.mode==SkiMode.Competition&&app.State.screen==AppScreen.ModeSelect);Capture("competition-choice");
            Command("navigate","{\"screen\":\"track_select\"}");Capture("track");
            Command("navigate","{\"screen\":\"equipment\"}");Command("select_equipment","{\"equipmentId\":\"carving\"}");Capture("equipment");
            Command("navigate","{\"screen\":\"settings\"}");
            foreach(var category in new[]{"display","audio","controls","comfort","coach","devices"}){ui.SelectLocalTab("settings",category);CheckThat("category_"+category,ui.approved.variants.Any(p=>p.key=="settings-"+category&&p.view.activeInHierarchy));Capture("settings-"+category);}
            CheckThat("ten_page_follow_options_default_off",PreferenceValues.FollowFields.Length==10&&PreferenceValues.FollowFields.All(f=>!new AppSettings().BoolValue(f)));
            ui.SelectLocalTab("settings","following");
            foreach(var group in new[]{"menus","activity"}){ui.SelectLocalTab("follow",group);foreach(var toggle in ui.GetComponentsInChildren<ApprovedToggle>()){Bool(toggle.field,false);toggle.OnPointerClick(null);CheckThat("independent_toggle_"+toggle.field,app.State.settings.BoolValue(toggle.field));}Capture("settings-following-"+group);}
            var savedFollow=AppSettings.Read(File.ReadAllText(Path.Combine(Application.persistentDataPath,"settings.json")));CheckThat("page_follow_preferences_persist",PreferenceValues.FollowFields.All(savedFollow.BoolValue));
            Command("reset_preferences","{\"field\":\"following\"}");CheckThat("page_follow_reset_defaults_off",PreferenceValues.FollowFields.All(f=>!app.State.settings.BoolValue(f)));
            ui.SelectLocalTab("settings","display");ui.SelectLocalTab("display","help");Capture("settings-display-help");
            foreach(var key in PreferenceValues.DisplayFields){ui.SelectLocalTab("settings","display");ui.SelectLocalTab("display",Array.IndexOf(PreferenceValues.DisplayFields,key)<6?"basic":"help");Bool(key,true);var toggle=ui.GetComponentsInChildren<ApprovedToggle>().Single(t=>t.field==key);toggle.OnPointerClick(null);CheckThat("toggle_"+key,!app.State.settings.BoolValue(key)&&toggle.image.sprite==toggle.off);toggle.OnSubmit(null);CheckThat("submit_"+key,app.State.settings.BoolValue(key)&&toggle.image.sprite==toggle.on);}
            Command("hud_preset","{\"field\":\"minimal\"}");CheckThat("minimal_preset_keeps_core",app.State.settings.hudSpeed&&app.State.settings.hudTime&&!app.State.settings.hudPoleContact);
            Command("hud_preset","{\"field\":\"full\"}");CheckThat("full_preset",PreferenceValues.DisplayFields.All(app.State.settings.BoolValue));
            Command("set_preference","{\"field\":\"musicVolume\",\"number\":2}");CheckThat("new_volume_clamped",Mathf.Approximately(app.State.settings.musicVolume,1));Command("set_preference","{\"field\":\"unknown\",\"number\":0}");CheckThat("unknown_preference_ignored",Mathf.Approximately(app.State.settings.musicVolume,1));
            Command("set_preference","{\"field\":\"musicVolume\",\"number\":0.2}");Command("reset_preferences","{\"field\":\"controls\"}");CheckThat("category_reset_preserves_other_groups",Mathf.Approximately(app.State.settings.musicVolume,.2f));
            var persisted=AppSettings.Read(File.ReadAllText(Path.Combine(Application.persistentDataPath,"settings.json")));CheckThat("new_settings_persist",Mathf.Approximately(persisted.musicVolume,.2f)&&persisted.hudPoleForce);
            var contract=JsonUtility.FromJson<ViewState>(StateJson.Serialize(app.State));CheckThat("shared_ui_contract_carries_new_preferences",Mathf.Approximately(contract.settings.musicVolume,.2f)&&contract.settings.hudPoleForce);
            Command("reset_preferences","{\"field\":\"audio\"}");Bool("musicEnabled",true);yield return new WaitForSecondsRealtime(.6f);CheckThat("music_channel_gain",Mathf.Abs(director.MusicGain-.35f)<.01f,"gain="+director.MusicGain);
            Bool("musicEnabled",false);yield return null;CheckThat("music_switch_mutes_channel",director.MusicGain==0);Bool("musicEnabled",true);
            director.Preview("coach-volume-sample");yield return new WaitForSecondsRealtime(.3f);CheckThat("voice_sample_ducks_music",director.IsDucked&&director.MusicGain<.1f,"gain="+director.MusicGain);
            yield return new WaitForSecondsRealtime(4.3f);CheckThat("music_restores_after_voice",!director.IsDucked&&Mathf.Abs(director.MusicGain-.35f)<.01f);
            Command("return_to_menu");Command("navigate","{\"screen\":\"settings\"}");Command("back_from_settings");CheckThat("settings_back_returns_to_menu",app.State.screen==AppScreen.MainMenu);
            Command("recalibrate");Capture("calibration");Command("confirm_calibration");yield return new WaitForSecondsRealtime(.7f);CheckThat("skiing_started",app.State.screen==AppScreen.Skiing);Capture("skiing-full");
            CheckThat("skiing_keeps_physical_pole_input_enabled",binding.devices&&!binding.devices.UiActive);
            var pause=ui.GetComponentsInChildren<ApprovedButton>().Single(b=>b.command=="pause_session");var pauseRect=(RectTransform)pause.transform;
            var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=Camera.main.WorldToScreenPoint(pauseRect.TransformPoint(pauseRect.rect.center))};var hits=new List<UnityEngine.EventSystems.RaycastResult>();ui.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
            CheckThat("hud_remains_raycastable_while_pole_input_runs",hits.Any(h=>h.gameObject==pause.gameObject));pause.GetComponent<Button>().onClick.Invoke();yield return null;
            CheckThat("hud_pause_click_opens_menu_and_suspends_poles",app.State.screen==AppScreen.Paused&&binding.devices.UiActive);Command("resume_session");yield return null;
            var comfort=FindFirstObjectByType<ComfortEffects>();if(input)input.probeSteer=1;yield return new WaitForSecondsRealtime(.2f);Command("pause_session");yield return null;
            CheckThat("pause_removes_motion_vignette",comfort&&comfort.overlay&&!comfort.overlay.enabled);
            CheckThat("pause_has_no_fullscreen_dim_paint",ui.approved.Document.variants.Where(v=>v.screen=="paused").All(v=>v.baseLayers.All(l=>l.rect.width<1600||l.rect.height<900)));Capture("paused-without-dim");if(input)input.probeSteer=0;Command("resume_session");yield return null;
            CheckThat("resume_restores_physical_pole_input",app.State.screen==AppScreen.Skiing&&!binding.devices.UiActive);
            var camera=Camera.main;var runSnapshot=ui.LastStateJson;app.enabled=false;Time.timeScale=0;
            foreach(var page in ui.screens){
                camera.transform.localRotation=Quaternion.identity;var view=new ViewState{screen=page.key,settings=new SettingsState()};ui.ApplyState(JsonUtility.ToJson(view));yield return null;
                var anchored=ui.transform.position;var rotation=ui.transform.rotation;camera.transform.localRotation=Quaternion.Euler(17,43,-8);yield return null;
                CheckThat("world_anchoring_"+page.key,ui.transform.parent!=camera.transform&&Vector3.Distance(anchored,ui.transform.position)<.0001f&&Quaternion.Angle(rotation,ui.transform.rotation)<.001f);
                var pageField=PreferenceValues.FollowFields.Single(f=>f[6..].ToLowerInvariant()==page.key.Replace("_",""));view.settings.SetBool(pageField,true);ui.ApplyState(JsonUtility.ToJson(view));yield return null;
                var before=ui.transform.localPosition;camera.transform.localRotation=Quaternion.Euler(-6,-31,4);yield return null;
                CheckThat("head_following_"+page.key,ui.transform.parent==camera.transform&&Vector3.Distance(before,ui.transform.localPosition)<.0001f&&Quaternion.Angle(ui.transform.localRotation,Quaternion.identity)<.001f);
            }
            ui.ApplyState(runSnapshot);app.enabled=true;Time.timeScale=1;camera.transform.localRotation=Quaternion.identity;yield return null;
            // Exercise both actual ControllerUiRay instances against the real HUD button.
            var rays=FindObjectsByType<ControllerUiRay>(FindObjectsSortMode.None);foreach(var ray in rays)ray.enabled=false;
            foreach(var ray in rays){
                ray.devices=testDevices;ray.canvas=ui.GetComponent<Canvas>();var hand=ray.left?testDevices.Left:testDevices.Right;hand.tracked=true;hand.trigger=0;
                var point=pauseRect.TransformPoint(pauseRect.rect.center);var origin=camera.transform.position+camera.transform.right*(ray.left?-.1f:.1f);ray.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(point-origin));ray.enabled=true;yield return null;yield return null;
                CheckThat((ray.left?"left":"right")+"_ray_cursor_hits_real_hud",ray.CursorVisible&&Vector3.Distance(ray.CursorWorldPosition,point)<.002f);
                Capture((ray.left?"left":"right")+"-ray-cursor");
                var rayPointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=camera.WorldToScreenPoint(point)};hits.Clear();ui.GetComponent<GraphicRaycaster>().Raycast(rayPointer,hits);CheckThat((ray.left?"left":"right")+"_cursor_does_not_intercept_clicks",hits.Count>0&&hits[0].gameObject==pause.gameObject);
                hand.trigger=1;yield return null;hand.trigger=0;yield return null;yield return null;CheckThat((ray.left?"left":"right")+"_ray_click_pauses_session",app.State.screen==AppScreen.Paused);
                hand.tracked=false;yield return null;CheckThat((ray.left?"left":"right")+"_cursor_hides_on_tracking_loss",!ray.CursorVisible);ray.enabled=false;Command("resume_session");yield return null;
            }
            camera.transform.localRotation=Quaternion.identity;Command("navigate","{\"screen\":\"settings\"}");CheckThat("opening_settings_pauses_motion",app.State.screen==AppScreen.Settings&&Time.timeScale==0);Command("back_from_settings");CheckThat("settings_returns_to_paused_run",app.State.screen==AppScreen.Paused);Capture("paused");Command("resume_session");
            Command("hud_preset","{\"field\":\"minimal\"}");Capture("skiing-minimal");Command("run_device_test");yield return new WaitForSecondsRealtime(.3f);Capture("device-test");
            Finish();
        }
        void Capture(string name)
        {
            Canvas.ForceUpdateCanvases();
            var missing=new List<string>();foreach(var text in ui.GetComponentsInChildren<TMPro.TMP_Text>()){if(string.IsNullOrWhiteSpace(text.text))continue;text.ForceMeshUpdate();if(text.textInfo.characterCount==0)missing.Add(text.name+"="+text.text);}
            foreach(var text in ui.GetComponentsInChildren<BrowserText>()){if(string.IsNullOrWhiteSpace(text.text))continue;if(!text.GetComponentsInChildren<BrowserGlyphGraphic>().Any(g=>g.Revision>0&&g.canvasRenderer.GetMesh()&&g.canvasRenderer.GetMesh().vertexCount>0))missing.Add(text.name+"="+text.text);}
            CheckThat("visible_text_has_mesh_"+name,missing.Count==0,string.Join(";",missing));
            foreach(var b in ui.bindings)if(b.label&&b.label.gameObject.activeInHierarchy){b.label.ForceMeshUpdate();if(name.StartsWith("skiing")&&b.key is "mode" or "track" or "speed" or "elapsed" or "gates")Debug.Log("[HUD layout] "+b.key+" text="+b.label.text+" rect="+b.label.rectTransform.rect+" characters="+b.label.textInfo.characterCount+" active="+b.label.gameObject.activeInHierarchy);}
            var camera=Camera.main;if(!camera)return;var rt=RenderTexture.GetTemporary(1600,900,24);var old=camera.targetTexture;var active=RenderTexture.active;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,900),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG());Destroy(texture);}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        }
        void Finish(){if(app&&originalSettings!=null){app.State.settings=AppSettings.Read(originalSettings);Command("update_settings");}Time.timeScale=1;report.passed=report.checks.All(c=>c.passed);File.WriteAllText(Path.Combine(directory,"ui-audio.json"),JsonUtility.ToJson(report,true));Application.Quit(report.passed?0:1);}
    }
}
#endif
