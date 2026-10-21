using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SnowSense.Presentation.Editor
{
    public static partial class PresentationBuilder
    {
        static string deliveryVersion="v004";
        [MenuItem("SnowSense/Build Presentation/04 Current v004 Delivery")]
        public static void BuildFinal004() { deliveryVersion="v004"; BuildFinal(); }
        public static void ExportCurrent004()
        {
            Guard(); Verify(); WriteFinalAssetMap(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            var output=Path.GetFullPath("../handoff/design/v004"); Directory.CreateDirectory(output);
            AssetDatabase.ExportPackage(Root,output+"/SnowSense-Presentation-v004.unitypackage",ExportPackageOptions.Recurse);
            Debug.Log("[Presentation] Exported current v004 assets; runtime captures remain unchanged.");
        }
        [MenuItem("SnowSense/Build Presentation/03 Final Design Delivery")]
        public static void BuildFinal()
        {
            Guard();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/Fonts/NotoSansSC-Dynamic.asset");
            snow = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Snow02-URP.mat");
            if (!font || !snow) throw new InvalidOperationException("Build the complete presentation assets first.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PresentationRoot.prefab");
            ui = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<PresentationRoot>();
            CreatePreview(true);
            var driver = new GameObject("PREVIEW ONLY - final design review").AddComponent<Preview.PreviewDriver>();
            driver.root = ui;
            driver.menuVisual = GameObject.Find("PREVIEW ONLY - MainMenuVisual");
            driver.trackVisual = GameObject.Find("PREVIEW ONLY - Track visual and surface proxy");
            driver.galleryPrefabs = new[] { "SkiVisual", "PoleVisual", "GateVisual", "SafetyFenceVisual", "PineTreeVisual", "RockVisual", "Ski-all_mountain", "Ski-carving", "Ski-racing", "Pole-carving", "Pole-racing" }
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + n + ".prefab")).ToArray();
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/DesignPreview.unity");
            AssetDatabase.SaveAssets();
            Verify();
            WriteFinalAssetMap();
            var output = Path.GetFullPath("../handoff/design/"+deliveryVersion);
            Directory.CreateDirectory(output);
            AssetDatabase.Refresh();
            AssetDatabase.ExportPackage(Root, output + "/SnowSense-Presentation-"+deliveryVersion+".unitypackage", ExportPackageOptions.Recurse);
            var settingsType = Type.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings, Unity.XR.OpenXR.Editor");
            var settings = settingsType?.GetMethod("GetOrCreateInstance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null) as UnityEngine.Object;
            if (settings) EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4", settings, true);
            AssetDatabase.SaveAssets();
            var player = output + "/PreviewBuild/SnowSense-DesignPreview.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(player));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Root + "/Scenes/DesignPreview.unity" }, locationPathName = player,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Final design preview build failed: " + report.summary.result);
            Debug.Log("[Presentation] "+deliveryVersion+" final delivery built without regenerating production meshes or prefabs.");
        }

        [Serializable] sealed class AssetMap { public string contract = "0.4.0-additive"; public Entry[] prefabs; }
        [Serializable] sealed class Entry {
            public string path, guid;
            public int renderers, materials, allLodTriangles, colliders, lodGroups;
            public Vector3 boundsSizeMetres;
        }
        static void WriteFinalAssetMap()
        {
            var entries = Directory.GetFiles(Root + "/Prefabs", "*.prefab").OrderBy(p => p).Select(path => {
                path = path.Replace('\\', '/');
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                var bounds = new Bounds(go.transform.position, Vector3.zero);
                if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); }
                return new Entry {
                    path = path, guid = AssetDatabase.AssetPathToGUID(path), renderers = renderers.Length,
                    materials = renderers.SelectMany(r => r.sharedMaterials).Distinct().Count(),
                    allLodTriangles = go.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh ? f.sharedMesh.triangles.Length / 3 : 0),
                    colliders = go.GetComponentsInChildren<Collider>(true).Length,
                    lodGroups = go.GetComponentsInChildren<LODGroup>(true).Length, boundsSizeMetres = bounds.size
                };
            }).ToArray();
            File.WriteAllText(Root + "/Documentation/asset-map.json", JsonUtility.ToJson(new AssetMap { prefabs = entries }, true));
        }
    }
}
