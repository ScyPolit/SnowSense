using SnowSense.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace SnowSense.Editor
{
    public static partial class IntegratedBuild
    {
        static Material ApprovedMaterial()=>ApprovedMaterial("ApprovedPaint","SnowSense/Approved browser paint");
        static Material ApprovedMaterial(string name,string shader){var path=ApprovedPath+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find(shader)){name=name};AssetDatabase.CreateAsset(mat,path);}mat.enableInstancing=name=="ApprovedPaint";EditorUtility.SetDirty(mat);return mat;}
        static void ConfigureApprovedCompositor()
        {
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/SnowSense/Settings/IntegratedRenderer.asset");
            renderer.transparentLayerMask=~(1<<30);renderer.opaqueLayerMask=~(1<<30);
            var feature=renderer.rendererFeatures.Find(f=>f is ApprovedUiRendererFeature) as ApprovedUiRendererFeature;
            if(!feature){feature=ScriptableObject.CreateInstance<ApprovedUiRendererFeature>();feature.name="Accepted preview UI color compositor";AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);}
            feature.compositeMaterial=ApprovedMaterial("ApprovedComposite","SnowSense/Approved browser composite");feature.Create();renderer.SetDirty();EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);
        }
    }
}
