using System;
using SnowSense.Input;
using UnityEngine;
namespace SnowSense.Gameplay
{
    public sealed class EquipmentRig : MonoBehaviour
    {
        public EquipmentCatalog catalog;
        public PoleSkiController poles;
        public XRDeviceBridge devices;
        public Transform leftSki, rightSki;
        public string SelectedId { get; private set; }
        public event Action<string> EquipmentChanged;
        public IEquipmentEntitlements Entitlements { get; set; } = new DemoEquipmentEntitlements();
        private float stance = .32f;
        public bool Select(string id)
        {
            var item = catalog ? catalog.Find(id) : null;
            if (!item || !item.skiPrefab || !item.polePrefab || !Entitlements.CanUse(id)) return false;
            if (SelectedId == id) return true;
            Replace(ref leftSki, item.skiPrefab, transform);
            Replace(ref rightSki, item.skiPrefab, transform);
            if (devices && poles)
            {
                Replace(ref poles.leftVisual, item.polePrefab, devices.leftHand);
                Replace(ref poles.rightVisual, item.polePrefab, devices.rightHand);
            }
            stance = item.stanceWidth; SelectedId = id;
            EquipmentChanged?.Invoke(id);
            return true;
        }
        private static void Replace(ref Transform current, GameObject prefab, Transform parent)
        {
            if (current) Destroy(current.gameObject);
            current = Instantiate(prefab, parent, false).transform;
        }
        private void LateUpdate()
        {
            float roll = poles ? poles.RollDegrees : 0, pitch = poles ? poles.PitchDegrees : 0;
            AnimateSki(leftSki, -1, roll, pitch); AnimateSki(rightSki, 1, roll, pitch);
        }
        private void AnimateSki(Transform ski, int side, float roll, float pitch)
        {
            if (!ski) return;
            ski.localPosition = new Vector3(side * stance * .5f + roll * .0018f, .015f, .22f + pitch * .001f);
            float edge=-roll*.65f;
            var target=transform.rotation*Quaternion.Euler(0,poles?poles.Braking*side*-9:0,edge);
            if(Physics.Raycast(ski.position+Vector3.up*.6f,Vector3.down,out var hit,1.8f,~0,QueryTriggerInteraction.Ignore)) {
                var forward=Vector3.ProjectOnPlane(transform.forward,hit.normal).normalized;
                target=Quaternion.LookRotation(forward,hit.normal)*Quaternion.Euler(0,poles?poles.Braking*side*-9:0,edge);
                ski.position=hit.point+hit.normal*(.003f+Mathf.Abs(Mathf.Sin(edge*Mathf.Deg2Rad))*.062f);
            }
            ski.rotation=Quaternion.Slerp(ski.rotation,target,1-Mathf.Exp(-Time.unscaledDeltaTime*18));
        }
    }
}
