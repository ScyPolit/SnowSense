using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowSense.Coach;
using SnowSense.Core;
using SnowSense.Gameplay;
using SnowSense.Haptics;
using SnowSense.Input;
using SnowSense.Presentation;
using SnowSense.Track;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace SnowSense.Editor
{
    public static partial class IntegratedBuild
    {
        const string Scene = "Assets/SnowSense/Scenes/SnowSenseIntegrated.unity";
        const string P = "Assets/Presentation";
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/SnowSense/Settings"); Directory.CreateDirectory("Assets/SnowSense/Scenes"); AssetDatabase.Refresh();
            if (TMP_Settings.instance == null || !Shader.Find("TextMeshPro/Mobile/Distance Field"))
            {
                AssetDatabase.ImportPackage(Path.GetFullPath("tmp-essential.unitypackage"), false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            if (!AssetDatabase.LoadAssetAtPath<EquipmentCatalog>("Assets/SnowSense/Settings/EquipmentCatalog.asset")) ResortArtBuilder.Build();
            ConfigureRendering(); ConfigureXR();
            PlayerSettings.companyName = "SnowSense"; PlayerSettings.productName = "雪境智感"; PlayerSettings.bundleVersion = "0.6.2";
            PlayerSettings.Android.bundleVersionCode = 602;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.snowsense.ski");
            PlayerSettings.runInBackground = true; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
            var serialized = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var inputMode = serialized.FindProperty("activeInputHandler"); if (inputMode != null) { inputMode.intValue = 1; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            CreateScene(); AssetDatabase.SaveAssets();
        }
        static void ConfigureRendering()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/SnowSense/Settings/IntegratedURP.asset");
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer, "Assets/SnowSense/Settings/IntegratedRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(pipeline, "Assets/SnowSense/Settings/IntegratedURP.asset");
            }
            bool android = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            pipeline.msaaSampleCount = 4; pipeline.renderScale = android ? 1 : 1.1f; pipeline.shadowDistance = android ? 55 : 100; pipeline.supportsHDR = false;
            pipeline.mainLightShadowmapResolution = android ? 2048 : 4096; pipeline.shadowCascadeCount = android ? 2 : 4;
            pipeline.shadowNormalBias = .6f; pipeline.shadowDepthBias = .7f;
            pipeline.supportsCameraDepthTexture = false; pipeline.supportsCameraOpaqueTexture = false;
            GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = pipeline; QualitySettings.vSyncCount = 0;
            var renderGraph = GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>();
            if (renderGraph != null) renderGraph.enableRenderCompatibilityMode = true;
            EditorUtility.SetDirty(pipeline);
        }
        static void ConfigureXR()
        {
            OpenXRPreload.Register();
            XRGeneralSettingsPerBuildTarget perTarget;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget))
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/SnowSense/Settings/XRSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var general = perTarget.SettingsForBuildTarget(group); general.InitManagerOnStart = true;
                if (!XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group)) throw new Exception("Could not assign OpenXR loader " + group);
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                FeatureHelpers.RefreshFeatures(group);
                settings.renderMode = group == BuildTargetGroup.Android ? OpenXRSettings.RenderMode.MultiPass : OpenXRSettings.RenderMode.SinglePassInstanced;
                foreach (var feature in settings.GetFeatures())
                {
                    var name = feature.GetType().Name;
                    if (feature is OpenXRInteractionFeature)
                        feature.enabled = group == BuildTargetGroup.Android ? name == "PICO4ControllerProfile" || name == "KHRSimpleControllerProfile" : name == "OculusTouchControllerProfile" || name == "ValveIndexControllerProfile" || name == "HTCViveControllerProfile" || name == "KHRSimpleControllerProfile";
                    else if (name == "PICOFeature") feature.enabled = group == BuildTargetGroup.Android;
                    EditorUtility.SetDirty(feature);
                }
                EditorUtility.SetDirty(settings); EditorUtility.SetDirty(general); EditorUtility.SetDirty(general.Manager);
            }
            EditorUtility.SetDirty(perTarget);
        }
        static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var systems = new GameObject("SnowSense Systems");
            var haptics = systems.AddComponent<HapticPolicy>(); var coach = systems.AddComponent<CoachClient>(); var race = systems.AddComponent<GateRace>(); var app = systems.AddComponent<AppController>();
            var ui = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/PresentationRoot.prefab"))).GetComponent<PresentationRoot>();
            // Save plain objects: saving a connected instance back onto itself can retain orphaned added overrides.
            PrefabUtility.UnpackPrefabInstance(ui.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            AddProductUi(ui);
            var audio=systems.AddComponent<SnowAudioDirector>();audio.clips=Directory.GetFiles("Assets/SnowSense/Audio","*.wav").Select(path=>AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\','/'))).Where(clip=>clip).ToArray();
            var track = new GameObject("TrackRoot"); var builder = track.AddComponent<ProceduralTrackBuilder>();
            builder.SetMaterial(AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/Snow02-URP.mat")); builder.gateVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/GateVisual.prefab");
            var alpine = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/Alpine01Visual.prefab")); alpine.transform.SetParent(track.transform, false);
            var menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/MainMenuVisual.prefab"));
            var skier = new GameObject("Skier XR Origin"); skier.transform.position = new Vector3(0, .12f, 0);
            var cc = skier.AddComponent<CharacterController>(); cc.height = 1.7f; cc.radius = .32f; cc.center = new Vector3(0, .85f, 0); cc.stepOffset = .25f; cc.minMoveDistance=0;
            var input = skier.AddComponent<SkiInputReader>(); var motor = skier.AddComponent<SkiMotor>(); var xr = skier.AddComponent<XRDeviceBridge>(); xr.presentation = ui; xr.haptics = haptics;
            var origin = skier.AddComponent<XROrigin>(); origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            var offset = new GameObject("Camera Floor Offset"); offset.transform.SetParent(skier.transform, false); origin.CameraFloorOffsetObject = offset;
            var cameraObject = new GameObject("XR Head Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData)); cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(offset.transform, false); cameraObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            var camera = cameraObject.GetComponent<Camera>(); camera.nearClipPlane = .06f; camera.farClipPlane = 1800; camera.fieldOfView = 65; origin.Camera = camera; xr.headCamera = camera;
            var pose = cameraObject.AddComponent<TrackedPoseDriver>(); pose.positionInput = new InputActionProperty(new InputAction("Head Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            pose.rotationInput = new InputActionProperty(new InputAction("Head Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            pose.trackingStateInput = new InputActionProperty(new InputAction("Head Tracking", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer")); xr.poseDriver = pose;
            xr.leftHand = Hand(offset.transform, xr, ui.GetComponent<Canvas>(), true); xr.rightHand = Hand(offset.transform, xr, ui.GetComponent<Canvas>(), false);
            var poles = skier.AddComponent<PoleSkiController>(); poles.devices = xr; poles.haptics = haptics;
            poles.leftVisual = xr.leftHand.GetChild(0); poles.rightVisual = xr.rightHand.GetChild(0);
            var equipment = skier.AddComponent<EquipmentRig>(); equipment.devices = xr; equipment.poles = poles;
            equipment.catalog = AssetDatabase.LoadAssetAtPath<EquipmentCatalog>("Assets/SnowSense/Settings/EquipmentCatalog.asset");
            var snowFeedback = skier.AddComponent<SkiSnowFeedback>();
            snowFeedback.dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/SnowDust.mat");
            snowFeedback.trailMaterial = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/SnowTrail.mat");
            var effects = systems.AddComponent<ComfortEffects>(); effects.app = app; effects.input = input; effects.motor = motor;
            var overlay = GameObject.CreatePrimitive(PrimitiveType.Quad); overlay.name = "Comfort vignette and transition"; UnityEngine.Object.DestroyImmediate(overlay.GetComponent<Collider>());
            overlay.transform.SetParent(cameraObject.transform, false); overlay.transform.localPosition = new Vector3(0, 0, .12f); overlay.transform.localScale = new Vector3(1, 1, 1);
            var overlayMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnowSense/Settings/ComfortOverlay.mat");
            if (!overlayMaterial) { overlayMaterial = new Material(Shader.Find("SnowSense/Comfort Overlay")); AssetDatabase.CreateAsset(overlayMaterial, "Assets/SnowSense/Settings/ComfortOverlay.mat"); }
            effects.overlay = overlay.GetComponent<MeshRenderer>(); effects.overlay.sharedMaterial = overlayMaterial; effects.overlay.shadowCastingMode = ShadowCastingMode.Off; effects.overlay.receiveShadows = false;
            for (int i = -1; i <= 1; i += 2)
            {
                var ski = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/SkiVisual.prefab")); ski.transform.SetParent(skier.transform, false); ski.transform.localPosition = new Vector3(i * .14f, .015f, .22f);
                if (i < 0) equipment.leftSki = ski.transform; else equipment.rightSki = ski.transform;
            }
            var spawn = new GameObject("SkiSpawn"); spawn.transform.SetParent(track.transform, false); spawn.transform.localPosition = new Vector3(0, .12f, 0);
            app.Configure(ui, motor, input, race, haptics, coach, spawn.transform);
            var binding = systems.AddComponent<WorldPresentationBinding>(); binding.presentation = ui; binding.skier = skier.transform; binding.head = camera; binding.devices = xr; binding.trackRoot = track; binding.menuVisual = menu;
            ui.GetComponent<Canvas>().worldCamera = camera;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var sun = new GameObject("Sun", typeof(Light)); var light = sun.GetComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.18f; light.color = new Color(1, .945f, .87f); light.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(32, -32, 0);
            RenderSettings.sun = light; RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/AlpineSky.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.7f, .79f, .86f); RenderSettings.ambientEquatorColor = new Color(.55f, .64f, .72f); RenderSettings.ambientGroundColor = new Color(.35f, .44f, .53f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .0009f; RenderSettings.fogColor = new Color(.67f, .77f, .82f);
            EditorSceneManager.SaveScene(scene, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }
        static Transform Hand(Transform parent, XRDeviceBridge xr, Canvas canvas, bool left)
        {
            var hand = new GameObject(left ? "Left Hand" : "Right Hand"); hand.transform.SetParent(parent, false);
            var pole = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Prefabs/PoleVisual.prefab")); pole.transform.SetParent(hand.transform, false);
            var line = hand.AddComponent<LineRenderer>(); line.positionCount = 2; line.startWidth = .004f; line.endWidth = .002f; line.useWorldSpace = true; line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/Equipment-Ice.mat");
            var ray = hand.AddComponent<ControllerUiRay>(); ray.devices = xr; ray.canvas = canvas; ray.left = left; ray.line = line;
            return hand.transform;
        }
        static void AddDeviceTest(PresentationRoot root)
        {
            if (root.screens.Any(s => s.key == "device_test")) return;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(P + "/Fonts/NotoSansSC-Dynamic.asset");
            var panel = UiRect(root.transform, "device_test", 50, 70, 1500, 760); panel.gameObject.AddComponent<Image>().color = new Color(.063f, .141f, .212f, .99f);
            Label(panel, "Title", "外设自检", 40, 15, 1200, 100, 53, font);
            Label(panel, "Help", "移动双手，按 X/Y、A/B 和扳机，观察计数。振动需本人确认。", 40, 119, 1420, 62, 28, font);
            var data = Label(panel, "Live Device Data", "等待设备数据", 40, 200, 1420, 360, 29, font); data.textWrappingMode = TextWrappingModes.Normal;
            var bindings = root.bindings.ToList(); bindings.Add(new PresentationRoot.Binding { key = "subtitle", label = data }); root.bindings = bindings.ToArray();
            var toast = UiRect(root.transform, "Service status toast", 90, 840, 1420, 60); toast.gameObject.AddComponent<Image>().color = new Color(.063f, .141f, .212f, .98f); toast.GetComponent<Image>().raycastTarget = false;
            var status = Label(toast, "Status", "", 20, 0, 1380, 60, 27, font); status.enableAutoSizing = true; status.fontSizeMin = 22; status.fontSizeMax = 27;
            status.textWrappingMode = TextWrappingModes.Normal; status.overflowMode = TextOverflowModes.Ellipsis;
            bindings.Add(new PresentationRoot.Binding { key = "subtitle", label = status }); root.bindings = bindings.ToArray(); root.statusToast = toast.gameObject;
            UiCommand(panel, "左手振动", 40, 630, 430, "test_haptic_left", font);
            UiCommand(panel, "右手振动", 530, 630, 430, "test_haptic_right", font);
            UiCommand(panel, "返回菜单", 1020, 630, 430, "return_to_menu", font);
            var screens = root.screens.ToList(); screens.Add(new PresentationRoot.Screen { key = "device_test", view = panel.gameObject }); root.screens = screens.ToArray(); panel.gameObject.SetActive(false);
            // Scene override extends the existing settings page without changing the v002 source prefab.
            var comfort = root.transform.Find("settings/Comfort Settings"); var old = comfort.Find("Button - 重新校准");
            if (old) { var r = old.GetComponent<RectTransform>(); r.sizeDelta = new Vector2(318, 70); old.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(204, 54); }
            UiCommand(comfort, "外设自检", 374, 496, 318, "run_device_test", font);
        }
        static RectTransform UiRect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static TMP_Text Label(Transform parent, string name, string text, float x, float y, float w, float h, float size, TMP_FontAsset font)
        {
            var r = UiRect(parent, name, x, y, w, h); var label = r.gameObject.AddComponent<TextMeshProUGUI>(); label.font = font; label.text = text; label.fontSize = size; label.color = new Color(.945f, .961f, .969f); label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; label.alignment = TextAlignmentOptions.MidlineLeft; return label;
        }
        static void UiCommand(Transform parent, string title, float x, float y, float width, string command, TMP_FontAsset font)
        {
            var r = UiRect(parent, "Button - " + title, x, y, width, 80); var image = r.gameObject.AddComponent<Image>(); image.color = Color.white;
            var button = r.gameObject.AddComponent<PresentationButton>(); button.targetGraphic = image;
            var colors = button.colors; colors.normalColor = new Color(.14f, .267f, .337f); colors.highlightedColor = new Color(.24f, .42f, .50f); colors.pressedColor = new Color(.79f, .65f, .42f); button.colors = colors;
            button.label = Label(r, "Label", title, 20, 5, width - 40, 70, 30, font); button.label.alignment = TextAlignmentOptions.Midline;
            var cb = r.gameObject.AddComponent<CommandButton>(); cb.command = command;
        }
        public static void BuildWindows()
        {
            Prepare(); Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SnowSense.exe");
        }
        public static void BuildAndroid()
        {
            Prepare(); Build(BuildTarget.Android, "Builds/Android/SnowSense.apk");
        }
        static void Build(BuildTarget target, string destination)
        {
            var path = Path.GetFullPath(destination); Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = target, options = BuildOptions.Development });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Integrated build failed: " + report.summary.result);
            Debug.Log("[SnowSense] Integrated build succeeded: " + path);
        }
    }
}
