using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class SettingsTabButton : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private SettingsTabGroup group;
        [SerializeField] private Button control;
        [SerializeField] private Graphic icon;
        [SerializeField] private Graphic label;
        [SerializeField] private GameObject activeLine;
        [SerializeField] private GameObject page;

        public Button Control => control;

        private void OnEnable()
        {
            if (control) control.onClick.AddListener(Activate);
        }

        private void OnDisable()
        {
            if (control) control.onClick.RemoveListener(Activate);
        }

        // Unity's UI input module sends this for keyboard and gamepad navigation.
        public void OnSelect(BaseEventData eventData) => Activate();

        private void Activate()
        {
            if (isActiveAndEnabled && group && control && control.IsInteractable())
                group.Activate(this);
        }

        internal void SetActiveState(bool active, Color tint)
        {
            label.color = tint;
            icon.color = tint;
            activeLine.SetActive(active);
            page.SetActive(active);
        }

#if UNITY_EDITOR
        public void Configure(SettingsTabGroup owner, Button button, Graphic symbol,
            Graphic text, GameObject line, GameObject content)
        {
            group = owner;
            control = button;
            icon = symbol;
            label = text;
            activeLine = line;
            page = content;
        }
#endif
    }
}
