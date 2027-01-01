using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    // SettingsTabGroup supplies the current tab as Back's up/down neighbour.
    // When Back gains focus, route Up to the last row of the visible page.
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class SettingsBackNavigation : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private Selectable[] lastRows = new Selectable[0];

        public void OnSelect(BaseEventData eventData)
        {
            var back = GetComponent<Button>();
            var nav = back.navigation;
            foreach (var row in lastRows)
            {
                if (!row || !row.isActiveAndEnabled || !row.IsInteractable()) continue;
                nav.selectOnUp = row;
                back.navigation = nav;
                return;
            }
        }

#if UNITY_EDITOR
        public void Configure(params Selectable[] rows) => lastRows = rows;
#endif
    }
}
