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
        public float distance=2.1f;
        private string previous;
        private bool previousFollow,trackingAnchored;
        public void Reanchor() { previous=null; }
        private void Update()
        {
            if (!presentation || !head) return;
            var screen = presentation.CurrentScreen;
            bool run = screen == "skiing", track = run || screen == "paused" || screen == "results";
            if (trackRoot && trackRoot.activeSelf != track) trackRoot.SetActive(track);
            if (menuVisual && menuVisual.activeSelf == track) menuVisual.SetActive(!track);
            if (menuVisual && !track && skier) menuVisual.transform.position = skier.position;
            if (devices) devices.UiActive = !run;
            bool follow=presentation.Preferences.FollowsHead(screen);
            if(!trackingAnchored&&devices&&devices.HeadTracked){trackingAnchored=true;previous=null;}
            if(!run&&devices&&devices.RecalibratePressed)previous=null;
            if(follow){
                if(presentation.transform.parent!=head.transform)presentation.transform.SetParent(head.transform,false);
                presentation.transform.localPosition=new Vector3(0,0,distance);presentation.transform.localRotation=Quaternion.identity;
            }else if(previous!=screen||previousFollow!=follow){
                // World anchored menus; skiing HUD rides with the skier without rotating with the head.
                presentation.transform.SetParent(run?skier:null,true);
                var forward=Vector3.ProjectOnPlane(run&&skier?skier.forward:head.transform.forward,Vector3.up).normalized;
                if(forward.sqrMagnitude<.1f)forward=skier?skier.forward:Vector3.forward;
                var origin=run&&skier?new Vector3(skier.position.x,head.transform.position.y,skier.position.z):head.transform.position;
                presentation.transform.SetPositionAndRotation(origin+forward*distance,Quaternion.LookRotation(forward,Vector3.up));
            }
            previous=screen;previousFollow=follow;
            float vertical=Mathf.Tan(head.fieldOfView*.5f*Mathf.Deg2Rad),horizontal=vertical*head.aspect;
            if(head.stereoEnabled) {
                var left=head.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);var right=head.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right);
                horizontal=Mathf.Min((1-Mathf.Abs(left.m02))/Mathf.Abs(left.m00),(1-Mathf.Abs(right.m02))/Mathf.Abs(right.m00),Mathf.Tan(42*Mathf.Deg2Rad));
                vertical=Mathf.Min((1-Mathf.Abs(left.m12))/Mathf.Abs(left.m11),(1-Mathf.Abs(right.m12))/Mathf.Abs(right.m11),Mathf.Tan(32*Mathf.Deg2Rad));
            }
            float scale=Mathf.Min(2*distance*Mathf.Max(.2f,horizontal)/1672,2*distance*Mathf.Max(.2f,vertical)/941);
            presentation.transform.localScale=Vector3.one*scale;
            presentation.GetComponent<Canvas>().worldCamera = head;
        }
    }
}
