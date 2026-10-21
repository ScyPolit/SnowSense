using SnowSense.Gameplay;
using UnityEngine;
using System.Collections.Generic;

namespace SnowSense.Track
{
    public sealed class ProceduralTrackBuilder : MonoBehaviour
    {
        [SerializeField] private TextAsset layoutJson;
        [SerializeField] private Material snowMaterial;
        [SerializeField] private GateRace race;
        [SerializeField] private bool buildOnAwake = true;
        public GameObject gateVisualPrefab;
        [TextArea(5, 20), SerializeField] private string embeddedLayout = EmbeddedTrackLayout.Json;
        public TrackLayout Layout { get; private set; }

        private void Awake() { if (race == null) race = FindFirstObjectByType<GateRace>(); if (buildOnAwake) Build(); }
        [ContextMenu("Build Track")]
        public void Build()
        {
            ClearGenerated();
            Layout = JsonUtility.FromJson<TrackLayout>(layoutJson != null ? layoutJson.text : embeddedLayout);
            if (Layout == null || Layout.route == null || Layout.route.Length < 2) { Debug.LogError("SnowSense track layout is invalid.", this); return; }
            GameObject generated = new GameObject("GeneratedTrack"); generated.transform.SetParent(transform, false);
            BuildSurface(generated.transform);
            if (Layout.gates != null) for (int i = 0; i < Layout.gates.Length; i++) BuildGate(generated.transform, Layout.gates[i]);
            BuildFinish(generated.transform, Layout.finish);
            SnowSense.Haptics.HapticPolicy hapticPolicy = FindFirstObjectByType<SnowSense.Haptics.HapticPolicy>();
            if (race != null) race.Configure(Layout.gates?.Length ?? 0, hapticPolicy);
        }
        private void ClearGenerated() { Transform old = transform.Find("GeneratedTrack"); if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); } }
        public void SetMaterial(Material material) => snowMaterial = material;
        private void BuildSurface(Transform parent)
        {
            const int rows = 127, across = 9;
            var vertices = new Vector3[rows * across]; var uv = new Vector2[vertices.Length]; var triangles = new List<int>();
            for (int r = 0; r < rows; r++)
            {
                float z = -10 + r * 5; var center = TrackSampler.Center(Layout, z, out float width); center.z = z;
                for (int x = 0; x < across; x++)
                {
                    int k = r * across + x; vertices[k] = center + Vector3.right * (((float)x / (across - 1) * 2 - 1) * width); uv[k] = new Vector2(vertices[k].x / 2, z / 2);
                    if (r < rows - 1 && x < across - 1) triangles.AddRange(new[] { k, k + across, k + 1, k + 1, k + across, k + across + 1 });
                }
            }
            var mesh = new Mesh { name = "Authoritative Alpine01 ski surface", vertices = vertices, uv = uv, triangles = triangles.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var surface = new GameObject("AuthoritativeSnowSurface", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)); surface.transform.SetParent(parent, false);
            surface.GetComponent<MeshFilter>().sharedMesh = mesh; surface.GetComponent<MeshCollider>().sharedMesh = mesh; surface.GetComponent<MeshRenderer>().sharedMaterial = snowMaterial;
        }
        private void BuildGate(Transform parent, GateData gate)
        {
            GameObject root = new GameObject("Gate_" + gate.order); root.transform.SetParent(parent, false); root.transform.localPosition = gate.Position; root.transform.localRotation = Quaternion.Euler(0f, gate.yawDegrees, 0f);
            if (gateVisualPrefab != null)
            {
                var visual = Instantiate(gateVisualPrefab, root.transform, false); visual.transform.localScale = new Vector3(gate.width / 8, 1, 1);
            }
            else { CreatePole(root.transform, -gate.width * 0.5f); CreatePole(root.transform, gate.width * 0.5f); }
            BoxCollider trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.center = Vector3.up * 1.5f; trigger.size = new Vector3(gate.width, 3f, 1f);
            root.AddComponent<GateTrigger>().Configure(gate.order, race);
        }
        private static void CreatePole(Transform parent, float x) { GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pole.name = "Pole"; pole.transform.SetParent(parent, false); pole.transform.localPosition = new Vector3(x, 1.5f, 0f); pole.transform.localScale = new Vector3(0.08f, 1.5f, 0.08f); Collider collider = pole.GetComponent<Collider>(); if (collider != null) collider.enabled = false; }
        private void BuildFinish(Transform parent, PoseData finish) { GameObject root = new GameObject("Finish"); root.transform.SetParent(parent, false); root.transform.localPosition = finish.Position; root.transform.localRotation = Quaternion.Euler(0f, finish.yawDegrees, 0f); BoxCollider box = root.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(24f, 4f, 2f); root.AddComponent<FinishTrigger>().Configure(race); }

    }
}
