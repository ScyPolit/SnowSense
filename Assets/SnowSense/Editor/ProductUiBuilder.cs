using System.Linq;
using SnowSense.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Editor
{
    public static partial class IntegratedBuild
    {
        static TMP_FontAsset productFont;
        static void AddProductUi(PresentationRoot root)
        {
            productFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(P + "/Fonts/NotoSansSC-Dynamic.asset");
            var calibration = ReplaceProductScreen(root, "calibration");
            ProductHeading(calibration, "方向与触地校准", "每次启动重新记录；左右杆长由实际握持点到地面的高度测量");
            var left = ProductPanel(calibration, "Direction", 20, 174, 750, 390);
            ProductText(left, "Step", "01  /  记录前向", 30, 20, 680, 62, 36);
            ProductText(left, "Help", "保持自然游玩姿态，平视你希望作为前方的方向。\n按右手 A 或点击下方按钮记录。", 30, 100, 690, 108, 29);
            ProductBind(root, left, "direction_status", 30, 222, 690, 48, 28);
            ProductButton(left, "记录方向", 30, 296, 690, "calibrate_direction");
            var right = ProductPanel(calibration, "Height", 790, 174, 770, 390);
            ProductText(right, "Step", "02  /  双杆竖直触地", 30, 20, 700, 62, 36);
            ProductText(right, "Help", "让真实双杆竖直，两个杆尖都轻触地面。\n自然握持，按右手 A 或下方按钮测量高度。", 30, 100, 710, 108, 29);
            ProductBind(root, right, "height_status", 30, 222, 710, 48, 28);
            ProductButton(right, "测量高度与杆长", 30, 296, 710, "calibrate_height");
            var status = ProductPanel(calibration, "Measured Calibration", 20, 590, 1540, 170);
            ProductBind(root, status, "calibration_message", 28, 10, 1070, 95, 27);
            ProductBind(root, status, "calibration_metrics", 28, 112, 1070, 42, 25);
            root.calibrationConfirm = ProductButton(status, "完成校准", 1140, 62, 370, "confirm_calibration", "{}", true).GetComponent<Button>();

            var settings = ReplaceProductScreen(root, "settings");
            ProductHeading(settings, "设置", "身体倾角与撑杖力度、舒适辅助与声音设置");
            var comfort = ProductPanel(settings, "Comfort Settings", 20, 174, 500, 586);
            ProductText(comfort, "Title", "舒适与校准", 24, 14, 450, 58, 34);
            ProductText(comfort, "Comfort", "舒适辅助", 24, 82, 450, 45, 27);
            for (int i = 0; i < 3; i++) ProductChoice(comfort, new[] { "低", "中", "高" }[i], 24 + i * 153, 138, 140, "{\"comfortLevel\":" + i + "}", "comfort", i.ToString());
            ProductText(comfort, "Posture", "游玩姿态", 24, 230, 450, 45, 27);
            ProductChoice(comfort, "站姿", 24, 288, 210, "{\"posture\":\"standing\"}", "posture", "standing");
            ProductChoice(comfort, "坐姿", 264, 288, 210, "{\"posture\":\"seated\"}", "posture", "seated");
            ProductButton(comfort, "方向与高度校准", 24, 396, 450, "recalibrate");
            ProductButton(comfort, "外设自检", 24, 496, 450, "run_device_test");
            var body = ProductPanel(settings, "Body Control", 540, 174, 500, 586);
            ProductText(body, "Title", "身体角度来源", 24, 14, 450, 58, 34);
            var ids = new[] { "joystick", "headset", "none" }; var names = new[] { "摇杆", "头显姿态", "无" };
            var choiceX=new[]{24,158,372};var choiceW=new[]{120,190,100};
            for (int i = 0; i < ids.Length; i++) ProductChoice(body, names[i], choiceX[i], 94, choiceW[i], "{\"bodyControl\":\"" + ids[i] + "\"}", "body", ids[i]);
            ProductText(body, "Explanation", "双摇杆或头显代理身体倾角。\n选“无”时只用实体双杆。", 24, 190, 450, 74, 24);
            root.steering = ProductSlider(root, body, "倾角灵敏度", "steerSensitivity", "steer", 285);
            root.poleStrength = ProductSlider(root,body,"撑杖力度","poleStrength","pole_strength",400);
            root.poleStrength.minValue=.5f;root.poleStrength.maxValue=2;root.poleStrength.SetValueWithoutNotify(1);
            var reset=ProductButton(body,"恢复撑杖力度 1.00×",24,508,450,"update_settings","{\"poleStrength\":1}");
            reset.GetComponent<RectTransform>().sizeDelta=new Vector2(450,70);reset.GetComponent<PresentationButton>().label.rectTransform.sizeDelta=new Vector2(410,60);
            var audio = ProductPanel(settings, "Audio Settings", 1060, 174, 500, 586);
            ProductText(audio, "Title", "声音与触感", 24, 14, 450, 58, 34);
            root.haptics = ProductSlider(root, audio, "振动强度", "hapticIntensity", "haptics", 85);
            root.volume = ProductSlider(root, audio, "主音量", "masterVolume", "volume", 210);
            ProductChoice(audio, "开启语音", 24, 335, 210, "{\"voiceEnabled\":true}", "voice", "true");
            ProductChoice(audio, "关闭语音", 264, 335, 210, "{\"voiceEnabled\":false}", "voice", "false");
            ProductBind(root, audio, "microphone", 24, 423, 450, 48, 26);
            ProductButton(audio, "测试麦克风", 24, 496, 450, "test_microphone");

            var equipment = ReplaceProductScreen(root, "equipment");
            ProductHeading(equipment, "滑雪装备", "可切换的外观套装；实体杆长始终使用本次测量值");
            var equipmentIds = new[] { "all_mountain", "carving", "racing" };
            var descriptions = new[] { "宽容稳定的全山外形\n冰蓝、深蓝与暖金细节", "较宽的板头与弧线腰身\n适合展示压刃与刻滑姿态", "修长竞速外形与醒目饰线\n突出竞技模式的速度感" };
            for (int i = 0; i < 3; i++)
            {
                var card = ProductPanel(equipment, "Equipment " + equipmentIds[i], 20 + i * 525, 174, 490, 586);
                ProductText(card, "Name", PresentationRoot.EquipmentName(equipmentIds[i]), 28, 16, 434, 64, 34);
                var image = UiRect(card, "Actual equipment render", 28, 94, 434, 225).gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(P + "/Textures/Equipment-" + equipmentIds[i] + ".png"); image.preserveAspect = true; image.color = image.sprite ? Color.white : new Color(.12f, .24f, .32f);
                ProductText(card, "Description", descriptions[i], 28, 340, 434, 100, 27);
                var button = ProductButton(card, "使用这套装备", 28, 478, 434, "select_equipment", "{\"equipmentId\":\"" + equipmentIds[i] + "\"}");
                ProductMark(button, "equipment", equipmentIds[i]);
            }
            var menu = root.transform.Find("main_menu");
            var oldEntry = menu.Find("Equipment Entry"); if (oldEntry) Object.DestroyImmediate(oldEntry.gameObject);
            var entry = ProductPanel(menu, "Equipment Entry", 850, 280, 690, 166);
            ProductText(entry, "Eyebrow", "雪具工坊  /  EQUIPMENT", 26, 12, 620, 42, 25);
            ProductBind(root, entry, "equipment", 26, 64, 390, 64, 31);
            ProductButton(entry, "切换装备", 430, 64, 234, "navigate", "{\"screen\":\"equipment\"}");
            var skiing = root.transform.Find("skiing");
            var oldFeedback = skiing.Find("Body and pole feedback"); if (oldFeedback) Object.DestroyImmediate(oldFeedback.gameObject);
            var feedback = ProductPanel(skiing, "Body and pole feedback", 1220, 310, 340, 206);
            ProductBind(root, feedback, "body_source", 24, 10, 292, 38, 24);
            ProductBind(root, feedback, "body_angles", 24, 50, 292, 62, 24);
            ProductBind(root, feedback, "pole_contact", 24, 116, 292, 36, 23);
            ProductBind(root, feedback, "pole_force", 24, 158, 292, 36, 23);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) {
                text.text = text.text.Replace("转向灵敏度", "倾角灵敏度").Replace("左摇杆左右控制方向，自由转头观察。", "通过身体倾角与双杆动作控制转弯。");
            }
            root.bindings = root.bindings.Where(b => b.label).ToArray();
            root.selectionMarks = root.GetComponentsInChildren<SelectionMark>(true);
            // Preserve the prefab GUID and keep UI independent of camera, XR and gameplay components.
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, P + "/Prefabs/PresentationRoot.prefab");
        }

        static RectTransform ReplaceProductScreen(PresentationRoot root, string key)
        {
            foreach (var child in root.transform.Cast<Transform>().Where(t => t.name == key).ToArray()) Object.DestroyImmediate(child.gameObject);
            var rect = UiRect(root.transform, key, 0, 70, 1600, 760);
            root.screens = root.screens.Where(s => s.key != key).Concat(new[] { new PresentationRoot.Screen { key = key, view = rect.gameObject } }).ToArray();
            return rect;
        }
        static RectTransform ProductPanel(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = UiRect(parent, name, x, y, width, height); rect.gameObject.AddComponent<Image>().color = new Color(.063f, .141f, .212f, .98f); return rect;
        }
        static TMP_Text ProductText(Transform parent, string name, string text, float x, float y, float w, float h, float size)
        {
            var label = Label(parent, name, text, x, y, w, h, size, productFont); label.textWrappingMode = TextWrappingModes.Normal; return label;
        }
        static void ProductBind(PresentationRoot root, Transform parent, string key, float x, float y, float w, float h, float size)
        {
            var label = ProductText(parent, key, "", x, y, w, h, size); root.bindings = root.bindings.Concat(new[] { new PresentationRoot.Binding { key = key, label = label } }).ToArray();
        }
        static void ProductHeading(Transform parent, string title, string detail)
        {
            var panel = ProductPanel(parent, "Heading", 20, 0, 1540, 150);
            ProductText(panel, "Title", title, 32, 8, 1020, 80, 49); ProductText(panel, "Detail", detail, 34, 95, 1150, 45, 26);
            ProductButton(panel, "返回菜单", 1280, 32, 230, "return_to_menu");
        }
        static Transform ProductButton(Transform parent, string title, float x, float y, float width, string command, string payload = "{}", bool primary = false)
        {
            UiCommand(parent, title, x, y, width, command, productFont);
            var rect = parent.Find("Button - " + title); rect.GetComponent<CommandButton>().payload = payload;
            var button = rect.GetComponent<PresentationButton>(); button.primary = primary;
            var colors = button.colors; colors.normalColor = primary ? new Color(.54f, .78f, .88f) : new Color(.14f, .267f, .337f);
            colors.selectedColor = new Color(.22f, .39f, .48f); colors.disabledColor = new Color(.12f, .2f, .25f); colors.fadeDuration = .09f; button.colors = colors;
            button.label.fontSize = 28; return rect;
        }
        static void ProductChoice(Transform parent, string title, float x, float y, float w, string payload, string key, string value)
        {
            var button = ProductButton(parent, title, x, y, w, "update_settings", payload);
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(w, 70);
            button.GetComponent<PresentationButton>().label.rectTransform.sizeDelta = new Vector2(w - 40, 60);
            ProductMark(button, key, value);
        }
        static void ProductMark(Transform parent, string key, string value)
        {
            var mark = parent.gameObject.AddComponent<SelectionMark>(); mark.key = key; mark.value = value;
            var indicator = UiRect(parent, "Selected", 0, 0, 6, parent.GetComponent<RectTransform>().sizeDelta.y);
            indicator.gameObject.AddComponent<Image>().color = new Color(.54f, .78f, .88f); mark.indicator = indicator.gameObject;
        }
        static Slider ProductSlider(PresentationRoot root, Transform parent, string title, string field, string binding, float y)
        {
            ProductText(parent, title, title, 24, y, 310, 42, 27); ProductBind(root, parent, binding, 360, y, 110, 42, 26);
            var rect = UiRect(parent, "Slider - " + field, 24, y + 48, 450, 44); var slider = rect.gameObject.AddComponent<Slider>();
            var rail = UiRect(rect, "Rail", 0, 14, 450, 12); rail.gameObject.AddComponent<Image>().color = new Color(.22f, .34f, .42f);
            var fillArea = UiRect(rect, "Fill Area", 0, 14, 450, 12); var fill = UiRect(fillArea, "Fill", 0, 0, 450, 12); fill.gameObject.AddComponent<Image>().color = new Color(.54f, .78f, .88f);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handleArea = UiRect(rect, "Handle Area", 16, 0, 418, 44); var handle = UiRect(handleArea, "Handle", 0, 0, 32, 44);
            handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.up; handle.pivot = new Vector2(.5f, .5f); handle.sizeDelta = new Vector2(32, 0); handle.anchoredPosition = Vector2.zero;
            var image = handle.gameObject.AddComponent<Image>(); image.color = Color.white;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = image; slider.minValue = 0; slider.maxValue = 1;
            rect.gameObject.AddComponent<SettingSlider>().field = field; return slider;
        }
    }
}
