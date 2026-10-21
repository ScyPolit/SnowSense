using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    /// <summary>Contract 0.2.0. Displays snapshots; commands have no gameplay side effects.</summary>
    public sealed partial class PresentationRoot : MonoBehaviour
    {
        public event Action<string, string> CommandRequested;
        [Serializable] public sealed class Screen { public string key; public GameObject view; }
        [Serializable] public sealed class Binding { public string key; public TMP_Text label; }
        [SerializeField] public Screen[] screens = Array.Empty<Screen>();
        [SerializeField] public Binding[] bindings = Array.Empty<Binding>();
        [SerializeField] public GameObject previewBadge;
        [SerializeField] public GameObject tutorialHint;
        [SerializeField] public GameObject competitionDetail;
        [SerializeField] public GameObject subtitlePanel;
        [SerializeField] public TMP_Text inputError;
        [SerializeField] public GameObject statusToast;
        [SerializeField] public Slider steering, haptics, volume, poleStrength;
        [SerializeField] public SelectionMark[] selectionMarks = Array.Empty<SelectionMark>();
        [SerializeField] public Image coachIndicator;
        [SerializeField] public Button calibrationConfirm;
        private ViewState state = new ViewState();
        public string LastStateJson { get; private set; } = "{}";
        public string CurrentScreen => state.screen;
        public SettingsState Preferences => state.settings;
        public ApprovedPresentation approved;
        public event Action<string> FeedbackRequested;
        public void Feedback(string cue)=>FeedbackRequested?.Invoke(cue);

        private void Awake() { Render(); }

        public void RequestCommand(string commandName, string payloadJson = "{}")
        {
            if (!string.IsNullOrWhiteSpace(commandName))
                CommandRequested?.Invoke(commandName, string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson);
        }

        public void ApplyState(string stateJson)
        {
            try
            {
                var json = string.IsNullOrWhiteSpace(stateJson) ? "{}" : stateJson;
                if (!json.TrimStart().StartsWith("{")) throw new ArgumentException("State must be a JSON object");
                var next = JsonUtility.FromJson<ViewState>(json);
                if (next == null) throw new ArgumentException("Empty state");
                next.settings ??= new SettingsState();
                state = next;
                LastStateJson = json;
                if (inputError) inputError.text = "";
                Render();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException)
            {
                if (inputError) inputError.text = "界面数据异常 · 正在等待更新";
                Debug.LogWarning("[Presentation] Invalid state snapshot; last valid view retained.", this);
            }
        }

        private void Render()
        {
            var found = false;
            foreach (var screen in screens) if (screen.key == state.screen) found = true;
            var active = found ? state.screen : "main_menu";
            foreach (var screen in screens) SetVisible(screen.view, screen.key == active);
            if (!found && inputError) inputError.text = "界面状态不受支持 · 请返回主菜单";
            SetVisible(previewBadge, state.isPreview);
            SetVisible(tutorialHint, state.mode == "tutorial" && !string.IsNullOrWhiteSpace(state.hint));
            SetVisible(competitionDetail, state.mode == "competition");
            SetVisible(subtitlePanel, !string.IsNullOrWhiteSpace(state.subtitle));
            SetVisible(statusToast, active != "skiing" && active != "device_test" && !string.IsNullOrWhiteSpace(state.subtitle));
            if (calibrationConfirm) calibrationConfirm.interactable = state.calibrationReady;
            foreach (var binding in bindings)
            {
                if (!binding.label) continue;
                var value = Value(binding.key);
                if (binding.label.text != value) binding.label.text = value;
            }
            if (steering) steering.SetValueWithoutNotify(Safe01(state.settings.steerSensitivity));
            if (haptics) haptics.SetValueWithoutNotify(Safe01(state.settings.hapticIntensity));
            if (volume) volume.SetValueWithoutNotify(Safe01(state.settings.masterVolume));
            if (poleStrength) poleStrength.SetValueWithoutNotify(SafeStrength(state.settings.poleStrength));
            foreach (var mark in selectionMarks)
                if (mark) mark.SetSelected(mark.key switch
                {
                    "mode" => mark.value == state.mode,
                    "posture" => mark.value == state.settings.posture,
                    "comfort" => mark.value == Mathf.Clamp(state.settings.comfortLevel, 0, 2).ToString(),
                    "voice" => mark.value == (state.settings.voiceEnabled ? "true" : "false"),
                    "body" => mark.value == state.settings.bodyControl,
                    "equipment" => mark.value == state.settings.equipmentId,
                    _ => false
                });
            if (coachIndicator) coachIndicator.color = state.coachState is "error" or "offline" ? Hex("C9A66B") : Hex("8AC8E0");
            RenderUnifiedLayout();
        }

        private string Value(string key)
        {
            var result = state.result;
            return key switch
            {
                "mode" => ModeName(state.mode),
                "track" => state.trackId == "alpine_01" ? "雪岭初航" : "未知雪道",
                "speed" => Valid(state.speedKmh) ? Mathf.Max(0, state.speedKmh).ToString("0") : "—",
                "elapsed" => FormatTime(state.elapsedSeconds),
                "gates" => state.gatesTotal > 0 ? $"{Mathf.Clamp(state.gatesPassed, 0, state.gatesTotal):00} / {state.gatesTotal:00}" : "— / —",
                "next_gate" => state.gatesTotal <= 0 ? "等待旗门数据" : state.nextGateOrder > state.gatesTotal ? "前往终点" : state.gatesPassed >= state.gatesTotal ? "已通过全部旗门" : $"下一旗门  {Mathf.Max(1, state.nextGateOrder > 0 ? state.nextGateOrder : state.gatesPassed + 1):00}",
                "coach" => CoachName(state.coachState),
                "microphone" => MicrophoneName(state.microphoneStatus),
                "subtitle" => state.subtitle ?? "",
                "hint" => state.hint ?? "",
                "calibration_message" => state.calibrationMessage ?? "请按顺序记录方向和触地高度",
                "direction_status" => state.directionReady ? "方向已记录" : "等待记录方向",
                "height_status" => state.heightReady ? "左右杆长已测量" : "等待双杆触地测量",
                "calibration_metrics" => state.heightReady ? $"左杆 {state.leftPoleLength:0.00} m   右杆 {state.rightPoleLength:0.00} m   眼高 {state.measuredEyeHeight:0.00} m" : "左右杆长分别测量，不采用固定人体高度",
                "body_source" => "身体倾角 · " + (state.settings.bodyControl == "headset" ? "头显姿态" : state.settings.bodyControl == "none" ? "无" : "摇杆"),
                "body_angles" => $"左右倾角 {state.bodyRoll:0}°   前后倾角 {state.bodyPitch:0}°",
                "pole_contact" => $"左杖 {(state.leftPoleContact ? "触雪" : "悬空")}   /   右杖 {(state.rightPoleContact ? "触雪" : "悬空")}",
                "pole_force" => $"{(state.poleLongitudinal < 0 ? "后" : "前")} {Mathf.RoundToInt(Mathf.Abs(state.poleLongitudinal)/3*100)}%  {(state.poleLateral < 0 ? "左" : "右")} {Mathf.RoundToInt(Mathf.Abs(state.poleLateral)/3*100)}%  阻 {Mathf.RoundToInt(state.poleBrake*100)}%",
                "equipment" => EquipmentName(state.settings.equipmentId),
                "comfort" => new[] { "低 · 保留周边视野", "中 · 转向时收窄视野", "高 · 更强舒适辅助" }[Mathf.Clamp(state.settings.comfortLevel, 0, 2)],
                "steer" => Mathf.RoundToInt(Safe01(state.settings.steerSensitivity) * 100) + "%",
                "haptics" => Mathf.RoundToInt(Safe01(state.settings.hapticIntensity) * 100) + "%",
                "volume" => Mathf.RoundToInt(Safe01(state.settings.masterVolume) * 100) + "%",
                "pole_strength" => SafeStrength(state.settings.poleStrength).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture) + "×",
                "voice" => state.settings.voiceEnabled ? "AI 语音已开启" : "AI 语音已关闭",
                "settings_title" => settingsCategory switch {"audio"=>"声音与音乐","controls"=>"操作与姿态","comfort"=>"舒适与画面","coach"=>"AI 教练","devices"=>"校准与外设",_=>"滑行显示"},
                "musicVolume" => Percent(state.settings.musicVolume),"ambienceVolume" => Percent(state.settings.ambienceVolume),"sfxVolume" => Percent(state.settings.sfxVolume),"coachVolume" => Percent(state.settings.coachVolume),
                "uiScale" => state.settings.uiScale.ToString("0")+"%","edgeMargin" => state.settings.edgeMargin.ToString("0")+"%",
                "result_title" => result == null ? "等待本次成绩" : result.completed ? "抵达终点" : "本次滑行已结束",
                "result_time" => result == null ? "—" : FormatTime(result.elapsedSeconds + result.penaltySeconds),
                "result_base" => result == null ? "滑行用时  —" : "滑行用时  " + FormatTime(result.elapsedSeconds),
                "result_penalty" => result == null ? "罚时  —" : $"罚时  +{Mathf.Max(0, result.penaltySeconds):0.0} s",
                "result_gates" => result == null || result.gatesTotal <= 0 ? "旗门  — / —" : $"通过旗门  {result.gatesPassed} / {result.gatesTotal}",
                "result_rank" => result == null || result.rank <= 0 ? "暂无排名记录" : $"本地排名  #{result.rank}",
                "result_kind" => result == null ? "暂无历史成绩" : result.isPractice ? "练习成绩 · 不计入竞技排名" : "本次成绩",
                "result_summary" => string.IsNullOrWhiteSpace(result?.coachSummary) ? "暂无教练复盘" : result.coachSummary,
                _ => ""
            };
        }

        public static string FormatTime(float seconds)
        {
            if (!Valid(seconds)) return "—:—.—";
            seconds = Mathf.Min(seconds, 359999);
            return $"{(int)seconds / 60:00}:{(int)seconds % 60:00}.{(int)(seconds * 10) % 10}";
        }
        public static string ModeName(string mode) => mode == "tutorial" ? "教学辅助模式" : mode == "competition" ? "竞技模式" : "运动模式";
        public static string EquipmentName(string id) => id == "carving" ? "弧线刻滑套装" : id == "racing" ? "雪线竞速套装" : "全山巡航套装";
        public static string CoachName(string value) => value switch
        {
            "connecting" => "AI 教练 · 连接中", "listening" => "AI 教练 · 监听中",
            "transcribing" => "AI 教练 · 识别中", "thinking" => "AI 教练 · 思考中",
            "speaking" => "AI 教练 · 播报中", "cancelled" => "AI 教练 · 已中断",
            "offline" => "AI 教练 · 离线", "error" => "AI 教练 · 连接错误",
            "idle" => "AI 教练 · 待命", _ => "AI 教练 · 状态未知"
        };
        public static string MicrophoneName(string value) => value switch
        {
            "unavailable" => "未检测到麦克风", "permission_required" => "麦克风需要授权",
            "ready" => "麦克风已就绪", "recording" => "麦克风录音中", "error" => "麦克风异常",
            _ => "麦克风状态待检测"
        };
        private static bool Valid(float value) => value >= 0 && !float.IsNaN(value) && !float.IsInfinity(value);
        private static string Percent(float value)=>Mathf.RoundToInt(Safe01(value)*100)+"%";
        private static float Safe01(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Mathf.Clamp01(value);
        private static float SafeStrength(float value) => float.IsFinite(value) && value > 0 ? Mathf.Clamp(value,.5f,2) : 1;
        private static void SetVisible(GameObject go, bool active) { if (go && go.activeSelf != active) go.SetActive(active); }
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }
    }

    [Serializable] public sealed class ViewState
    {
        public string screen = "main_menu", mode = "sport", trackId = "alpine_01";
        public float speedKmh = -1, elapsedSeconds = -1;
        public int gatesPassed, gatesTotal, nextGateOrder;
        public string coachState = "offline", microphoneStatus = "unknown", subtitle = "", hint = "";
        public string headTracking="等待追踪",leftTracking="等待追踪",rightTracking="等待追踪";
        public bool isPreview;
        public SettingsState settings = new SettingsState();
        public ResultState result;
        public bool calibrationReady, directionReady, heightReady, leftPoleContact, rightPoleContact;
        public float leftPoleLength, rightPoleLength, measuredEyeHeight, bodyRoll, bodyPitch;
        public float polePower,poleBrake;
        public float poleLateral,poleLongitudinal;
        public string calibrationMessage = "请依次记录方向和触地高度";
    }
    [Serializable] public sealed class SettingsState : PreferenceValues
    {
        public string posture = "standing";
        public string bodyControl = "joystick";
    }
    [Serializable] public sealed class ResultState
    {
        public bool completed, isPractice;
        public float elapsedSeconds, penaltySeconds;
        public int gatesPassed, gatesTotal, rank;
        public string coachSummary = "";
    }
}
