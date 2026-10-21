using UnityEngine;

namespace SnowSense.Presentation
{
    public sealed class SelectionMark : MonoBehaviour
    {
        public string key, value;
        public GameObject indicator;
        public void SetSelected(bool selected) { if (indicator && indicator.activeSelf != selected) indicator.SetActive(selected); }
    }
}
