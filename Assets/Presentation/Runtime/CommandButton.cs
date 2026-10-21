using UnityEngine;
using UnityEngine.UI;

namespace SnowSense.Presentation
{
    [RequireComponent(typeof(Button))]
    public sealed class CommandButton : MonoBehaviour
    {
        public string command;
        [TextArea] public string payload = "{}";
        private PresentationRoot root;
        private Button button;
        private void Awake()
        {
            root = GetComponentInParent<PresentationRoot>(true);
            button = GetComponent<Button>();
            button.onClick.AddListener(Emit);
        }
        private void OnDestroy() { if (button) button.onClick.RemoveListener(Emit); }
        public void Emit() { if (root && button && button.interactable) {root.Feedback(command is "return_to_menu" or "back_from_settings"?"ui-back":"ui-confirm");root.RequestCommand(command, payload);} }
    }
}
