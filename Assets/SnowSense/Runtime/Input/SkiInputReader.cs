using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowSense.Input
{
    public sealed class SkiInputReader : MonoBehaviour
    {
        [Header("Optional actions; bootstrap creates keyboard/gamepad-safe defaults")]
        [SerializeField] private InputActionReference steer;
        [SerializeField] private InputActionReference brake;
        [SerializeField] private InputActionReference polePush;
        [SerializeField] private InputActionReference pause;
        [SerializeField] private InputActionReference coach;

        private InputAction fallbackSteer;
        private InputAction fallbackBrake;
        private InputAction fallbackPole;
        private InputAction fallbackPause;
        private InputAction fallbackCoach;
        private XRDeviceBridge xr;
        internal bool probeEnabled;
        internal float probeSteer, probeBrake;
        internal bool probePole;

        public float Steer => probeEnabled ? probeSteer : xr && xr.Left.tracked ? xr.Left.stick.x : ReadFloat(steer, fallbackSteer);
        public float Brake => probeEnabled ? probeBrake : Mathf.Clamp01(Mathf.Max(xr ? Mathf.Max(xr.Left.trigger, xr.Right.trigger) : 0, ReadFloat(brake, fallbackBrake)));
        public bool PolePushPressed => probeEnabled ? probePole : (xr && xr.PoleStroke) || WasPressed(polePush, fallbackPole);
        public bool PausePressed => (xr && xr.PausePressed) || WasPressed(pause, fallbackPause);
        public bool CoachPressed => (xr && xr.CoachPressed) || WasPressed(coach, fallbackCoach);
        public bool RecalibratePressed => xr && xr.RecalibratePressed;

        private void OnEnable()
        {
            xr = GetComponent<XRDeviceBridge>();
            if (fallbackSteer == null) { fallbackSteer = new InputAction("Steer", InputActionType.Value, "<Gamepad>/leftStick/x"); fallbackSteer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d"); }
            if (fallbackBrake == null) { fallbackBrake = new InputAction("Brake", InputActionType.Value, "<Gamepad>/leftTrigger"); fallbackBrake.AddBinding("<Gamepad>/rightTrigger"); fallbackBrake.AddBinding("<Keyboard>/s"); }
            if (fallbackPole == null) { fallbackPole = new InputAction("PolePush", InputActionType.Button, "<Gamepad>/rightShoulder"); fallbackPole.AddBinding("<Keyboard>/space"); }
            if (fallbackPause == null) { fallbackPause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"); fallbackPause.AddBinding("<Gamepad>/start"); }
            if (fallbackCoach == null) { fallbackCoach = new InputAction("Coach", InputActionType.Button, "<Gamepad>/buttonEast"); fallbackCoach.AddBinding("<Keyboard>/c"); }
            SetEnabled(true);
        }

        private void OnDisable() => SetEnabled(false);
        private void OnDestroy()
        {
            fallbackSteer?.Dispose(); fallbackBrake?.Dispose(); fallbackPole?.Dispose(); fallbackPause?.Dispose(); fallbackCoach?.Dispose();
        }

        private void SetEnabled(bool enabled)
        {
            Set(steer, fallbackSteer, enabled); Set(brake, fallbackBrake, enabled); Set(polePush, fallbackPole, enabled); Set(pause, fallbackPause, enabled); Set(coach, fallbackCoach, enabled);
        }

        private static void Set(InputActionReference reference, InputAction fallback, bool enabled)
        {
            InputAction action = reference != null && reference.action != null ? reference.action : fallback;
            if (action == null) return;
            if (enabled) action.Enable(); else action.Disable();
        }
        private static float ReadFloat(InputActionReference reference, InputAction fallback) => (reference != null && reference.action != null ? reference.action : fallback)?.ReadValue<float>() ?? 0f;
        private static bool WasPressed(InputActionReference reference, InputAction fallback) => (reference != null && reference.action != null ? reference.action : fallback)?.WasPressedThisFrame() ?? false;
    }
}
