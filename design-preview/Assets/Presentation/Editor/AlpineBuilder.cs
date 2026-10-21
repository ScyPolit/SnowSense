using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowSense.Presentation.Editor
{
    public static partial class PresentationBuilder
    {
        [Serializable] internal sealed class Layout { public string schemaVersion, trackId; public RoutePoint[] route; public GatePoint[] gates; }
        [Serializable] internal sealed class RoutePoint { public float[] position; public float halfWidth; }
        [Serializable] internal sealed class GatePoint { public int order; public float[] position; public float yawDegrees, width; }
        static Layout ReadLayout() => JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../handoff/shared/track-layout.json")));
        static Material snow, vertex, dark, ice, gold, rubber, gateFabric;
        static readonly Dictionary<string, Mesh> generatedMeshes = new();

        static void BuildAlpineAssets()
        {
            generatedMeshes.Clear();
            foreach (var item in new[] { ("snow_02_diffuse_2k.jpg", true, false), ("snow_02_nor_gl_2k.jpg", false, true), ("Snow02-MetallicSmoothness.png", false, false) })
            {
                var importer = AssetImporter.GetAtPath(Root + "/Textures/" + item.Item1) as TextureImporter;
                importer.textureType = item.Item3 ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = item.Item2; importer.maxTextureSize = 2048; importer.mipmapEnabled = true; importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Repeat; importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.SaveAndReimport();
            }
            vertex = MakeMaterial("AlpineVertex", "SnowSense/Alpine Vertex", Color.white);
            snow = MakeMaterial("Snow02-URP", "Universal Render Pipeline/Lit", C("F1F5F7"));
            snow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/snow_02_diffuse_2k.jpg"));
            snow.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/snow_02_nor_gl_2k.jpg"));
            snow.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Snow02-MetallicSmoothness.png"));
            snow.SetFloat("_BumpScale", .48f); snow.SetFloat("_Smoothness", .28f); snow.EnableKeyword("_NORMALMAP"); snow.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(snow);
            dark = MakeMaterial("Equipment-Navy", "Universal Render Pipeline/Lit", Ink, .3f);
            ice = MakeMaterial("Equipment-Ice", "Universal Render Pipeline/Lit", Ice, .45f);
            gold = MakeMaterial("Equipment-Gold", "Universal Render Pipeline/Lit", Gold, .4f);
            rubber = MakeMaterial("Equipment-Rubber", "Universal Render Pipeline/Lit", C("182028"), .08f);
            gateFabric = MakeMaterial("Gate-Fabric", "Universal Render Pipeline/Lit", C("DC714C"), .12f); gateFabric.SetFloat("_Cull", 0);
            BuildEquipment(); BuildTrees(); BuildRock();
            var layout = ReadLayout();
            var alpine = new GameObject("Alpine01Visual");
            MakeBanks(alpine.transform, layout);
            for (int i = 0; i < 7; i++)
            {
                var pos = new Vector3((i % 2 == 0 ? -1 : 1) * (560 + (i % 3) * 120), -150, 200 + i * 135);
                MeshObject(alpine.transform, "Alpine Peak " + i, Mountain("Mountain" + i, 81, 460 + i * 23, 230 + (i % 3) * 70, 7 + i * 11), vertex, pos);
            }
            var rng = new System.Random(21823);
            var treeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PineTreeVisual.prefab");
            var rockAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/RockVisual.prefab");
            for (int i = 0; i < 128; i++)
            {
                var z = (float)rng.NextDouble() * 640 - 15;
                var route = RouteAt(layout, z);
                var offset = route.w + 9 + (float)rng.NextDouble() * 69;
                var sign = i % 2 == 0 ? 1 : -1;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(treeAsset); tree.name = "Pine " + i; tree.transform.SetParent(alpine.transform, false);
                tree.transform.localPosition = new Vector3(route.p.x + offset * sign, BankHeight(route, offset, z), z);
                tree.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0); tree.transform.localScale = Vector3.one * (.65f + (float)rng.NextDouble() * .65f);
            }
            for (int i = 0; i < 32; i++)
            {
                var z = 8 + (float)rng.NextDouble() * 600; var route = RouteAt(layout, z); var offset = route.w + 5 + (float)rng.NextDouble() * 18;
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(rockAsset); rock.name = "Rock " + i; rock.transform.SetParent(alpine.transform, false);
                rock.transform.localPosition = new Vector3(route.p.x + offset * (i % 2 == 0 ? 1 : -1), BankHeight(route, offset, z), z);
                rock.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0); rock.transform.localScale = Vector3.one * (.6f + (float)rng.NextDouble());
            }
            var fenceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/SafetyFenceVisual.prefab");
            for (int i = 0; i < 10; i++) foreach (var sign in new[] { -1, 1 })
            {
                float z = 15 + i * 20; var a = RouteAt(layout, z); var b = RouteAt(layout, z + 12);
                var fence = (GameObject)PrefabUtility.InstantiatePrefab(fenceAsset); fence.transform.SetParent(alpine.transform, false);
                fence.transform.localPosition = new Vector3(a.p.x + sign * (a.w + 3), BankHeight(a, a.w + 3, z), z);
                fence.transform.localRotation = Quaternion.LookRotation(b.p - a.p, Vector3.up);
            }
            SavePrefab(alpine, "Alpine01Visual");
            var menu = new GameObject("MainMenuVisual");
            var floor = Grid("MenuSnowDrift", 65, (x, z) => new Vector3(x * 260, -2.5f + Mathf.PerlinNoise(x * 4 + 22, z * 5 + 8) * 2.3f, z * 300 + 100), (_, _) => Color.white);
            MeshObject(menu.transform, "Static menu snowfield - no collider", floor, snow, Vector3.zero);
            var menuPeaks = new[] { new Vector3(120, -62, 650), new Vector3(-310, -85, 830), new Vector3(430, -120, 1080), new Vector3(-550, -110, 1150) };
            for (int i = 0; i < menuPeaks.Length; i++) MeshObject(menu.transform, "Backdrop summit " + i, Mountain("MenuPeak" + i, 101, 330 + i * 65, 225 + i * 40, 93 + i * 8), vertex, menuPeaks[i]);
            for (int i = 0; i < 28; i++)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(treeAsset); tree.transform.SetParent(menu.transform, false);
                var z = 28 + i * 6; var x = (i % 2 == 0 ? -1 : 1) * (18 + (i % 6) * 4);
                tree.transform.localPosition = new Vector3(x, -1.8f, z); tree.transform.localScale = Vector3.one * (.8f + (i % 5) * .14f); tree.transform.localRotation = Quaternion.Euler(0, i * 57, 0);
            }
            SavePrefab(menu, "MainMenuVisual");
            AssetDatabase.SaveAssets(); WriteAssetMetrics();
        }
        static Material MakeMaterial(string name, string shaderName, Color color, float smooth = .15f)
        {
            var m = new Material(Shader.Find(shaderName)); m.name = name;
            m.SetColor(shaderName.StartsWith("SnowSense") ? "_Tint" : "_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true;
            var path = Root + "/Materials/" + name + ".mat"; Asset(m, path); return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        static (Vector3 p, float w) RouteAt(Layout layout, float z)
        {
            for (int i = 1; i < layout.route.Length; i++)
            {
                var b = layout.route[i]; var a = layout.route[i - 1];
                if (z <= b.position[2] || i == layout.route.Length - 1)
                {
                    var t = Mathf.InverseLerp(a.position[2], b.position[2], z);
                    return (Vector3.Lerp(new Vector3(a.position[0], a.position[1], a.position[2]), new Vector3(b.position[0], b.position[1], b.position[2]), t), Mathf.Lerp(a.halfWidth, b.halfWidth, t));
                }
            }
            return (Vector3.zero, 12);
        }
        static float BankHeight((Vector3 p, float w) route, float offset, float z) => route.p.y + (offset - route.w - .6f) * .15f + Mathf.PerlinNoise(offset * .08f, z * .018f) * Mathf.Min(3, (offset - route.w) * .15f) - .08f;
        static void MakeBanks(Transform parent, Layout layout)
        {
            foreach (var sign in new[] { -1, 1 })
            {
                const int longitudinal = 136, cross = 14;
                var vertices = new Vector3[longitudinal * cross]; var uv = new Vector2[vertices.Length]; var tris = new List<int>();
                for (int zIndex = 0; zIndex < longitudinal; zIndex++)
                {
                    var z = -30 + zIndex * 5f; var route = RouteAt(layout, z);
                    for (int xIndex = 0; xIndex < cross; xIndex++)
                    {
                        var offset = route.w + .6f + xIndex * 8f; var k = zIndex * cross + xIndex;
                        vertices[k] = new Vector3(route.p.x + offset * sign, BankHeight(route, offset, z), z); uv[k] = new Vector2(vertices[k].x / 2, z / 2);
                        if (zIndex > 0 && xIndex > 0)
                        {
                            int a = k - cross - 1, b = k - cross, c = k - 1, d = k;
                            if (sign > 0) tris.AddRange(new[] { a, c, b, b, c, d }); else tris.AddRange(new[] { a, b, c, b, d, c });
                        }
                    }
                }
                var mesh = new Mesh { name = "Bank " + sign, vertices = vertices, uv = uv, triangles = tris.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
                MeshObject(parent, "Outside corridor snow bank " + sign, StoreMesh(mesh, "SnowBank" + sign), snow, Vector3.zero);
            }
        }
        static Mesh Mountain(string name, int count, float width, float height, float seed)
        {
            var mesh = Grid(name, count, (x, z) =>
            {
                float px = x * 2, pz = z * 2;
                float radial = Mathf.Sqrt(px * px + pz * pz * .95f);
                float envelope = Mathf.Pow(Mathf.Max(0, 1 - radial), 1.28f);
                float ridges = 1 - Mathf.Abs(Mathf.PerlinNoise(px * 4 + seed, pz * 4 + seed) * 2 - 1);
                float detail = Mathf.PerlinNoise(px * 19 + seed, pz * 19 + seed);
                float h = envelope * height * (.64f + ridges * .42f + detail * .15f);
                return new Vector3(x * width * 2, h, z * width * 2);
            }, (_, _) => Color.white);
            var colors = new Color[mesh.vertexCount]; var v = mesh.vertices; var normals = mesh.normals;
            for (int i = 0; i < colors.Length; i++)
            {
                float noise = Mathf.PerlinNoise(v[i].x * .05f + seed, v[i].z * .05f + seed);
                float exposed = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .88f, normals[i].y + (noise - .5f) * .22f));
                colors[i] = Color.Lerp(C("627381"), C("E6EFF2"), exposed);
            }
            mesh.colors = colors; EditorUtility.SetDirty(mesh); return mesh;
        }
        static Mesh Grid(string name, int n, Func<float, float, Vector3> position, Func<float, float, Color> color)
        {
            var v = new Vector3[n * n]; var uv = new Vector2[v.Length]; var colors = new Color[v.Length]; var tris = new int[(n - 1) * (n - 1) * 6]; int k = 0;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float px = (float)x / (n - 1) - .5f, pz = (float)z / (n - 1) - .5f; int i = z * n + x;
                v[i] = position(px, pz); uv[i] = new Vector2(v[i].x / 2, v[i].z / 2); colors[i] = color(px, pz);
                if (x == n - 1 || z == n - 1) continue;
                tris[k++] = i; tris[k++] = i + n; tris[k++] = i + 1; tris[k++] = i + 1; tris[k++] = i + n; tris[k++] = i + n + 1;
            }
            var mesh = new Mesh { name = name, vertices = v, uv = uv, colors = colors, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return StoreMesh(mesh, name);
        }
        static Mesh StoreMesh(Mesh mesh, string name)
        {
            var path = Root + "/Models/" + name + ".asset"; Asset(mesh, path); var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path); generatedMeshes[name] = stored; return stored;
        }
        static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material; return go;
        }
        static void Primitive(Transform parent, string name, PrimitiveType type, Vector3 p, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = p; go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material;
        }
        static void SavePrefab(GameObject go, string name) { PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(go); }

        static void BuildTrees()
        {
            var tree = new GameObject("PineTreeVisual"); var group = tree.AddComponent<LODGroup>(); var lods = new LOD[3];
            int[] sides = { 11, 7, 5 }, tiers = { 14, 9, 5 }; float[] thresholds = { .15f, .045f, .008f };
            for (int l = 0; l < 3; l++)
            {
                var vertices = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>();
                for (int tier = 0; tier < tiers[l]; tier++)
                {
                    float t = (float)tier / tiers[l]; float baseY = 1 + t * 6.6f, radius = (1 - t) * 2.05f + .12f;
                    for (int s = 0; s < sides[l]; s++)
                    {
                        float angle = (float)s / sides[l] * Mathf.PI * 2 + tier * .77f;
                        float uneven = .88f + .18f * Mathf.Sin(s * 4.7f + tier * 1.9f);
                        var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)); var tangent = new Vector3(-radial.z, 0, radial.x);
                        var attach = radial * .065f + Vector3.up * (baseY + .55f * (1 - t * .4f));
                        var middle = radial * radius * .59f + Vector3.up * (baseY + .08f);
                        var tip = radial * radius * uneven + Vector3.up * (baseY - .20f - .12f * Mathf.Sin(s * 4 + tier));
                        Vector3 left = middle - tangent * radius * .19f, right = middle + tangent * radius * .19f;
                        var lower = middle - Vector3.up * .23f;
                        var snowColor = s % 4 == 0 ? C("42605B") : C("CEDFE4");
                        Triangle(vertices, colors, tris, attach, right, tip, snowColor);
                        Triangle(vertices, colors, tris, attach, tip, left, snowColor);
                        Triangle(vertices, colors, tris, attach, lower, right, C("203E36"));
                        Triangle(vertices, colors, tris, attach, left, lower, C("2B4A40"));
                        Triangle(vertices, colors, tris, tip, right, lower, C("31564B"));
                        Triangle(vertices, colors, tris, tip, lower, left, C("27483E"));
                    }
                }
                int trunkStart = vertices.Count;
                for (int ring = 0; ring < 2; ring++) for (int s = 0; s < 6; s++)
                { float angle = s * Mathf.PI / 3; vertices.Add(new Vector3(Mathf.Cos(angle) * .12f, ring * 7.7f, Mathf.Sin(angle) * .12f)); colors.Add(C("4E4740")); }
                for (int s = 0; s < 6; s++) { int a = trunkStart + s, b = trunkStart + (s + 1) % 6; tris.AddRange(new[] { a, a + 6, b, b, a + 6, b + 6 }); }
                var mesh = new Mesh { name = "Pine LOD" + l, vertices = vertices.ToArray(), colors = colors.ToArray(), triangles = tris.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var node = MeshObject(tree.transform, "Pine LOD" + l, StoreMesh(mesh, "Pine-LOD" + l), vertex, Vector3.zero);
                lods[l] = new LOD(thresholds[l], new[] { node.GetComponent<Renderer>() });
            }
            group.SetLODs(lods); group.fadeMode = LODFadeMode.None; group.RecalculateBounds(); SavePrefab(tree, "PineTreeVisual");
        }
        static void Triangle(List<Vector3> vertices, List<Color> colors, List<int> indices, Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int index = vertices.Count; vertices.AddRange(new[] { a, b, c }); colors.AddRange(new[] { color, color, color }); indices.AddRange(new[] { index, index + 1, index + 2 });
        }
        static void BuildRock()
        {
            const int n = 10, rings = 7; var v = new Vector3[(rings + 1) * n]; var col = new Color[v.Length]; var tr = new List<int>();
            for (int r = 0; r <= rings; r++) for (int s = 0; s < n; s++)
            {
                float theta = r * Mathf.PI / rings, phi = s * 2 * Mathf.PI / n;
                float jitter = 1 + .17f * Mathf.Sin(s * 8.1f + r * 3.4f); int i = r * n + s;
                v[i] = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi) * 1.8f, Mathf.Cos(theta) * 1.15f + .35f, Mathf.Sin(theta) * Mathf.Sin(phi) * 1.25f) * jitter;
                col[i] = r <= 2 ? C("E8F0F3") : C("667681");
                if (r < rings) { int a = i, b = r * n + (s + 1) % n, c = a + n, d = b + n; tr.AddRange(new[] { a, b, c, b, d, c }); }
            }
            var mesh = new Mesh { vertices = v, colors = col, triangles = tr.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var rock = new GameObject("RockVisual"); MeshObject(rock.transform, "Snow capped rock", StoreMesh(mesh, "SnowRock"), vertex, Vector3.zero); SavePrefab(rock, "RockVisual");
        }
        static void BuildEquipment()
        {
            var ski = new GameObject("SkiVisual +Z forward");
            const int segments = 20; var v = new Vector3[(segments + 1) * 4]; var uv = new Vector2[v.Length]; var tr = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments, z = t * 1.72f - .86f;
                float width = .044f + .017f * Mathf.Pow(Mathf.Abs(t - .47f) * 2, 2); if (t > .93f) width *= Mathf.Lerp(1, .1f, (t - .93f) / .07f);
                float y = t > .83f ? Mathf.Pow((t - .83f) / .17f, 2) * .095f : t < .08f ? Mathf.Pow((.08f - t) / .08f, 2) * .022f : 0;
                v[i * 4] = new Vector3(-width, y + .012f, z); v[i * 4 + 1] = new Vector3(width, y + .012f, z); v[i * 4 + 2] = new Vector3(-width, y, z); v[i * 4 + 3] = new Vector3(width, y, z);
                for (int k = 0; k < 4; k++) uv[i * 4 + k] = new Vector2(k % 2, t);
                if (i == segments) continue; int a = i * 4;
                tr.AddRange(new[] { a, a + 4, a + 1, a + 1, a + 4, a + 5, a + 2, a + 3, a + 6, a + 3, a + 7, a + 6, a, a + 2, a + 4, a + 2, a + 6, a + 4, a + 1, a + 5, a + 3, a + 3, a + 5, a + 7 });
            }
            tr.AddRange(new[] { 0, 1, 2, 1, 3, 2, segments * 4, segments * 4 + 2, segments * 4 + 1, segments * 4 + 1, segments * 4 + 2, segments * 4 + 3 });
            var skiMesh = new Mesh { vertices = v, uv = uv, triangles = tr.ToArray() }; skiMesh.RecalculateNormals(); skiMesh.RecalculateBounds();
            MeshObject(ski.transform, "Curved ski shell", StoreMesh(skiMesh, "SkiShell"), ice, Vector3.zero);
            Primitive(ski.transform, "Binding rail", PrimitiveType.Cube, new Vector3(0, .03f, -.035f), new Vector3(.07f, .025f, .37f), dark);
            Primitive(ski.transform, "Toe binding", PrimitiveType.Cube, new Vector3(0, .063f, .14f), new Vector3(.085f, .06f, .07f), rubber);
            Primitive(ski.transform, "Heel binding", PrimitiveType.Cube, new Vector3(0, .064f, -.2f), new Vector3(.085f, .065f, .09f), rubber);
            Primitive(ski.transform, "Nose stripe", PrimitiveType.Cube, new Vector3(0, .021f, .4f), new Vector3(.074f, .002f, .09f), gold); SavePrefab(ski, "SkiVisual");
            var pole = new GameObject("PoleVisual grip origin -Y tip");
            Primitive(pole.transform, "Shaft", PrimitiveType.Cylinder, new Vector3(0, -.59f, 0), new Vector3(.014f, .57f, .014f), dark);
            Primitive(pole.transform, "Grip", PrimitiveType.Cylinder, new Vector3(0, -.015f, 0), new Vector3(.035f, .065f, .035f), rubber);
            Primitive(pole.transform, "Snow basket", PrimitiveType.Cylinder, new Vector3(0, -1.11f, 0), new Vector3(.09f, .006f, .09f), ice);
            Primitive(pole.transform, "Tip", PrimitiveType.Cylinder, new Vector3(0, -1.185f, 0), new Vector3(.006f, .045f, .006f), gold); SavePrefab(pole, "PoleVisual");
            var gate = new GameObject("GateVisual width 8m origin bottom centre");
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(gate.transform, "Gate pole " + side, PrimitiveType.Cylinder, new Vector3(side * 4, 1.15f, 0), new Vector3(.04f, 1.15f, .04f), ice);
                Primitive(gate.transform, "Fabric marker " + side, PrimitiveType.Cube, new Vector3(side * 3.68f, 1.75f, 0), new Vector3(.64f, .55f, .016f), gateFabric);
            }
            SavePrefab(gate, "GateVisual");
            var fence = new GameObject("SafetyFenceVisual segment 12m +Z");
            for (int i = 0; i < 5; i++) Primitive(fence.transform, "Post " + i, PrimitiveType.Cylinder, new Vector3(0, .65f, i * 3), new Vector3(.045f, .65f, .045f), gold);
            for (int i = 0; i < 3; i++) Primitive(fence.transform, "Horizontal net rail " + i, PrimitiveType.Cube, new Vector3(0, .28f + i * .32f, 6), new Vector3(.012f, .012f, 12), gateFabric);
            for (int i = 1; i < 24; i++) Primitive(fence.transform, "Net vertical " + i, PrimitiveType.Cube, new Vector3(0, .6f, i * .5f), new Vector3(.008f, .65f, .008f), gateFabric);
            CombineFence(fence); SavePrefab(fence, "SafetyFenceVisual");
        }
        static void CombineFence(GameObject root)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            var materials = filters.Select(f => f.GetComponent<Renderer>().sharedMaterial).Distinct().ToArray();
            var groups = new List<Mesh>();
            foreach (var material in materials)
            {
                var pieces = filters.Where(f => f.GetComponent<Renderer>().sharedMaterial == material).Select(f => new CombineInstance { mesh = f.sharedMesh, transform = root.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
                var group = new Mesh(); group.CombineMeshes(pieces, true, true); groups.Add(group);
            }
            var final = new Mesh(); final.CombineMeshes(groups.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), false, false);
            foreach (var filter in filters) UnityEngine.Object.DestroyImmediate(filter.gameObject);
            root.AddComponent<MeshFilter>().sharedMesh = StoreMesh(final, "SafetyFence"); root.AddComponent<MeshRenderer>().sharedMaterials = materials;
            foreach (var group in groups) UnityEngine.Object.DestroyImmediate(group);
        }
        static void WriteAssetMetrics()
        {
            var lines = new List<string> { "# 实际资产统计", "", "Unity 编辑器从最终 Mesh/Renderer/TextureImporter 读取；三角形包含不同时显示的 LOD，不能当作单帧 GPU 测量。", "", "## 原创网格", "", "| Mesh | 顶点 | 三角形 |", "|---|---:|---:|" };
            foreach (var kv in generatedMeshes.OrderBy(x => x.Key)) lines.Add($"| {kv.Key} | {kv.Value.vertexCount} | {kv.Value.triangles.Length / 3} |");
            lines.Add("\n## Prefab\n\n| Prefab | Renderer 数（含 LOD） | 唯一材质数 | 所有 LOD 三角形之和 | Collider |\n|---|---:|---:|---:|---:|");
            foreach (var path in Directory.GetFiles(Root + "/Prefabs", "*.prefab"))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path); var renderers = go.GetComponentsInChildren<Renderer>(true);
                var count = go.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh ? f.sharedMesh.triangles.Length / 3 : 0);
                lines.Add($"| {Path.GetFileNameWithoutExtension(path)} | {renderers.Length} | {renderers.SelectMany(r => r.sharedMaterials).Distinct().Count()} | {count} | {go.GetComponentsInChildren<Collider>(true).Length} |");
            }
            lines.Add("\n## 贴图\n\n| 文件 | 尺寸 | sRGB | 类型 |\n|---|---|---|---|");
            foreach (var path in Directory.GetFiles(Root + "/Textures").Where(p => p.EndsWith(".jpg") || p.EndsWith(".png")))
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                lines.Add($"| {Path.GetFileName(path)} | {t.width}×{t.height} | {importer.sRGBTexture} | {importer.textureType} |");
            }
            lines.Add("\n## 风险与建议\n\n- 松树使用 3 个真实几何 LOD，无 Alpha 叠层；材质开启 GPU Instancing。SRP Batcher、阴影和实例化的实际收益待主工程 Profiler 验证。\n- 所有环境装饰均无 Collider，未生成权威雪道、旗门触发器或计分对象；仅独立预览可使用无碰撞路面代理。\n- 2K 法线和颜色有 mipmap，雪面 UV 按 2 m 重复；移动端应再测 1K 与 ASTC。\n- 静态山体是几何体，远景接受雾化；阴影距离建议 80 m，远景关闭投影或烘焙。\n- 未使用透明树叶、屏幕模糊、体积云、运动模糊和雪体形变。护栏以不透明细杆实现，远处应禁用或合批。\n- 动态中文字库保留完整 Regular 源文件，可显示外部字幕；首次新字形生成和多 atlas 增长可能造成小幅停顿，正式演示前应预热预计字幕。\n- 文本超长时字幕与复盘采用明确省略；字幕分页/滚动策略需由开发方业务层处理。\n- 未测头显 GPU/CPU 帧时，不声称达到 90 Hz 或 APK 性能目标。\n");
            File.WriteAllLines(Root + "/Documentation/PERFORMANCE.md", lines); AssetDatabase.Refresh();
        }
        static void CreateTrackPreview()
        {
            var root = new GameObject("PREVIEW ONLY - Track visual and surface proxy");
            var layout = ReadLayout();
            var environment = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Alpine01Visual.prefab")); environment.transform.SetParent(root.transform, false);
            const int rows = 121, across = 9;
            var v = new Vector3[rows * across]; var uv = new Vector2[v.Length]; var tr = new List<int>();
            for (int r = 0; r < rows; r++)
            {
                float z = r * 5; var p = RouteAt(layout, z);
                for (int x = 0; x < across; x++)
                {
                    int k = r * across + x; v[k] = new Vector3(p.p.x + ((float)x / (across - 1) * 2 - 1) * p.w, p.p.y, z); uv[k] = new Vector2(v[k].x / 2, z / 2);
                    if (r < rows - 1 && x < across - 1) tr.AddRange(new[] { k, k + across, k + 1, k + 1, k + across, k + across + 1 });
                }
            }
            var surface = new Mesh { vertices = v, uv = uv, triangles = tr.ToArray() }; surface.RecalculateNormals(); surface.RecalculateBounds();
            // The proxy is preview-only; it is never inside Alpine01Visual or any production prefab.
            var proxyPath = Root + "/Preview/TrackSurfaceProxy.asset"; Asset(surface, proxyPath);
            MeshObject(root.transform, "PREVIEW ONLY - noncolliding surface proxy", AssetDatabase.LoadAssetAtPath<Mesh>(proxyPath), snow, Vector3.zero);
            foreach (var g in layout.gates)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/GateVisual.prefab")); go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(g.position[0], g.position[1], g.position[2]); go.transform.localRotation = Quaternion.Euler(0, g.yawDegrees, 0); go.transform.localScale = new Vector3(g.width / 8, 1, 1);
            }
        }
    }
}
