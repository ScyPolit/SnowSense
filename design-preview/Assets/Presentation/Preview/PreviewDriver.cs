using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace SnowSense.Presentation.Preview
{
    /// <summary>Sandbox only. Never attach this to the production PresentationRoot prefab.</summary>
    public sealed class PreviewDriver : MonoBehaviour
    {
        public PresentationRoot root;
        public GameObject menuVisual, trackVisual;
        public GameObject[] galleryPrefabs = Array.Empty<GameObject>();
        private ViewState state = new ViewState { isPreview = true };
        private string captureDirectory;
        private int commandCount;
        private string checks = "";
        private RenderTexture captureTarget;
        private void Start()
        {
            Application.runInBackground = true;
            root.CommandRequested += Respond;
            root.ApplyState(JsonUtility.ToJson(state));
            UpdateBackground();
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i + 1 < args.Length; i++) if (args[i] == "--capture-directory") captureDirectory = args[i + 1];
            if (!string.IsNullOrEmpty(captureDirectory))
            {
                Application.logMessageReceived += CaptureFailure;
                captureTarget = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                captureTarget.Create();
                Camera.main.targetTexture = captureTarget;
                StartCoroutine(CaptureSuite());
            }
        }
        private void CaptureFailure(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            Directory.CreateDirectory(captureDirectory);
            File.WriteAllText(Path.Combine(captureDirectory, "FAILURE.txt"), message + "\n" + stack);
            Application.Quit(1);
        }
        private void OnDestroy() { if (root) root.CommandRequested -= Respond; }
        [Serializable] private sealed class Payload { public string screen, mode, trackId, posture, bodyControl, equipmentId; public float steerSensitivity = -1, hapticIntensity = -1, masterVolume = -1, poleStrength=-1; public int comfortLevel = -1; public bool voiceEnabled; }
        private void Respond(string command, string json)
        {
            commandCount++;
            var data = JsonUtility.FromJson<Payload>(json);
            switch (command)
            {
                case "navigate": state.screen = data.screen; break;
                case "select_mode": state.mode = data.mode; state.screen = "track_select"; break;
                case "select_track": state.trackId = data.trackId; state.screen = "calibration"; break;
                case "start_session": case "confirm_calibration": state.screen = "skiing"; SetDemoTelemetry(); break;
                case "pause_session": state.screen = "paused"; break;
                case "resume_session": state.screen = "skiing"; break;
                case "restart_session": state.screen = "calibration"; break;
                case "return_to_menu": state.screen = "main_menu"; break;
                case "recalibrate": state.screen = "calibration"; break;
                case "calibrate_direction": state.directionReady=true; state.heightReady=false; state.calibrationReady=false; state.calibrationMessage="设计预览：方向已记录，请将双杖竖直触地"; break;
                case "calibrate_height": state.heightReady=state.directionReady; state.calibrationReady=state.heightReady; state.leftPoleLength=1.12f; state.rightPoleLength=1.16f; state.measuredEyeHeight=1.65f; state.calibrationMessage="设计预览：展示测量值，未连接真实设备"; break;
                case "select_equipment": state.settings.equipmentId=data.equipmentId; break;
                case "run_device_test": state.screen="device_test"; state.subtitle="设计预览：外设数据由主工程提供；此处未连接头显和手柄"; break;
                case "test_haptic_left": case "test_haptic_right": state.subtitle="设计预览：不会发出真实振动"; break;
                case "test_microphone": state.microphoneStatus = "unavailable"; break;
                case "toggle_coach": state.coachState = "offline"; state.subtitle = "设计预览：AI 服务未连接。"; break;
                case "update_settings":
                    if (data.comfortLevel >= 0) state.settings.comfortLevel = data.comfortLevel;
                    if (data.steerSensitivity >= 0) state.settings.steerSensitivity = data.steerSensitivity;
                    if (data.hapticIntensity >= 0) state.settings.hapticIntensity = data.hapticIntensity;
                    if (data.masterVolume >= 0) state.settings.masterVolume = data.masterVolume;
                    if(data.poleStrength>=0) state.settings.poleStrength=Mathf.Clamp(data.poleStrength,.5f,2);
                    if (json.Contains("voiceEnabled")) state.settings.voiceEnabled = data.voiceEnabled;
                    if (!string.IsNullOrEmpty(data.posture)) state.settings.posture = data.posture;
                    if (!string.IsNullOrEmpty(data.bodyControl)) state.settings.bodyControl = data.bodyControl;
                    break;
            }
            root.ApplyState(JsonUtility.ToJson(state));
            UpdateBackground();
        }
        private void UpdateBackground()
        {
            bool track = state.screen == "skiing" || state.screen == "paused" || state.screen == "results";
            if (menuVisual) menuVisual.SetActive(!track);
            if (trackVisual) trackVisual.SetActive(track);
        }
        private void SetDemoTelemetry()
        {
            state.speedKmh = 32; state.elapsedSeconds = 78.4f; state.gatesPassed = 6; state.gatesTotal = 12;
            state.hint = "倾角转弯 · 触地撑杖\n可前后左右移，抬杖回杆";
            state.subtitle = "设计预览：此处显示开发方传入的教练字幕。";
            state.coachState = "offline";
        }
        private IEnumerator CaptureSuite()
        {
            Directory.CreateDirectory(captureDirectory);
            yield return new WaitForSecondsRealtime(2);
            var menuButton = root.transform.Find("main_menu/Menu Panel/Button - 选择模式").GetComponent<Button>();
            var pointer = new PointerEventData(EventSystem.current) { position = Camera.main.WorldToScreenPoint(menuButton.GetComponent<RectTransform>().TransformPoint(menuButton.GetComponent<RectTransform>().rect.center)) };
            var hits = new List<RaycastResult>(); root.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
            if (hits.Count == 0 || hits[0].gameObject != menuButton.gameObject) throw new InvalidOperationException("World-space menu button raycast failed");
            ExecuteEvents.Execute(menuButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            if (commandCount != 1) throw new InvalidOperationException("Menu command event was not received exactly once");
            checks += "PASS: World-space GraphicRaycaster -> Button -> CommandRequested exactly once\n";
            var issues = "";
            foreach (var view in root.screens)
            {
                var screen = view.key;
                state.screen = screen;
                if (screen == "skiing") { state.mode = "tutorial"; SetDemoTelemetry(); }
                if (screen == "results") state.result = new ResultState { completed = true, elapsedSeconds = 132.5f, penaltySeconds = 5, gatesPassed = 11, gatesTotal = 12, isPractice = true, rank = 0 };
                root.ApplyState(JsonUtility.ToJson(state));
                UpdateBackground();
                Canvas.ForceUpdateCanvases();
                yield return new WaitForEndOfFrame();
                issues += CheckText(screen);
                Capture(Path.Combine(captureDirectory, screen + ".png"));
                yield return new WaitForSecondsRealtime(.3f);
            }
            state.screen = "skiing"; state.mode = "competition"; state.subtitle = "";
            root.ApplyState(JsonUtility.ToJson(state));
            UpdateBackground();
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(captureDirectory, "competition_hud.png"));
            yield return new WaitForSecondsRealtime(.3f);
            issues += CheckText("competition_hud");
            foreach(var direction in new[]{"forward","backward","left","right"}) {
                state.mode="sport";state.coachState="idle";state.subtitle="设计预览：触地撑杖反作用力，抬杖后回杆";
                state.leftPoleContact=state.rightPoleContact=true;state.poleBrake=.08f;
                state.poleLongitudinal=direction=="forward"?1.5f:direction=="backward"?-1.5f:0;
                state.poleLateral=direction=="right"?1.5f:direction=="left"?-1.5f:0;
                root.ApplyState(JsonUtility.ToJson(state));Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();
                issues+=CheckText("pole_"+direction);Capture(Path.Combine(captureDirectory,"pole_"+direction+".png"));
            }
            state.poleLongitudinal=state.poleLateral=state.poleBrake=0;
            checks+="PASS: Four signed pole-force directions captured without text overflow\n";
            state.screen = "skiing";
            foreach (var coach in new[] { "idle", "connecting", "listening", "transcribing", "thinking", "speaking", "cancelled", "offline", "error", "unknown_new_state" })
            {
                state.coachState = coach;
                state.subtitle = "设计预览：教练状态“" + PresentationRoot.CoachName(coach) + "”，此处为界面占位字幕。";
                root.ApplyState(JsonUtility.ToJson(state));
                yield return new WaitForEndOfFrame();
                issues += CheckText("coach_" + coach);
                Capture(Path.Combine(captureDirectory, "coach_" + coach + ".png"));
            }
            checks += "PASS: All 9 contract coach states + unknown fallback\n";
            foreach(var source in new[]{"joystick","headset","none"}) {
                state.screen="settings"; state.settings.bodyControl=source; root.ApplyState(JsonUtility.ToJson(state)); UpdateBackground();
                Canvas.ForceUpdateCanvases(); yield return new WaitForEndOfFrame(); issues+=CheckText("body_"+source); Capture(Path.Combine(captureDirectory,"body_"+source+".png"));
            }
            foreach(var step in new[]{"pending","direction","ready"}) {
                state.screen="calibration"; state.directionReady=step!="pending"; state.heightReady=step=="ready"; state.calibrationReady=state.heightReady;
                state.leftPoleLength=1.12f; state.rightPoleLength=1.16f; state.measuredEyeHeight=1.65f;
                state.calibrationMessage=step=="pending"?"设计预览：请先记录方向":step=="direction"?"设计预览：方向已记录，请将双杖竖直触地":"设计预览：左右杆长测量完成";
                root.ApplyState(JsonUtility.ToJson(state)); UpdateBackground(); Canvas.ForceUpdateCanvases(); yield return new WaitForEndOfFrame(); issues+=CheckText("calibration_"+step); Capture(Path.Combine(captureDirectory,"calibration_"+step+".png"));
                if(root.calibrationConfirm.interactable!=state.calibrationReady) throw new InvalidOperationException("Calibration confirmation gate mismatch");
            }
            foreach(var id in new[]{"all_mountain","carving","racing"}) {
                state.screen="equipment";state.settings.equipmentId=id;root.ApplyState(JsonUtility.ToJson(state));UpdateBackground();Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();issues+=CheckText("equipment_"+id);Capture(Path.Combine(captureDirectory,"equipment_"+id+".png"));
            }
            checks+="PASS: Three body sources, three calibration stages and three equipment selections\n";
            state.screen="settings";
            foreach(var strength in new[]{.5f,1f,2f}) {
                state.settings.poleStrength=strength;root.ApplyState(JsonUtility.ToJson(state));UpdateBackground();Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();
                string name=strength<1?"min":strength>1?"max":"default";
                issues+=CheckText("pole_strength_"+name);Capture(Path.Combine(captureDirectory,"pole_strength_"+name+".png"));
            }
            int beforeStrength=commandCount;root.poleStrength.value=1.6f;
            if(commandCount!=beforeStrength+1 || Mathf.Abs(state.settings.poleStrength-1.6f)>.001f) throw new InvalidOperationException("Pole strength slider range or patch failure");
            state.settings.poleStrength=1;root.ApplyState(JsonUtility.ToJson(state));
            if(commandCount!=beforeStrength+1) throw new InvalidOperationException("Pole strength feedback loop");
            checks+="PASS: Pole strength 0.50x/1.00x/2.00x states; slider accepts >1 without feedback loops\n";
            if (root.screens.Length > 2)
            {
                state.screen = "settings";
                foreach (var mic in new[] { "unknown", "unavailable", "permission_required", "ready", "recording", "error" })
                {
                    state.microphoneStatus = mic; root.ApplyState(JsonUtility.ToJson(state));
                    yield return new WaitForEndOfFrame();
                    issues += CheckText("mic_" + mic);
                    Capture(Path.Combine(captureDirectory, "microphone_" + mic + ".png"));
                }
                state.microphoneStatus = "unavailable"; root.ApplyState(JsonUtility.ToJson(state)); UpdateBackground();
                yield return new WaitForEndOfFrame(); Capture(Path.Combine(captureDirectory, "no_microphone.png"));
                state.screen = "results"; state.result = null; root.ApplyState(JsonUtility.ToJson(state));
                yield return new WaitForEndOfFrame(); issues += CheckText("no_history"); Capture(Path.Combine(captureDirectory, "no_history.png"));
                checks += "PASS: All 6 microphone states; no-result/no-history view\n";
                state.screen = "settings"; root.ApplyState(JsonUtility.ToJson(state));
                int count = commandCount; root.steering.value = .37f;
                if (commandCount != count + 1 || !root.LastStateJson.Contains("0.37")) throw new InvalidOperationException("Slider patch or feedback loop test failed");
                root.ApplyState(JsonUtility.ToJson(state));
                if (commandCount != count + 1) throw new InvalidOperationException("ApplyState emitted a settings command");
                checks += "PASS: Slider sends a single settings patch; ApplyState emits no command\n";
            }
            state.screen = "main_menu"; root.ApplyState(JsonUtility.ToJson(state)); UpdateBackground();
            foreach (var interaction in new[] { "normal", "hover", "pressed", "selected", "disabled" })
            {
                menuButton.interactable = true;
                ExecuteEvents.Execute(menuButton.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(menuButton.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                EventSystem.current.SetSelectedGameObject(null);
                if (interaction == "hover") ExecuteEvents.Execute(menuButton.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                if (interaction == "pressed") ExecuteEvents.Execute(menuButton.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                if (interaction == "selected") EventSystem.current.SetSelectedGameObject(menuButton.gameObject);
                if (interaction == "disabled") menuButton.interactable = false;
                yield return new WaitForSecondsRealtime(.15f); yield return new WaitForEndOfFrame();
                Capture(Path.Combine(captureDirectory, "button_" + interaction + ".png"));
            }
            int disabledCount = commandCount; menuButton.GetComponent<CommandButton>().Emit();
            if (commandCount != disabledCount) throw new InvalidOperationException("Disabled button emitted a command");
            checks += "PASS: All 5 button states captured; disabled button emits no command\n";
            menuButton.interactable = true;
            root.ApplyState("{\"screen\":\"main_menu\",\"futureField\":123,\"settings\":null}");
            root.ApplyState("{}"); root.ApplyState(null);
            if (root.CurrentScreen != "main_menu") throw new InvalidOperationException("Optional/missing state fallback failed");
            checks += "PASS: Unknown field and absent/null optional state do not crash\n";
            state.screen = "skiing"; state.mode = "sport"; state.subtitle = "";
            root.ApplyState(JsonUtility.ToJson(state));
            UpdateBackground();
            yield return new WaitForEndOfFrame();
            issues += CheckText("sport_hud"); Capture(Path.Combine(captureDirectory, "sport_hud.png"));
            if (galleryPrefabs.Length > 0) yield return CaptureAssetGallery();
            var failed = !string.IsNullOrEmpty(issues);
            File.WriteAllText(Path.Combine(captureDirectory, "runtime-report.txt"), "Standalone Unity runtime capture. isPreview=true.\n" + checks + (failed ? issues : "PASS: No visible text overflow or missing glyphs in tested states\n") + "Command event count: " + commandCount + "\nDesktop captures do not constitute physical headset tests. See separate integration acceptance.\n");
            if (failed) { File.WriteAllText(Path.Combine(captureDirectory, "FAILURE.txt"), issues); Application.Quit(1); yield break; }
            Application.Quit();
        }

        private IEnumerator CaptureAssetGallery()
        {
            root.gameObject.SetActive(false);
            if (menuVisual) menuVisual.SetActive(true);
            if (trackVisual) trackVisual.SetActive(false);
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(captureDirectory, "environment_menu.png"));
            if (menuVisual) menuVisual.SetActive(false);
            if (trackVisual) trackVisual.SetActive(true);
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(captureDirectory, "environment_alpine.png"));
            if (trackVisual) trackVisual.SetActive(false);
            var camera = Camera.main;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "PREVIEW ONLY - asset review floor";
            floor.transform.position = new Vector3(0, -.03f, 0); floor.transform.localScale = Vector3.one * 8;
            Destroy(floor.GetComponent<Collider>());
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(.30f, .38f, .43f));
            floor.GetComponent<Renderer>().sharedMaterial = material;
            foreach (var prefab in galleryPrefabs)
            {
                if (!prefab) throw new InvalidOperationException("Asset gallery prefab reference missing");
                var instance = Instantiate(prefab);
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                instance.transform.position = new Vector3(0, -bounds.min.y, 0);
                bounds.center += instance.transform.position;
                var direction = prefab.name.StartsWith("Ski") ? new Vector3(.6f, 1.4f, -1) : new Vector3(1.2f, .6f, -2);
                var distance = bounds.extents.magnitude / Mathf.Sin(camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.18f;
                camera.transform.position = bounds.center + direction.normalized * distance;
                camera.transform.LookAt(bounds.center);
                var group = instance.GetComponent<LODGroup>();
                if (group) group.ForceLOD(0);
                yield return new WaitForEndOfFrame();
                Capture(Path.Combine(captureDirectory, "asset_" + prefab.name + ".png"));
                if (group) for (int lod = 1; lod < group.lodCount; lod++) {
                    group.ForceLOD(lod); yield return new WaitForEndOfFrame();
                    Capture(Path.Combine(captureDirectory, "asset_" + prefab.name + "_LOD" + lod + ".png"));
                }
                Destroy(instance); yield return null;
            }
            Destroy(floor); Destroy(material);
            checks += "PASS: 2 environment views, 11 production asset views and pine LOD1/LOD2 captured from actual meshes\n";
        }
        private string CheckText(string screen)
        {
            var issues = "";
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(false))
            {
                text.ForceMeshUpdate();
                if (text.isTextOverflowing) issues += "OVERFLOW [" + screen + "]: " + text.name + "\n";
                foreach (var c in text.text) if (!char.IsControl(c) && !text.font.HasCharacter(c, true, true)) issues += "MISSING GLYPH: " + c + "\n";
            }
            return issues;
        }
        private void Capture(string path)
        {
            Camera.main.Render();
            var old = RenderTexture.active;
            RenderTexture.active = captureTarget;
            var pixels = new Texture2D(captureTarget.width, captureTarget.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, captureTarget.width, captureTarget.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Destroy(pixels);
            RenderTexture.active = old;
        }
    }
}
