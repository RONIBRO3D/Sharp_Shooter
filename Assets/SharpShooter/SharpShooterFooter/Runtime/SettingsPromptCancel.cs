using UnityEngine;
using UnityEngine.EventSystems;

namespace SharpShooter.UI
{
    // The EventSystem sends Cancel to the focused button.
    public sealed class SettingsPromptCancel : MonoBehaviour, ICancelHandler
    {
        public void OnCancel(BaseEventData data)
        {
            var prompt = GetComponentInParent<SettingsPrompt>();
            if (!prompt) return;
            data.Use();
            prompt.Cancel();
        }
    }
}
