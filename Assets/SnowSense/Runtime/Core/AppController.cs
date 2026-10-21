using System;
using System.IO;
using SnowSense.Coach;
using SnowSense.Gameplay;
using SnowSense.Haptics;
using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;

namespace SnowSense.Core
{
    public sealed partial class AppController : MonoBehaviour
    {
        [SerializeField] private PresentationRoot presentation;
        [SerializeField] private SkiMotor motor;
        [SerializeField] private SkiInputReader input;
        [SerializeField] private GateRace race;
        [SerializeField] private HapticPolicy haptics;
        [SerializeField] private CoachClient coach;
        [SerializeField] private Transform skiSpawn;
        private readonly AppState state = new AppState();
        private bool started;
        private XRDeviceBridge xr;
        private ComfortEffects comfort;
        private PoleSkiController poles;
        private EquipmentRig equipment;
        private SnowAudioDirector audioDirector;
        private AppScreen settingsReturn=AppScreen.MainMenu;
        private bool pendingStart, applyingCoachAction;
        private int tutorialStep;
        private float tutorialTurn, tutorialBrake;
        private float nextDeviceState, nextUiUpdate, trackingLostSince = -1;
        public AppState State => state;

        public void Configure(PresentationRoot presentationRoot, SkiMotor skiMotor, SkiInputReader inputReader, GateRace gateRace, HapticPolicy hapticPolicy, CoachClient coachClient, Transform spawn)
        {
            presentation = presentationRoot; motor = skiMotor; input = inputReader; race = gateRace; haptics = hapticPolicy; coach = coachClient; skiSpawn = spawn;
        }

        private void Awake()
        {
            if (presentation == null) presentation = FindFirstObjectByType<PresentationRoot>();
            if (motor == null) motor = FindFirstObjectByType<SkiMotor>();
            if (input == null) input = FindFirstObjectByType<SkiInputReader>();
            if (race == null) race = FindFirstObjectByType<GateRace>();
            if (haptics == null) haptics = FindFirstObjectByType<HapticPolicy>();
            if (coach == null) coach = FindFirstObjectByType<CoachClient>();
            xr = FindFirstObjectByType<XRDeviceBridge>();
            comfort = FindFirstObjectByType<ComfortEffects>();
            poles = FindFirstObjectByType<PoleSkiController>(); equipment = FindFirstObjectByType<EquipmentRig>();
            audioDirector=GetComponent<SnowAudioDirector>();
        }
        private void OnEnable()
        {
            if (presentation != null) presentation.CommandRequested += OnCommand;
            if (presentation != null) presentation.FeedbackRequested += OnFeedback;
            if (race != null) { race.ProgressChanged += OnProgress; race.RaceFinished += OnFinished; }
            if (coach != null) { coach.StateChanged += OnCoachState; coach.MicrophoneStatusChanged += OnMicrophoneState; coach.ExecuteAppAction = ExecuteCoachAction; }
        }
        private void Start()
        {
            try { var path = Path.Combine(Application.persistentDataPath, "settings.json"); if (File.Exists(path)) state.settings=AppSettings.Read(File.ReadAllText(path)); } catch (Exception ex) { Debug.LogWarning("Settings fallback: " + ex.GetType().Name); }
            state.coachState = "offline";
            state.microphoneStatus = Microphone.devices.Length > 0 ? "ready" : "unavailable";
            state.screen = AppScreen.Calibration;
            ApplySettings(); Publish();
        }
        private void OnDisable()
        {
            if (presentation != null) presentation.CommandRequested -= OnCommand;
            if (presentation != null) presentation.FeedbackRequested -= OnFeedback;
            if (race != null) { race.ProgressChanged -= OnProgress; race.RaceFinished -= OnFinished; }
            if (coach != null) { coach.StateChanged -= OnCoachState; coach.MicrophoneStatusChanged -= OnMicrophoneState; coach.ExecuteAppAction = null; }
        }
        private void OnApplicationPause(bool paused) { if (paused && state.screen == AppScreen.Skiing) Pause(); }
        private void OnApplicationFocus(bool focused) { if (!focused && state.screen == AppScreen.Skiing) Pause(); }
        private void Update()
        {
            UpdatePoseState();
            if (state.screen == AppScreen.Calibration && xr && xr.ConfirmPressed && !xr.ConfirmConsumed)
            {
                xr.ConsumeConfirm();
                if (!state.directionReady) OnCommand("calibrate_direction", "{}");
                else if (!state.heightReady) OnCommand("calibrate_height", "{}");
                else OnCommand("confirm_calibration", "{}");
            }
            if (input != null && input.CoachPressed && state.screen != AppScreen.DeviceTest) ToggleCoach();
            if (input != null && input.RecalibratePressed && state.screen == AppScreen.Paused) OnCommand("recalibrate", "{}");
            if (state.screen == AppScreen.DeviceTest && Time.unscaledTime >= nextDeviceState)
            {
                nextDeviceState = Time.unscaledTime + .2f;
                state.subtitle = DeviceSummary();
                Publish();
            }
            else if (state.screen == AppScreen.Calibration || state.screen == AppScreen.Settings) PublishThrottled();
            if (state.screen == AppScreen.Skiing && started)
            {
                state.elapsedSeconds = race != null ? race.ElapsedSeconds : state.elapsedSeconds + Time.deltaTime;
                state.speedKmh = motor != null ? motor.SpeedMetresPerSecond * 3.6f : 0f;
                if (input != null && input.PausePressed) Pause();
                if (xr != null && xr.HmdEverSeen && (!xr.HeadTracked || poles && (!xr.Left.tracked || !xr.Right.tracked)))
                {
                    if (trackingLostSince < 0) trackingLostSince = Time.unscaledTime;
                    if (Time.unscaledTime - trackingLostSince > .75f) { state.hint = "头显或手柄追踪丢失，滑行已暂停"; Pause(); }
                }
                else trackingLostSince = -1;
                if (state.mode == SkiMode.Tutorial) UpdateTutorial();
                PublishThrottled();
            }
        }

        private void OnCommand(string command, string payload)
        {
            if (!applyingCoachAction && command is "navigate" or "preview_mode" or "back_from_settings" or "select_mode" or "select_track" or "return_to_menu" or "recalibrate" or "select_equipment" or "start_session" or "restart_session" or "pause_session" or "resume_session" or "run_device_test") coach?.Cancel();
            switch (command)
            {
                case "navigate": Navigate(ReadString(payload, "screen")); break;
                case "select_mode": state.mode = ParseMode(ReadString(payload, "mode")); state.screen = AppScreen.TrackSelect; break;
                case "preview_mode":state.mode=ParseMode(ReadString(payload,"mode"));break;
                case "select_track": state.trackId = ReadString(payload, "trackId", "alpine_01"); pendingStart = true; state.screen = AppScreen.Calibration; break;
                case "start_session": pendingStart = true; BeginSession(); break;
                case "confirm_calibration": CompleteCalibration(); break;
                case "calibrate_direction": poles?.CaptureDirection(); UpdatePoseState(); break;
                case "calibrate_height": poles?.CaptureHeight(); UpdatePoseState(); break;
                case "pause_session": Pause(); break;
                case "resume_session": Resume(); break;
                case "restart_session": BeginSession(); break;
                case "return_to_menu": ReturnToMenu(); break;
                case "update_settings": UpdateSettings(payload); break;
                case "set_preference": SetPreference(payload); break;
                case "reset_preferences": ResetPreferences(ReadString(payload,"field")); break;
                case "hud_preset": SetHudPreset(ReadString(payload,"field")); break;
                case "preview_audio": audioDirector?.Preview(ReadString(payload,"field")); break;
                case "back_from_settings": state.screen=settingsReturn;break;
                case "recalibrate": Recalibrate(); break;
                case "select_equipment":
                    var id = ReadString(payload, "equipmentId");
                    if (equipment && equipment.Select(id)) { state.settings.equipmentId = id; SaveSettings(); }
                    break;
                case "toggle_coach": ToggleCoach(); break;
                case "test_microphone": coach?.TestMicrophone(); break;
                case "run_device_test": motor?.SetMovementEnabled(false); race?.Pause(); if (started) race?.MarkPractice(); Time.timeScale = 1; state.screen = AppScreen.DeviceTest; break;
                case "test_haptic_left": haptics?.TestHand(true); break;
                case "test_haptic_right": haptics?.TestHand(false); break;
            }
            Publish();
        }
        private void BeginSession(bool cancelCoach = true)
        {
            if (poles && !poles.Calibration.Ready && !(input && input.probeEnabled))
            {
                pendingStart = true; state.screen = AppScreen.Calibration;
                state.subtitle = "请先完成本次方向与高度校准"; Publish(); return;
            }
            pendingStart = false;
            motor?.SetMovementEnabled(false); if (cancelCoach && !applyingCoachAction) coach?.Cancel();
            if (comfort) comfort.Transition(ResetSession); else ResetSession();
        }
        private void ResetSession()
        {
            Time.timeScale = 1f; started = true; state.screen = AppScreen.Skiing; state.result = null; state.elapsedSeconds = 0f; state.speedKmh = 0f; state.subtitle = ""; trackingLostSince = -1;
            if (motor != null)
            {
                if (skiSpawn != null)
                {
                    CharacterController character = motor.GetComponent<CharacterController>();
                    if (character != null) character.enabled = false;
                    motor.transform.SetPositionAndRotation(skiSpawn.position, skiSpawn.rotation);
                    if (character != null) character.enabled = true;
                }
                if (poles && poles.Calibration.Ready) poles.ApplyRigCalibration(); else if (xr) xr.Calibrate(state.settings.posture);
                motor.SetMode(state.mode); motor.ResetMotion(); motor.SetMovementEnabled(true);
            }
            tutorialStep = 0; tutorialTurn = tutorialBrake = 0;
            race?.Begin(state.mode != SkiMode.Competition);
            Publish();
        }
        private void Pause() { if (state.screen != AppScreen.Skiing) return; state.screen = AppScreen.Paused; motor?.SetMovementEnabled(false); race?.MarkPractice(); race?.Pause(); Time.timeScale = 0f; Publish(); }
        private void Resume() { if (state.screen != AppScreen.Paused) return; Time.timeScale = 1f; race?.Resume(); state.screen = AppScreen.Skiing; motor?.SetMovementEnabled(true); Publish(); }
        private void ReturnToMenu() { if(!applyingCoachAction)coach?.Cancel(); Time.timeScale = 1f; started = false; race?.Cancel(); state.screen = AppScreen.MainMenu; state.subtitle = ""; motor?.SetMovementEnabled(false); }
        private void ToggleCoach()
        {
            if (coach == null) return;
            if(coach.State is CoachState.Listening or CoachState.Transcribing or CoachState.Thinking or CoachState.Speaking or CoachState.Connecting){coach.Cancel();return;}
            if (!state.settings.voiceEnabled)
            {
                coach.Cancel(); state.coachState = "offline"; state.subtitle = "AI 教练已在设置中关闭"; return;
            }
            haptics?.Submit(HapticCue.CoachListening, HapticHand.Right);
            audioDirector?.PlayCue("coach-alert");
            coach.BeginListening(StateJson.Serialize(state));
        }
        private void UpdateTutorial()
        {
            if (input == null) return;
            if (tutorialStep == 0 && input.PolePushPressed) tutorialStep = 1;
            if (tutorialStep == 1) { tutorialTurn += Mathf.Abs(input.Steer) * Time.deltaTime; if (tutorialTurn > .4f) tutorialStep = 2; }
            if (tutorialStep == 2) { if (input.Brake > .5f) tutorialBrake += Time.deltaTime; if (tutorialBrake > .7f) tutorialStep = 3; }
            state.hint = tutorialStep switch { 0 => "1 / 4 撑杖起步\n触雪后轻轻向后撑杖", 1 => "2 / 4 压刃转弯\n倾斜身体或交替撑杖", 2 => "3 / 4 植杖减速\n前方插杖，扳机急刹", _ => "4 / 4 旗门练习\n穿过双旗，漏门罚时" };
        }
        private string DeviceSummary()
        {
            if (!xr) return "XR 输入尚未初始化";
            return $"头显追踪：{(xr.HeadTracked ? "正常" : "未追踪")}\n" +
                $"左手柄：{(xr.Left.tracked ? "已追踪" : "未追踪")}  按键 {xr.Left.primaryPresses}/{xr.Left.secondaryPresses}\n" +
                $"右手柄：{(xr.Right.tracked ? "已追踪" : "未追踪")}  按键 {xr.Right.primaryPresses}/{xr.Right.secondaryPresses}\n" +
                $"左扳机 {xr.Left.trigger:0.00}  右扳机 {xr.Right.trigger:0.00}  摇杆 {xr.Left.stick.x:0.00}, {xr.Left.stick.y:0.00}\n" +
                $"振动能力：左 {(xr.Left.hapticSupported ? "支持" : "未报告")} / 右 {(xr.Right.hapticSupported ? "支持" : "未报告")}\n" +
                $"左振动：{(haptics ? haptics.LeftDispatch : "未初始化")}\n右振动：{(haptics ? haptics.RightDispatch : "未初始化")}";
        }
        private void OnProgress(int passed, int total) { state.gatesPassed = passed; state.gatesTotal = total; state.nextGateOrder = race ? race.NextGateOrder : passed + 1; Publish(); }
        private void OnFinished(SessionResult result) { started = false; state.result = result; result.rank = LocalRanking.Record(state.trackId, state.mode, result); result.coachSummary = $"本地记录：通过 {result.gatesPassed}/{result.gatesTotal} 个旗门，漏门罚时 {result.penaltySeconds:0} 秒。按右手 B 可向 AI 教练询问本次滑行。"; state.screen = AppScreen.Results; motor?.SetMovementEnabled(false); Publish(); }
        private void OnCoachState(CoachState value, string text) { state.coachState = value.ToString().ToLowerInvariant(); state.subtitle = text; Publish(); }
        private void OnMicrophoneState(string value) { state.microphoneStatus = value; Publish(); }
        private void Publish() {if(xr){state.headTracking=xr.HeadTracked?"追踪正常":"未追踪";state.leftTracking=xr.Left.tracked?"追踪正常":"未追踪";state.rightTracking=xr.Right.tracked?"追踪正常":"未追踪";}if (presentation != null) presentation.ApplyState(StateJson.Serialize(state)); }
        private void PublishThrottled() { if (Time.unscaledTime < nextUiUpdate) return; nextUiUpdate=Time.unscaledTime+.05f; Publish(); }
        private void ApplySettings() { state.settings.Clamp(); AudioListener.volume = state.settings.masterVolume; motor?.SetSteerSensitivity(poles ? .5f : state.settings.steerSensitivity); haptics?.SetIntensity(state.settings.hapticIntensity); if (poles) {poles.BodySource = state.settings.bodyControl;poles.BodySensitivity=state.settings.steerSensitivity;poles.Strength=state.settings.poleStrength;} if (equipment) equipment.Select(state.settings.equipmentId); }

        private void Navigate(string value)
        {
            if(value=="main_menu"){ReturnToMenu();return;}
            if(state.screen==AppScreen.Skiing)Pause();
            if(value=="settings"&&state.screen!=AppScreen.Settings)settingsReturn=started?AppScreen.Paused:AppScreen.MainMenu;
            state.screen = value switch { "mode_select" => AppScreen.ModeSelect, "track_select" => AppScreen.TrackSelect, "settings" => AppScreen.Settings, "equipment" => AppScreen.Equipment, "calibration" => AppScreen.Calibration, _ => AppScreen.MainMenu };
        }
        private static SkiMode ParseMode(string value) => value == "tutorial" ? SkiMode.Tutorial : value == "competition" ? SkiMode.Competition : SkiMode.Sport;
        [Serializable] private sealed class SettingsPatch { public int comfortLevel = -1; public float steerSensitivity = -1f; public float hapticIntensity = -1f; public float masterVolume = -1f; public float poleStrength=-1; public bool voiceEnabled; public string posture, bodyControl; }
        private void UpdateSettings(string json)
        {
            SettingsPatch patch = JsonUtility.FromJson<SettingsPatch>(string.IsNullOrWhiteSpace(json) ? "{}" : json) ?? new SettingsPatch();
            if (patch.comfortLevel >= 0) state.settings.comfortLevel = patch.comfortLevel; if (patch.steerSensitivity >= 0f) state.settings.steerSensitivity = patch.steerSensitivity;
            if (patch.hapticIntensity >= 0f) state.settings.hapticIntensity = patch.hapticIntensity; if (patch.masterVolume >= 0f) state.settings.masterVolume = patch.masterVolume;
            if(patch.poleStrength>=0) state.settings.poleStrength=patch.poleStrength;
            if (json.Contains("voiceEnabled")) state.settings.voiceEnabled = patch.voiceEnabled; if (!string.IsNullOrEmpty(patch.posture)) state.settings.posture = patch.posture == "seated" ? Posture.Seated : Posture.Standing;
            if (patch.bodyControl is "joystick" or "headset" or "none") state.settings.bodyControl = patch.bodyControl == "headset" ? BodyControlSource.Headset : patch.bodyControl == "none" ? BodyControlSource.None : BodyControlSource.Joystick;
            ApplySettings();
            SaveSettings();
        }
        private void SaveSettings() { try { File.WriteAllText(Path.Combine(Application.persistentDataPath, "settings.json"), JsonUtility.ToJson(state.settings, true)); } catch (IOException) { } }
        [Serializable] private sealed class StringPayload { public string screen; public string mode; public string trackId, equipmentId,field; }
        private static string ReadString(string json, string field, string fallback = "") { StringPayload payload = JsonUtility.FromJson<StringPayload>(string.IsNullOrWhiteSpace(json) ? "{}" : json); if (payload == null) return fallback; string value = field == "screen" ? payload.screen : field == "mode" ? payload.mode : field == "equipmentId" ? payload.equipmentId : field=="field"?payload.field:payload.trackId; return string.IsNullOrEmpty(value) ? fallback : value; }

        private void UpdatePoseState()
        {
            if (!poles) return;
            var c = poles.Calibration;
            state.calibrationReady = c.Ready; state.directionReady = c.directionReady; state.heightReady = c.heightReady;
            state.leftPoleLength = c.leftLength; state.rightPoleLength = c.rightLength; state.measuredEyeHeight = c.eyeHeight;
            state.calibrationMessage = poles.CalibrationMessage; state.bodyRoll = poles.RollDegrees; state.bodyPitch = poles.PitchDegrees;
            state.leftPoleContact = poles.Left.touching; state.rightPoleContact = poles.Right.touching;
            state.polePower=poles.Propulsion; state.poleBrake=poles.Braking;
            state.poleLateral=poles.Drive.x; state.poleLongitudinal=poles.Drive.y;
        }
        private void CompleteCalibration()
        {
            if (input && input.probeEnabled) { BeginSession(); return; }
            UpdatePoseState();
            if (!state.calibrationReady) { state.subtitle = "请依次记录方向与触地高度，数据就绪后再完成校准"; return; }
            poles.ApplyRigCalibration();
            if (pendingStart) BeginSession(); else ReturnToMenu();
        }
        private void Recalibrate()
        {
            race?.MarkPractice(); race?.Pause(); if (!applyingCoachAction) coach?.Cancel(); Time.timeScale = 1;
            motor?.SetMovementEnabled(false); state.screen = AppScreen.Calibration; pendingStart = false;
            if (poles) { poles.Calibration.directionReady = false; poles.Calibration.heightReady = false; }
            UpdatePoseState();
        }
        private string ExecuteCoachAction(AppUiAction action)
        {
            if (action == null) return "没有可执行的界面操作。";
            applyingCoachAction = true;
            try
            {
                switch (action.name)
                {
                    case "start_mode" when action.mode is "sport" or "tutorial" or "competition":
                        state.mode = ParseMode(action.mode); pendingStart = true; BeginSession(false);
                        Publish(); return state.screen == AppScreen.Calibration ? "已选择目标模式，请先完成本次方向和高度校准。" : "已开始" + PresentationRoot.ModeName(action.mode) + "，请控制身体倾角并按需撑杖。";
                    case "navigate" when action.screen is "main_menu" or "mode_select" or "track_select" or "settings" or "equipment" or "calibration":
                        Navigate(action.screen); Publish(); return "已打开" + (action.screen == "equipment" ? "滑雪装备" : action.screen == "settings" ? "设置" : action.screen == "calibration" ? "校准" : action.screen == "main_menu" ? "主菜单" : "模式与雪道页面") + "。";
                    case "pause": Pause(); Publish(); return state.screen == AppScreen.Paused ? "滑行已暂停。" : "当前没有正在进行的滑行。";
                    case "resume": Resume(); Publish(); return state.screen == AppScreen.Skiing ? "已继续滑行。" : "当前没有可继续的暂停滑行。";
                    case "recalibrate": Recalibrate(); Publish(); return "已打开校准，请平视前方记录方向，再将两根杖竖直触地记录高度。";
                    case "select_equipment":
                        if (state.screen == AppScreen.Skiing) return "请先暂停滑行再更换装备。";
                        if (!equipment || !equipment.Select(action.equipmentId)) return "这套装备当前不可用。";
                        state.settings.equipmentId = action.equipmentId; SaveSettings(); Publish(); return "滑雪装备已更换，实体杆长继续使用本次校准数据。";
                    default: return "该操作暂不支持，请使用界面按钮。";
                }
            }
            finally { applyingCoachAction = false; }
        }
    }
}
