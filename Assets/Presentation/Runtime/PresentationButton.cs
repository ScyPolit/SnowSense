using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SnowSense.Presentation
{
    /// <summary>Keeps foreground contrast readable through all five selectable states.</summary>
    public sealed class PresentationButton : Button
    {
        public TMP_Text label, index;
        public bool primary;
        public override void OnPointerEnter(PointerEventData data){base.OnPointerEnter(data);if(IsInteractable())GetComponentInParent<PresentationRoot>()?.Feedback("ui-focus");}
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            bool dark = state == SelectionState.Pressed || (primary && state != SelectionState.Disabled);
            var foreground = state == SelectionState.Disabled ? new Color(.58f, .66f, .71f) : dark ? new Color(.063f, .141f, .212f) : new Color(.945f, .961f, .969f);
            if (label) label.color = foreground;
            if (index) index.color = foreground;
        }
    }
}
