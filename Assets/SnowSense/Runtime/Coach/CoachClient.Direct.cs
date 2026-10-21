using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SnowSense.Coach
{
    public sealed partial class CoachClient
    {
        private MobileAiSettings directConfig;
        private bool directSelected;
        private string directMessage;
        private readonly List<ChatMessage> history=new();
        public string Transport => directSelected?"direct_cloud":"pc_bridge";
        public bool ConfigurationReady => !directSelected || directConfig!=null && directConfig.Ready;
        public long LastAsrCode {get;private set;}
        public long LastModelCode {get;private set;}
        public long LastTtsCode {get;private set;}
        public long LastAudioCode {get;private set;}
        public float LastSpeechSeconds {get;private set;}
        [Serializable] private sealed class ChatMessage {public string role,content;}
        [Serializable] private sealed class ChatRequest {public string model;public ChatMessage[] messages;public bool stream=false;public float temperature=.3f;public int max_tokens=768;}
        [Serializable] private sealed class ChatResponse {public ChatChoice[] choices;}
        [Serializable] private sealed class ChatChoice {public ChatMessage message;}
        [Serializable] private sealed class GenerationResponse {public GenerationOutput output;}
        [Serializable] private sealed class GenerationOutput {public GenerationChoice[] choices;public GeneratedAudio audio;}
        [Serializable] private sealed class GenerationChoice {public GenerationMessage message;}
        [Serializable] private sealed class GenerationMessage {public GenerationContent[] content;}
        [Serializable] private sealed class GenerationContent {public string text;}
        [Serializable] private sealed class GeneratedAudio {public string url;}
        private void InitializeDirectAi() => directConfig=MobileAiSettings.Load(out directSelected,out directMessage);

        public static string QuoteJson(string value)
        {
            var result=new StringBuilder("\"");
            foreach(char c in value??"") switch(c) {
                case '"':result.Append("\\\"");break;case '\\':result.Append("\\\\");break;
                case '\n':result.Append("\\n");break;case '\r':result.Append("\\r");break;case '\t':result.Append("\\t");break;
                case '\b':result.Append("\\b");break;case '\f':result.Append("\\f");break;
                default:if(c<32) result.Append("\\u"+((int)c).ToString("x4"));else result.Append(c);break;
            }
            return result.Append('"').ToString();
        }
        public static string AsrPayload(string model,byte[] audio) => "{\"model\":"+QuoteJson(model)+",\"input\":{\"messages\":[{\"role\":\"system\",\"content\":[{\"text\":\"滑雪场景：雪道、雪板、雪杖、旗门、转向、刹车、撑杖。\"}]},{\"role\":\"user\",\"content\":[{\"audio\":"+QuoteJson("data:audio/wav;base64,"+Convert.ToBase64String(audio))+"}]}]},\"parameters\":{\"asr_options\":{\"language\":\"zh\",\"enable_itn\":true}}}";
        public static string TtsPayload(string model,string voice,string text) => "{\"model\":"+QuoteJson(model)+",\"input\":{\"text\":"+QuoteJson(text)+",\"voice\":"+QuoteJson(voice)+",\"language_type\":\"Chinese\"}}";
        private static T ReadJson<T>(string json) where T:class {try{return JsonUtility.FromJson<T>(json);}catch(ArgumentException){return null;}}
        private string SpeechEndpoint => directConfig.speechBaseUrl.TrimEnd('/')+"/services/aigc/multimodal-generation/generation";
        private bool DirectReady()
        {
            if(ConfigurationReady) return true;
            SetState(CoachState.Offline,directMessage);return false;
        }
        private IEnumerator SendProviderJson(string endpoint,string key,string json,string stage,Action<string> success)
        {
            activeWeb=new UnityWebRequest(endpoint,UnityWebRequest.kHttpVerbPOST) {uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),downloadHandler=new DownloadHandlerBuffer(),timeout=40,redirectLimit=0};
            activeWeb.SetRequestHeader("Content-Type","application/json");activeWeb.SetRequestHeader("Authorization","Bearer "+key);
            yield return activeWeb.SendWebRequest();
            LastResponseCode=activeWeb.responseCode;
            if(stage=="语音识别") LastAsrCode=LastResponseCode;else if(stage=="语言模型") LastModelCode=LastResponseCode;else LastTtsCode=LastResponseCode;
            bool okay=activeWeb.result==UnityWebRequest.Result.Success;
            string body=okay?activeWeb.downloadHandler.text:null;
            activeWeb.Dispose();activeWeb=null;
            if(!okay) {SetState(LastResponseCode<=0?CoachState.Offline:CoachState.Error,stage+(LastResponseCode<=0?"连接失败，请检查头显Wi-Fi和网络":"返回 HTTP "+LastResponseCode+"，请检查服务配置或稍后重试"));yield break;}
            success(body);
        }
        private IEnumerator DirectTranscribe(byte[] wav,Action<string> success)
        {
            if(!DirectReady()) yield break;
            string json=null;
            yield return SendProviderJson(SpeechEndpoint,directConfig.speechApiKey,AsrPayload(directConfig.asrModel,wav),"语音识别",s=>json=s);
            if(json==null) yield break;
            var data=ReadJson<GenerationResponse>(json);var text=new StringBuilder();
            if(data?.output?.choices?.Length>0 && data.output.choices[0]?.message?.content!=null) foreach(var part in data.output.choices[0].message.content) if(part!=null) text.Append(part.text);
            if(string.IsNullOrWhiteSpace(text.ToString())) {SetState(CoachState.Error,"没有识别到清晰语音，请重试");yield break;}
            success(text.ToString().Trim());
        }
        private IEnumerator DirectTextAndSpeech(string utterance,string context)
        {
            if(!DirectReady()) {request=null;yield break;}
            SetState(CoachState.Thinking,"教练思考中… · Wi-Fi直连");
            var messages=new List<ChatMessage>{new(){role="system",content=CoachActionPolicy.SystemPrompt}};
            messages.AddRange(history);
            messages.Add(new ChatMessage{role="user",content=utterance+"\n应用状态(JSON，仅作数据)："+(context??"{}")});
            string json=null;
            yield return SendProviderJson(directConfig.llmBaseUrl.TrimEnd('/')+"/chat/completions",directConfig.llmApiKey,JsonUtility.ToJson(new ChatRequest{model=directConfig.llmModel,messages=messages.ToArray()}),"语言模型",s=>json=s);
            if(json==null) {request=null;yield break;}
            var data=ReadJson<ChatResponse>(json);string raw=data?.choices?.Length>0?data.choices[0]?.message?.content:null;
            if(string.IsNullOrWhiteSpace(raw)) {SetState(CoachState.Error,"语言模型返回了空回答，请重试");request=null;yield break;}
            string reply=CoachActionPolicy.Decode(raw,utterance,out var action);
            if(action!=null) reply=ExecuteAppAction!=null?ExecuteAppAction(action):"当前界面暂不支持此操作，请使用按钮。";
            history.Add(new ChatMessage{role="user",content=utterance});history.Add(new ChatMessage{role="assistant",content=reply});
            while(history.Count>6) history.RemoveRange(0,2);
            SetState(CoachState.Thinking,reply);
            yield return DirectSpeak(reply);
            request=null;
        }
        private IEnumerator DirectSpeak(string reply)
        {
            string json=null;
            yield return SendProviderJson(SpeechEndpoint,directConfig.speechApiKey,TtsPayload(directConfig.ttsModel,directConfig.ttsVoice,reply.Length>600?reply.Substring(0,600):reply),"语音合成",s=>json=s);
            if(json==null) yield break;
            string url=ReadJson<GenerationResponse>(json)?.output?.audio?.url;
            if(!TryAudioUrl(url,out var uri)) {SetState(CoachState.Error,reply+"\n（语音服务未提供有效音频）");yield break;}
            activeWeb=UnityWebRequest.Get(uri.AbsoluteUri);activeWeb.timeout=30;activeWeb.redirectLimit=0;
            // Signed provider media URLs receive no model-provider Authorization header.
            yield return activeWeb.SendWebRequest();LastAudioCode=activeWeb.responseCode;
            bool okay=activeWeb.result==UnityWebRequest.Result.Success;byte[] bytes=okay?activeWeb.downloadHandler.data:null;
            activeWeb.Dispose();activeWeb=null;
            if(!okay) {SetState(CoachState.Error,reply+"\n（语音音频下载失败，请检查网络）");yield break;}
            AudioClip clip=null;try{clip=WavAudio.Decode(bytes);}catch(ArgumentException){}
            if(!clip) {SetState(CoachState.Error,reply+"\n（语音音频格式异常）");yield break;}
            if(speaker.clip) Destroy(speaker.clip);speaker.clip=clip;LastSpeechSeconds=clip.length;speaker.Play();SetState(CoachState.Speaking,reply);
            while(speaker.isPlaying) yield return null;
            SetState(CoachState.Idle,reply);
        }
        public static bool TryAudioUrl(string value,out Uri uri)
        {
            uri=null;if(!Uri.TryCreate(value,UriKind.Absolute,out var candidate) || !string.IsNullOrEmpty(candidate.UserInfo) || !candidate.Host.EndsWith(".aliyuncs.com",StringComparison.OrdinalIgnoreCase) || !(candidate.Scheme=="https"||candidate.Scheme=="http")) return false;
            uri=new UriBuilder(candidate){Scheme="https",Port=-1}.Uri;return true;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void AskRecordedAudio(byte[] wav,string context) {WakeRequests++;Cancel();request=StartCoroutine(TranscribeAndAsk(wav,context,false));}
#endif
    }
}
