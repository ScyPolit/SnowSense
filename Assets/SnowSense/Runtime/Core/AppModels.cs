using System;
using UnityEngine;
using SnowSense.Input;

namespace SnowSense.Core
{
    public enum AppScreen { MainMenu, ModeSelect, TrackSelect, Settings, Calibration, Skiing, Paused, Results, DeviceTest, Equipment }
    public enum SkiMode { Sport, Tutorial, Competition }
    public enum Posture { Standing, Seated }

    [Serializable]
    public sealed class AppSettings
    {
        public int comfortLevel = 1;
        [Range(0f, 1f)] public float steerSensitivity = 0.5f;
        [Range(0f, 1f)] public float hapticIntensity = 0.7f;
        [Range(0f, 1f)] public float masterVolume = 0.8f;
        [Range(.5f, 2f)] public float poleStrength = 1f;
        public bool voiceEnabled = true;
        public Posture posture = Posture.Standing;
        public BodyControlSource bodyControl = BodyControlSource.Joystick;
        public string equipmentId = "all_mountain";

        public void Clamp()
        {
            comfortLevel = Mathf.Clamp(comfortLevel, 0, 2);
            steerSensitivity = Mathf.Clamp01(steerSensitivity);
            hapticIntensity = Mathf.Clamp01(hapticIntensity);
            masterVolume = Mathf.Clamp01(masterVolume);
            poleStrength = float.IsFinite(poleStrength) ? Mathf.Clamp(poleStrength, .5f, 2) : 1;
        }
    }

    [Serializable]
    public sealed class SessionResult
    {
        public bool completed;
        public float elapsedSeconds;
        public float penaltySeconds;
        public int gatesPassed;
        public int gatesTotal;
        public bool isPractice;
        public int rank;
        public string coachSummary = string.Empty;
        public float FinalSeconds => elapsedSeconds + penaltySeconds;
    }

    [Serializable]
    public sealed class AppState
    {
        public int nextGateOrder = 1;
        public AppScreen screen = AppScreen.MainMenu;
        public SkiMode mode = SkiMode.Sport;
        public string trackId = "alpine_01";
        public float speedKmh;
        public float elapsedSeconds;
        public int gatesPassed;
        public int gatesTotal;
        public string coachState = "idle";
        public string subtitle = string.Empty;
        public string hint = string.Empty;
        public string microphoneStatus = "unknown";
        public bool isPreview;
        public AppSettings settings = new AppSettings();
        public SessionResult result;
        public bool calibrationReady, directionReady, heightReady, leftPoleContact, rightPoleContact;
        public float leftPoleLength, rightPoleLength, measuredEyeHeight, bodyRoll, bodyPitch;
        public float polePower,poleBrake;
        public float poleLateral, poleLongitudinal;
        public string calibrationMessage = "每次启动需要校准方向和实体雪杖高度";
    }

    internal static class ContractNames
    {
        public static string Screen(AppScreen value) => value switch
        {
            AppScreen.MainMenu => "main_menu", AppScreen.ModeSelect => "mode_select",
            AppScreen.TrackSelect => "track_select", AppScreen.Settings => "settings",
            AppScreen.Calibration => "calibration", AppScreen.Skiing => "skiing",
            AppScreen.Paused => "paused", AppScreen.Results => "results", AppScreen.DeviceTest => "device_test", AppScreen.Equipment => "equipment", _ => "main_menu"
        };

        public static string Mode(SkiMode value) => value switch
        {
            SkiMode.Tutorial => "tutorial", SkiMode.Competition => "competition", _ => "sport"
        };
    }
}
