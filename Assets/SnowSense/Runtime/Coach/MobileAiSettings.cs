using System;
using System.IO;
using UnityEngine;

namespace SnowSense.Coach
{
    [Serializable]
    public sealed class MobileAiSettings
    {
        public string mode="direct";
        public string llmBaseUrl="http://ddns.trdyun.xyz:10003/v1", llmModel="qwen3.8-flash", llmApiKey;
        public string speechBaseUrl="https://dashscope.aliyuncs.com/api/v1", speechApiKey;
        public string asrModel="qwen3-asr-flash", ttsModel="qwen3-tts-flash", ttsVoice="Cherry";
        public bool Ready => ValidEndpoint(llmBaseUrl) && ValidEndpoint(speechBaseUrl) && ValidKey(llmApiKey) && ValidKey(speechApiKey)
            && !string.IsNullOrWhiteSpace(llmModel) && !string.IsNullOrWhiteSpace(asrModel) && !string.IsNullOrWhiteSpace(ttsModel);
        private static bool ValidEndpoint(string value) => Uri.TryCreate(value,UriKind.Absolute,out var uri) && (uri.Scheme=="http"||uri.Scheme=="https") && !uri.IsLoopback && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);
        private static bool ValidKey(string value)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=4096&&value.IndexOfAny(new[]{'\r','\n'})<0;

        public static MobileAiSettings Load(out bool direct, out string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            direct=true;
#else
            direct=false;
#endif
            message="AI直连尚未配置，请导入本机服务配置";
            try {
#if UNITY_ANDROID && !UNITY_EDITOR
                using var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var directory=activity.Call<AndroidJavaObject>("getFilesDir");
                string pending=Path.Combine(directory.Call<string>("getAbsolutePath"),"mobile-ai-import.json");
                using var store=new AndroidJavaClass("com.snowsense.ai.AiCredentialStore");
                string json;
                if(File.Exists(pending)) {
                    json=File.ReadAllText(pending);
                    var imported=JsonUtility.FromJson<MobileAiSettings>(json);
                    if(imported==null || !imported.Ready) {message="AI配置不完整，请重新导入";return null;}
                    store.CallStatic("save",activity,json);
                    File.Delete(pending);
                } else json=store.CallStatic<string>("load",activity);
#else
                string path=Path.Combine(Application.persistentDataPath,"mobile-ai-config.json");
                if(!File.Exists(path)) return null;
                string json=File.ReadAllText(path);direct=true;
#endif
                if(string.IsNullOrWhiteSpace(json)) return null;
                var config=JsonUtility.FromJson<MobileAiSettings>(json);
                if(config!=null && config.Ready) {message="AI直连已配置 · 通过Wi-Fi访问在线服务";return config;}
                message="AI配置不完整，请重新导入";
            } catch(Exception) {message="AI私有配置读取失败，请重新导入";}
            return null;
        }
    }
}
