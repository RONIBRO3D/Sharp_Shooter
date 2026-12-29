using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsTabGroup : MonoBehaviour
    {
        [SerializeField] private SettingsTabButton[] tabs;
        [SerializeField] private Button backButton;
        [SerializeField] private Color activeColor = new Color32(92, 235, 255, 255);
        [SerializeField] private Color inactiveColor = new Color32(177, 198, 225, 255);

        private void OnEnable()
        {
            if (tabs == null || tabs.Length == 0 || !backButton)
            {
                Debug.LogError("Settings tabs are missing references. Check Settings Panel.", this);
                return;
            }

            // The approved menu starts on Display every time it opens.
            Activate(tabs[0]);
        }

        internal void Activate(SettingsTabButton selected)
        {
            if (!selected || !isActiveAndEnabled) return;

            foreach (SettingsTabButton tab in tabs)
            {
                bool active = tab == selected;
                tab.SetActiveState(active, active ? activeColor : inactiveColor);
            }

            // Focus may move down to Back without changing the active page.
            var navigation = backButton.navigation;
            navigation.selectOnUp = selected.Control;
            navigation.selectOnDown = selected.Control;
            backButton.navigation = navigation;
        }

#if UNITY_EDITOR
        public void Configure(SettingsTabButton[] buttons, Button back)
        {
            tabs = buttons;
            backButton = back;
        }
#endif
    }
}
