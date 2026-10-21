using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowSense.Gameplay;
using SnowSense.Presentation;
using SnowSense.Track;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SnowSense.Editor
{
    /// <summary>Reproducible, locally authored resort and equipment geometry. No downloaded model dependency.</summary>
    public static class ResortArtBuilder
    {
        const string P = "Assets/Presentation";
        static Material snow, steel, timber, glass, rubber, vertex;
        static readonly string[] ids = { "all_mountain", "carving", "racing" };
        public static void RenderEquipmentPreviews()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            try {
                var cameraObject=new GameObject("Equipment studio camera",typeof(Camera)); var camera=cameraObject.GetComponent<Camera>();
                camera.transform.position=new Vector3(-2.1f,1.75f,-3.3f); camera.transform.LookAt(new Vector3(.14f,.1f,0)); camera.orthographic=true; camera.orthographicSize=1.15f;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.065f,.14f,.2f); camera.allowHDR=false; camera.allowMSAA=true;
                var light=new GameObject("Studio key",typeof(Light)).GetComponent<Light>(); light.type=LightType.Directional; light.intensity=1.6f; light.transform.rotation=Quaternion.Euler(35,-28,0);
                RenderSettings.sun=light; RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.5f,.55f,.6f);
                var fill=new GameObject("Studio fill",typeof(Light)).GetComponent<Light>(); fill.type=LightType.Directional; fill.intensity=.7f; fill.transform.rotation=Quaternion.Euler(15,140,0);
                foreach(var id in ids) {
                    var root=new GameObject(id);
                    for(int side=-1;side<=1;side+=2) {
                        var ski=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P+"/Prefabs/Ski-"+id+".prefab")); ski.transform.SetParent(root.transform,false); ski.transform.localPosition=new Vector3(side*.15f,0,0); ski.transform.localRotation=Quaternion.Euler(-90,0,side*-6);
                        var pole=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P+"/Prefabs/Pole-"+id+".prefab")); pole.transform.SetParent(root.transform,false); pole.transform.localPosition=new Vector3(.57f+side*.08f,.9f,0); pole.transform.localRotation=Quaternion.Euler(0,0,side*3);
                    }
                    var rt=RenderTexture.GetTemporary(1024,600,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4); camera.targetTexture=rt; var active=RenderTexture.active;
                    try { camera.Render(); camera.Render(); RenderTexture.active=rt; var image=new Texture2D(1024,600,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1024,600),0,0); image.Apply(); File.WriteAllBytes(P+"/Textures/Equipment-"+id+".png",image.EncodeToPNG()); Object.DestroyImmediate(image); }
                    finally { camera.targetTexture=null; RenderTexture.active=active; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(root); }
                }
            } finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var id in ids) { var importer=(TextureImporter)AssetImporter.GetAtPath(P+"/Textures/Equipment-"+id+".png"); importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single; importer.maxTextureSize=1024; importer.mipmapEnabled=false; importer.SaveAndReimport(); }
        }
        public static void Build()
        {
            snow = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/Snow02-URP.mat");
            vertex = AssetDatabase.LoadAssetAtPath<Material>(P + "/Materials/AlpineVertex.mat");
            steel = Material("Resort-Steel", new Color(.18f, .23f, .27f), .58f, .65f);
            timber = Material("Resort-Timber", new Color(.25f, .13f, .065f), .22f);
            glass = Material("Resort-Window", new Color(.15f, .32f, .39f), .85f, .35f);
            rubber = Material("Equipment-Rubber", new Color(.035f, .045f, .06f), .15f);
            EffectMaterials();
            foreach (var texture in new[] { "snow_02_diffuse_2k.jpg", "snow_02_nor_gl_2k.jpg", "Snow02-MetallicSmoothness.png" })
            {
                var importer = AssetImporter.GetAtPath(P + "/Textures/" + texture) as TextureImporter;
                if (!importer) continue;
                importer.anisoLevel = 8; importer.mipmapEnabled = true; importer.mipMapBias = -.15f; importer.SaveAndReimport();
            }
            ConfigureSnow4K();
            BuildEquipment(); BuildTrees(); SmoothMountains();
            UpgradeEnvironment("Alpine01Visual", false); UpgradeEnvironment("MainMenuVisual", true);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            File.WriteAllText("handoff/integration/art-v004.json", JsonUtility.ToJson(new ArtReport {
                equipmentSets = 3, mountainGrid = 161, treeLods = 3, textureResolution = File.Exists(P+"/Textures/snow_02_diff_4k.jpg")?4096:2048,
                note = "Locally authored smooth geometry; Poly Haven CC0 snow. Native 4K enabled only after verified assets are available; Android texture cap 2K."
            }, true));
        }
        [Serializable] sealed class ArtReport { public int equipmentSets, mountainGrid, treeLods, textureResolution; public string note; }
        static void EffectMaterials()
        {
            string path=P+"/Materials/SnowDust.mat"; var dust=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!dust) {dust=new Material(Shader.Find("SnowSense/Snow Dust"));AssetDatabase.CreateAsset(dust,path);}
            path=P+"/Materials/SnowTrail.mat"; var trail=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!trail) {trail=new Material(Shader.Find("SnowSense/Snow Dust"));AssetDatabase.CreateAsset(trail,path);}
            trail.shader=Shader.Find("SnowSense/Snow Dust");trail.renderQueue=3000;trail.SetColor("_BaseColor",new Color(.77f,.84f,.9f,.45f));EditorUtility.SetDirty(trail);
        }
        static void ConfigureSnow4K()
        {
            if (!File.Exists(P+"/Textures/snow_02_diff_4k.jpg")) return;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var name in new[]{"snow_02_diff_4k.jpg","snow_02_nor_gl_4k.jpg","snow_02_rough_4k.jpg"}) {
                var importer=(TextureImporter)AssetImporter.GetAtPath(P+"/Textures/"+name);
                importer.textureType=name.Contains("nor_gl")?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=name.Contains("diff"); importer.maxTextureSize=4096; importer.mipmapEnabled=true; importer.anisoLevel=8;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.ASTC_6x6});
                importer.SaveAndReimport();
            }
            var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(P+"/Textures/snow_02_rough_4k.jpg");
            var ri=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(rough)); ri.isReadable=true; ri.SaveAndReimport();
            var pixels=rough.GetPixels32(); for(int i=0;i<pixels.Length;i++) pixels[i]=new Color32(0,0,0,(byte)(255-pixels[i].r));
            var packed=new Texture2D(rough.width,rough.height,TextureFormat.RGBA32,false,true); packed.SetPixels32(pixels); packed.Apply();
            File.WriteAllBytes(P+"/Textures/Snow04-MetallicSmoothness.png",packed.EncodeToPNG()); Object.DestroyImmediate(packed); ri.isReadable=false; ri.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var pi=(TextureImporter)AssetImporter.GetAtPath(P+"/Textures/Snow04-MetallicSmoothness.png"); pi.sRGBTexture=false; pi.maxTextureSize=4096; pi.mipmapEnabled=true; pi.anisoLevel=8;
            pi.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.ASTC_6x6}); pi.SaveAndReimport();
            snow.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(P+"/Textures/snow_02_diff_4k.jpg"));
            snow.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(P+"/Textures/snow_02_nor_gl_4k.jpg"));
            snow.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(P+"/Textures/Snow04-MetallicSmoothness.png"));
            snow.SetFloat("_BumpScale",.32f); snow.SetFloat("_Smoothness",.24f); snow.EnableKeyword("_NORMALMAP"); snow.EnableKeyword("_METALLICSPECGLOSSMAP"); EditorUtility.SetDirty(snow);
        }
        static Material Material(string name, Color color, float smoothness = .3f, float metallic = 0)
        {
            string path = P + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", smoothness); mat.SetFloat("_Metallic", metallic); mat.enableInstancing = true; EditorUtility.SetDirty(mat); return mat;
        }
        static Mesh Store(Mesh mesh, string name)
        {
            mesh.name = name; mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            var path = P + "/Models/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old); return old; }
            AssetDatabase.CreateAsset(mesh, path); return mesh;
        }
        static GameObject MeshNode(Transform parent, string name, Mesh mesh, Material mat, Vector3 p = default)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = p;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = mat; return go;
        }
        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.transform.localScale = scale; go.transform.localRotation = rotation ?? Quaternion.identity;
            Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = mat; return go;
        }
        static void Beam(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * .5f; go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); go.transform.localScale = new Vector3(radius * 2, Vector3.Distance(a, b) * .5f, radius * 2);
            Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = mat;
        }
        static void Save(GameObject go, string name) { PrefabUtility.SaveAsPrefabAsset(go, P + "/Prefabs/" + name + ".prefab"); Object.DestroyImmediate(go); }

        static void BuildEquipment()
        {
            var colors = new[] { new Color(.29f,.65f,.77f), new Color(.85f,.44f,.20f), new Color(.73f,.12f,.13f) };
            var definitions = new List<EquipmentDefinition>();
            for (int variant = 0; variant < 3; variant++)
            {
                string id = ids[variant]; var top = Material("Equipment-" + id, colors[variant], .62f, .28f);
                var accent = Material("Equipment-Accent-" + id, variant == 2 ? Color.white : new Color(.77f,.65f,.4f), .58f, .4f);
                var ski = new GameObject("Ski-" + id);
                MeshNode(ski.transform, "Laminated curved ski", Store(SkiMesh(variant), "Ski-" + id), top);
                MeshNode(ski.transform, "Steel running edges", Store(SkiMesh(variant, 1.035f, -.004f), "Ski-Edge-" + id), steel);
                // Separate short raised bindings and boots expose depth and avoid flat slab silhouettes.
                Box(ski.transform, "Binding rail", new Vector3(0,.035f,-.05f), new Vector3(.065f,.035f,.42f), rubber);
                Box(ski.transform, "Toe binding", new Vector3(0,.068f,.13f), new Vector3(.088f,.065f,.11f), steel);
                Box(ski.transform, "Heel binding", new Vector3(0,.08f,-.22f), new Vector3(.08f,.08f,.12f), steel);
                MeshNode(ski.transform,"Rounded boot shell",Store(RoundedBox(new Vector3(.095f,.13f,.28f),.023f),"BootShell"),rubber,new Vector3(0,.105f,-.025f));
                var cuff=MeshNode(ski.transform,"Rounded boot cuff",Store(RoundedBox(new Vector3(.094f,.16f,.125f),.022f),"BootCuff"),top,new Vector3(0,.22f,-.10f)); cuff.transform.localRotation=Quaternion.Euler(9,0,0);
                for (int i = 0; i < 3; i++) Box(ski.transform, "Buckle " + i, new Vector3(0,.153f + i * .04f,-.03f - i * .027f), new Vector3(.094f,.013f,.022f), accent);
                Box(ski.transform, "Tip inlay", new Vector3(0,.023f,.48f), new Vector3(.021f,.002f,.35f), accent);
                CombineStatic(ski); Save(ski, "Ski-" + id);
                var pole = new GameObject("Pole-" + id);
                Beam(pole.transform,"Aluminium shaft",new Vector3(0,-.13f,0),new Vector3(0,-1.18f,0),.0075f,top);
                Beam(pole.transform,"Textured grip",new Vector3(0,.025f,0),new Vector3(0,-.14f,0),.019f,rubber);
                for (int k=0;k<7;k++) MeshNode(pole.transform,"Grip ridge " + k,Store(Torus(.0195f,.0018f,24,6),"PoleGripRing"),steel,new Vector3(0,-.015f-k*.018f,0));
                MeshNode(pole.transform,"Snow basket",Store(Torus(.043f,.005f,32,8),"PoleBasket"),rubber,new Vector3(0,-1.12f,0));
                for(int k=0;k<4;k++) { float a=k*Mathf.PI*.5f; Beam(pole.transform,"Basket spoke",new Vector3(0,-1.12f,0),new Vector3(Mathf.Cos(a)*.043f,-1.12f,Mathf.Sin(a)*.043f),.0025f,rubber); }
                Beam(pole.transform,"Carbide tip",new Vector3(0,-1.18f,0),new Vector3(0,-1.23f,0),.004f,steel);
                CombineStatic(pole); Save(pole,"Pole-"+id);
                var path="Assets/SnowSense/Settings/Equipment-"+id+".asset";
                var definition=AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path);
                if(!definition) { definition=ScriptableObject.CreateInstance<EquipmentDefinition>(); AssetDatabase.CreateAsset(definition,path); }
                definition.id=id; definition.displayName=PresentationRoot.EquipmentName(id); definition.description="独立装备资源，可由商品与内容接口扩展";
                definition.skiPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(P+"/Prefabs/Ski-"+id+".prefab"); definition.polePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(P+"/Prefabs/Pole-"+id+".prefab");
                definition.stanceWidth=.32f; definition.productSku="snowsense."+id; definition.contentVersion="0.4.0"; EditorUtility.SetDirty(definition); definitions.Add(definition);
            }
            string catalogPath="Assets/SnowSense/Settings/EquipmentCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<EquipmentCatalog>(catalogPath);
            if(!catalog) { catalog=ScriptableObject.CreateInstance<EquipmentCatalog>(); AssetDatabase.CreateAsset(catalog,catalogPath); }
            catalog.items=definitions.ToArray(); EditorUtility.SetDirty(catalog);
            // Existing public prefab slots retain their GUIDs and receive the new all-mountain geometry.
            foreach(var pair in new[]{("Ski-all_mountain","SkiVisual"),("Pole-all_mountain","PoleVisual")}) {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P+"/Prefabs/"+pair.Item1+".prefab"));
                PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction); Save(go,pair.Item2);
            }
        }
        static Mesh SkiMesh(int variant, float widen=1, float lift=0)
        {
            const int rows=97, ring=8; var v=new Vector3[rows*ring]; var uv=new Vector2[v.Length]; var tr=new List<int>();
            float length=variant==2 ? 1.88f : variant==1 ? 1.68f : 1.76f;
            for(int i=0;i<rows;i++) {
                float t=(float)i/(rows-1), z=(t-.5f)*length;
                float half=(.045f+.019f*Mathf.Pow(Mathf.Abs(t-.5f)*2,1.6f))*(variant==1?1.13f:variant==2?.90f:1)*widen;
                float cap=Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(t,1-t)/.035f)); half*=Mathf.Max(.08f,cap);
                float y=.013f+Mathf.Pow(Mathf.Max(0,(t-.82f)/.18f),2)*.095f+Mathf.Pow(Mathf.Max(0,(.08f-t)/.08f),2)*.025f+lift;
                for(int j=0;j<ring;j++) {
                    float a=j*Mathf.PI*2/ring; int k=i*ring+j;
                    v[k]=new Vector3(Mathf.Cos(a)*half,y+Mathf.Sin(a)*.008f,z); uv[k]=new Vector2((Mathf.Cos(a)+1)*.5f,t);
                    if(i<rows-1) { int n=i*ring+(j+1)%ring; tr.AddRange(new[]{k,n,k+ring,n,n+ring,k+ring}); }
                }
            }
            return new Mesh { vertices=v,uv=uv,triangles=tr.ToArray() };
        }
        static Mesh Torus(float radius,float tube,int segments,int sides)
        {
            var v=new Vector3[segments*sides]; var uv=new Vector2[v.Length]; var tr=new List<int>();
            for(int i=0;i<segments;i++) for(int j=0;j<sides;j++) {
                float a=i*Mathf.PI*2/segments,b=j*Mathf.PI*2/sides; int k=i*sides+j;
                v[k]=new Vector3(Mathf.Cos(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(b)*tube,Mathf.Sin(a)*(radius+Mathf.Cos(b)*tube)); uv[k]=new Vector2((float)i/segments,(float)j/sides);
                int n=i*sides+(j+1)%sides, q=((i+1)%segments)*sides+j, r=((i+1)%segments)*sides+(j+1)%sides;
                tr.AddRange(new[]{k,n,q,n,r,q});
            }
            return new Mesh { vertices=v,uv=uv,triangles=tr.ToArray() };
        }
        static Mesh RoundedBox(Vector3 size,float radius)
        {
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var tr=new List<int>(); const int ring=24,rows=9;
            for(int y=0;y<rows;y++) {
                float fy=(float)y/(rows-1), edge=Mathf.Min(fy,1-fy)*size.y;
                float inset=radius-Mathf.Sqrt(Mathf.Max(0,radius*radius-Mathf.Pow(Mathf.Max(0,radius-edge),2)));
                for(int i=0;i<ring;i++) {
                    float a=i*Mathf.PI*2/ring, co=Mathf.Cos(a),si=Mathf.Sin(a);
                    v.Add(new Vector3(Mathf.Sign(co)*(size.x*.5f-radius)+co*(radius-inset),(fy-.5f)*size.y,Mathf.Sign(si)*(size.z*.5f-radius)+si*(radius-inset)));
                    uv.Add(new Vector2((float)i/ring,fy));
                    if(y<rows-1) { int k=y*ring+i,n=y*ring+(i+1)%ring; tr.AddRange(new[]{k,k+ring,n,n,k+ring,n+ring}); }
                }
            }
            for(int i=1;i<ring-1;i++) {tr.AddRange(new[]{0,i+1,i,(rows-1)*ring,(rows-1)*ring+i,(rows-1)*ring+i+1});}
            return new Mesh{vertices=v.ToArray(),uv=uv.ToArray(),triangles=tr.ToArray()};
        }
        static void SmoothMountains()
        {
            for(int i=0;i<11;i++) {
                bool menu=i>=7; int ix=menu?i-7:i; string name=(menu?"MenuPeak":"Mountain")+ix;
                float width=menu?330+ix*65:460+ix*23, height=menu?225+ix*40:230+ix%3*70, seed=menu?93+ix*8:7+ix*11;
                const int n=161; var v=new Vector3[n*n]; var uv=new Vector2[v.Length]; var c=new Color[v.Length]; var tr=new List<int>();
                for(int z=0;z<n;z++) for(int x=0;x<n;x++) {
                    float px=(float)x/(n-1)*2-1,pz=(float)z/(n-1)*2-1; int k=z*n+x;
                    float radial=Mathf.Sqrt(px*px+pz*pz*.95f), envelope=Mathf.Pow(Mathf.Max(0,1-radial),1.28f);
                    float ridge=1-Mathf.Abs(Mathf.PerlinNoise(px*4+seed,pz*4+seed)*2-1);
                    float detail=Mathf.PerlinNoise(px*19+seed,pz*19+seed);
                    v[k]=new Vector3(px*width,envelope*height*(.64f+ridge*.42f+detail*.15f),pz*width); uv[k]=new Vector2(px,pz);
                    if(x<n-1&&z<n-1) tr.AddRange(new[]{k,k+n,k+1,k+1,k+n,k+n+1});
                }
                var mesh=new Mesh{vertices=v,uv=uv,triangles=tr.ToArray()}; mesh.RecalculateNormals();
                var normals=mesh.normals;
                for(int k=0;k<c.Length;k++) { float noise=Mathf.PerlinNoise(v[k].x*.05f+seed,v[k].z*.05f+seed); float exposure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.88f,normals[k].y+(noise-.5f)*.22f)); c[k]=Color.Lerp(new Color(.32f,.38f,.42f),new Color(.88f,.94f,.96f),exposure); }
                mesh.colors=c; Store(mesh,name);
            }
        }
        static void BuildTrees()
        {
            var tree=new GameObject("PineTreeVisual"); var group=tree.AddComponent<LODGroup>(); var lods=new LOD[3];
            for(int l=0;l<3;l++) {
                var v=new List<Vector3>(); var c=new List<Color>(); var tr=new List<int>(); int tiers= l==0?14:l==1?9:6, spokes=l==0?10:l==1?7:5;
                AddCone(v,c,tr,Vector3.zero,Vector3.up*8,.19f,.045f,12,new Color(.18f,.13f,.085f));
                for(int tier=0;tier<tiers;tier++) {
                    float t=(float)tier/(tiers-1), y=1.1f+t*6.4f, reach=(1-t)*2.05f+.16f;
                    for(int s=0;s<spokes;s++) {
                        float a=s*Mathf.PI*2/spokes+tier*1.31f;
                        var start=new Vector3(Mathf.Cos(a)*reach*.35f,y+.16f,Mathf.Sin(a)*reach*.35f);
                        var end=new Vector3(Mathf.Cos(a)*reach,y-.28f,Mathf.Sin(a)*reach);
                        AddCone(v,c,tr,end,start,reach*.20f,.035f,l==0?8:6,new Color(.09f,.20f,.16f));
                        // Snow caps occupy upper branches rather than an opaque triangle cone silhouette.
                        AddCone(v,c,tr,end+Vector3.up*.065f,start+Vector3.up*.12f,reach*.17f,.015f,l==0?8:6,new Color(.86f,.94f,.96f));
                    }
                }
                var mesh=new Mesh{vertices=v.ToArray(),colors=c.ToArray(),triangles=tr.ToArray()};
                var node=MeshNode(tree.transform,"Pine LOD"+l,Store(mesh,"Pine-LOD"+l),vertex);
                lods[l]=new LOD(new[]{.10f,.035f,.008f}[l],new[]{node.GetComponent<Renderer>()});
            }
            group.SetLODs(lods); group.RecalculateBounds(); Save(tree,"PineTreeVisual");
        }
        static void AddCone(List<Vector3> v,List<Color> colors,List<int> tr,Vector3 a,Vector3 b,float ra,float rb,int segments,Color color)
        {
            var q=Quaternion.FromToRotation(Vector3.up,(b-a).normalized); int start=v.Count;
            for(int row=0;row<2;row++) for(int j=0;j<=segments;j++) {
                float angle=j*Mathf.PI*2/segments; v.Add((row==0?a:b)+q*new Vector3(Mathf.Cos(angle)*(row==0?ra:rb),0,Mathf.Sin(angle)*(row==0?ra:rb))); colors.Add(color);
            }
            for(int j=0;j<segments;j++) { int k=start+j,n=k+segments+1; tr.AddRange(new[]{k,n,k+1,k+1,n,n+1}); }
        }
        static void UpgradeEnvironment(string name,bool menu)
        {
            var root=PrefabUtility.LoadPrefabContents(P+"/Prefabs/"+name+".prefab");
            try {
                var old=root.transform.Find("Resort infrastructure 0.4"); if(old) Object.DestroyImmediate(old.gameObject);
                var infrastructure=new GameObject("Resort infrastructure 0.4"); infrastructure.transform.SetParent(root.transform,false);
                var layout=JsonUtility.FromJson<TrackLayout>(File.ReadAllText("handoff/shared/track-layout.json"));
                if(menu) {
                    Lodge(infrastructure.transform,new Vector3(-31,-1.5f,60),1.25f,18);
                    VillageSlope(infrastructure.transform);
                    Lift(infrastructure.transform,new Vector3(42,7.5f,52),new Vector3(100,125.5f,470),false);
                    for(int i=0;i<5;i++) TrailSign(infrastructure.transform,new Vector3(12,-1.5f,22+i*15),"SNOWSENSE",i%2==0);
                } else {
                    for(int i=0;i<4;i++) {
                        float z=45+i*150; var p=TrackSampler.Center(layout,z,out var width);
                        Lodge(infrastructure.transform,new Vector3(p.x+width+21,p.y+2,z),i==0?1:.7f,i*29-12);
                    }
                    var a=TrackSampler.Center(layout,15,out var aw); var b=TrackSampler.Center(layout,560,out var bw);
                    Lift(infrastructure.transform,new Vector3(a.x-aw-28,a.y+9,15),new Vector3(b.x-bw-28,b.y+9,560),true);
                    for(int i=0;i<18;i++) { float z=12+i*32; var p=TrackSampler.Center(layout,z,out var width); TrailSign(infrastructure.transform,p+new Vector3(width+2.2f,.3f,0),i%3==0?"ALPINE 01":"雪岭初航",i%2==0); }
                    Gantry(infrastructure.transform,TrackSampler.Center(layout,5,out _),"雪岭初航  /  START",28);
                    Gantry(infrastructure.transform,layout.finish.Position,"SNOWSENSE  /  FINISH",32);
                    // A distant ridge provides a continuous valley instead of isolated floating cones.
                    for(int side=-1;side<=1;side+=2) for(int i=0;i<5;i++) {
                        var go=MeshNode(infrastructure.transform,"Distant ridge",AssetDatabase.LoadAssetAtPath<Mesh>(P+"/Models/Mountain"+(i%7)+".asset"),vertex,new Vector3(side*(1100+i*40),-200,200+i*280));
                        go.transform.localScale=new Vector3(1.2f,1.25f,1.35f); go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root,P+"/Prefabs/"+name+".prefab");
            } finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        static void Lodge(Transform parent,Vector3 position,float scale,float yaw)
        {
            var root=new GameObject("Alpine timber chalet"); root.transform.SetParent(parent,false); root.transform.localPosition=position; root.transform.localScale=Vector3.one*scale; root.transform.localRotation=Quaternion.Euler(0,yaw,0);
            Box(root.transform,"Stone foundation",new Vector3(0,.45f,0),new Vector3(10,.9f,7),steel);
            Box(root.transform,"Timber walls",new Vector3(0,2.4f,0),new Vector3(9.5f,3.4f,6.6f),timber);
            for(int side=-1;side<=1;side+=2) {
                Box(root.transform,"Roof",new Vector3(side*2.7f,4.9f,0),new Vector3(6.1f,.22f,8.2f),steel,Quaternion.Euler(0,0,-side*24));
                Box(root.transform,"Roof snow",new Vector3(side*2.7f,5.04f,0),new Vector3(6.14f,.22f,8.25f),snow,Quaternion.Euler(0,0,-side*24));
                for(int j=-1;j<=1;j++) { Box(root.transform,"Window",new Vector3(j*2.65f,2.7f,side*3.34f),new Vector3(1.65f,1.65f,.055f),glass); Box(root.transform,"Window mullion",new Vector3(j*2.65f,2.7f,side*3.39f),new Vector3(.08f,1.72f,.07f),timber); }
            }
            for(int i=0;i<12;i++) Box(root.transform,"Cladding rail",new Vector3(0,1.1f+i*.24f,-3.34f),new Vector3(9.6f,.045f,.045f),steel);
            Box(root.transform,"Chimney",new Vector3(2,5.8f,1.8f),new Vector3(.65f,2.6f,.7f),steel);
            Box(root.transform,"Deck",new Vector3(0,.6f,-5.1f),new Vector3(10,.25f,3.2f),timber);
            for(int i=0;i<7;i++) Beam(root.transform,"Deck railing",new Vector3(-4.5f+i*1.5f,.7f,-6.6f),new Vector3(-4.5f+i*1.5f,1.6f,-6.6f),.045f,timber);
            Beam(root.transform,"Hand rail",new Vector3(-4.7f,1.6f,-6.6f),new Vector3(4.7f,1.6f,-6.6f),.05f,timber);
            CombineStatic(root);
        }
        static void VillageSlope(Transform parent)
        {
            const int rows=161,columns=65; var v=new Vector3[rows*columns]; var uv=new Vector2[v.Length]; var tr=new List<int>();
            for(int z=0;z<rows;z++) for(int x=0;x<columns;x++) {
                float t=(float)z/(rows-1), across=(float)x/(columns-1)*2-1; int k=z*columns+x;
                float height=Mathf.Clamp01((t*620-52)/418)*118;
                v[k]=new Vector3(42+Mathf.Clamp01((t*620-52)/418)*58+across*110,-1.5f+height*Mathf.Pow(Mathf.Cos(across*Mathf.PI*.5f),.65f),t*620);
                uv[k]=new Vector2(v[k].x/2,v[k].z/2);
                if(x<columns-1&&z<rows-1) tr.AddRange(new[]{k,k+columns,k+1,k+1,k+columns,k+columns+1});
            }
            MeshNode(parent,"Village lift snow slope - visual only",Store(new Mesh{vertices=v,uv=uv,triangles=tr.ToArray()},"VillageLiftSlope"),snow);
        }
        static void Gantry(Transform parent,Vector3 p,string text,float width)
        {
            var go=new GameObject(text); go.transform.SetParent(parent,false); go.transform.localPosition=p;
            for(int sign=-1;sign<=1;sign+=2) Beam(go.transform,"Frame upright",new Vector3(sign*width*.5f,0,0),new Vector3(sign*width*.5f,5,0),.15f,steel);
            Box(go.transform,"Gantry header",new Vector3(0,4.7f,0),new Vector3(width+1,1.1f,.35f),steel);
            SignText(go.transform,text,new Vector3(0,4.7f,-.2f),width,.7f);
        }
        static void TrailSign(Transform parent,Vector3 p,string title,bool blue)
        {
            var root=new GameObject("Trail direction sign"); root.transform.SetParent(parent,false); root.transform.localPosition=p;
            Beam(root.transform,"Post",Vector3.zero,Vector3.up*2.8f,.07f,timber);
            var mat=Material(blue?"Trail-Blue":"Trail-Red",blue?new Color(.025f,.20f,.35f):new Color(.65f,.10f,.07f));
            Box(root.transform,"Trail marker",new Vector3(0,2.4f,0),new Vector3(2.2f,.65f,.12f),mat);
            SignText(root.transform,title,new Vector3(0,2.4f,-.07f),2,.4f);
        }
        static void SignText(Transform parent,string value,Vector3 p,float w,float h)
        {
            var go=new GameObject("Resort typography",typeof(TextMeshPro)); go.transform.SetParent(parent,false); go.transform.localPosition=p; go.transform.localRotation=Quaternion.identity;
            var text=go.GetComponent<TextMeshPro>(); text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(P+"/Fonts/NotoSansSC-Dynamic.asset"); text.text=value; text.fontSize=3; text.enableAutoSizing=true; text.fontSizeMin=.4f; text.fontSizeMax=3; text.color=Color.white; text.alignment=TextAlignmentOptions.Center; text.rectTransform.sizeDelta=new Vector2(w,h);
        }
        static void Lift(Transform parent,Vector3 lower,Vector3 upper,bool course)
        {
            var root=new GameObject(course?"Course chairlift":"Village chairlift"); root.transform.SetParent(parent,false); var motion=root.AddComponent<ResortMotion>(); motion.lower=lower; motion.upper=upper;
            var direction=(upper-lower).normalized; var side=Vector3.Cross(Vector3.up,direction).normalized*2.8f;
            for(int i=0;i<7;i++) {
                var p=Vector3.Lerp(lower,upper,i/6f); Beam(root.transform,"Lift tower",p-Vector3.up*9,p,.24f,steel);
                Beam(root.transform,"Tower head",p-side*1.3f,p+side*1.3f,.18f,steel);
                for(int sign=-1;sign<=1;sign+=2) Beam(root.transform,"Sheave train",p+side*sign-direction*1.2f,p+side*sign+direction*1.2f,.11f,rubber);
                if(i<6) {
                    var next=Vector3.Lerp(lower,upper,(i+1)/6f);
                    for(int sign=-1;sign<=1;sign+=2) for(int s=0;s<8;s++) {
                        float t=s/8f,u=(s+1)/8f; var a=Vector3.Lerp(p,next,t)+side*sign-Vector3.up*Mathf.Sin(t*Mathf.PI)*.6f;
                        var b=Vector3.Lerp(p,next,u)+side*sign-Vector3.up*Mathf.Sin(u*Mathf.PI)*.6f;
                        Beam(root.transform,"Haul rope",a,b,.026f,steel);
                    }
                }
            }
            // Keep each animated chair combined into three shared-material renderers.
            var chairs=new List<Transform>(); int count=course?24:16; motion.spacing=(Vector3.Distance(lower,upper)*2+2*Mathf.PI*2.8f)/count;
            for(int i=0;i<count;i++) {
                var chair=new GameObject("Chair "+i); chair.transform.SetParent(root.transform,false);
                Beam(chair.transform,"Hanger",Vector3.zero,new Vector3(0,-2.1f,0),.045f,steel);
                Box(chair.transform,"Bench",new Vector3(0,-2.25f,.2f),new Vector3(2.3f,.18f,.65f),rubber);
                Box(chair.transform,"Seat back",new Vector3(0,-1.9f,.55f),new Vector3(2.3f,.65f,.12f),glass);
                Beam(chair.transform,"Safety bar",new Vector3(-1.2f,-1.7f,-.25f),new Vector3(1.2f,-1.7f,-.25f),.035f,steel);
                CombineStatic(chair); chair.transform.localPosition=Vector3.Lerp(lower,upper,(float)i/count)+side; chairs.Add(chair.transform);
            }
            motion.chairs=chairs.ToArray();
            foreach(var p in new[]{lower,upper}) { var station=new GameObject("Lift station"); station.transform.SetParent(root.transform,false); station.transform.localPosition=p-Vector3.up*9; Box(station.transform,"Station cabin",new Vector3(0,3,0),new Vector3(9,6,12),steel); Box(station.transform,"Glazed front",new Vector3(0,4,-6.02f),new Vector3(7,2,.05f),glass); Box(station.transform,"Snow roof",new Vector3(0,6.2f,0),new Vector3(10,.4f,13),snow); CombineStatic(station); }
            // Merge only nonanimated root meshes. Chair transforms are deliberately excluded.
            CombineStatic(root,true);
        }
        static void CombineStatic(GameObject root,bool directOnly=false)
        {
            var filters=root.GetComponentsInChildren<MeshFilter>().Where(f=>!directOnly||f.transform.parent==root.transform).ToArray();
            foreach(var group in filters.GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial)) {
                var combine=group.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=root.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32}; mesh.CombineMeshes(combine,true,true);
                string key=root.name.Replace(" ","-")+"-"+group.Key.name;
                MeshNode(root.transform,"Batched "+group.Key.name,Store(mesh,key),group.Key);
            }
            foreach(var f in filters) Object.DestroyImmediate(f.gameObject);
        }
    }
}
