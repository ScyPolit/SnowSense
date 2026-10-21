using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuTab:MonoBehaviour
    {
        public string group,key;public GameObject selected;
        private Button button;private PresentationRoot root;
        private void Awake(){button=GetComponent<Button>();root=GetComponentInParent<PresentationRoot>(true);button.onClick.AddListener(Select);}
        private void Select(){if(root){root.Feedback("ui-confirm");root.SelectLocalTab(group,key);}}
        public void Refresh(string value){if(selected)selected.SetActive(value==key);}
        private void OnDestroy(){if(button)button.onClick.RemoveListener(Select);}
    }
}
