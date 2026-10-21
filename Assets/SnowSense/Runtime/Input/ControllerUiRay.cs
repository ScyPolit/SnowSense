using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowSense.Input
{
    public sealed class ControllerUiRay : MonoBehaviour
    {
        public XRDeviceBridge devices;
        public bool left;
        public Canvas canvas;
        public LineRenderer line;
        private Image cursor;
        private static Sprite cursorSprite;
        public bool CursorVisible=>cursor&&cursor.gameObject.activeSelf;
        public Vector3 CursorWorldPosition=>cursor?cursor.transform.position:Vector3.zero;
        private PointerEventData pointer;
        private GameObject hover, pressed, drag;
        private bool held;
        private readonly List<RaycastResult> results = new();
        private readonly List<Image> surfaces = new();
        private void Update()
        {
            if(!devices){Release();if(line)line.enabled=false;return;}
            var hand = left ? devices.Left : devices.Right;
            if (!EventSystem.current || !canvas || !hand.tracked) { Release(); if (line) line.enabled = false; return; }
            pointer ??= new PointerEventData(EventSystem.current) { pointerId = left ? -101 : -102, button = PointerEventData.InputButton.Left };
            var plane = new Plane(canvas.transform.forward, canvas.transform.position); var ray = new Ray(transform.position, transform.forward);
            GameObject target = null; Vector3 end = ray.GetPoint(5);bool onPanel=false;
            if (plane.Raycast(ray, out var distance) && distance < 8)
            {
                end = ray.GetPoint(distance);
                pointer.position = canvas.worldCamera.WorldToScreenPoint(end);
                results.Clear(); canvas.GetComponent<GraphicRaycaster>().Raycast(pointer, results);
                if (results.Count > 0) { target = results[0].gameObject; pointer.pointerCurrentRaycast = results[0]; }
                onPanel=target||OverPanel(end);
            }
            if (line) { line.enabled = !devices.presentation || devices.presentation.CurrentScreen!="skiing" || onPanel; line.SetPosition(0, transform.position); line.SetPosition(1, end); }
            ShowCursor(onPanel,end,hand.trigger>.65f);
            if (target != hover)
            {
                if (hover) ExecuteEvents.Execute(hover, pointer, ExecuteEvents.pointerExitHandler);
                hover = target;
                if (hover) ExecuteEvents.Execute(hover, pointer, ExecuteEvents.pointerEnterHandler);
            }
            bool down = hand.trigger > .65f;
            if (down && !held && hover)
            {
                pointer.pressPosition = pointer.position; pointer.pointerPressRaycast = pointer.pointerCurrentRaycast;
                pressed = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hover); pointer.pointerPress = pressed;
                ExecuteEvents.ExecuteHierarchy(hover, pointer, ExecuteEvents.pointerDownHandler);
                drag = ExecuteEvents.GetEventHandler<IDragHandler>(hover); pointer.pointerDrag = drag;
                if (drag) { ExecuteEvents.Execute(drag, pointer, ExecuteEvents.initializePotentialDrag); ExecuteEvents.Execute(drag, pointer, ExecuteEvents.beginDragHandler); }
                EventSystem.current.SetSelectedGameObject(pressed);
            }
            if (down && drag) ExecuteEvents.Execute(drag, pointer, ExecuteEvents.dragHandler);
            if (!down && held)
            {
                if (pressed) ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
                if (pressed && pressed == ExecuteEvents.GetEventHandler<IPointerClickHandler>(hover)) ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerClickHandler);
                if (drag) ExecuteEvents.Execute(drag, pointer, ExecuteEvents.endDragHandler);
                pressed = drag = null;
            }
            held = down;
            if (!left && devices.ConfirmPressed && !devices.ConfirmConsumed && hover && (!devices.presentation || devices.presentation.CurrentScreen!="calibration")) ExecuteEvents.ExecuteHierarchy(hover, pointer, ExecuteEvents.submitHandler);
        }
        private void Release()
        {
            if(cursor)cursor.gameObject.SetActive(false);
            if (pointer != null)
            {
                if (hover) ExecuteEvents.Execute(hover, pointer, ExecuteEvents.pointerExitHandler);
                if (pressed) ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
                if (drag) ExecuteEvents.Execute(drag, pointer, ExecuteEvents.endDragHandler);
            }
            hover = pressed = drag = null; held = false;
        }
        private void ShowCursor(bool visible,Vector3 position,bool down)
        {
            if(!visible){if(cursor)cursor.gameObject.SetActive(false);return;}
            if(!cursor){
                if(!cursorSprite){
                    const int size=96;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Ray cursor premultiplied cyan",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    var pixels=new Color32[size*size];var ice=new Color(137/255f,217/255f,252/255f);
                    for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                        float r=new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude/(size*.5f);
                        float core=1-Ramp(.18f,.25f,r),ring=(1-Ramp(.64f,.73f,r))*Ramp(.49f,.58f,r),glow=.25f*(1-Ramp(.25f,.98f,r));
                        float a=Mathf.Clamp01(core+ring*.9f+glow);var color=Color.Lerp(ice,Color.white,core);pixels[y*size+x]=new Color(color.r*a,color.g*a,color.b*a,a);
                    }
                    texture.SetPixels32(pixels);texture.Apply(false,true);cursorSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f));
                }
                var go=new GameObject(left?"Left ray cursor":"Right ray cursor",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=30;go.transform.SetParent(canvas.transform,false);
                cursor=go.GetComponent<Image>();cursor.sprite=cursorSprite;cursor.raycastTarget=false;
                var approved=canvas.GetComponent<SnowSense.Presentation.ApprovedPresentation>();if(approved)cursor.material=approved.paintMaterial;
                cursor.rectTransform.sizeDelta=Vector2.one*28;cursor.transform.SetAsLastSibling();
            }
            cursor.gameObject.SetActive(true);var local=canvas.transform.InverseTransformPoint(position);local.z=0;cursor.transform.localPosition=local;cursor.transform.localRotation=Quaternion.identity;cursor.transform.localScale=Vector3.one*(down?.8f:1);
        }
        private bool OverPanel(Vector3 point)
        {
            surfaces.Clear();canvas.GetComponentsInChildren(false,surfaces);
            foreach(var image in surfaces)if(image.enabled&&image.sprite&&image.sprite!=cursorSprite&&image.rectTransform.rect.Contains(image.rectTransform.InverseTransformPoint(point)))return true;
            return false;
        }
        private static float Ramp(float low,float high,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(low,high,value));
        private void OnDisable(){Release();if(line)line.enabled=false;}
        private void OnDestroy(){if(cursor)Destroy(cursor.gameObject);}
    }
}
