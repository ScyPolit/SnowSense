#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SnowSense.Coach;
using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;
using UnityEngine.XR;

namespace SnowSense.Core
{
    /// <summary>Explicit opt-in live-provider diagnostic. Never starts during normal product use.</summary>
    public sealed class StandaloneAiProbe:MonoBehaviour
    {
        [Serializable] private sealed class Check {public string name;public bool passed;public string detail;}
        [Serializable] private sealed class Report {public string kind="Live direct-provider integration; synthetic speech fixture, not a physical microphone test";public string platform,transport,transcript;public bool completed,passed;public List<Check> checks=new();}
        private readonly Report report=new();private string directory,fixture;private bool desktop;
        private CoachClient coach;private AppController app;private PresentationRoot ui;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            bool desktop=Array.IndexOf(Environment.GetCommandLineArgs(),"--standalone-ai-probe")>=0;
            string privateFolder=PrivateFolder();string marker=Path.Combine(privateFolder,"standalone-ai-probe.flag");
            if(!desktop && !File.Exists(marker)) return;
            if(File.Exists(marker)) File.Delete(marker);
            var probe=new GameObject("Explicit standalone AI diagnostic").AddComponent<StandaloneAiProbe>();probe.desktop=desktop;
            probe.directory=Path.Combine(Application.persistentDataPath,"standalone-ai-evidence");probe.fixture=Path.Combine(privateFolder,"standalone-ai-test.wav");
            if(desktop) {
                var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"--speech-fixture");if(at>=0&&at+1<args.Length)probe.fixture=args[at+1];
                at=Array.IndexOf(args,"--evidence-directory");if(at>=0&&at+1<args.Length)probe.directory=args[at+1];
            }
        }
        private static string PrivateFolder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");using var directory=activity.Call<AndroidJavaObject>("getFilesDir");return directory.Call<string>("getAbsolutePath");
#else
            return Application.persistentDataPath;
#endif
        }
        private void CheckThat(string name,bool value,string detail="") {report.checks.Add(new Check{name=name,passed=value,detail=detail});Save();Debug.Log("[Direct AI acceptance] "+name+": "+value);}
        private void Save() {Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"direct-ai.json"),JsonUtility.ToJson(report,true));}
        private IEnumerator Start()
        {
            report.platform=Application.platform.ToString();Save();
            if(desktop) {
                var manager=UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;if(manager!=null&&manager.activeLoader!=null){manager.StopSubsystems();manager.DeinitializeLoader();}
                var xr=FindFirstObjectByType<XRDeviceBridge>();if(xr){if(xr.poseDriver)xr.poseDriver.enabled=false;Destroy(xr);}
            } else {
                // Begin only with a worn headset. An idle startup snapshot cannot certify the pipeline.
                while(true) {var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);if(!head.TryGetFeatureValue(CommonUsages.userPresence,out bool present)||present)break;yield return null;}
            }
            yield return null;
            coach=FindFirstObjectByType<CoachClient>();app=FindFirstObjectByType<AppController>();ui=FindFirstObjectByType<PresentationRoot>();
            report.transport=coach?coach.Transport:"missing";
            CheckThat("direct_transport_and_private_configuration",coach&&coach.Transport=="direct_cloud"&&coach.ConfigurationReady);
            CheckThat("speech_fixture_available",File.Exists(fixture));
            if(!coach||!app||!ui||!coach.ConfigurationReady||!File.Exists(fixture)){Finish();yield break;}
            coach.AskRecordedAudio(File.ReadAllBytes(fixture),StateJson.Serialize(app.State));
            float until=Time.realtimeSinceStartup+90;
            while(coach.State!=CoachState.Speaking&&coach.State!=CoachState.Error&&coach.State!=CoachState.Offline&&Time.realtimeSinceStartup<until) yield return null;
            report.transcript=coach.LastTranscript;
            CheckThat("native_asr_recognises_fixture",coach.LastAsrCode==200&&coach.LastTranscript.Contains("刹车"),coach.LastTranscript);
            CheckThat("direct_model_response",coach.LastModelCode==200);
            CheckThat("tts_download_decode_and_play",coach.State==CoachState.Speaking&&coach.LastTtsCode==200&&coach.LastAudioCode==200&&coach.LastSpeechSeconds>.1f,"audioSeconds="+coach.LastSpeechSeconds.ToString("0.00"));
            coach.Cancel();CheckThat("speech_interrupt_stops_audio",!coach.GetComponent<AudioSource>().isPlaying&&coach.State==CoachState.Cancelled);
            foreach(string command in new[]{"帮我打开滑雪装备","帮我开一场竞技模式"}) {
                coach.Ask(command,StateJson.Serialize(app.State));until=Time.realtimeSinceStartup+60;
                while(coach.State!=CoachState.Speaking&&coach.State!=CoachState.Error&&coach.State!=CoachState.Offline&&Time.realtimeSinceStartup<until) yield return null;
                bool equipment=command.Contains("装备");
                CheckThat(equipment?"direct_command_opens_real_equipment_ui":"direct_competition_waits_for_calibration",coach.LastModelCode==200&&(equipment?app.State.screen==AppScreen.Equipment:app.State.mode==SkiMode.Competition&&app.State.screen==AppScreen.Calibration));
                coach.Cancel();
            }
            coach.Ask("帮我开一场运动模式",StateJson.Serialize(app.State));ui.RequestCommand("navigate","{\"screen\":\"settings\"}");yield return new WaitForSecondsRealtime(3);
            CheckThat("manual_navigation_cancels_old_direct_action",app.State.screen==AppScreen.Settings);
            coach.Cancel();ui.RequestCommand("recalibrate");Finish();
        }
        private void Finish(){report.completed=true;report.passed=report.checks.TrueForAll(c=>c.passed);Save();Debug.Log("[Direct AI acceptance] Complete: "+report.passed);if(desktop)Application.Quit(report.passed?0:1);}
    }
}
#endif
