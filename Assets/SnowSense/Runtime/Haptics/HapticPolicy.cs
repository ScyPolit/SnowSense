using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowSense.Haptics
{
    public enum HapticHand { Left, Right, Both }
    public enum HapticCue { PoleContact, SnowRoughness, TurnHint, Collision, GatePass, CoachListening }
    public interface IHapticPolicy { void Submit(HapticCue cue, HapticHand hand); }

    public sealed class HapticPolicy : MonoBehaviour, IHapticPolicy
    {
        [SerializeField, Range(0f, 1f)] private float userIntensity = 0.7f;
        [SerializeField] private float minimumSpacing = 0.08f;
        private float nextAllowed;
        public int LeftRequests { get; private set; }
        public int RightRequests { get; private set; }
        public bool LeftAccepted { get; private set; }
        public bool RightAccepted { get; private set; }
        public string LeftDispatch { get; private set; } = "未发送";
        public string RightDispatch { get; private set; } = "未发送";
        public void TestHand(bool left)
        {
            if (left) { LeftRequests++; LeftAccepted = Send(UnityEngine.XR.InputDeviceCharacteristics.Left, .4f * userIntensity, .2f, out var route); LeftDispatch = route; }
            else { RightRequests++; RightAccepted = Send(UnityEngine.XR.InputDeviceCharacteristics.Right, .4f * userIntensity, .2f, out var route); RightDispatch = route; }
        }
        public void SetIntensity(float value) => userIntensity = Mathf.Clamp01(value);
        public void Submit(HapticCue cue, HapticHand hand)
        {
            if (Time.unscaledTime < nextAllowed || userIntensity <= 0f) return;
            nextAllowed = Time.unscaledTime + minimumSpacing;
            float amplitude = cue == HapticCue.Collision ? 0.8f : cue == HapticCue.SnowRoughness ? 0.18f : 0.35f;
            float duration = cue == HapticCue.Collision ? 0.15f : 0.07f;
            if (hand != HapticHand.Right) { LeftRequests++; LeftAccepted = Send(UnityEngine.XR.InputDeviceCharacteristics.Left, amplitude * userIntensity, duration, out var route); LeftDispatch = route; }
            if (hand != HapticHand.Left) { RightRequests++; RightAccepted = Send(UnityEngine.XR.InputDeviceCharacteristics.Right, amplitude * userIntensity, duration, out var route); RightDispatch = route; }
        }
        private static bool Send(UnityEngine.XR.InputDeviceCharacteristics side, float amplitude, float duration, out string route)
        {
            route = "设备不可用";
            var devices = new List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(side | UnityEngine.XR.InputDeviceCharacteristics.Controller, devices);
            bool accepted = false;
            for (int i = 0; i < devices.Count; i++)
                if (devices[i].TryGetHapticCapabilities(out UnityEngine.XR.HapticCapabilities capabilities) && capabilities.supportsImpulse)
                {
                    bool sent = devices[i].SendHapticImpulse(0u, Mathf.Clamp01(amplitude), Mathf.Max(0f, duration));
                    accepted |= sent;
                    if (sent) route = "驱动已接受（待体感）";
                    else if (UnityEngine.XR.XRSettings.loadedDeviceName.Contains("OpenXR"))
                    {
                        UnityEngine.XR.OpenXR.Input.OpenXRInput.SendHapticImpulse(devices[i], Mathf.Clamp01(amplitude), 0, Mathf.Max(0f,duration));
                        route = "OpenXR 已提交（待体感）";
                    }
                }
            return accepted;
        }
    }
}
