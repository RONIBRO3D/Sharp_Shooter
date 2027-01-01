using System;
using SharpShooter.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SharpShooter.Finish
{
    // The original four-tab component stays on the panel, disabled. The same footer,
    // unsaved label, modal guards and tab events are used for every page.
    [DefaultExecutionOrder(-5000), DisallowMultipleComponent]
    public sealed class SettingsShortcuts : MonoBehaviour
    {
        [SerializeField] Button[] tabs;
        [SerializeField] Button back, apply;
        [SerializeField] SettingsPrompt prompt;
        [SerializeField] KeyBindingDialog keys;
        [SerializeField] ControllerMappingDialog mapping;
        [SerializeField] GraphicsPicker picker;
        [SerializeField] TMP_Text status, pending;
        Selectable last;
        int started, requested, direction;
        bool cancel, closePicker;
        bool Blocked => prompt.Open || keys.isActiveAndEnabled || mapping.isActiveAndEnabled;
        void OnEnable() { started=Time.frameCount; requested=-1; }
        void OnDisable()
        {
            if (pending) pending.gameObject.SetActive(false);
            if (picker && picker.Open) picker.Close(false);
            last=null;
        }
        void Update()
        {
            requested=-1;
            if (Time.frameCount==started || !Application.isFocused || Blocked) return;
            var k=Keyboard.current;
            var pad=Gamepad.current;
            cancel=(k!=null && k.escapeKey.wasPressedThisFrame) || (pad!=null && pad.buttonEast.wasPressedThisFrame);
            closePicker=picker.Open;
            direction=0;
            if (!closePicker)
            {
                if (k!=null && k.tabKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.altKey.isPressed)
                    direction=k.shiftKey.isPressed ? -1 : 1;
                else if (pad!=null)
                {
                    bool left=pad.leftShoulder.wasPressedThisFrame, right=pad.rightShoulder.wasPressedThisFrame;
                    if (left!=right) direction=left ? -1 : 1;
                }
            }
            if (cancel || direction!=0) requested=Time.frameCount;
        }
        void LateUpdate()
        {
            bool blocked=Blocked || picker.Open;
            bool show=!blocked && apply.IsInteractable() && string.IsNullOrEmpty(status.text);
            if (pending.gameObject.activeSelf!=show) pending.gameObject.SetActive(show);
            if (requested==Time.frameCount && closePicker)
            {
                if (picker.Open && cancel) picker.Cancel();
                return;
            }
            var es=EventSystem.current;
            if (blocked || started==Time.frameCount || !es || es.alreadySelecting) return;
            var current=back.navigation.selectOnDown;
            if (requested==Time.frameCount)
            {
                if (cancel) { if (Usable(back)) back.onClick.Invoke(); return; }
                int i=Array.IndexOf(tabs,current as Button);
                if (i>=0) tabs[(i+tabs.Length+direction)%tabs.Length].Select();
            }
            var selected=es.currentSelectedGameObject;
            if (selected && !selected.transform.IsChildOf(transform)) return;
            var item=selected ? selected.GetComponent<Selectable>() : null;
            if (Usable(item)) last=item;
            else if (Usable(last)) last.Select();
            else if (Usable(current)) current.Select();
        }
        static bool Usable(Selectable item)=>item && item.isActiveAndEnabled && item.IsInteractable();
#if UNITY_EDITOR
        public void Configure(Button[] items,Button previous,Button save,SettingsPrompt dialog,KeyBindingDialog keyboard,
                              ControllerMappingDialog pad,GraphicsPicker list,TMP_Text text,TMP_Text changes)
        {
            tabs=items; back=previous; apply=save; prompt=dialog; keys=keyboard;
            mapping=pad; picker=list; status=text; pending=changes;
        }
#endif
    }
}
