using System;
using UnityEngine;

namespace SnowSense.Presentation
{
    /// <summary>Shared persisted values for the game and presentation contract. No device or provider credentials.</summary>
    [Serializable]
    public class PreferenceValues
    {
        public int comfortLevel=1;
        public float steerSensitivity=.5f,hapticIntensity=.7f,masterVolume=.8f,poleStrength=1;
        public bool voiceEnabled=true;
        public string equipmentId="all_mountain";
        public bool hudMode=true,hudSpeed=true,hudTime=true,hudGates=true,hudNext=false,hudKeys=true;
        public bool hudCoach=true,hudSubtitles=true,hudTutorial=true,hudBody=true,hudPoleContact=true,hudPoleForce=false;
        public bool musicEnabled=true,ambienceEnabled=true,sfxEnabled=true,duckMusic=true;
        public float musicVolume=.35f,ambienceVolume=.45f,sfxVolume=.65f,coachVolume=.85f;
        public float uiScale=100,edgeMargin=4;
        public bool followMainMenu,followModeSelect,followTrackSelect,followEquipment,followSettings;
        public bool followSkiing,followPaused,followResults,followCalibration,followDeviceTest;
        public static readonly string[] FollowFields={"followMainMenu","followModeSelect","followTrackSelect","followEquipment","followSettings","followSkiing","followPaused","followResults","followCalibration","followDeviceTest"};
        public bool FollowsHead(string screen)=>BoolValue(screen switch {"main_menu"=>"followMainMenu","mode_select"=>"followModeSelect","track_select"=>"followTrackSelect","equipment"=>"followEquipment","settings"=>"followSettings","skiing"=>"followSkiing","paused"=>"followPaused","results"=>"followResults","calibration"=>"followCalibration","device_test"=>"followDeviceTest",_=>""});
        public static readonly string[] DisplayFields={"hudMode","hudSpeed","hudTime","hudGates","hudNext","hudKeys","hudCoach","hudSubtitles","hudTutorial","hudBody","hudPoleContact","hudPoleForce"};
        public bool BoolValue(string field)=>field switch {
            "followMainMenu"=>followMainMenu,"followModeSelect"=>followModeSelect,"followTrackSelect"=>followTrackSelect,"followEquipment"=>followEquipment,"followSettings"=>followSettings,
            "followSkiing"=>followSkiing,"followPaused"=>followPaused,"followResults"=>followResults,"followCalibration"=>followCalibration,"followDeviceTest"=>followDeviceTest,
            "hudMode"=>hudMode,"hudSpeed"=>hudSpeed,"hudTime"=>hudTime,"hudGates"=>hudGates,"hudNext"=>hudNext,"hudKeys"=>hudKeys,
            "hudCoach"=>hudCoach,"hudSubtitles"=>hudSubtitles,"hudTutorial"=>hudTutorial,"hudBody"=>hudBody,"hudPoleContact"=>hudPoleContact,"hudPoleForce"=>hudPoleForce,
            "musicEnabled"=>musicEnabled,"ambienceEnabled"=>ambienceEnabled,"sfxEnabled"=>sfxEnabled,"duckMusic"=>duckMusic,"voiceEnabled"=>voiceEnabled,_=>false};
        public bool SetBool(string field,bool value)
        {
            switch(field) {
                case "followMainMenu":followMainMenu=value;break;case "followModeSelect":followModeSelect=value;break;case "followTrackSelect":followTrackSelect=value;break;case "followEquipment":followEquipment=value;break;case "followSettings":followSettings=value;break;
                case "followSkiing":followSkiing=value;break;case "followPaused":followPaused=value;break;case "followResults":followResults=value;break;case "followCalibration":followCalibration=value;break;case "followDeviceTest":followDeviceTest=value;break;
                case "hudMode":hudMode=value;break;case "hudSpeed":hudSpeed=value;break;case "hudTime":hudTime=value;break;case "hudGates":hudGates=value;break;case "hudNext":hudNext=value;break;case "hudKeys":hudKeys=value;break;
                case "hudCoach":hudCoach=value;break;case "hudSubtitles":hudSubtitles=value;break;case "hudTutorial":hudTutorial=value;break;case "hudBody":hudBody=value;break;case "hudPoleContact":hudPoleContact=value;break;case "hudPoleForce":hudPoleForce=value;break;
                case "musicEnabled":musicEnabled=value;break;case "ambienceEnabled":ambienceEnabled=value;break;case "sfxEnabled":sfxEnabled=value;break;case "duckMusic":duckMusic=value;break;case "voiceEnabled":voiceEnabled=value;break;default:return false;
            }return true;
        }
        public float NumberValue(string field)=>field switch {
            "masterVolume"=>masterVolume,"musicVolume"=>musicVolume,"ambienceVolume"=>ambienceVolume,"sfxVolume"=>sfxVolume,"coachVolume"=>coachVolume,
            "poleStrength"=>poleStrength,"steerSensitivity"=>steerSensitivity,"hapticIntensity"=>hapticIntensity,"uiScale"=>uiScale,"edgeMargin"=>edgeMargin,_=>0};
        public bool SetNumber(string field,float value)
        {
            if(!float.IsFinite(value))return false;
            switch(field) {
                case "masterVolume":masterVolume=Mathf.Clamp01(value);break;case "musicVolume":musicVolume=Mathf.Clamp01(value);break;
                case "ambienceVolume":ambienceVolume=Mathf.Clamp01(value);break;case "sfxVolume":sfxVolume=Mathf.Clamp01(value);break;case "coachVolume":coachVolume=Mathf.Clamp01(value);break;
                case "steerSensitivity":steerSensitivity=Mathf.Clamp01(value);break;case "hapticIntensity":hapticIntensity=Mathf.Clamp01(value);break;
                case "poleStrength":poleStrength=Mathf.Clamp(value,.5f,2);break;case "uiScale":uiScale=Mathf.Clamp(value,80,120);break;case "edgeMargin":edgeMargin=Mathf.Clamp(value,4,10);break;default:return false;
            }return true;
        }
        private static float Safe(float value,float fallback,float min,float max)=>float.IsFinite(value)?Mathf.Clamp(value,min,max):fallback;
        public void ClampValues()
        {
            comfortLevel=Mathf.Clamp(comfortLevel,0,2);
            steerSensitivity=Safe(steerSensitivity,.5f,0,1);hapticIntensity=Safe(hapticIntensity,.7f,0,1);masterVolume=Safe(masterVolume,.8f,0,1);poleStrength=Safe(poleStrength,1,.5f,2);
            musicVolume=Safe(musicVolume,.35f,0,1);ambienceVolume=Safe(ambienceVolume,.45f,0,1);sfxVolume=Safe(sfxVolume,.65f,0,1);coachVolume=Safe(coachVolume,.85f,0,1);
            uiScale=Safe(uiScale,100,80,120);edgeMargin=Safe(edgeMargin,4,4,10);
        }
    }
}
