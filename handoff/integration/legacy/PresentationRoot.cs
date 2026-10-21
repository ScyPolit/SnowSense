using System;
using UnityEngine;

namespace SnowSense.Presentation
{
    /// <summary>Stable presentation boundary. A future designer prefab may replace the placeholder visuals.</summary>
    public class PresentationRoot : MonoBehaviour
    {
        public event System.Action<string, string> CommandRequested;

        [SerializeField, TextArea] private string lastStateJson;
        [SerializeField] private bool showDevelopmentOverlay = true;
        public string LastStateJson => lastStateJson;

        public void ApplyState(string stateJson)
        {
            lastStateJson = stateJson ?? "{}";
        }

        public void RequestCommand(string commandName, string payloadJson = "{}")
        {
            if (!string.IsNullOrWhiteSpace(commandName))
                CommandRequested?.Invoke(commandName, string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson);
        }

        private void OnGUI()
        {
            if (!showDevelopmentOverlay) return;
            GUI.Box(new Rect(16f, 16f, 360f, 126f), "雪境智感 · Development Placeholder");
            GUI.Label(new Rect(28f, 44f, 330f, 46f), "Keyboard: A/D steer, S brake, Space pole, Esc pause, C coach");
            if (GUI.Button(new Rect(28f, 94f, 150f, 32f), "Start Sport Session")) RequestCommand("start_session", "{}");
            if (GUI.Button(new Rect(190f, 94f, 150f, 32f), "Return to Menu")) RequestCommand("return_to_menu", "{}");
        }
    }
}
