using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    [Serializable] public sealed class BrowserRect { public float x,y,width,height; }
    [Serializable] public sealed class BrowserGlyph {public int code,atlas,x,y,w,h;public float advance;}
    [Serializable] public sealed class BrowserFontData
    {
        public string id,family,weight,style,color,align,atlasId;public bool fullCjk;public float size,lineHeight,spacing,ascent,descent,pad,scale;public int atlasCount;public BrowserGlyph[] glyphs;
        [NonSerialized] public Dictionary<int,BrowserGlyph> lookup;
        public void Prepare(){if(lookup!=null)return;lookup=new();foreach(var g in glyphs)lookup[g.code]=g;}
    }
    [Serializable] public sealed class BrowserLive {public string key,fontId,text;public BrowserRect rect;public float baseline;}
    [Serializable] public sealed class BrowserAttributes
    {
        public string go,action,mode,equipment,category,displayGroup,followGroup,preset,value,set,setting,audition,hand;
    }
    [Serializable] public sealed class BrowserControlData
    {
        public int id;public string tag,type,normal,hover,on,off,onHover,offHover;public string[] frames;public BrowserRect rect;public BrowserAttributes data;public float min,max,step;
    }
    [Serializable] public sealed class BrowserPaintLayer {public string paint;public BrowserRect rect;}
    [Serializable] public sealed class BrowserVariantData
    {
        public string key,screen,mode,equipment,category,display,follow,cluster;public int step,mask,captionLines;public bool caption;public string[] fields;public BrowserRect rect,baseRect;public string @base;public BrowserPaintLayer[] baseLayers;public BrowserLive[] live;public BrowserControlData[] controls;
    }
    [Serializable] public sealed class BrowserDocument {public int width,height;public BrowserVariantData[] variants;public BrowserFontData[] fonts;}

    // Browser-generated glyph coverage and advances preserve the approved font raster and its metrics.
    public sealed class BrowserText : MonoBehaviour
    {
        public ApprovedPresentation owner;public string fontId;public string text="";public float baseline;
        readonly List<BrowserGlyphGraphic> graphics=new();string previous;
        public void Set(string value)
        {
            value??="";if(previous==value)return;previous=text=value;
            var font=owner.Font(fontId);if(font==null)return;font.Prepare();
            while(graphics.Count<font.atlasCount){var go=new GameObject("Browser glyph atlas",typeof(RectTransform),typeof(CanvasRenderer));go.layer=30;go.transform.SetParent(transform,false);var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.pivot=new(0,1);rt.anchoredPosition=Vector2.zero;rt.sizeDelta=Vector2.zero;var g=go.AddComponent<BrowserGlyphGraphic>();g.raycastTarget=false;g.material=owner.paintMaterial;graphics.Add(g);}
            var lists=new List<UIVertex>[font.atlasCount];for(int i=0;i<lists.Length;i++)lists[i]=new();
            var rect=((RectTransform)transform).rect;float x=0,y=0;ColorUtility.TryParseHtmlString(ToHtml(font.color),out var color);
            var lines=new List<List<BrowserGlyph>>{new()};float lineWidth=0;foreach(char c in value){if(c=='\n'){lines.Add(new());lineWidth=0;continue;}if(!font.lookup.TryGetValue(c,out var glyph)&&!font.lookup.TryGetValue('?',out glyph))continue;if(lineWidth+glyph.advance>rect.width+.1f&&lines[^1].Count>0){lines.Add(new());lineWidth=0;}lines[^1].Add(glyph);lineWidth+=glyph.advance+font.spacing;}
            foreach(var line in lines){float width=0;foreach(var g in line)width+=g.advance+font.spacing;x=font.align=="right"?rect.width-width:font.align=="center"?(rect.width-width)/2:0;
                foreach(var glyph in line){float left=x-font.pad,top=y+baseline-font.ascent-font.pad,w=glyph.w/font.scale,h=glyph.h/font.scale;var uv=new Rect(glyph.x/2048f,1-(glyph.y+glyph.h)/2048f,glyph.w/2048f,glyph.h/2048f);var list=lists[glyph.atlas];
                    Add(list,new(left,-top-h),new(uv.xMin,uv.yMin),color);Add(list,new(left,-top),new(uv.xMin,uv.yMax),color);Add(list,new(left+w,-top),new(uv.xMax,uv.yMax),color);Add(list,new(left+w,-top-h),new(uv.xMax,uv.yMin),color);x+=glyph.advance+font.spacing;}
                y+=font.lineHeight;if(y>=rect.height+font.lineHeight*.1f)break;
            }
            for(int i=0;i<graphics.Count;i++)graphics[i].Set(owner.Atlas(font.id,i),lists[i]);
        }
        static string ToHtml(string value){if(value.StartsWith("rgb")){var p=value[(value.IndexOf('(')+1)..value.IndexOf(')')].Split(',');return $"#{int.Parse(p[0]):X2}{int.Parse(p[1]):X2}{int.Parse(p[2]):X2}";}return value;}
        static void Add(List<UIVertex> list,Vector2 pos,Vector2 uv,Color color){var v=UIVertex.simpleVert;v.position=pos;v.uv0=uv;v.color=color;list.Add(v);}
    }
}
