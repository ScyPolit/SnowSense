using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SnowSense.Presentation.Editor
{
    public static class PreviewProjectBootstrap
    {
        const string Root = "Assets/Presentation";
        const string FontPath = Root + "/Fonts/NotoSansSC-VF.ttf";
        const string FontAssetPath = Root + "/Fonts/NotoSansSC-Dynamic.asset";
        const string PipelinePath = Root + "/Settings/DesignPreviewPipeline.asset";
        const string RendererPath = Root + "/Settings/DesignPreviewRenderer.asset";
        const string ScenePath = Root + "/Scenes/DesignPreview.unity";
        const string DoneKey = "SnowSense.DesignPreview.Bootstrapped.v1";

        [MenuItem("SnowSense/Bootstrap Design Preview")]
        public static void Bootstrap()
        {
            try
            {
                Directory.CreateDirectory(Root + "/Settings");
                Directory.CreateDirectory(Root + "/Scenes");
                AssetDatabase.Refresh();

                EnsureChineseFont();
                EnsureUrp();
                EnsureScene(AssetDatabase.LoadAssetAtPath<Font>(FontPath));
                SessionState.SetBool(DoneKey, true);
                Debug.Log("[SnowSense] Design preview bootstrap completed: " + ScenePath);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                throw;
            }
        }

        static TMP_FontAsset EnsureChineseFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null && existing.atlasTextures != null && existing.atlasTextures.Length > 0 && existing.atlasTextures[0] != null)
                return existing;
            if (existing != null)
                AssetDatabase.DeleteAsset(FontAssetPath);

            EnsureTmpSettings();
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (source == null) throw new FileNotFoundException("Missing redistributable Chinese font", FontPath);

            var asset = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = "NotoSansSC-Dynamic";
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            asset.isMultiAtlasTexturesEnabled = true;
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        }

        static void EnsureTmpSettings()
        {
            if (TMP_Settings.instance != null && Shader.Find("TextMeshPro/Mobile/Distance Field") != null) return;

            var essentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            if (!File.Exists(essentials))
                throw new FileNotFoundException("TextMeshPro Essential Resources package is missing", essentials);

            AssetDatabase.ImportPackage(essentials, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (TMP_Settings.instance == null)
                throw new InvalidOperationException("Failed to import required TextMeshPro settings asset.");
        }

        static void EnsureUrp()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "DesignPreviewRenderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "DesignPreviewPipeline";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        static void EnsureScene(Font font)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "DesignPreview";

            var cameraGo = new GameObject("Preview Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.6f, -3.2f);
            cameraGo.transform.rotation = Quaternion.identity;
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("102436");

            var lightGo = new GameObject("Sun", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .94f, .82f);
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            var canvasGo = new GameObject("Design Preview Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1200, 700);
            canvasRect.localScale = Vector3.one * .0022f;
            canvasRect.position = new Vector3(0f, 1.6f, 0f);

            var panel = UiObject("Main Panel", canvasGo.transform, typeof(Image));
            Stretch(panel.GetComponent<RectTransform>(), 0, 0, 0, 0);
            panel.GetComponent<Image>().color = new Color(.035f, .09f, .13f, .94f);

            AddText("Preview Badge", panel.transform, "设计预览 · 非正式成绩", font, 26, Hex("8AC8E0"), new Vector2(64, -50), new Vector2(650, 50));
            AddText("Title", panel.transform, "雪境智感", font, 72, Hex("F1F5F7"), new Vector2(64, -130), new Vector2(700, 100));
            AddText("Subtitle", panel.transform, "雪岭初航  ·  ALPINE 01", font, 30, Hex("C9A66B"), new Vector2(68, -230), new Vector2(700, 60));

            AddButton(panel.transform, "选择模式", font, new Vector2(70, -340));
            AddButton(panel.transform, "滑雪赛道", font, new Vector2(70, -440));
            AddButton(panel.transform, "设置", font, new Vector2(70, -540));

            AddText("HUD", panel.transform, "32 km/h\n01:18.4\n旗门  6 / 12", font, 38, Hex("F1F5F7"), new Vector2(820, -180), new Vector2(300, 180));
            AddText("Coach", panel.transform, "● AI 教练 · 离线预览\n保持节奏，下一弯向左。", font, 26, Hex("8AC8E0"), new Vector2(730, -470), new Vector2(410, 120));

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = canvasGo;
        }

        static GameObject UiObject(string name, Transform parent, params Type[] components)
        {
            var go = new GameObject(name, components);
            go.transform.SetParent(parent, false);
            return go;
        }

        static void AddText(string name, Transform parent, string value, Font font, float size, Color color, Vector2 pos, Vector2 dimensions)
        {
            var go = UiObject(name, parent, typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = Mathf.RoundToInt(size);
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
        }

        static void AddButton(Transform parent, string label, Font font, Vector2 pos)
        {
            var go = UiObject(label + " Button", parent, typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(480, 76);
            go.GetComponent<Image>().color = new Color(.12f, .27f, .34f, .98f);
            AddText("Label", go.transform, label, font, 30, Hex("F1F5F7"), new Vector2(30, -15), new Vector2(420, 48));
        }

        static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}
