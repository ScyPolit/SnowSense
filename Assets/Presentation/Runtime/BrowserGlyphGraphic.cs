using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace SnowSense.Presentation
{
    public sealed class BrowserGlyphGraphic:MaskableGraphic
    {
        Texture2D atlas;List<UIVertex> vertices=new();public override Texture mainTexture=>atlas?atlas:Texture2D.whiteTexture;
        public int Revision{get;private set;}
        public void Set(Texture2D texture,List<UIVertex> values){atlas=texture;vertices=values;Revision++;SetVerticesDirty();SetMaterialDirty();}
        public void CopyMesh(Mesh mesh){using var helper=new VertexHelper();Fill(helper);helper.FillMesh(mesh);}
        protected override void OnPopulateMesh(VertexHelper helper)=>Fill(helper);
        void Fill(VertexHelper helper){helper.Clear();for(int i=0;i<vertices.Count;i+=4){helper.AddVert(vertices[i]);helper.AddVert(vertices[i+1]);helper.AddVert(vertices[i+2]);helper.AddVert(vertices[i+3]);helper.AddTriangle(i,i+1,i+2);helper.AddTriangle(i+2,i+3,i);}}
    }
}
