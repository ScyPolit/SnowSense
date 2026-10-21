using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowSense.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Editor
{
    public static partial class IntegratedBuild
    {
        const string ApprovedPath="Assets/Presentation/Approved";
        static void AddProductUi(PresentationRoot root)
        {
            foreach(var t in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
            var old=root.GetComponent<ApprovedPresentation>();if(old)UnityEngine.Object.DestroyImmediate(old);
            var approved=root.gameObject.AddComponent<ApprovedPresentation>();approved.document=AssetDatabase.LoadAssetAtPath<TextAsset>(ApprovedPath+"/approved-ui.json");
            if(!approved.document)throw new InvalidOperationException("Run scripts/Export-ApprovedUi.cjs before building.");
            approved.paintMaterial=ApprovedMaterial();
            var used=new HashSet<string>();foreach(var d in approved.Document.variants){if(d.baseLayers?.Length>0){foreach(var layer in d.baseLayers)used.Add(layer.paint);}else used.Add(d.@base);foreach(var c in d.controls){foreach(var key in new[]{c.normal,c.hover,c.on,c.off,c.onHover,c.offHover})if(!string.IsNullOrEmpty(key))used.Add(key);if(c.frames!=null)foreach(var key in c.frames)used.Add(key);}}
            var images=new Dictionary<string,Sprite>();foreach(var key in used){var p=ApprovedPath+"/PaintPremultiplied/"+key+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(p);
                if(importer.textureType!=TextureImporterType.Sprite||importer.sRGBTexture||importer.maxTextureSize<4096||importer.textureCompression!=TextureImporterCompression.Uncompressed){importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.sRGBTexture=false;importer.mipmapEnabled=false;importer.alphaIsTransparency=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();}images[key]=AssetDatabase.LoadAssetAtPath<Sprite>(p);}
            approved.paint=images.Values.ToArray();approved.fontAtlases=BuildBrowserFontAtlases(approved.Document);approved.document=AssetDatabase.LoadAssetAtPath<TextAsset>(ApprovedPath+"/approved-ui-runtime.json");
            root.screens=Array.Empty<PresentationRoot.Screen>();root.bindings=Array.Empty<PresentationRoot.Binding>();root.previewBadge=null;root.inputError=null;root.tutorialHint=null;root.subtitlePanel=null;root.statusToast=null;root.competitionDetail=null;root.coachIndicator=null;root.calibrationConfirm=null;root.steering=root.haptics=root.volume=root.poleStrength=null;
            root.hudVisibility=Array.Empty<PresentationRoot.Visibility>();root.hudCorners=Array.Empty<PresentationRoot.Corner>();root.localPanels=Array.Empty<PresentationRoot.LocalPanel>();root.preferenceToggles=Array.Empty<SettingToggle>();root.preferenceSliders=Array.Empty<SettingSlider>();root.menuTabs=Array.Empty<MenuTab>();root.selectionMarks=Array.Empty<SelectionMark>();root.resetCategoryButton=null;
            root.approved=approved;root.GetComponent<RectTransform>().sizeDelta=new(1672,941);root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var pages=new Dictionary<string,RectTransform>();foreach(var key in new[]{"main_menu","mode_select","track_select","calibration","skiing","paused","results","equipment","settings","device_test"}){var page=UiRect(root.transform,key,0,0,1672,941);pages[key]=page;root.screens=root.screens.Append(new PresentationRoot.Screen{key=key,view=page.gameObject}).ToArray();}
            var views=new List<ApprovedPresentation.PaintedVariant>();foreach(var d in approved.Document.variants){
                var parent=UiRect(pages[d.screen],d.key,d.rect.x,d.rect.y,d.rect.width,d.rect.height);var br=d.baseRect??d.rect;
                if(d.baseLayers?.Length>0){foreach(var layer in d.baseLayers){var lr=layer.rect;ApprovedPaint(parent,"Accepted HTML paint",lr.x-d.rect.x,lr.y-d.rect.y,lr.width,lr.height,images[layer.paint],approved.paintMaterial);}}
                else ApprovedPaint(parent,"Accepted HTML paint",br.x-d.rect.x,br.y-d.rect.y,br.width,br.height,images[d.@base],approved.paintMaterial);
                var labels=new List<BrowserText>();foreach(var live in d.live){var r=UiRect(parent,live.key,live.rect.x-d.rect.x,live.rect.y-d.rect.y,live.rect.width,live.rect.height);r.pivot=new(0,1);var text=r.gameObject.AddComponent<BrowserText>();text.owner=approved;text.fontId=live.fontId;text.baseline=live.baseline;labels.Add(text);}
                var toggles=new List<ApprovedToggle>();var ranges=new List<ApprovedRange>();foreach(var c in d.controls){
                    var r=UiRect(parent,"Control "+c.id,Mathf.Floor(c.rect.x)-d.rect.x,Mathf.Floor(c.rect.y)-d.rect.y,Mathf.Ceil(c.rect.width),Mathf.Ceil(c.rect.height));var image=r.gameObject.AddComponent<Image>();image.material=approved.paintMaterial;image.raycastTarget=true;
                    if(c.type=="checkbox"){var toggle=r.gameObject.AddComponent<ApprovedToggle>();toggle.field=c.data.setting;toggle.image=image;toggle.on=images[c.on];toggle.off=images[c.off];image.sprite=toggle.off;toggles.Add(toggle);}
                    else if(c.type=="range"){
                        image.sprite=images[c.frames[0]];var slider=r.gameObject.AddComponent<Slider>();slider.minValue=c.min;slider.maxValue=c.max;slider.transition=Selectable.Transition.None;slider.targetGraphic=image;
                        var handle=UiRect(r,"Input handle",0,0,1,c.rect.height);slider.handleRect=handle;var range=r.gameObject.AddComponent<ApprovedRange>();range.field=c.data.setting;range.slider=slider;range.image=image;range.frames=c.frames.Select(k=>images[k]).ToArray();range.step=c.step;ranges.Add(range);
                        if(c.data.setting=="poleStrength")root.poleStrength=slider;else if(c.data.setting=="steerSensitivity")root.steering=slider;else if(c.data.setting=="masterVolume")root.volume=slider;else if(c.data.setting=="hapticIntensity")root.haptics=slider;
                    }else{
                        image.sprite=images[c.normal];var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{highlightedSprite=images[c.hover],pressedSprite=images[c.hover],selectedSprite=images[c.hover],disabledSprite=images[c.normal]};button.navigation=new Navigation{mode=Navigation.Mode.None};var command=r.gameObject.AddComponent<ApprovedButton>();MapApprovedCommand(command,c.data,d);
                        if(!string.IsNullOrEmpty(c.data.set)){command.setting=c.data.set;command.settingValue=c.data.value;command.on=images[c.on];command.off=images[c.off];command.onHover=images[c.onHover];command.offHover=images[c.offHover];command.image=image;}
                        if(d.screen=="calibration"&&d.step==2&&c.data.action=="calibration-next")root.calibrationConfirm=button;
                    }
                }
                var anchors=parent.Cast<RectTransform>().Where(r=>r.rect.width<1600).Select(r=>new ApprovedPresentation.Anchor{rect=r,x=r.anchoredPosition.x,right=r.anchoredPosition.x+r.rect.width/2>836}).ToArray();
                views.Add(new ApprovedPresentation.PaintedVariant{key=d.key,view=parent.gameObject,labels=labels.ToArray(),toggles=toggles.ToArray(),ranges=ranges.ToArray(),buttons=parent.GetComponentsInChildren<ApprovedButton>(true),anchors=anchors});
            }
            approved.variants=views.ToArray();ApprovedLayer(root.transform);foreach(var page in root.screens)page.view.SetActive(page.key=="main_menu");ConfigureApprovedCompositor();PrefabUtility.SaveAsPrefabAsset(root.gameObject,P+"/Prefabs/PresentationRoot.prefab");
        }
        static Texture2D[] BuildBrowserFontAtlases(BrowserDocument doc)
        {
            var textures=new List<Texture2D>();var rasterGroups=new Dictionary<string,BrowserFontData>();foreach(var font in doc.fonts){string signature=$"{font.family}/{font.style}/{font.weight}/{font.size}/{font.fullCjk}";
                if(font.fullCjk&&rasterGroups.TryGetValue(signature,out var alias)){font.atlasId=alias.id;font.glyphs=alias.glyphs;font.atlasCount=alias.atlasCount;continue;}rasterGroups[signature]=font;font.atlasId=font.id;
                for(int i=0;i<font.atlasCount;i++){string name=font.id+"-"+i,path=ApprovedPath+"/Fonts/"+name+".asset";var bytes=File.ReadAllBytes(ApprovedPath+"/Fonts/"+name+".png");using var sha=System.Security.Cryptography.SHA256.Create();string hash=Convert.ToBase64String(sha.ComputeHash(bytes));var saved=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var importer=AssetImporter.GetAtPath(path);
                    if(!saved||importer.userData!=hash){var source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);source.LoadImage(bytes);var colors=source.GetPixels32();var alpha=new byte[colors.Length];for(int n=0;n<alpha.Length;n++)alpha[n]=colors[n].a;var texture=new Texture2D(source.width,source.height,TextureFormat.Alpha8,false,true){name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};texture.LoadRawTextureData(alpha);texture.Apply(false,true);if(saved){EditorUtility.CopySerialized(texture,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(texture);}else{AssetDatabase.CreateAsset(texture,path);saved=texture;}UnityEngine.Object.DestroyImmediate(source);importer=AssetImporter.GetAtPath(path);importer.userData=hash;importer.SaveAndReimport();}textures.Add(saved);}
            }
            // Retain shared glyph data and atlas aliases in the generated manifest.
            File.WriteAllText(ApprovedPath+"/approved-ui-runtime.json",JsonUtility.ToJson(doc));AssetDatabase.ImportAsset(ApprovedPath+"/approved-ui-runtime.json");return textures.ToArray();
        }
        static Image ApprovedPaint(Transform p,string name,float x,float y,float w,float h,Sprite sprite,Material mat){var image=UiRect(p,name,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.material=mat;image.raycastTarget=false;return image;}
        static void ApprovedLayer(Transform t){t.gameObject.layer=30;foreach(Transform child in t)ApprovedLayer(child);}
        static void MapApprovedCommand(ApprovedButton b,BrowserAttributes a,BrowserVariantData d)
        {
            if(!string.IsNullOrEmpty(a.followGroup)){b.group="follow";b.key=a.followGroup;return;}
            if(!string.IsNullOrEmpty(a.category)){b.group="settings";b.key=a.category;return;}if(!string.IsNullOrEmpty(a.displayGroup)){b.group="display";b.key=a.displayGroup;return;}
            if(!string.IsNullOrEmpty(a.mode)){b.command="preview_mode";b.payload="{\"mode\":\""+a.mode+"\"}";return;}if(!string.IsNullOrEmpty(a.equipment)){b.command="select_equipment";b.payload="{\"equipmentId\":\""+a.equipment+"\"}";return;}
            if(!string.IsNullOrEmpty(a.preset)){b.command="hud_preset";b.payload="{\"field\":\""+a.preset+"\"}";return;}if(!string.IsNullOrEmpty(a.audition)){b.command="preview_audio";b.payload="{\"field\":\""+(a.audition=="coach-voice"?"coach-volume-sample":a.audition)+"\"}";return;}
            if(!string.IsNullOrEmpty(a.set)){b.command="update_settings";b.payload=a.set=="bodySource"?"{\"bodyControl\":\""+a.value+"\"}":"{\"comfortLevel\":"+(a.value=="low"?0:a.value=="high"?2:1)+"}";return;}
            var go=a.go;if(go=="main_menu"){b.command="return_to_menu";return;}if(go=="skiing"){b.command=d.screen=="paused"?"resume_session":"restart_session";return;}if(go=="paused"){b.command="pause_session";return;}if(go=="calibration"){b.command="recalibrate";return;}if(!string.IsNullOrEmpty(go)){b.command="navigate";b.payload="{\"screen\":\""+go+"\"}";return;}
            b.command=a.action switch {"back"=>d.screen=="settings"?"back_from_settings":"return_to_menu","go-track"=>"navigate","go-calibration"=>"select_track","go-device"=>"run_device_test","calibration-reset"=>"recalibrate","calibration-next"=>d.step==0?"calibrate_direction":d.step==1?"calibrate_height":"confirm_calibration","coach"=>"toggle_coach","coach-sample"=>"preview_audio","haptic-demo"=>a.hand=="左手"?"test_haptic_left":"test_haptic_right","apply-equipment"=>"return_to_menu","reset-category"=>"reset_preferences",_=>""};
            b.payload=a.action switch {"go-track"=>"{\"screen\":\"track_select\"}","go-calibration"=>"{\"trackId\":\"alpine_01\"}","coach-sample"=>"{\"field\":\"coach-volume-sample\"}","reset-category"=>"{\"field\":\""+d.category+"\"}",_=>"{}"};
        }
    }
}
