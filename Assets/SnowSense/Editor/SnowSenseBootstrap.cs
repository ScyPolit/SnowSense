using System.IO;
using SnowSense.Coach;
using SnowSense.Core;
using SnowSense.Gameplay;
using SnowSense.Haptics;
using SnowSense.Input;
using SnowSense.Presentation;
using SnowSense.Track;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnowSense.Editor
{
    public static class SnowSenseBootstrap
    {
        private const string SceneDirectory = "Assets/SnowSense/Scenes";
        private const string ScenePath = SceneDirectory + "/SnowSenseDemo.unity";

        [MenuItem("SnowSense/Bootstrap Demo Scene")]
        public static void CreateDemoScene()
        {
            if (!Directory.Exists(SceneDirectory)) Directory.CreateDirectory(SceneDirectory);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject systems = new GameObject("SnowSense Systems");
            PresentationRoot presentation = systems.AddComponent<PresentationRoot>();
            HapticPolicy haptics = systems.AddComponent<HapticPolicy>();
            CoachClient coach = systems.AddComponent<CoachClient>();
            GateRace race = systems.AddComponent<GateRace>();
            AppController app = systems.AddComponent<AppController>();

            GameObject track = new GameObject("TrackRoot");
            track.AddComponent<ProceduralTrackBuilder>();

            GameObject skier = new GameObject("Skier");
            skier.transform.position = new Vector3(0f, 2f, 0f);
            CharacterController controller = skier.AddComponent<CharacterController>();
            controller.height = 1.7f; controller.radius = 0.35f; controller.center = new Vector3(0f, 0.85f, 0f);
            SkiInputReader input = skier.AddComponent<SkiInputReader>();
            SkiMotor motor = skier.AddComponent<SkiMotor>();
            GameObject spawnObject = new GameObject("SkiSpawn");
            spawnObject.transform.SetParent(track.transform, false);
            spawnObject.transform.SetPositionAndRotation(skier.transform.position, skier.transform.rotation);
            app.Configure(presentation, motor, input, race, haptics, coach, spawnObject.transform);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(skier.transform, false); cameraObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            cameraObject.AddComponent<Camera>(); cameraObject.AddComponent<AudioListener>();

            GameObject lightObject = new GameObject("Sun");
            Light sun = lightObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.2f; lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Selection.activeGameObject = systems;
            Debug.Log("SnowSense demo scene created at " + ScenePath + ". Use PresentationRoot.RequestCommand(\"start_session\") to begin; XR rig replacement remains an integration step.");
        }

        [MenuItem("SnowSense/Build Windows Demo")]
        public static void BuildWindowsDemo()
        {
            if (!File.Exists(ScenePath)) CreateDemoScene();
            OpenXRPreload.Register();
            string output = Path.GetFullPath("Builds/Windows/SnowSense.exe"); Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        }

        // Optional command-line entry: Unity -batchmode -projectPath ... -executeMethod SnowSense.Editor.SnowSenseBootstrap.BuildWindowsDemo
        public static void BuildWindowsFromCommandLine() => BuildWindowsDemo();
    }
}
