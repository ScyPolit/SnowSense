using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SnowSense.Coach
{
    [Serializable] public sealed class AppUiAction { public string name, mode, screen, equipmentId; }
    public enum CoachState { Idle, Connecting, Listening, Transcribing, Thinking, Speaking, Cancelled, Offline, Error }
    public interface ICoachClient
    {
        CoachState State { get; }
        event Action<CoachState, string> StateChanged;
        void Ask(string utterance, string contextJson);
        void Cancel();
    }
    public sealed partial class CoachClient : MonoBehaviour, ICoachClient
    {
        [SerializeField] private string bridgeUrl = "http://127.0.0.1:8787/coach";
        private Coroutine request;
        private UnityWebRequest activeWeb;
        private AudioSource speaker;
        private AudioClip recording;
        private string microphone, sessionId;
        public CoachState State { get; private set; } = CoachState.Offline;
        public float MicrophoneRms { get; private set; }
        public int WakeRequests { get; private set; }
        public string ActiveMicrophone => microphone ?? "";
        public long LastResponseCode { get; private set; }
        public string LastTranscript {get;private set;}="";
        public string LastAppAction {get;private set;}="";
        public string LastAppActionResult {get;private set;}="";
        public int ExecutedAppActions {get;private set;}
        public void SetPlaybackVolume(float volume){if(speaker)speaker.volume=Mathf.Clamp01(volume);}
        public event Action<CoachState, string> StateChanged;
        public event Action<string> MicrophoneStatusChanged;
        public Func<AppUiAction, string> ExecuteAppAction;
        [Serializable] private sealed class RequestBody { public string text, session_id, context; public bool app_actions; }
        [Serializable] private sealed class AudioBody { public string audio_base64, context, session_id; }
        [Serializable] private sealed class ResponseBody { public string state, reply, text; public ErrorBody error; public AppUiAction action; }
        [Serializable] private sealed class ErrorBody { public string code, message; }
        [Serializable] private sealed class ClientConfig { public string bridgeUrl; }
        private string BaseUrl => bridgeUrl.TrimEnd('/').EndsWith("/coach") ? bridgeUrl.TrimEnd('/').Substring(0, bridgeUrl.TrimEnd('/').Length - 6) : bridgeUrl.TrimEnd('/');
        private void Awake()
        {
            sessionId = Guid.NewGuid().ToString("N");
            InitializeDirectAi();
            speaker = gameObject.AddComponent<AudioSource>(); speaker.spatialBlend = 0; speaker.playOnAwake = false;
            try
            {
                var path = Path.Combine(Application.persistentDataPath, "client-config.json");
                if (File.Exists(path))
                {
                    var config = JsonUtility.FromJson<ClientConfig>(File.ReadAllText(path));
                    if (Uri.TryCreate(config?.bridgeUrl, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https")) bridgeUrl = config.bridgeUrl;
                }
            }
            catch (Exception) { }
        }
        private IEnumerator Start()
        {
            if(directSelected) {SetState(ConfigurationReady?CoachState.Idle:CoachState.Offline,ConfigurationReady?"":directMessage);yield break;}
            using var web = UnityWebRequest.Get(BaseUrl + "/health"); web.timeout = 5;
            yield return web.SendWebRequest();
            SetState(web.result == UnityWebRequest.Result.Success ? CoachState.Idle : CoachState.Offline, web.result == UnityWebRequest.Result.Success ? "" : "教练服务离线，本地滑行仍可使用");
        }
        public void Ask(string utterance, string contextJson)
        {
            Cancel(); if (isActiveAndEnabled && !string.IsNullOrWhiteSpace(utterance)) request = StartCoroutine(TextAndSpeech(utterance, contextJson));
        }
        public void BeginListening(string contextJson) { WakeRequests++; Cancel(); if (isActiveAndEnabled) request = StartCoroutine(RecordAndAsk(contextJson, false)); }
        public void TestMicrophone() { Cancel(); if (isActiveAndEnabled) request = StartCoroutine(RecordAndAsk("{}", true)); }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void UseAcceptanceEndpoint(string url) { Cancel(); StopAllCoroutines(); directSelected=false; bridgeUrl = url; }
#endif
        public void Cancel()
        {
            bool active = request != null || (speaker && speaker.isPlaying);
            if (activeWeb != null) { activeWeb.Abort(); activeWeb.Dispose(); activeWeb = null; }
            if (request != null) { StopCoroutine(request); request = null; }
            if (!string.IsNullOrEmpty(microphone) && Microphone.IsRecording(microphone)) Microphone.End(microphone);
            if (recording) { Destroy(recording); recording = null; }
            if (speaker) { speaker.Stop(); if (speaker.clip) { Destroy(speaker.clip); speaker.clip = null; } }
            if (active) { MicrophoneStatusChanged?.Invoke("ready"); SetState(CoachState.Cancelled, "已中断"); }
        }
        private void OnDisable() => Cancel();
        private IEnumerator RecordAndAsk(string contextJson, bool testOnly)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                MicrophoneStatusChanged?.Invoke("permission_required");
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                float permissionUntil = Time.realtimeSinceStartup + 15;
                while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone) && Time.realtimeSinceStartup < permissionUntil) yield return null;
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) { SetState(CoachState.Error, "请允许麦克风权限后重试"); request = null; yield break; }
            }
#endif
            var names = Microphone.devices;
            if (names.Length == 0) { MicrophoneStatusChanged?.Invoke("unavailable"); SetState(CoachState.Offline, "未检测到麦克风，请检查设备麦克风和录音权限"); request = null; yield break; }
            microphone = names[0];
            foreach (var name in names) if (name.IndexOf("pico", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("streaming", StringComparison.OrdinalIgnoreCase) >= 0) { microphone = name; break; }
            recording = Microphone.Start(microphone, false, 12, 16000);
            if (!recording) { MicrophoneStatusChanged?.Invoke("error"); SetState(CoachState.Error, "麦克风录音启动失败"); request = null; yield break; }
            MicrophoneStatusChanged?.Invoke("recording"); SetState(CoachState.Listening, testOnly ? "麦克风测试：请说一句中文" : "正在听，请说出你的问题…");
            float start = Time.realtimeSinceStartup, lastVoice = start, nextMeter = start; bool heard = false; var buffer = new float[1024];
            while (Time.realtimeSinceStartup - start < 8)
            {
                int position = Microphone.GetPosition(microphone);
                if (position > buffer.Length)
                {
                    recording.GetData(buffer, position - buffer.Length); float sum = 0;
                    foreach (float sample in buffer) sum += sample * sample;
                    MicrophoneRms = Mathf.Sqrt(sum / buffer.Length);
                    if (MicrophoneRms > .003f) { heard = true; lastVoice = Time.realtimeSinceStartup; }
                    if (Time.realtimeSinceStartup > nextMeter)
                    {
                        nextMeter = Time.realtimeSinceStartup + .25f;
                        SetState(CoachState.Listening, "正在听，请说话… · 麦克风音量 " + Mathf.RoundToInt(Mathf.Clamp01(MicrophoneRms * 25) * 100) + "%");
                    }
                }
                if (heard && Time.realtimeSinceStartup - lastVoice > .9f && Time.realtimeSinceStartup - start > 1) break;
                yield return new WaitForSecondsRealtime(.05f);
            }
            int frames = Microphone.GetPosition(microphone); Microphone.End(microphone); MicrophoneStatusChanged?.Invoke("ready");
            if (!heard || frames < 2400) { Destroy(recording); recording = null; SetState(CoachState.Error, "没有检测到清晰语音，请再试一次"); request = null; yield break; }
            var wav = Wav(recording, frames); Destroy(recording); recording = null;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (testOnly) File.WriteAllBytes(Path.Combine(Application.persistentDataPath,"last-mic-test.wav"),wav);
#endif
            yield return TranscribeAndAsk(wav,contextJson,testOnly);
        }
        private IEnumerator TranscribeAndAsk(byte[] wav,string context,bool testOnly)
        {
            SetState(CoachState.Transcribing,"正在识别你的问题…");string transcript=null;
            if(directSelected) yield return DirectTranscribe(wav,s=>transcript=s);
            else {
                activeWeb=JsonPost("/asr",new AudioBody{audio_base64=Convert.ToBase64String(wav),context=context??"{}",session_id=sessionId});
                yield return activeWeb.SendWebRequest();LastAsrCode=activeWeb.responseCode;
                if(!TryResponse(activeWeb,out var response)) {activeWeb.Dispose();activeWeb=null;request=null;yield break;}
                transcript=response.text;activeWeb.Dispose();activeWeb=null;
            }
            if(string.IsNullOrWhiteSpace(transcript)) {if(State!=CoachState.Error&&State!=CoachState.Offline)SetState(CoachState.Error,"语音识别结果为空");request=null;yield break;}
            LastTranscript=transcript;
            if(testOnly) {SetState(CoachState.Idle,"麦克风识别："+transcript);request=null;yield break;}
            yield return TextAndSpeech(transcript,context);
        }
        private IEnumerator TextAndSpeech(string utterance, string context)
        {
            // Explicit finite UI commands execute locally; prose from the model cannot replace the action.
            var exact=CoachActionPolicy.IsTextOnly(utterance)?null:CoachActionPolicy.Exact(utterance);
            if(exact!=null){
                string acknowledgement=ApplyAppAction(exact);SetState(CoachState.Thinking,acknowledgement);
                if(directSelected){if(DirectReady())yield return DirectSpeak(acknowledgement);}else yield return BridgeSpeak(acknowledgement);
                request=null;yield break;
            }
            if(directSelected) {yield return DirectTextAndSpeech(utterance,context);yield break;}
            SetState(CoachState.Thinking, "教练思考中…");
            activeWeb = JsonPost("/coach", new RequestBody { text = utterance, context = context ?? "{}", app_actions = true, session_id = sessionId });
            yield return activeWeb.SendWebRequest();
            if (!TryResponse(activeWeb, out var response)) { activeWeb.Dispose(); activeWeb = null; request = null; yield break; }
            activeWeb.Dispose(); activeWeb = null;
            string reply = response.reply;
            if (string.IsNullOrWhiteSpace(reply)) { SetState(CoachState.Error, "教练返回了空回答"); request = null; yield break; }
            if (response.action != null)
                reply = ApplyAppAction(response.action);
            SetState(CoachState.Thinking, reply);
            yield return BridgeSpeak(reply);request=null;
        }
        private string ApplyAppAction(AppUiAction action)
        {
            if(!CoachActionPolicy.Valid(action)||ExecuteAppAction==null)return "当前客户端不支持此操作，请使用界面按钮。";
            LastAppAction=action.name+"/"+(action.screen??action.mode??action.equipmentId??"");
            LastAppActionResult=ExecuteAppAction(action);ExecutedAppActions++;return LastAppActionResult;
        }
        private IEnumerator BridgeSpeak(string reply)
        {
            activeWeb = UnityWebRequestMultimedia.GetAudioClip(BaseUrl + "/tts", AudioType.WAV);
            activeWeb.method = UnityWebRequest.kHttpVerbPOST;
            activeWeb.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new RequestBody { text = reply.Length > 600 ? reply.Substring(0, 600) : reply })));
            activeWeb.SetRequestHeader("Content-Type", "application/json"); activeWeb.timeout = 40;
            yield return activeWeb.SendWebRequest();
            if (activeWeb.result != UnityWebRequest.Result.Success) { SetState(CoachState.Error, reply + "\n（语音播放暂不可用）"); activeWeb.Dispose(); activeWeb = null; request = null; yield break; }
            var clip = DownloadHandlerAudioClip.GetContent(activeWeb); activeWeb.Dispose(); activeWeb = null;
            if (!clip) { SetState(CoachState.Error, reply + "\n（未获取到语音音频）"); request = null; yield break; }
            if (speaker.clip) Destroy(speaker.clip); speaker.clip = clip; speaker.Play(); SetState(CoachState.Speaking, reply);
            while (speaker.isPlaying) yield return null;
            SetState(CoachState.Idle, reply); request = null;
        }
        private UnityWebRequest JsonPost(string path, object body)
        {
            var web = new UnityWebRequest(BaseUrl + path, UnityWebRequest.kHttpVerbPOST) { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body))), downloadHandler = new DownloadHandlerBuffer(), timeout = 40 };
            web.SetRequestHeader("Content-Type", "application/json"); return web;
        }
        private bool TryResponse(UnityWebRequest web, out ResponseBody body)
        {
            LastResponseCode = web.responseCode;
            body = null;
            try { body = JsonUtility.FromJson<ResponseBody>(web.downloadHandler.text); } catch (ArgumentException) { }
            if (web.result != UnityWebRequest.Result.Success || body?.state != "online")
            {
                SetState(web.responseCode <= 0 ? CoachState.Offline : CoachState.Error, body?.error?.message ?? "教练连接失败，请确认电脑桥接服务与 USB 连接"); return false;
            }
            return true;
        }
        private static byte[] Wav(AudioClip clip, int frames)
        {
            var samples = new float[frames * clip.channels]; clip.GetData(samples, 0);
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory);
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + frames * 2); writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(clip.frequency); writer.Write(clip.frequency * 2); writer.Write((short)2); writer.Write((short)16); writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(frames * 2);
            for (int i = 0; i < frames; i++) { float value = 0; for (int c = 0; c < clip.channels; c++) value += samples[i * clip.channels + c]; writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(value / clip.channels, -1, 1) * 32767)); }
            writer.Flush(); return memory.ToArray();
        }
        private void SetState(CoachState state, string subtitle) { State = state; StateChanged?.Invoke(state, subtitle); }
    }
}
