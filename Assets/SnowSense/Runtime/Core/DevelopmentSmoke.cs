#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SnowSense.Gameplay;
using SnowSense.Input;
using SnowSense.Presentation;
using SnowSense.Track;
using UnityEngine;

namespace SnowSense.Core
{
    // Explicit command-line acceptance runner. It never runs during a normal demo.
    public sealed class DevelopmentSmoke : MonoBehaviour
    {
        [Serializable] private sealed class Check { public string name; public bool passed; public string detail; }
        [Serializable] private sealed class Report { public string kind = "automated desktop gameplay, not physical XR acceptance"; public List<Check> checks = new(); }
        private readonly Report report = new();
        private string directory;
        private AppController app;
        private PresentationRoot ui;
        private SkiMotor motor;
        private SkiInputReader input;
        private ProceduralTrackBuilder track;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--integration-smoke") >= 0)
                new GameObject("Explicit automated acceptance runner").AddComponent<DevelopmentSmoke>();
        }
        private void CheckThat(string name, bool passed, string detail = "")
        {
            report.checks.Add(new Check { name = name, passed = passed, detail = detail });
            Debug.Log("[Acceptance] " + name + ": " + (passed ? "PASS " : "FAIL ") + detail);
        }
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int flag = Array.IndexOf(args, "--evidence-directory");
            directory = flag >= 0 && flag + 1 < args.Length ? args[flag + 1] : Path.Combine(Application.persistentDataPath, "automated-acceptance");
            Directory.CreateDirectory(directory);
            if (Array.IndexOf(args, "--offline-coach-probe") >= 0)
            {
                var coach = FindFirstObjectByType<SnowSense.Coach.CoachClient>();
                coach.UseAcceptanceEndpoint("http://127.0.0.1:65001/coach"); coach.Ask("offline connection acceptance", "{}");
                float until = Time.realtimeSinceStartup + 6;
                while (coach.State != SnowSense.Coach.CoachState.Offline && Time.realtimeSinceStartup < until) yield return null;
                bool failedClearly = coach.State == SnowSense.Coach.CoachState.Offline || coach.State == SnowSense.Coach.CoachState.Error;
                CheckThat("unreachable_coach_explicit_failure", failedClearly && (coach.LastResponseCode <= 0 || coach.LastResponseCode >= 400), "state=" + coach.State + ", HTTP=" + coach.LastResponseCode);
            }
            var manager = UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;
            if (manager != null && manager.activeLoader != null) { manager.StopSubsystems(); manager.DeinitializeLoader(); }
            var xr = FindFirstObjectByType<XRDeviceBridge>();
            if (xr) { if (xr.poseDriver) xr.poseDriver.enabled = false; Destroy(xr); }
            if (Camera.main) { Camera.main.transform.localPosition = new Vector3(0,1.65f,0); Camera.main.transform.localRotation = Quaternion.identity; }
            yield return new WaitForSecondsRealtime(2);
            app = FindFirstObjectByType<AppController>(); ui = FindFirstObjectByType<PresentationRoot>(); motor = FindFirstObjectByType<SkiMotor>(); input = FindFirstObjectByType<SkiInputReader>(); track = FindFirstObjectByType<ProceduralTrackBuilder>(FindObjectsInactive.Include);
            CheckThat("integrated_scene_references", app && ui && motor && input && track);
            if (!app || !ui || !motor || !input || !track) { Finish(); yield break; }
            input.probeEnabled = true;
            Capture("integrated-main-menu");
            if (Array.IndexOf(args,"--network-only") >= 0) { Finish(); yield break; }
            var initialSettings = JsonUtility.ToJson(app.State.settings);
            ui.RequestCommand("update_settings", "{\"masterVolume\":2,\"hapticIntensity\":-1,\"steerSensitivity\":2,\"comfortLevel\":9}");
            CheckThat("settings_clamped", app.State.settings.masterVolume == 1 && app.State.settings.steerSensitivity == 1 && app.State.settings.comfortLevel == 2);
            app.State.settings = JsonUtility.FromJson<AppSettings>(initialSettings);
            ui.RequestCommand("update_settings", "{}");
            TestGateRules();
            foreach (var mode in new[] { "sport", "tutorial", "competition" })
            {
                ui.RequestCommand("select_mode", "{\"mode\":\"" + mode + "\"}");
                CheckThat(mode + "_mode_selection", app.State.screen == AppScreen.TrackSelect);
                ui.RequestCommand("select_track", "{\"trackId\":\"alpine_01\"}");
                CheckThat(mode + "_calibration", app.State.screen == AppScreen.Calibration);
                ui.RequestCommand("confirm_calibration");
                yield return new WaitForSecondsRealtime(.8f);
                ui.RequestCommand("pause_session");
                var beforePause = motor.transform.position;
                yield return new WaitForSecondsRealtime(.15f);
                CheckThat(mode + "_pause_stops_motion", app.State.screen == AppScreen.Paused && Vector3.Distance(beforePause, motor.transform.position) < .001f);
                ui.RequestCommand("resume_session");
                Time.timeScale = 5;
                float start = Time.realtimeSinceStartup;
                bool captured = false, brakeTested = false, poleTested = false;
                float brakingSince = -1;
                while (app.State.screen == AppScreen.Skiing && Time.realtimeSinceStartup - start < 50)
                {
                    var position = motor.transform.position;
                    Vector3 target = track.Layout.finish.Position;
                    foreach (var gate in track.Layout.gates) if (gate.Position.z > position.z + 2) { target = gate.Position; break; }
                    var delta = target - position; delta.y = 0;
                    float heading = Mathf.Atan2(delta.x, Mathf.Max(2, delta.z)) * Mathf.Rad2Deg;
                    input.probeSteer = Mathf.Clamp(Mathf.DeltaAngle(motor.transform.eulerAngles.y, heading) / 14, -1, 1);
                    if (!brakeTested && (motor.SpeedMetresPerSecond > 3 || brakingSince >= 0))
                    {
                        if (brakingSince < 0) brakingSince = Time.realtimeSinceStartup;
                        input.probeBrake = 1;
                        if (Time.realtimeSinceStartup - brakingSince > .5f)
                        {
                            CheckThat(mode + "_brakes_reduce_speed", motor.SpeedMetresPerSecond < 1);
                            brakeTested = true; input.probeBrake = 0;
                        }
                    }
                    if (brakeTested && !poleTested)
                    {
                        float before = motor.SpeedMetresPerSecond; input.probePole = true;
                        yield return null;
                        CheckThat(mode + "_pole_input_accelerates", motor.SpeedMetresPerSecond > before + 1);
                        input.probePole = false; poleTested = true;
                    }
                    var center = TrackSampler.Center(track.Layout, position.z, out var width);
                    if (position.y < center.y - 1.5f) { CheckThat(mode + "_continuous_ground", false, "fell below surface at z=" + position.z); break; }
                    if (!captured && position.z > 150) { Capture("integrated-" + mode); captured = true; }
                    yield return null;
                }
                Time.timeScale = 1; input.probeBrake = input.probeSteer = 0;
                var result = app.State.result;
                CheckThat(mode + "_collision_finish", app.State.screen == AppScreen.Results && result != null && result.completed, "z=" + motor.transform.position.z.ToString("0.0"));
                CheckThat(mode + "_gates_detected", result != null && result.gatesPassed >= 9, result == null ? "no result" : result.gatesPassed + "/" + result.gatesTotal);
                if (result != null) CheckThat(mode + "_penalty_and_practice", Mathf.Approximately(result.penaltySeconds, (result.gatesTotal - result.gatesPassed) * 5) && result.isPractice && result.rank == 0);
                Capture("integrated-" + mode + "-results");
                ui.RequestCommand("return_to_menu"); yield return null;
                CheckThat(mode + "_return_to_menu", app.State.screen == AppScreen.MainMenu);
            }
            input.probeEnabled = false;
            Finish();
        }
        private void TestGateRules()
        {
            var owner = new GameObject("Isolated scoring acceptance"); var race = owner.AddComponent<GateRace>(); race.Configure(12, null);
            SessionResult result = null; race.RaceFinished += r => result = r; race.Begin(false);
            CheckThat("skipped_gate_later_passes", race.TryPassGate(2));
            CheckThat("duplicates_and_reverse_rejected", !race.TryPassGate(2) && !race.TryPassGate(1));
            race.TryPassGate(12); race.Finish();
            CheckThat("missed_gates_count_once", result != null && result.gatesPassed == 2 && result.penaltySeconds == 50);
            race.Begin(false); race.Pause(); CheckThat("paused_gate_ignored", !race.TryPassGate(1)); race.Resume(); CheckThat("resumed_gate_accepted", race.TryPassGate(1));
            race.Cancel(); CheckThat("cancelled_gate_ignored", !race.TryPassGate(2));
            Destroy(owner);
        }
        private void Capture(string name)
        {
            var camera = Camera.main; if (!camera) return;
            var rt = RenderTexture.GetTemporary(1600, 900, 24); var previous = camera.targetTexture; var active = RenderTexture.active;
            try
            {
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false); texture.ReadPixels(new Rect(0,0,1600,900),0,0); texture.Apply(); File.WriteAllBytes(Path.Combine(directory, name + ".png"),texture.EncodeToPNG()); Destroy(texture);
            }
            finally { camera.targetTexture = previous; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt); }
        }
        private void Finish()
        {
            Time.timeScale = 1; File.WriteAllText(Path.Combine(directory,"automated-gameplay.json"),JsonUtility.ToJson(report,true));
            bool pass = report.checks.TrueForAll(c => c.passed); Debug.Log("[Acceptance] Complete: " + pass); Application.Quit(pass ? 0 : 1);
        }
    }
}
#endif
