using System;
using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;

namespace SnowSense.Core
{
    public sealed partial class AppController
    {
        [Serializable] private sealed class PreferencePatch {public string field,type;public float number;public bool boolean;}
        private void OnFeedback(string cue)=>audioDirector?.PlayCue(cue);
        private void SetPreference(string json)
        {
            PreferencePatch patch;try{patch=JsonUtility.FromJson<PreferencePatch>(json);}catch(ArgumentException){return;}
            if(patch==null)return;
            bool changed=patch.type=="bool"?state.settings.SetBool(patch.field,patch.boolean):state.settings.SetNumber(patch.field,patch.number);
            if(!changed)return;ApplySettings();SaveSettings();if(!state.settings.voiceEnabled)coach?.Cancel();
        }
        private void SetHudPreset(string preset)
        {
            if(preset is not ("minimal" or "full"))return;
            foreach(var field in PreferenceValues.DisplayFields)state.settings.SetBool(field,preset=="full");
            if(preset=="minimal")foreach(var field in new[]{"hudMode","hudSpeed","hudTime","hudCoach","hudSubtitles"})state.settings.SetBool(field,true);
            SaveSettings();
        }
        private void ResetPreferences(string category)
        {
            var d=new AppSettings();string[] numbers=Array.Empty<string>(),booleans=Array.Empty<string>();
            switch(category) {
                case "display":booleans=PreferenceValues.DisplayFields;break;
                case "audio":numbers=new[]{"masterVolume","musicVolume","ambienceVolume","sfxVolume","coachVolume"};booleans=new[]{"musicEnabled","ambienceEnabled","sfxEnabled","duckMusic"};break;
                case "controls":numbers=new[]{"poleStrength","steerSensitivity","hapticIntensity"};state.settings.bodyControl=BodyControlSource.Joystick;state.settings.posture=Posture.Standing;break;
                case "comfort":numbers=new[]{"uiScale","edgeMargin"};state.settings.comfortLevel=1;break;
                case "following":booleans=PreferenceValues.FollowFields;break;
                case "coach":numbers=new[]{"coachVolume"};booleans=new[]{"voiceEnabled","hudSubtitles"};break;
                default:return;
            }
            foreach(var key in numbers)state.settings.SetNumber(key,d.NumberValue(key));foreach(var key in booleans)state.settings.SetBool(key,d.BoolValue(key));ApplySettings();SaveSettings();
        }
    }
}
