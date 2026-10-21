using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    // Keep the scene's linear lighting. Paint and composite the accepted UI in CSS sRGB space.
    public sealed class ApprovedUiRendererFeature:ScriptableRendererFeature
    {
        public Material compositeMaterial;
        public static RenderTexture ReviewUiTexture,ReviewCompositeTexture;
        ApprovedPass pass;
        public override void Create(){pass?.Dispose();pass=new ApprovedPass{renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing};}
        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data){if(!compositeMaterial||!ApprovedPresentation.Current||data.cameraData.cameraType!=CameraType.Game)return;pass.material=compositeMaterial;renderer.EnqueuePass(pass);}
        protected override void Dispose(bool disposing){pass?.Dispose();}

        sealed class ApprovedPass:ScriptableRenderPass
        {
            public Material material;
            RTHandle uiTarget,compositeTarget;
            readonly Dictionary<Graphic,Mesh> meshes=new();
            readonly Dictionary<Graphic,int> revisions=new();
            readonly Dictionary<Graphic,Material> materials=new();
            readonly Dictionary<Graphic,Matrix4x4[]> matrices=new();
            readonly List<Graphic> graphics=new();
            public ApprovedPass(){requiresIntermediateTexture=true;}
            sealed class Draw{public Mesh mesh;public Matrix4x4 transform;public Material material;}
            sealed class PaintData{public List<Draw> draws;}
            sealed class CompositeData{public TextureHandle scene,ui;public Material material;}
            public void Dispose(){uiTarget?.Release();compositeTarget?.Release();foreach(var mesh in meshes.Values)CoreUtils.Destroy(mesh);foreach(var mat in materials.Values)CoreUtils.Destroy(mat);meshes.Clear();materials.Clear();matrices.Clear();revisions.Clear();}

            Mesh MeshFor(Graphic graphic)
            {
                if(!meshes.TryGetValue(graphic,out var mesh)){mesh=new Mesh{name="Owned accepted UI geometry"};mesh.MarkDynamic();meshes[graphic]=mesh;}
                int revision=graphic is BrowserGlyphGraphic glyph?glyph.Revision:graphic.rectTransform.rect.GetHashCode()^graphic.color.GetHashCode();
                if(revisions.TryGetValue(graphic,out var previous)&&previous==revision)return mesh;revisions[graphic]=revision;
                if(graphic is BrowserGlyphGraphic text){text.CopyMesh(mesh);return mesh;}
                if(graphic is not Image image)return null;
                var r=image.rectTransform.rect;var sprite=image.overrideSprite;var uv=sprite?UnityEngine.Sprites.DataUtility.GetOuterUV(sprite):new Vector4(0,0,1,1);
                mesh.Clear();mesh.vertices=new[]{new Vector3(r.xMin,r.yMin),new Vector3(r.xMin,r.yMax),new Vector3(r.xMax,r.yMax),new Vector3(r.xMax,r.yMin)};
                mesh.uv=new[]{new Vector2(uv.x,uv.y),new Vector2(uv.x,uv.w),new Vector2(uv.z,uv.w),new Vector2(uv.z,uv.y)};mesh.colors=new[]{image.color,image.color,image.color,image.color};mesh.triangles=new[]{0,1,2,2,3,0};return mesh;
            }
            List<Draw> Draws(Matrix4x4 left,Matrix4x4 right)
            {
                graphics.Clear();ApprovedPresentation.Current.GetComponentsInChildren(false,graphics);var draws=new List<Draw>(graphics.Count);
                foreach(var graphic in graphics){if(!graphic.enabled)continue;var mesh=MeshFor(graphic);if(!mesh||mesh.vertexCount==0)continue;
                    if(!materials.TryGetValue(graphic,out var mat)){mat=new Material(ApprovedPresentation.Current.paintMaterial);materials[graphic]=mat;matrices[graphic]=new Matrix4x4[2];}
                    var model=graphic.transform.localToWorldMatrix;var pair=matrices[graphic];pair[0]=left*model;pair[1]=right*model;
                    mat.SetMatrixArray("_ApprovedMvp",pair);mat.SetTexture("_MainTex",graphic.mainTexture);mat.SetFloat("_ApprovedAlphaOnly",graphic is BrowserGlyphGraphic?1:0);
                    draws.Add(new Draw{mesh=mesh,transform=model,material=mat});
                }return draws;
            }
            public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data)
            {
                var descriptor=data.cameraData.cameraTargetDescriptor;descriptor.msaaSamples=1;descriptor.depthBufferBits=0;
                RenderingUtils.ReAllocateHandleIfNeeded(ref compositeTarget,descriptor,name:"Accepted UI composite output");descriptor.graphicsFormat=GraphicsFormat.R8G8B8A8_UNorm;
                RenderingUtils.ReAllocateHandleIfNeeded(ref uiTarget,descriptor,name:"Accepted UI browser paint");ReviewUiTexture=uiTarget.rt;ReviewCompositeTexture=compositeTarget.rt;
            }
            public override void Execute(ScriptableRenderContext context,ref RenderingData data)
            {
                var left=data.cameraData.GetGPUProjectionMatrix()*data.cameraData.GetViewMatrix();var right=data.cameraData.xr!=null&&data.cameraData.xr.singlePassEnabled?data.cameraData.GetGPUProjectionMatrix(1)*data.cameraData.GetViewMatrix(1):left;
                var cmd=CommandBufferPool.Get("Accepted UI CSS color compositor");CoreUtils.SetRenderTarget(cmd,uiTarget,ClearFlag.Color,Color.clear);cmd.SetViewport(new Rect(0,0,uiTarget.rt.width,uiTarget.rt.height));cmd.DisableScissorRect();
                foreach(var draw in Draws(left,right))cmd.DrawMesh(draw.mesh,draw.transform,draw.material,0,0);
                cmd.SetGlobalTexture("_ApprovedUiTexture",uiTarget);var scene=data.cameraData.renderer.cameraColorTargetHandle;
                Blitter.BlitCameraTexture(cmd,scene,compositeTarget,material,0);Blitter.BlitCameraTexture(cmd,compositeTarget,scene);context.ExecuteCommandBuffer(cmd);CommandBufferPool.Release(cmd);
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var resources=frame.Get<UniversalResourceData>();if(resources.isActiveTargetBackBuffer)return;var camera=frame.Get<UniversalCameraData>();
                var left=camera.GetGPUProjectionMatrix()*camera.GetViewMatrix();var right=camera.xr!=null&&camera.xr.singlePassEnabled?camera.GetGPUProjectionMatrix(1)*camera.GetViewMatrix(1):left;
                var scene=resources.activeColorTexture;var desc=graph.GetTextureDesc(scene);desc.name="Accepted UI sRGB layer";desc.colorFormat=GraphicsFormat.R8G8B8A8_UNorm;desc.depthBufferBits=DepthBits.None;desc.msaaSamples=MSAASamples.None;desc.clearBuffer=true;desc.clearColor=Color.clear;var ui=graph.CreateTexture(desc);
                using(var builder=graph.AddRasterRenderPass<PaintData>("Paint accepted UI in CSS color space",out var data)){data.draws=Draws(left,right);builder.SetRenderAttachment(ui,0,AccessFlags.Write);builder.SetRenderFunc((PaintData d,RasterGraphContext ctx)=>{foreach(var draw in d.draws)ctx.cmd.DrawMesh(draw.mesh,draw.transform,draw.material,0,0);});}
                var targetDesc=graph.GetTextureDesc(scene);targetDesc.name="Scene with accepted UI";targetDesc.clearBuffer=false;var target=graph.CreateTexture(targetDesc);
                using(var builder=graph.AddRasterRenderPass<CompositeData>("Composite accepted UI using CSS alpha",out var data)){data.scene=scene;data.ui=ui;data.material=material;builder.UseTexture(scene);builder.UseTexture(ui);builder.SetRenderAttachment(target,0,AccessFlags.Write);builder.AllowGlobalStateModification(true);builder.SetRenderFunc((CompositeData d,RasterGraphContext ctx)=>{ctx.cmd.SetGlobalTexture("_ApprovedUiTexture",d.ui);Blitter.BlitTexture(ctx.cmd,d.scene,new Vector4(1,1,0,0),d.material,0);});}
                resources.cameraColor=target;
            }
        }
    }
}
