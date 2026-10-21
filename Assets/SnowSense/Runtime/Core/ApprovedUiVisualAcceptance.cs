#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Core
{
    // Deterministic, explicit review fixture. Never enabled in ordinary gameplay.
    public sealed class ApprovedUiVisualAcceptance:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--approved-ui-review")>=0)new GameObject("Explicit accepted UI review").AddComponent<ApprovedUiVisualAcceptance>();}
        IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"--evidence-directory");string directory=args[at+1];Directory.CreateDirectory(directory);
            var manager=UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;if(manager?.activeLoader!=null){manager.StopSubsystems();manager.DeinitializeLoader();}
            var xr=FindFirstObjectByType<XRDeviceBridge>();if(xr){if(xr.poseDriver)xr.poseDriver.enabled=false;Destroy(xr);}
            yield return new WaitForSecondsRealtime(.5f);
            var app=FindFirstObjectByType<AppController>();app.enabled=false;var binding=FindFirstObjectByType<WorldPresentationBinding>();binding.enabled=false;if(binding.trackRoot)binding.trackRoot.SetActive(false);if(binding.menuVisual)binding.menuVisual.SetActive(false);
            var camera=Camera.main;camera.transform.rotation=Quaternion.identity;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(90/255f,138/255f,180/255f);camera.cullingMask=1<<30;camera.aspect=1672f/941;camera.fieldOfView=60;
            var root=FindFirstObjectByType<PresentationRoot>();root.transform.SetParent(camera.transform,false);root.transform.localPosition=new(0,0,2.1f);root.transform.localRotation=Quaternion.identity;root.transform.localScale=Vector3.one*(4.2f*Mathf.Tan(30*Mathf.Deg2Rad)/941);
            var ui=root.approved;
            var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;var renderScale=pipeline.GetType().GetProperty("renderScale");renderScale?.SetValue(pipeline,1f);
            if(UnityEngine.EventSystems.EventSystem.current)UnityEngine.EventSystems.EventSystem.current.enabled=false;
            foreach(var d in ui.Document.variants){
                var state=Fixture(d);root.SelectLocalTab("settings",string.IsNullOrEmpty(d.category)?"display":d.category);root.SelectLocalTab("display",d.display=="help"?"help":"basic");root.ApplyState(JsonUtility.ToJson(state));
                root.SelectLocalTab("follow",d.follow=="activity"?"activity":"menus");
                // Review individual exported HUD clusters as well as complete application pages.
                if(!string.IsNullOrEmpty(d.cluster))foreach(var view in ui.variants)view.view.SetActive(view.key==d.key);
                yield return null;foreach(var button in root.GetComponentsInChildren<Button>()){button.OnPointerExit(null);button.OnDeselect(null);if(button.targetGraphic is Image image)image.overrideSprite=null;}Canvas.ForceUpdateCanvases();Capture(camera,Path.Combine(directory,d.key+".png"));if(d.key=="main_menu"){CaptureTexture(ApprovedUiRendererFeature.ReviewUiTexture,Path.Combine(directory,"debug-paint.png"));CaptureTexture(ApprovedUiRendererFeature.ReviewCompositeTexture,Path.Combine(directory,"debug-composite.png"));}Debug.Log("[Approved UI review] "+d.key);
            }
            // A complete live HUD uses the same code path as gameplay.
            var full=Fixture(new BrowserVariantData{screen="skiing",mode="sport"});full.subtitle="前方插杖可以减速，扳机可紧急刹车。";root.ApplyState(JsonUtility.ToJson(full));yield return null;Canvas.ForceUpdateCanvases();Capture(camera,Path.Combine(directory,"skiing-complete.png"));
            File.WriteAllText(Path.Combine(directory,"capture.json"),"{\"actualUnity\":true,\"version\":\""+Application.version+"\",\"width\":1672,\"height\":941,\"captures\":"+(ui.variants.Length+1)+"}");Application.Quit(0);
        }
        static ViewState Fixture(BrowserVariantData d)
        {
            var s=new ViewState{screen=d.screen,mode=string.IsNullOrEmpty(d.mode)?"sport":d.mode,settings=new SettingsState(),speedKmh=32,elapsedSeconds=7.8f,gatesPassed=3,gatesTotal=12,nextGateOrder=4,coachState="idle",leftPoleContact=true,rightPoleContact=false,leftPoleLength=1.22f,rightPoleLength=1.20f,measuredEyeHeight=1.64f,poleLongitudinal=1.26f,poleLateral=.36f,calibrationReady=d.step==2,directionReady=d.step>0,heightReady=d.step>1,subtitle=d.caption?"前方插杖可以减速，扳机可紧急刹车。":"",hint="触雪后轻轻向后撑杖，\n感受向前滑动。",result=new ResultState{completed=true,elapsedSeconds=53.7f,gatesPassed=12,gatesTotal=12,isPractice=d.mode=="competition",coachSummary="转弯与撑杖之间，\n找到更流畅的节奏。"}};
            s.settings.equipmentId=string.IsNullOrEmpty(d.equipment)?"all_mountain":d.equipment;if(d.captionLines>1)s.subtitle=new string('雪',24*d.captionLines);
            if(d.fields!=null&&d.fields.Length>0){foreach(var key in PreferenceValues.DisplayFields)s.settings.SetBool(key,false);for(int i=0;i<d.fields.Length;i++)s.settings.SetBool(d.fields[i],(d.mask&(1<<i))!=0);}
            return s;
        }
        static void Capture(Camera camera,string file){var rt=RenderTexture.GetTemporary(1672,941,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=camera.targetTexture;var active=RenderTexture.active;try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1672,941,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1672,941),0,0);image.Apply();File.WriteAllBytes(file,image.EncodeToPNG());Destroy(image);}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}}
        static void CaptureTexture(RenderTexture rt,string file){if(!rt)return;var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(file,image.EncodeToPNG());Destroy(image);RenderTexture.active=old;}
    }
}
#endif
