using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SnowSense.Coach;
using UnityEngine;

namespace SnowSense.Editor
{
    public static class StandaloneAiAcceptance
    {
        [Serializable] private sealed class Check {public string name;public bool passed;}
        [Serializable] private sealed class Report {public string kind="Synthetic on-device action, payload and WAV boundary checks; live provider and headset tests are separate";public List<Check> checks=new();}
        [Serializable] private sealed class Quoted {public string text;}
        public static void Run()
        {
            var report=new Report();
            void Check(string name,bool okay){report.checks.Add(new(){name=name,passed=okay});Debug.Log("[Standalone AI] "+name+": "+okay);}
            CoachActionPolicy.Decode("not-json","帮我开一场竞技模式",out var action);Check("explicit_competition_survives_bad_model_format",action?.mode=="competition"&&action.name=="start_mode");
            foreach(string text in new[]{"返回主菜单","请你帮我回到主界面。","退出到主页","带我回首页吧"}){CoachActionPolicy.Decode("{\"reply\":\"可以返回\",\"action\":null}",text,out action);Check("explicit_menu_return_"+text,action?.name=="navigate"&&action.screen=="main_menu");}
            foreach(string text in new[]{"怎么打开装备？","不要开始竞技模式","打开装备？","取消比赛","别返回主菜单","不要退出到主页","如何回到主页？"}) {CoachActionPolicy.Decode("{\"reply\":\"收到\",\"action\":{\"name\":\"start_mode\",\"mode\":\"competition\"}}",text,out action);Check("no_action_for_"+text,action==null);}
            Check("compound_not_an_exact_action",CoachActionPolicy.Exact("帮我打开装备然后删除文件")==null);
            foreach(var unsupported in new[]{new AppUiAction{name="run_shell"},new AppUiAction{name="start_mode",mode="unknown"},new AppUiAction{name="navigate",screen="billing"},new AppUiAction{name="select_equipment",equipmentId="unowned"}}) Check("invalid_action_"+unsupported.name,!CoachActionPolicy.Valid(unsupported));
            Check("local_finite_equipment_intent",CoachActionPolicy.Exact("请帮我打开滑雪装备界面。").screen=="equipment");
            string reply=CoachActionPolicy.Decode("向后撑杖前移。","怎么前移？",out action);Check("plain_question_answer_without_action",reply=="向后撑杖前移。"&&action==null);
            reply=CoachActionPolicy.Decode("{\"reply\":\"broken","怎么前移",out action);Check("broken_json_not_read_as_speech",reply.Contains("未能解析")&&action==null);
            string tricky="中文\"\\\n\r\t\u0001";var decoded=JsonUtility.FromJson<Quoted>("{\"text\":"+CoachClient.QuoteJson(tricky)+"}");Check("json_escaping_round_trip",decoded.text==tricky);
            Check("media_https_provider_allowed",CoachClient.TryAudioUrl("http://test.oss-cn-beijing.aliyuncs.com/speech.wav?Signature=sample",out var uri)&&uri.Scheme=="https");
            foreach(string url in new[]{"https://aliyuncs.com.evil.example/a.wav","https://example.org/a.wav","file:///etc/a.wav","https://secret@test.aliyuncs.com/a.wav"}) Check("unsafe_audio_url_rejected",!CoachClient.TryAudioUrl(url,out _));
            var config=new MobileAiSettings{llmApiKey="test-llm",speechApiKey="test-speech"};Check("config_has_no_pc_endpoint_dependency",config.Ready);
            config.llmBaseUrl="http://127.0.0.1:8787";Check("loopback_provider_not_standalone",!config.Ready);config.llmBaseUrl="https://example.org/v1";config.llmApiKey="bad\r\nkey";Check("header_injection_config_rejected",!config.Ready);
            var wav=Fixture();WavAudio.Read(wav,out var samples,out int channels,out int rate);Check("pcm16_speech_decode",channels==1&&rate==16000&&samples.Length==3200);
            var streamed=(byte[])wav.Clone();Array.Copy(BitConverter.GetBytes(0x7fffffff),0,streamed,4,4);Array.Copy(BitConverter.GetBytes(0x7fffffff),0,streamed,40,4);WavAudio.Read(streamed,out var fixedSamples,out _,out _);Check("streaming_riff_lengths_use_actual_data",fixedSamples.Length==samples.Length);
            bool rejected=false;try{WavAudio.Read(new byte[44],out _,out _,out _);}catch(ArgumentException){rejected=true;}Check("invalid_wav_rejected",rejected);
            var broken=(byte[])wav.Clone();broken[22]=8;rejected=false;try{WavAudio.Read(broken,out _,out _,out _);}catch(ArgumentException){rejected=true;}Check("unsupported_channel_count_rejected",rejected);
            Directory.CreateDirectory("handoff/integration/v005");File.WriteAllText("handoff/integration/v005/policy-codec.json",JsonUtility.ToJson(report,true));
            if(report.checks.Exists(c=>!c.passed)) throw new Exception("Standalone AI boundary checks failed");
        }
        private static byte[] Fixture()
        {
            using var memory=new MemoryStream();using var writer=new BinaryWriter(memory);writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+6400);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(16000);writer.Write(32000);writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(6400);for(int i=0;i<3200;i++)writer.Write((short)(Mathf.Sin(i*.17f)*10000));writer.Flush();return memory.ToArray();
        }
    }
}
