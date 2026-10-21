using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    /// <summary>Contract 0.2.0. Displays snapshots; commands have no gameplay side effects.</summary>
    public sealed class PresentationRoot : MonoBehaviour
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
        [SerializeField] public Slider steering, haptics, volume;
        [SerializeField] public SelectionMark[] selectionMarks = Array.Empty<SelectionMark>();
        [SerializeField] public Image coachIndicator;
        private ViewState state = new ViewState();
        public string LastStateJson { get; private set; } = "{}";
        public string CurrentScreen => state.screen;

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
            foreach (var binding in bindings)
            {
                if (!binding.label) continue;
                var value = Value(binding.key);
                if (binding.label.text != value) binding.label.text = value;
            }
            if (steering) steering.SetValueWithoutNotify(Safe01(state.settings.steerSensitivity));
            if (haptics) haptics.SetValueWithoutNotify(Safe01(state.settings.hapticIntensity));
            if (volume) volume.SetValueWithoutNotify(Safe01(state.settings.masterVolume));
            foreach (var mark in selectionMarks)
                if (mark) mark.SetSelected(mark.key switch
                {
                    "mode" => mark.value == state.mode,
                    "posture" => mark.value == state.settings.posture,
                    "comfort" => mark.value == Mathf.Clamp(state.settings.comfortLevel, 0, 2).ToString(),
                    "voice" => mark.value == (state.settings.voiceEnabled ? "true" : "false"),
                    _ => false
                });
            if (coachIndicator) coachIndicator.color = state.coachState is "error" or "offline" ? Hex("C9A66B") : Hex("8AC8E0");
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
                "comfort" => new[] { "低 · 保留周边视野", "中 · 转向时收窄视野", "高 · 更强舒适辅助" }[Mathf.Clamp(state.settings.comfortLevel, 0, 2)],
                "steer" => Mathf.RoundToInt(Safe01(state.settings.steerSensitivity) * 100) + "%",
                "haptics" => Mathf.RoundToInt(Safe01(state.settings.hapticIntensity) * 100) + "%",
                "volume" => Mathf.RoundToInt(Safe01(state.settings.masterVolume) * 100) + "%",
                "voice" => state.settings.voiceEnabled ? "AI 语音已开启" : "AI 语音已关闭",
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
        private static float Safe01(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Mathf.Clamp01(value);
        private static void SetVisible(GameObject go, bool active) { if (go && go.activeSelf != active) go.SetActive(active); }
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }
    }

    [Serializable] public sealed class ViewState
    {
        public string screen = "main_menu", mode = "sport", trackId = "alpine_01";
        public float speedKmh = -1, elapsedSeconds = -1;
        public int gatesPassed, gatesTotal, nextGateOrder;
        public string coachState = "offline", microphoneStatus = "unknown", subtitle = "", hint = "";
        public bool isPreview;
        public SettingsState settings = new SettingsState();
        public ResultState result;
    }
    [Serializable] public sealed class SettingsState
    {
        public int comfortLevel = 1;
        public float steerSensitivity = .5f, hapticIntensity = .7f, masterVolume = .8f;
        public bool voiceEnabled = true;
        public string posture = "standing";
    }
    [Serializable] public sealed class ResultState
    {
        public bool completed, isPractice;
        public float elapsedSeconds, penaltySeconds;
        public int gatesPassed, gatesTotal, rank;
        public string coachSummary = "";
    }
}
