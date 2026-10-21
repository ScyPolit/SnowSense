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
        private string settingsBeforeAcceptance;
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
            settingsBeforeAcceptance=JsonUtility.ToJson(app.State.settings);
            input.probeEnabled = true;
            CheckThat("launch_requires_new_calibration",app.State.screen==AppScreen.Calibration && !app.State.calibrationReady);
            CheckVisibleScreen("calibration");
            Capture("integrated-startup-calibration");
            TestPoleRules();
            ui.RequestCommand("navigate","{\"screen\":\"settings\"}"); CheckVisibleScreen("settings"); Capture("integrated-body-settings");
            foreach(var source in new[]{"joystick","headset","none"}) {
                ui.RequestCommand("update_settings","{\"bodyControl\":\""+source+"\"}");
                CheckThat("body_source_"+source,app.State.settings.bodyControl.ToString().Equals(source,StringComparison.OrdinalIgnoreCase));
            }
            TestPoleStrengthSettings();
            ui.RequestCommand("navigate","{\"screen\":\"equipment\"}");
            CheckVisibleScreen("equipment");
            var equipment=FindFirstObjectByType<EquipmentRig>();
            foreach(var id in new[]{"all_mountain","carving","racing"}) { ui.RequestCommand("select_equipment","{\"equipmentId\":\""+id+"\"}"); CheckThat("equipment_"+id,equipment && equipment.SelectedId==id && equipment.leftSki && equipment.poles.leftVisual); }
            Capture("integrated-equipment");
            ui.RequestCommand("return_to_menu"); CheckVisibleScreen("main_menu"); Capture("integrated-main-menu");
            var actionCoach=FindFirstObjectByType<SnowSense.Coach.CoachClient>();
            string acknowledgement=actionCoach.ExecuteAppAction?.Invoke(new SnowSense.Coach.AppUiAction{name="navigate",screen="equipment"});
            CheckThat("coach_executes_equipment_navigation",app.State.screen==AppScreen.Equipment && !string.IsNullOrEmpty(acknowledgement));
            actionCoach.ExecuteAppAction?.Invoke(new SnowSense.Coach.AppUiAction{name="start_mode",mode="shell"});
            CheckThat("coach_rejects_unknown_mode",app.State.screen==AppScreen.Equipment);
            ui.RequestCommand("return_to_menu");
            if (Array.IndexOf(args,"--coach-action-probe") >= 0) yield return TestLiveCoachActions(actionCoach);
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
                app.SendMessage("Pause");
                CheckThat(mode+"_internal_pause_renders_immediately",ui.CurrentScreen=="paused");
                var beforePause = motor.transform.position;
                yield return new WaitForSecondsRealtime(.15f);
                CheckThat(mode + "_pause_stops_motion", app.State.screen == AppScreen.Paused && Vector3.Distance(beforePause, motor.transform.position) < .001f);
                app.SendMessage("Resume");
                CheckThat(mode+"_internal_resume_renders_immediately",ui.CurrentScreen=="skiing");
                if(mode=="sport") {
                    yield return TestFourDirectionMovement();
                    if(Array.IndexOf(args,"--directions-only")>=0) {input.probeEnabled=false;Finish();yield break;}
                }
                input.probePole=true;yield return null;input.probePole=false;
                CheckThat(mode+"_planted_stroke_starts_from_rest",motor.SpeedMetresPerSecond>1);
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
                    if (!captured && position.z > 150) { CheckGroundedEquipment(mode); Capture("integrated-" + mode); captured = true; }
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
        private void TestPoleRules()
        {
            CheckThat("both_sticks_independently_control_body",PoleSkiController.CombineSticks(new Vector2(.7f,-.4f),Vector2.zero)==new Vector2(.7f,-.4f) && PoleSkiController.CombineSticks(Vector2.zero,new Vector2(-.7f,.4f))==new Vector2(-.7f,.4f));
            CheckThat("opposing_sticks_balance",PoleSkiController.CombineSticks(Vector2.one,-Vector2.one)==Vector2.zero);
            CheckThat("pole_length_not_fixed",PoleSkiController.ValidLength(.55f) && PoleSkiController.ValidLength(1.43f) && !PoleSkiController.ValidLength(float.NaN));
            float Stroke(Vector3 velocity,float grip=1,float height=0,float angle=20)=>PoleSkiController.StrokePower(velocity,Vector3.forward,grip,height,angle);
            CheckThat("backward_planted_stroke_produces_force",Stroke(Vector3.back)>.25f);
            CheckThat("stationary_or_virtual_motion_no_force",Stroke(Vector3.zero)==0);
            CheckThat("airborne_pole_no_force",Stroke(Vector3.back,1,.2f)==0);
            CheckThat("forward_recovery_no_propulsion",Stroke(Vector3.forward)==0);
            CheckThat("tracking_jump_no_impulse",Stroke(Vector3.back*10)==0);
            CheckThat("zero_load_no_force",Stroke(Vector3.back,0)==0);
            CheckThat("flat_pole_no_force",Stroke(Vector3.back,1,0,85)==0);
            CheckThat("real_tip_clearance_independent_of_virtual_slope",Mathf.Abs(PoleSkiController.PhysicalTipClearance(new Vector3(.2f,1.1f,.8f),Quaternion.identity,Vector3.down,1.1f))<.001f);
            CheckThat("planted_pole_has_drag_without_grip_button",PoleSkiController.ContactResistance(0,0,.65f,0,0)>.15f);
            CheckThat("forward_plant_increases_drag",PoleSkiController.ContactResistance(30,.5f,.65f,0,0)>PoleSkiController.ContactResistance(0,0,.65f,0,0));
            CheckThat("left_drag_turns_left_and_left_stroke_turns_right",PoleSkiController.ContactSteering(0,0,0,.3f,0)<0&&PoleSkiController.ContactSteering(0,.7f,0,0,0)>0);
            CheckThat("balanced_poles_do_not_turn",PoleSkiController.ContactSteering(0,.5f,.5f,.2f,.2f)==0);
            Vector2 Drive(Vector3 velocity,float height=0)=>PoleSkiController.StrokeDrive(velocity,Vector3.forward,1,height,20);
            CheckThat("backward_stroke_reacts_forward",Drive(Vector3.back).y>.25f);
            CheckThat("forward_grounded_stroke_reacts_backward",Drive(Vector3.forward).y<-.25f);
            CheckThat("left_stroke_reacts_right",Drive(Vector3.left).x>.25f);
            CheckThat("right_stroke_reacts_left",Drive(Vector3.right).x<-.25f);
            CheckThat("airborne_four_direction_recovery_no_force",Drive(Vector3.right,.2f)==Vector2.zero&&Drive(Vector3.forward,.2f)==Vector2.zero);
            CheckThat("diagonal_force_preserves_both_axes",Drive(new Vector3(-1,0,-1)).x>.25f&&Drive(new Vector3(-1,0,-1)).y>.25f);
            CheckThat("vertical_motion_and_jitter_no_planar_force",Drive(Vector3.up)==Vector2.zero&&Drive(Vector3.right*.05f)==Vector2.zero);
            CheckThat("calibrated_forward_rotates_force_axes",PoleSkiController.StrokeDrive(Vector3.left,Vector3.right,1,0,20).y>.25f);
            var reverse=SkiMotor.AdvancePlanarVelocity(Vector2.zero,Vector2.down,0,.12f,0,9,.5f);
            CheckThat("motor_accepts_signed_reverse_speed",reverse.y<-.5f);
            CheckThat("brake_stops_reverse_and_lateral_motion",SkiMotor.AdvancePlanarVelocity(new Vector2(-1,-1),Vector2.zero,0,.12f,1,9,.1f)==Vector2.zero);
            CheckThat("flat_stationary_motor_does_not_creep",SkiMotor.AdvancePlanarVelocity(Vector2.zero,Vector2.zero,0,.12f,0,9,1)==Vector2.zero);
            CheckThat("reverse_stroke_overcomes_downhill_slope",SkiMotor.AdvancePlanarVelocity(Vector2.zero,Vector2.down*1.5f,3.8f,.12f,0,9,.5f).y<-.5f);
            CheckThat("reverse_and_side_speed_limits",SkiMotor.AdvancePlanarVelocity(new Vector2(9,-9),new Vector2(3,-3),0,.12f,0,9,.1f)==new Vector2(3.5f,-3));
            var force=new Vector2(.3f,-.4f);
            CheckThat("pole_strength_scales_both_axes",(PoleSkiController.ComposeDrive(force,Vector2.zero,2)-force*2).sqrMagnitude<.0001f&&(PoleSkiController.ComposeDrive(force,Vector2.zero,.5f)-force*.5f).sqrMagnitude<.0001f);
            CheckThat("pole_strength_preserves_force_ceiling",PoleSkiController.ComposeDrive(Vector2.one*2,Vector2.one*2,2).magnitude<=3.001f);
        }
        private void TestPoleStrengthSettings()
        {
            ui.SelectLocalTab("settings","controls");
            ui.RequestCommand("update_settings","{\"poleStrength\":10}");
            CheckThat("pole_strength_upper_limit",Mathf.Approximately(app.State.settings.poleStrength,2));
            ui.RequestCommand("update_settings","{\"poleStrength\":0}");
            CheckThat("pole_strength_lower_limit",Mathf.Approximately(app.State.settings.poleStrength,.5f));
            ui.poleStrength.value=1.6f;
            var poles=FindFirstObjectByType<PoleSkiController>();
            CheckThat("pole_strength_slider_updates_runtime",poles&&Mathf.Approximately(poles.Strength,1.6f)&&Mathf.Approximately(app.State.settings.poleStrength,1.6f));
            var saved=JsonUtility.FromJson<AppSettings>(File.ReadAllText(Path.Combine(Application.persistentDataPath,"settings.json")));
            CheckThat("pole_strength_persisted",Mathf.Approximately(saved.poleStrength,1.6f));
            ui.RequestCommand("update_settings","{\"poleStrength\":1}");
        }
        private IEnumerator TestFourDirectionMovement()
        {
            var origin=motor.transform.position;var rotation=motor.transform.rotation;
            var controller=motor.GetComponent<CharacterController>();
            var directions=new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right};
            var names=new[]{"forward","backward","left","right"};
            for(int i=0;i<directions.Length;i++) {
                controller.enabled=false;motor.transform.SetPositionAndRotation(origin,rotation);motor.ResetMotion();controller.enabled=true;
                input.probeDrive=directions[i]*1.5f; input.probeSteer=input.probeBrake=0;
                float simulated=0,maxDelta=0;Vector2 integrated=Vector2.zero;int frames=0;
                while(simulated<.7f) { yield return null; simulated+=Time.deltaTime;maxDelta=Mathf.Max(maxDelta,Time.deltaTime);integrated+=motor.LocalPlanarVelocity*Time.deltaTime;frames++; }
                var delta=Quaternion.Inverse(rotation)*(motor.transform.position-origin);
                float moved=Vector2.Dot(new Vector2(delta.x,delta.z),directions[i]);
                CheckThat("grounded_pole_moves_"+names[i],moved>.2f,"signed displacement="+moved.ToString("0.000")+"m in "+simulated.ToString("0.000")+" game seconds; velocity="+motor.LocalPlanarVelocity+"; integrated="+integrated+"; frames="+frames+"; maxDt="+maxDelta.ToString("0.000")+"; origin="+origin+"; end="+motor.transform.position);
            }
            input.probeDrive=Vector2.zero;
            controller.enabled=false;motor.transform.SetPositionAndRotation(origin,rotation);motor.ResetMotion();controller.enabled=true;
            yield return null;
        }
        private void CheckGroundedEquipment(string mode)
        {
            var rig=FindFirstObjectByType<EquipmentRig>(); bool okay=rig;
            if(rig) foreach(var ski in new[]{rig.leftSki,rig.rightSki}) {
                if(!ski || !Physics.Raycast(ski.position+Vector3.up*.6f,Vector3.down,out var hit,1.8f,~0,QueryTriggerInteraction.Ignore)) {okay=false;continue;}
                float clearance=Vector3.Dot(ski.position-hit.point,hit.normal);okay&=clearance>=-.01f&&clearance<.055f;
            }
            CheckThat(mode+"_skis_grounded_on_authoritative_surface",okay);
        }
        private void CheckVisibleScreen(string expected)
        {
            bool okay=true; int active=0;
            foreach(var screen in ui.screens) { if(!screen.view) {okay=false;continue;} if(screen.view.activeSelf) {active++;okay&=screen.key==expected;} int count=0; foreach(Transform child in ui.transform) if(child.name==screen.key) count++; okay&=count==1; }
            CheckThat("only_expected_screen_"+expected,okay&&active==1);
        }
        private IEnumerator TestLiveCoachActions(SnowSense.Coach.CoachClient coach)
        {
            input.probeEnabled=false;
            coach.Ask("帮我开一场竞技模式",StateJson.Serialize(app.State)); float until=Time.realtimeSinceStartup+30;
            while(app.State.screen!=AppScreen.Calibration && Time.realtimeSinceStartup<until) yield return null;
            CheckThat("live_coach_queues_competition_until_calibrated",coach.LastAppAction=="start_mode/competition" && app.State.mode==SkiMode.Competition && app.State.screen==AppScreen.Calibration && !app.State.calibrationReady,"action="+coach.LastAppAction+", state="+coach.State+", screen="+app.State.screen);
            coach.Cancel(); ui.RequestCommand("return_to_menu");
            coach.Ask("帮我打开滑雪装备",StateJson.Serialize(app.State)); until=Time.realtimeSinceStartup+30;
            while(app.State.screen!=AppScreen.Equipment && Time.realtimeSinceStartup<until) yield return null;
            CheckThat("live_coach_changes_real_screen",coach.LastAppAction=="navigate/equipment" && app.State.screen==AppScreen.Equipment,"action="+coach.LastAppAction+", state="+coach.State+", screen="+app.State.screen);
            coach.Cancel(); ui.RequestCommand("return_to_menu");
            input.probeEnabled=true;ui.RequestCommand("start_session");yield return new WaitForSecondsRealtime(.7f);input.probePole=true;yield return null;input.probePole=false;
            CheckThat("voice_return_probe_starts_while_skiing",app.State.screen==AppScreen.Skiing&&motor.SpeedMetresPerSecond>1);
            coach.Ask("返回主菜单",StateJson.Serialize(app.State));yield return null;
            CheckThat("voice_return_reaches_real_main_menu",app.State.screen==AppScreen.MainMenu&&ui.CurrentScreen=="main_menu"&&Time.timeScale==1&&coach.LastAppAction=="navigate/main_menu");
            var position=motor.transform.position;yield return new WaitForSecondsRealtime(.2f);CheckThat("voice_return_stops_motion",Vector3.Distance(position,motor.transform.position)<.001f);
            until=Time.realtimeSinceStartup+35;while(coach.State is not (SnowSense.Coach.CoachState.Speaking or SnowSense.Coach.CoachState.Idle or SnowSense.Coach.CoachState.Error or SnowSense.Coach.CoachState.Offline)&&Time.realtimeSinceStartup<until)yield return null;
            CheckThat("voice_return_acknowledgement_not_self_cancelled",coach.LastTtsCode==200&&coach.LastAudioCode==200&&coach.State is SnowSense.Coach.CoachState.Speaking or SnowSense.Coach.CoachState.Idle,"state="+coach.State+", TTS="+coach.LastTtsCode+", audio="+coach.LastAudioCode);
            coach.Cancel();input.probeEnabled=false;
            coach.Ask("帮我开一场竞技模式",StateJson.Serialize(app.State));
            ui.RequestCommand("navigate","{\"screen\":\"settings\"}"); yield return new WaitForSecondsRealtime(8);
            CheckThat("manual_navigation_cancels_pending_action",app.State.screen==AppScreen.Settings);
            ui.RequestCommand("return_to_menu"); input.probeEnabled=true;
        }
        private void Capture(string name)
        {
            Canvas.ForceUpdateCanvases();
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
            if(app && ui && !string.IsNullOrEmpty(settingsBeforeAcceptance)) { app.State.settings=JsonUtility.FromJson<AppSettings>(settingsBeforeAcceptance); ui.RequestCommand("update_settings","{}"); }
            Time.timeScale = 1; File.WriteAllText(Path.Combine(directory,"automated-gameplay.json"),JsonUtility.ToJson(report,true));
            bool pass = report.checks.TrueForAll(c => c.passed); Debug.Log("[Acceptance] Complete: " + pass); Application.Quit(pass ? 0 : 1);
        }
    }
}
#endif
