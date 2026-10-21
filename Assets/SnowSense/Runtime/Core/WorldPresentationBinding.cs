using SnowSense.Input;
using SnowSense.Presentation;
using UnityEngine;

namespace SnowSense.Core
{
    [DefaultExecutionOrder(-180)]
    public sealed class WorldPresentationBinding : MonoBehaviour
    {
        public PresentationRoot presentation;
        public Transform skier;
        public Camera head;
        public XRDeviceBridge devices;
        public GameObject trackRoot, menuVisual;
        private string previous;
        private bool trackingAnchored;
        public void Reanchor() { previous = null; }
        private void Update()
        {
            if (!presentation || !head) return;
            var screen = presentation.CurrentScreen;
            bool run = screen == "skiing", track = run || screen == "paused" || screen == "results";
            if (trackRoot && trackRoot.activeSelf != track) trackRoot.SetActive(track);
            if (menuVisual && menuVisual.activeSelf == track) menuVisual.SetActive(!track);
            if (menuVisual && !track) menuVisual.transform.position = skier.position;
            if (devices) devices.UiActive = !run;
            if (!trackingAnchored && devices && devices.HeadTracked) { trackingAnchored = true; previous = null; }
            if (!run && devices && devices.RecalibratePressed) previous = null;
            if (screen == previous) return;
            previous = screen;
            presentation.transform.SetParent(run ? skier : null, true);
            if (run)
            {
                presentation.transform.localPosition = new Vector3(0, 1.5f, 3.1f);
                presentation.transform.localRotation = Quaternion.identity;
            }
            else
            {
                var forward = Vector3.ProjectOnPlane(head.transform.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < .1f) forward = skier.forward;
                presentation.transform.SetPositionAndRotation(head.transform.position + forward * 3.1f, Quaternion.LookRotation(forward, Vector3.up));
            }
            presentation.GetComponent<Canvas>().worldCamera = head;
        }
    }
}
