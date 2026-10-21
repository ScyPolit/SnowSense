using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using SnowSense.Input;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
namespace SnowSense.Editor
{
    public static class PoleCalibrationAcceptance
    {
        [Serializable] sealed class Check { public string name; public bool passed; }
        [Serializable] sealed class Report { public string kind="Synthetic calibration math and validation; physical rod alignment requires headset acceptance"; public List<Check> checks=new(); }
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var report=new Report();
            void Assert(string name,bool okay) { report.checks.Add(new Check{name=name,passed=okay}); Debug.Log("[Pole calibration] "+name+": "+okay); }
            var root=new GameObject("Synthetic calibration origin"); var device=root.AddComponent<XRDeviceBridge>(); var pole=root.AddComponent<PoleSkiController>(); pole.devices=device;
            var offset=new GameObject("Offset"); offset.transform.SetParent(root.transform,false);
            var head=new GameObject("Head",typeof(Camera)); head.transform.SetParent(offset.transform,false); device.headCamera=head.GetComponent<Camera>();
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            void Set(string field,bool value)=>typeof(XRDeviceBridge).GetField("<"+field+">k__BackingField",flags).SetValue(device,value);
            Set("HeadTracked",true); Set("FloorOriginAvailable",true); device.Left.tracked=device.Right.tracked=true;
            head.transform.localPosition=new Vector3(.35f,1.48f,.27f); head.transform.localRotation=Quaternion.Euler(0,90,0);
            device.Left.position=new Vector3(-.2f,.68f,0); device.Right.position=new Vector3(.2f,1.38f,0);
            Assert("height_requires_direction_first",!pole.CaptureHeight());
            Assert("direction_capture",pole.CaptureDirection());
            Assert("implausible_side_difference_rejected",!pole.CaptureHeight());
            device.Right.position=new Vector3(.2f,.82f,0); device.Left.rotation=Quaternion.Euler(0,0,90); device.Right.rotation=Quaternion.Euler(35,20,0);
            Assert("independent_measured_lengths",pole.CaptureHeight()&&Mathf.Abs(pole.Calibration.leftLength-.68f)<.001f&&Mathf.Abs(pole.Calibration.rightLength-.82f)<.001f);
            Assert("controller_mount_angles_calibrated",Vector3.Distance(device.Left.rotation*pole.Calibration.leftAxis,Vector3.down)<.001f&&Vector3.Distance(device.Right.rotation*pole.Calibration.rightAxis,Vector3.down)<.001f);
            pole.ApplyRigCalibration();
            Assert("forward_and_horizontal_center_rebased",Vector3.Angle(head.transform.forward,Vector3.forward)<.01f&&Mathf.Abs(head.transform.position.x)<.001f&&Mathf.Abs(head.transform.position.z)<.001f);
            Assert("measured_eye_height_preserved",Mathf.Abs(head.transform.position.y-1.48f)<.001f);
            pole.CaptureDirection(); Assert("direction_recapture_invalidates_height",!pole.Calibration.Ready);
            Set("FloorOriginAvailable",false); Assert("missing_floor_never_guesses_height",!pole.CaptureHeight()&&!pole.Calibration.heightReady);
            Set("FloorOriginAvailable",true); device.Left.position=Vector3.up*1.21f; device.Right.position=Vector3.up*1.31f;
            Assert("new_physical_length_adapts",pole.CaptureHeight()&&Mathf.Abs(pole.Calibration.leftLength-1.21f)<.001f);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(0,-.5f,0);floor.transform.localScale=new Vector3(10,1,10);
            var capsule=root.AddComponent<CharacterController>();capsule.height=1.7f;capsule.center=Vector3.up*.85f;root.transform.position=Vector3.up*.12f;device.UiActive=false;Physics.SyncTransforms();
            pole.SendMessage("LateUpdate");
            Assert("controller_skin_clearance_does_not_raise_physical_floor",Mathf.Abs(pole.FloorOffsetMetres+.12f)<.001f&&Mathf.Abs(head.transform.position.y-1.48f)<.001f);
            Object.DestroyImmediate(floor);
            device.Left.tracked=false; Assert("untracked_controller_rejected",!pole.CaptureDirection());
            device.Left.tracked=true; device.Left.position=Vector3.up*float.NaN;
            Assert("invalid_measurement_rejected",!pole.CaptureHeight());
            Object.DestroyImmediate(root);
            Directory.CreateDirectory("handoff/integration/v004-desktop"); File.WriteAllText("handoff/integration/v004-desktop/calibration-math.json",JsonUtility.ToJson(report,true));
            if(report.checks.Exists(c=>!c.passed)) throw new Exception("Calibration acceptance failed");
        }
    }
}
