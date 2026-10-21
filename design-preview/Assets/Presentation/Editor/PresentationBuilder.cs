using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using SnowSense.Presentation.Preview;

namespace SnowSense.Presentation.Editor
{
    public static partial class PresentationBuilder
    {
        internal const string Root = "Assets/Presentation";
        static TMP_FontAsset font;
        static readonly List<PresentationRoot.Screen> screens = new();
        static readonly List<PresentationRoot.Binding> bindings = new();
        static PresentationRoot ui;
        static readonly Color Ice = C("8AC8E0"), White = C("F1F5F7"), Gold = C("C9A66B"), Muted = C("ACBFCD"), Ink = C("102436");

        [MenuItem("SnowSense/Build Presentation/01 Minimum Package")]
        public static void BuildMinimum() { Build(false); }
        [MenuItem("SnowSense/Build Presentation/02 Complete Package")]
        public static void BuildComplete() { Build(true); }
        static void Guard()
        {
            if (!Application.dataPath.Replace('\\', '/').EndsWith("/design-preview/Assets", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Preview generation is restricted to the isolated design-preview project. Import prefabs into the main project instead.");
        }
        static void Build(bool complete)
        {
            Guard();
            foreach (var dir in new[] { "Prefabs", "Materials", "Models", "Textures", "Preview", "Documentation" }) Directory.CreateDirectory(Root + "/" + dir);
            AssetDatabase.Refresh();
            EnsureFont();
            if (complete) BuildAlpineAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateUi(complete);
            var prefab = PrefabUtility.SaveAsPrefabAsset(ui.gameObject, Root + "/Prefabs/PresentationRoot.prefab");
            UnityEngine.Object.DestroyImmediate(ui.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ui = instance.GetComponent<PresentationRoot>();
            CreatePreview(complete);
            var driver = new GameObject("PREVIEW ONLY - sandbox state").AddComponent<PreviewDriver>(); driver.root = ui;
            driver.menuVisual = GameObject.Find("PREVIEW ONLY - MainMenuVisual");
            driver.trackVisual = GameObject.Find("PREVIEW ONLY - Track visual and surface proxy");
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/DesignPreview.unity");
            AssetDatabase.SaveAssets();
            Verify();
            var version = complete ? "v002" : "v001";
            var output = Path.GetFullPath("../handoff/design/" + version);
            Directory.CreateDirectory(output);
            AssetDatabase.ExportPackage(new[] { Root + "/Runtime", Root + "/Prefabs", Root + "/Fonts", Root + "/Materials", Root + "/Models", Root + "/Textures", Root + "/Shaders", Root + "/Documentation" }, output + "/SnowSense-Presentation-" + version + ".unitypackage", ExportPackageOptions.Recurse);
            var buildPath = Path.GetFullPath("../handoff/design/" + version + "/PreviewBuild/SnowSense-DesignPreview.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(buildPath));
            // OpenXR package build hook needs its settings registered even for a desktop-only preview.
            var settingsType = Type.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings, Unity.XR.OpenXR.Editor");
            var settings = settingsType?.GetMethod("GetOrCreateInstance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null) as UnityEngine.Object;
            if (settings) EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4", settings, true);
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Root + "/Scenes/DesignPreview.unity" }, locationPathName = buildPath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Preview build failed: " + report.summary.result);
            Debug.Log("[Presentation] " + version + " package and standalone preview built: " + output);
        }

        static void EnsureFont()
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/NotoSansCJKsc-Regular.otf") ?? AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/NotoSansSC-VF.ttf");
            var path = Root + "/Fonts/NotoSansSC-Dynamic.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            var fresh = TMP_FontAsset.CreateFontAsset(source, 64, 7, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fresh.name = "NotoSansSC-Dynamic";
            fresh.isMultiAtlasTexturesEnabled = true;
            if (font == null) { font = fresh; AssetDatabase.CreateAsset(font, path); }
            else
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path)) if (sub != font) UnityEngine.Object.DestroyImmediate(sub, true);
                EditorUtility.CopySerialized(fresh, font);
                fresh.material = null;
                fresh.atlasTextures = Array.Empty<Texture2D>();
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) { atlas.name = "NotoSansSC Atlas"; AssetDatabase.AddObjectToAsset(atlas, font); }
            var corpus = string.Concat(Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
            corpus += "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz，。！？：；（）·— /%#.+\n设计预览";
            corpus = new string(corpus.Where(c => !char.IsControl(c)).Distinct().ToArray());
            if (!font.TryAddCharacters(corpus, out var missing)) Debug.LogWarning("[Presentation] Non-UI source characters not in font: " + missing);
            EditorUtility.SetDirty(font);
            EditorUtility.SetDirty(font.material);
            foreach (var atlas in font.atlasTextures) { EditorUtility.SetDirty(atlas); if (!AssetDatabase.Contains(atlas)) AssetDatabase.AddObjectToAsset(atlas, font); }
            AssetDatabase.SaveAssets();
        }

        static void CreateUi(bool complete)
        {
            screens.Clear(); bindings.Clear();
            var go = new GameObject("PresentationRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster), typeof(PresentationRoot));
            ui = go.GetComponent<PresentationRoot>();
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1600, 900); rect.localScale = Vector3.one * .0024f; rect.position = new Vector3(0, 1.65f, 3.1f);
            canvas.sortingOrder = 10;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 16;
            var brand = Panel(go.transform, "Brand Plate", 20, 8, 580, 46, C("102436", .95f));
            Text(brand, "Brand", "雪境智感  /  SNOWSENSE", 16, 0, 550, 46, 23, Ice);
            var badge = Panel(go.transform, "Preview Badge", 1120, 8, 442, 46, C("193E50"));
            Text(badge, "Preview", "设计预览 · 非正式成绩", 20, 5, 405, 36, 24, Ice);
            ui.previewBadge = badge.gameObject;
            ui.inputError = Text(go.transform, "Input Error", "", 420, 850, 1000, 45, 26, Gold);
            MainMenu(); Hud();
            if (complete) { ModeSelect(); TrackSelect(); Settings(); Calibration(); Paused(); Results(); }
            ui.screens = screens.ToArray(); ui.bindings = bindings.ToArray();
            ui.selectionMarks = go.GetComponentsInChildren<SelectionMark>(true);
            foreach (var screen in screens) screen.view.SetActive(screen.key == "main_menu");
        }
        static Transform Screen(string key)
        {
            var rect = Rect(ui.transform, key, 0, 70, 1600, 760);
            screens.Add(new PresentationRoot.Screen { key = key, view = rect.gameObject });
            return rect;
        }
        static void MainMenu()
        {
            var s = Screen("main_menu");
            var p = Panel(s, "Menu Panel", 20, 0, 700, 760, C("102436", .97f));
            Text(p, "Eyebrow", "高 山 滑 雪  /  ALPINE EXPERIENCE", 48, 42, 620, 44, 23, Ice);
            Text(p, "Title", "雪境智感", 42, 94, 630, 144, 82, White);
            Text(p, "Subtitle", "在雪岭之间，找回你的节奏。", 48, 242, 620, 60, 30, Muted);
            Line(p, 48, 330, 600, Ice);
            Action(p, "选择模式", "01", 48, 370, 604, 92, "navigate", "{\"screen\":\"mode_select\"}", true);
            Action(p, "滑雪赛道", "02", 48, 480, 604, 92, "navigate", "{\"screen\":\"track_select\"}");
            Action(p, "设置", "03", 48, 590, 604, 92, "navigate", "{\"screen\":\"settings\"}");
            Text(p, "Interaction hint", "指向选项  ·  扳机确认", 48, 705, 600, 38, 23, Muted);
            var header = Panel(s, "Track Header", 850, 22, 690, 232, C("102436", .90f));
            Text(header, "Track Index", "ALPINE  /  01", 24, 11, 640, 59, 30, Ice);
            Text(header, "Track Title", "雪岭初航", 20, 73, 650, 140, 66, White);
            var track = Panel(s, "Track Information", 850, 485, 690, 275, C("102436", .95f));
            Text(track, "Track caption", "今日雪场", 34, 26, 590, 48, 27, Ice);
            Text(track, "Track description", "日间高山  ·  松林雪道\n宽缓弯道与旗门练习", 34, 84, 610, 104, 31, White);
            Line(track, 34, 202, 616, C("4C6578"));
            Text(track, "Track data", "600 m  规划长度        首条雪道", 34, 220, 620, 40, 25, Muted);
        }
        static void Hud()
        {
            var s = Screen("skiing");
            var head = Panel(s, "Run Header", 440, -3, 710, 64, C("102436", .94f));
            Bind(head, "mode", 22, 9, 360, 44, 28, Ice);
            Bind(head, "track", 425, 9, 270, 44, 28, White);
            Action(s, "暂停", "Ⅱ", 1340, 0, 220, 70, "pause_session", "{}");
            var speed = Panel(s, "Speed Card", 20, 558, 300, 202, C("102436", .95f));
            Text(speed, "Speed caption", "当前速度", 28, 16, 240, 42, 25, Muted);
            Bind(speed, "speed", 24, 46, 186, 124, 72, White);
            Text(speed, "Speed units", "km/h", 205, 117, 90, 38, 25, Ice);
            var progress = Panel(s, "Telemetry", 1220, 540, 340, 220, C("102436", .95f));
            Text(progress, "Time caption", "滑行时间", 26, 12, 290, 42, 24, Muted);
            Bind(progress, "elapsed", 24, 47, 300, 78, 43, White);
            var comp = Rect(progress, "Competition Details", 0, 126, 340, 90);
            Bind(comp, "gates", 25, -4, 280, 54, 32, Gold);
            Bind(comp, "next_gate", 25, 48, 290, 37, 23, Muted);
            ui.competitionDetail = comp.gameObject;
            var coach = Panel(s, "Coach", 20, 458, 396, 78, C("102436", .95f));
            ui.coachIndicator = Panel(coach, "Coach light", 21, 29, 12, 12, Ice).GetComponent<Image>();
            Bind(coach, "coach", 52, 18, 335, 45, 26, Ice);
            Action(s, "唤醒教练", "B", 20, 362, 330, 74, "toggle_coach", "{}");
            var caption = Panel(s, "Subtitle Panel", 368, 616, 804, 144, C("102436", .97f));
            var subtitle = Bind(caption, "subtitle", 28, 18, 748, 110, 29, White); subtitle.enableWordWrapping = true; subtitle.overflowMode = TextOverflowModes.Ellipsis;
            ui.subtitlePanel = caption.gameObject;
            var hint = Panel(s, "Tutorial Hint", 20, 192, 395, 146, C("173C4C", .98f));
            Bind(hint, "hint", 26, 17, 345, 116, 30, White); ui.tutorialHint = hint.gameObject;
        }
        static void PageHeading(Transform screen, string title, string subtitle)
        {
            var head = Panel(screen, "Page Heading", 20, 0, 1540, 150, C("102436", .96f));
            Text(head, "Title", title, 32, 10, 1050, 82, 49, White);
            Text(head, "Description", subtitle, 36, 94, 1110, 43, 26, Muted);
            Action(head, "返回", "‹", 1280, 31, 230, 83, "return_to_menu", "{}");
        }
        static void ModeSelect()
        {
            var s = Screen("mode_select");
            PageHeading(s, "选择你的滑行方式", "三种节奏，同一片雪场。选择后进入雪道页面。");
            var ids = new[] { "sport", "tutorial", "competition" };
            var names = new[] { "运动模式", "教学辅助模式", "竞技模式" };
            var slogans = new[] { "专注每一次转弯", "从容迈出第一步", "追逐自己的纪录" };
            var details = new[] { "自由掌握滑行节奏\n简洁的速度与时间显示\n按需唤醒 AI 教练", "逐步熟悉撑杖与刹车\n清晰的操作提示\n可读字幕与教练状态", "按顺序通过旗门\n突出计时与漏门罚时\n本地成绩与练习标记" };
            for (int i = 0; i < 3; i++)
            {
                var p = Panel(s, "Mode Card " + ids[i], 20 + i * 525, 175, 490, 585, C("102436", .98f));
                var accent = i == 2 ? Gold : Ice;
                Text(p, "Index", "0" + (i + 1) + "  /  " + ids[i].ToUpperInvariant(), 30, 20, 430, 46, 25, accent);
                Text(p, "Mode name", names[i], 28, 84, 438, 73, 39, White);
                Text(p, "Slogan", slogans[i], 30, 172, 430, 57, 30, accent);
                Line(p, 30, 258, 430, C("446275"));
                var desc = Text(p, "Description", details[i], 30, 287, 430, 168, 29, Muted); desc.enableWordWrapping = true;
                var b = Action(p, "选择此模式", "→", 30, 478, 430, 80, "select_mode", "{\"mode\":\"" + ids[i] + "\"}", i == 1);
                Mark(b.transform, "mode", ids[i]);
            }
        }
        static void TrackSelect()
        {
            var s = Screen("track_select");
            PageHeading(s, "滑雪赛道", "首条雪道 · 雪岭初航");
            var map = Panel(s, "Track Schematic", 20, 175, 742, 585, C("102436", .97f));
            Text(map, "Map caption", "ALPINE 01  /  路线示意", 30, 18, 680, 50, 27, Ice);
            var layout = ReadLayout();
            for (int i = 1; i < layout.route.Length; i++)
            {
                Vector2 a = MapPoint(layout.route[i - 1].position), b = MapPoint(layout.route[i].position);
                Segment(map, a, b, 8, Ice);
            }
            Text(map, "Start label", "起点", 85, 76, 150, 50, 27, White);
            Text(map, "Finish label", "终点", 468, 462, 180, 50, 27, White);
            foreach (var gate in layout.gates)
            {
                var v = MapPoint(gate.position); Panel(map, "Gate " + gate.order, v.x - 9, v.y - 7, 18, 14, Gold);
            }
            Text(map, "Map note", "按共享布局绘制 · 非实景地图", 30, 520, 670, 45, 25, Muted);
            var card = Panel(s, "Track Details", 790, 175, 770, 585, C("102436", .98f));
            Text(card, "Track name", "雪岭初航", 35, 24, 700, 89, 51, White);
            Text(card, "Track subtitle", "松林、高山与宽缓连续弯", 38, 126, 700, 55, 30, Muted);
            Text(card, "Dimensions", "600 m  路线规划\n24 m  标准道宽\n12  道有序旗门", 38, 203, 680, 168, 32, Ice);
            Bind(card, "mode", 38, 386, 680, 55, 30, Gold);
            Action(card, "进入校准与教学", "→", 38, 478, 692, 80, "select_track", "{\"trackId\":\"alpine_01\"}", true);
        }
        static Vector2 MapPoint(float[] p) => new Vector2(335 + p[0] * 4.5f + p[2] * .12f, 115 + p[2] * .58f);
        static void Segment(Transform parent, Vector2 a, Vector2 b, float width, Color color)
        {
            var delta = b - a; var r = Panel(parent, "Route segment", a.x, a.y, delta.magnitude, width, color);
            r.pivot = new Vector2(0, .5f); r.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
        static void Settings()
        {
            var s = Screen("settings"); PageHeading(s, "设置", "按自己的节奏调整，实际参数由游戏应用。");
            var l = Panel(s, "Comfort Settings", 20, 174, 742, 586, C("102436", .98f));
            Text(l, "Comfort title", "舒适与姿态", 32, 16, 670, 58, 34, White);
            Text(l, "Comfort label", "舒适程度", 32, 94, 600, 50, 28, Muted);
            for (int i = 0; i < 3; i++) Choice(l, new[] { "低", "中", "高" }[i], 32 + 224 * i, 156, 208, "{\"comfortLevel\":" + i + "}", "comfort", i.ToString());
            Bind(l, "comfort", 32, 242, 680, 55, 27, Ice);
            Text(l, "Posture label", "游玩姿态", 32, 330, 600, 50, 28, Muted);
            Choice(l, "站姿", 32, 394, 318, "{\"posture\":\"standing\"}", "posture", "standing");
            Choice(l, "坐姿", 374, 394, 318, "{\"posture\":\"seated\"}", "posture", "seated");
            Action(l, "重新校准", "R", 32, 496, 660, 70, "recalibrate", "{}");
            var r = Panel(s, "Audio Settings", 790, 174, 770, 586, C("102436", .98f));
            ui.steering = Setting(r, "转向灵敏度", "steerSensitivity", "steer", 20);
            ui.haptics = Setting(r, "振动强度", "hapticIntensity", "haptics", 126);
            ui.volume = Setting(r, "主音量", "masterVolume", "volume", 232);
            Choice(r, "开启 AI 语音", 32, 352, 330, "{\"voiceEnabled\":true}", "voice", "true");
            Choice(r, "关闭 AI 语音", 390, 352, 340, "{\"voiceEnabled\":false}", "voice", "false");
            Bind(r, "microphone", 32, 438, 690, 52, 27, Ice);
            Action(r, "测试麦克风", "●", 32, 502, 698, 64, "test_microphone", "{}");
        }
        static Slider Setting(Transform parent, string title, string field, string binding, float y)
        {
            Text(parent, title, title, 32, y, 450, 47, 28, White); Bind(parent, binding, 580, y, 140, 47, 27, Ice);
            var r = Rect(parent, "Slider - " + field, 32, y + 50, 688, 48);
            var slider = r.gameObject.AddComponent<Slider>();
            var bg = Panel(r, "Rail", 0, 17, 688, 12, C("35566A")); bg.GetComponent<Image>().raycastTarget = true;
            var area = Rect(r, "Fill Area", 0, 17, 688, 12); var fill = Panel(area, "Fill", 0, 0, 688, 12, Ice);
            var handleArea = Rect(r, "Handle Area", 20, 0, 648, 48); var handle = Panel(handleArea, "Handle", 0, 0, 40, 48, White);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.up; handle.pivot = new Vector2(.5f, .5f); handle.sizeDelta = new Vector2(40, 0); handle.anchoredPosition = Vector2.zero;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>(); slider.minValue = 0; slider.maxValue = 1; slider.value = .5f;
            var control = r.gameObject.AddComponent<SettingSlider>(); control.field = field;
            return slider;
        }
        static void Choice(Transform p, string title, float x, float y, float width, string payload, string key, string value)
        {
            var r = Panel(p, "Choice - " + title, x, y, width, 70, Color.white); r.GetComponent<Image>().raycastTarget = true;
            var b = r.gameObject.AddComponent<PresentationButton>(); b.targetGraphic = r.GetComponent<Image>();
            var colors = b.colors; colors.normalColor = C("244456"); colors.highlightedColor = C("3D6A80"); colors.pressedColor = Gold; colors.selectedColor = C("386478"); colors.disabledColor = C("263B48"); colors.fadeDuration = .09f; b.colors = colors;
            var t = Text(r, "Label", title, 18, 5, width - 36, 60, 27, White); t.alignment = TextAlignmentOptions.Midline;
            b.label = t;
            var cb = r.gameObject.AddComponent<CommandButton>(); cb.command = "update_settings"; cb.payload = payload;
            Mark(r, key, value);
        }
        static void Mark(Transform p, string key, string value)
        {
            var mark = p.gameObject.AddComponent<SelectionMark>(); mark.key = key; mark.value = value;
            mark.indicator = Panel(p, "Selected indicator", 0, 0, 6, p.GetComponent<RectTransform>().sizeDelta.y, Ice).gameObject;
            mark.indicator.SetActive(false);
        }
        static void Calibration()
        {
            var s = Screen("calibration"); PageHeading(s, "准备出发", "保持自然姿态，按游戏提示完成校准。");
            var p = Panel(s, "Instructions", 20, 175, 1000, 585, C("102436", .98f));
            var titles = new[] { "转向", "撑杖", "刹车", "教练与暂停" };
            var details = new[] { "左摇杆左右控制方向，自由转头观察。", "握紧手柄，触雪后向后撑杖。", "双手扳机减速，先在低速下练习。", "右手 B 唤醒教练，左手 X 暂停。" };
            for (int i = 0; i < 4; i++)
            {
                Text(p, "Step " + i, "0" + (i + 1), 30, 20 + i * 130, 90, 74, 38, Ice);
                Text(p, "Step title " + i, titles[i], 132, 22 + i * 130, 820, 58, 32, White);
                Text(p, "Step text " + i, details[i], 132, 78 + i * 130, 820, 46, 27, Muted);
            }
            var r = Panel(s, "Calibration Summary", 1050, 175, 510, 585, C("102436", .98f));
            Text(r, "Heading", "检查你的准备", 30, 24, 450, 65, 33, White);
            Bind(r, "mode", 30, 110, 450, 65, 31, Ice); Bind(r, "track", 30, 180, 450, 65, 31, White);
            Text(r, "Calibration Note", "校准数值由游戏确认\n此界面只提交请求", 30, 280, 450, 110, 28, Muted);
            Action(r, "确认并出发", "→", 30, 474, 450, 84, "confirm_calibration", "{}", true);
        }
        static void Paused()
        {
            var s = Screen("paused");
            var p = Panel(s, "Pause Panel", 320, 14, 960, 726, C("102436", .99f));
            Text(p, "Pause eyebrow", "留在此刻  /  TAKE A BREATH", 42, 24, 870, 48, 25, Ice);
            Text(p, "Pause title", "滑行已暂停", 38, 86, 880, 108, 62, White);
            Text(p, "Pause note", "竞技滑行暂停后将记为练习成绩。", 42, 210, 870, 60, 29, Muted);
            Action(p, "继续滑行", "→", 42, 315, 876, 84, "resume_session", "{}", true);
            Action(p, "重新开始", "R", 42, 418, 876, 84, "restart_session", "{}");
            Action(p, "返回主菜单", "‹", 42, 521, 876, 84, "return_to_menu", "{}");
            Action(p, "重新校准", "Y", 42, 624, 876, 70, "recalibrate", "{}");
        }
        static void Results()
        {
            var s = Screen("results");
            var p = Panel(s, "Result Main", 20, 0, 930, 760, C("102436", .99f));
            Text(p, "Result eyebrow", "本次滑行  /  SESSION RESULT", 36, 20, 850, 50, 25, Gold);
            Bind(p, "result_title", 32, 86, 860, 109, 60, White);
            Bind(p, "result_kind", 36, 214, 850, 53, 28, Ice);
            Bind(p, "result_time", 30, 292, 870, 125, 75, White);
            Bind(p, "result_base", 36, 444, 850, 57, 31, Muted);
            Bind(p, "result_penalty", 36, 510, 850, 57, 31, Gold);
            Bind(p, "result_gates", 36, 576, 850, 57, 31, Muted);
            Bind(p, "result_rank", 36, 654, 850, 58, 32, Ice);
            var r = Panel(s, "Result Actions", 980, 0, 580, 760, C("102436", .98f));
            Text(r, "Coach summary title", "教练复盘", 32, 20, 516, 70, 34, White);
            var summary = Bind(r, "result_summary", 32, 120, 516, 218, 29, Muted); summary.enableWordWrapping = true; summary.overflowMode = TextOverflowModes.Ellipsis;
            Text(r, "Local History", "成绩由游戏保存与提供", 32, 369, 516, 56, 27, Muted);
            Action(r, "再滑一次", "R", 32, 470, 516, 86, "restart_session", "{}", true);
            Action(r, "返回主菜单", "‹", 32, 582, 516, 86, "return_to_menu", "{}");
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, name, x, y, w, h); var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return r;
        }
        static TMP_Text Text(Transform parent, string name, string value, float x, float y, float w, float h, float size, Color color)
        {
            var r = Rect(parent, name, x, y, w, h); var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.text = value; t.fontSize = size; t.color = color; t.raycastTarget = false; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Truncate; t.alignment = TextAlignmentOptions.MidlineLeft; t.margin = Vector4.zero;
            return t;
        }
        static TMP_Text Bind(Transform parent, string key, float x, float y, float w, float h, float size, Color color)
        {
            var t = Text(parent, "State - " + key, "", x, y, w, h, size, color); bindings.Add(new PresentationRoot.Binding { key = key, label = t }); return t;
        }
        static Button Action(Transform parent, string label, string index, float x, float y, float w, float h, string command, string payload, bool primary = false)
        {
            var r = Panel(parent, "Button - " + label, x, y, w, h, primary ? C("8AC8E0") : C("244456"));
            var image = r.GetComponent<Image>(); image.raycastTarget = true; image.color = Color.white;
            var button = r.gameObject.AddComponent<PresentationButton>(); button.targetGraphic = image; button.primary = primary;
            var cb = button.colors; cb.normalColor = primary ? Ice : C("244456"); cb.highlightedColor = primary ? C("BCE8F7") : C("3D6A80"); cb.pressedColor = Gold; cb.selectedColor = primary ? C("ABDDEB") : C("386478"); cb.disabledColor = C("263B48"); cb.fadeDuration = .09f; button.colors = cb;
            button.index = Text(r, "Index", index, 20, 8, 58, h - 16, 26, primary ? Ink : Ice);
            button.label = Text(r, "Label", label, 86, 8, w - 116, h - 16, 32, primary ? Ink : White);
            var commandButton = r.gameObject.AddComponent<CommandButton>(); commandButton.command = command; commandButton.payload = payload;
            return button;
        }
        static void Line(Transform parent, float x, float y, float width, Color color) { Panel(parent, "Rule", x, y, width, 2, color); }
        static Color C(string hex, float alpha = 1) { ColorUtility.TryParseHtmlString("#" + hex, out var c); c.a = alpha; return c; }

        static void CreatePreview(bool complete)
        {
            var cameraGo = new GameObject("Preview Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraGo.tag = "MainCamera"; cameraGo.transform.position = new Vector3(0, 1.65f, 0);
            var cam = cameraGo.GetComponent<Camera>(); cam.fieldOfView = 49; cam.farClipPlane = 2200; cam.backgroundColor = C("92B8CC"); cam.clearFlags = CameraClearFlags.SolidColor;
            ui.GetComponent<Canvas>().worldCamera = cam;
            var sun = new GameObject("Preview Sun", typeof(Light)); sun.transform.rotation = Quaternion.Euler(32, -32, 0);
            var light = sun.GetComponent<Light>(); light.type = LightType.Directional; light.color = C("FFF1D9"); light.intensity = 2; light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = C("B5D2E7"); RenderSettings.ambientEquatorColor = C("8FA8BD"); RenderSettings.ambientGroundColor = C("677989");
            if (complete)
            {
                light.intensity = 1.18f;
                RenderSettings.sun = light; RenderSettings.ambientSkyColor = C("7894AA"); RenderSettings.ambientEquatorColor = C("4D667D"); RenderSettings.ambientGroundColor = C("2C4051");
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .0009f; RenderSettings.fogColor = C("ACC4D2");
                var sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint", C("7296B6")); sky.SetColor("_GroundColor", C("C5D7E1")); sky.SetFloat("_AtmosphereThickness", .7f); sky.SetFloat("_Exposure", 1.1f); Asset(sky, Root + "/Materials/AlpineSky.mat");
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/AlpineSky.mat"); cam.clearFlags = CameraClearFlags.Skybox;
                var menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/MainMenuVisual.prefab")); menu.name = "PREVIEW ONLY - MainMenuVisual";
                CreateTrackPreview();
            }
            else
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Preview only - static backdrop floor"; floor.transform.position = new Vector3(0, -2, 70); floor.transform.localScale = new Vector3(50, 1, 50); UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetColor("_BaseColor", C("ECF1F4")); mat.SetFloat("_Smoothness", .18f); Asset(mat, Root + "/Materials/PreviewSnow.mat"); floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/PreviewSnow.mat");
            }
            var eventSystem = new GameObject("PREVIEW ONLY - EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        static void Asset(UnityEngine.Object value, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (existing) { EditorUtility.CopySerialized(value, existing); UnityEngine.Object.DestroyImmediate(value); EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(value, path);
        }
        [MenuItem("SnowSense/Verify Presentation")]
        public static void Verify()
        {
            if (!font) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/Fonts/NotoSansSC-Dynamic.asset");
            if (!font) throw new Exception("Missing Chinese font asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PresentationRoot.prefab");
            if (!prefab || !prefab.GetComponent<PresentationRoot>()) throw new Exception("Missing PresentationRoot prefab");
            if (prefab.GetComponentInChildren<Camera>(true) || prefab.GetComponentInChildren<EventSystem>(true)) throw new Exception("Production UI must not own a camera/EventSystem");
            if (prefab.GetComponentInChildren<PreviewDriver>(true)) throw new Exception("Preview driver leaked into production prefab");
            if (!font.material || font.atlasTextures.Any(t => t == null)) throw new Exception("Font subasset missing");
            var alpine = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Alpine01Visual.prefab");
            if (alpine)
            {
                if (alpine.GetComponentInChildren<Collider>(true)) throw new Exception("Visual environment contains collider");
                var layout = ReadLayout();
                foreach (var filter in alpine.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Alpine Peak")))
                    foreach (var v in filter.sharedMesh.vertices)
                    {
                        var point = filter.transform.TransformPoint(v);
                        if (point.z < 0 || point.z > 600) continue;
                        var route = RouteAt(layout, point.z);
                        if (Mathf.Abs(point.x - route.p.x) <= route.w + 1 && point.y > route.p.y - 1) throw new Exception("Mountain intersects route corridor: " + filter.name);
                    }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { Root + "/Shaders" }))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
                if (ShaderUtil.ShaderHasError(shader)) throw new Exception("Shader compilation error: " + shader.name);
            }
            Debug.Log("[Presentation] Structural checks passed; font, UI boundary and production ownership verified.");
        }
    }
}
