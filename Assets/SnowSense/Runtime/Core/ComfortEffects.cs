using System;
using System.Collections;
using SnowSense.Gameplay;
using SnowSense.Input;
using UnityEngine;

namespace SnowSense.Core
{
    public sealed class ComfortEffects : MonoBehaviour
    {
        public AppController app;
        public SkiInputReader input;
        public SkiMotor motor;
        public MeshRenderer overlay;
        private Material material;
        private float fade, vignette;
        private Coroutine transition;

        private void Awake() { if (overlay) material = overlay.material; }
        private void Update()
        {
            if (!material || !app) return;
            bool moving = app.State.screen == AppScreen.Skiing;
            int level = app.State.settings.comfortLevel;
            float target = moving && level > 0 ? Mathf.Clamp01(Mathf.Abs(input.Steer) * 1.4f) * (level == 2 ? 1 : .6f) : 0;
            vignette = moving?Mathf.MoveTowards(vignette, target, Time.unscaledDeltaTime * 3):0;
            material.SetFloat("_Vignette", vignette);
            material.SetFloat("_Fade", fade);
            overlay.enabled = fade > .001f || vignette > .001f;
        }
        public void Transition(Action action)
        {
            if (transition != null) StopCoroutine(transition);
            transition = StartCoroutine(FadeThrough(action));
        }
        private IEnumerator FadeThrough(Action action)
        {
            while (fade < 1) { fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / .16f); yield return null; }
            action();
            yield return null;
            while (fade > 0) { fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime / .22f); yield return null; }
            transition = null;
        }
        private void OnDestroy() { if (material) Destroy(material); }
    }
}
