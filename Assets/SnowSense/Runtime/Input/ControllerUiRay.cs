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
        private PointerEventData pointer;
        private GameObject hover, pressed, drag;
        private bool held;
        private readonly List<RaycastResult> results = new();
        private void Update()
        {
            var hand = left ? devices.Left : devices.Right;
            if (!EventSystem.current || !canvas || !devices.UiActive || !hand.tracked) { Release(); if (line) line.enabled = false; return; }
            pointer ??= new PointerEventData(EventSystem.current) { pointerId = left ? -101 : -102, button = PointerEventData.InputButton.Left };
            var plane = new Plane(canvas.transform.forward, canvas.transform.position); var ray = new Ray(transform.position, transform.forward);
            GameObject target = null; Vector3 end = ray.GetPoint(5);
            if (plane.Raycast(ray, out var distance) && distance < 8)
            {
                end = ray.GetPoint(distance);
                pointer.position = canvas.worldCamera.WorldToScreenPoint(end);
                results.Clear(); canvas.GetComponent<GraphicRaycaster>().Raycast(pointer, results);
                if (results.Count > 0) { target = results[0].gameObject; pointer.pointerCurrentRaycast = results[0]; }
            }
            if (line) { line.enabled = true; line.SetPosition(0, transform.position); line.SetPosition(1, end); }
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
            if (pointer != null)
            {
                if (hover) ExecuteEvents.Execute(hover, pointer, ExecuteEvents.pointerExitHandler);
                if (pressed) ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
                if (drag) ExecuteEvents.Execute(drag, pointer, ExecuteEvents.endDragHandler);
            }
            hover = pressed = drag = null; held = false;
        }
        private void OnDisable() => Release();
    }
}
