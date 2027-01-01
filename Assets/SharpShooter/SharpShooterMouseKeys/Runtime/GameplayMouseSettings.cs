using System;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SharpShooter.Gameplay
{
    // Starter Assets consumes look in LateUpdate. Run after weapon Update and before that read.
    [DefaultExecutionOrder(-8000), DisallowMultipleComponent]
    public sealed class GameplayMouseSettings : MonoBehaviour
    {
        [SerializeField] private PlayerInput player;
        [SerializeField] private StarterAssetsInputs inputs;
        [SerializeField] private GameObject zoomVignette;
        [SerializeField] private MouseBindingLayout layout;
        private MousePreferences settings;
        private InputAction look;
        private bool started, freshMouse;
        private Vector2 sample, remainder;
        private const float LookThresholdSquared = .01f;

        private struct Change
        {
            public InputAction action;
            public int index;
            public InputBinding before;
            public string path;
        }

        private readonly List<Change> changes = new List<Change>(8);
        private int applied;

        private void Start()
        {
            started = true;
            Connect();
        }

        private void OnEnable()
        {
            if (started) Connect();
        }

        private void Connect()
        {
            if (!player || !inputs || !player.actions || layout == null || layout.slots == null)
            {
                Debug.LogWarning("Check the Mouse & Keys references on Player.", this);
                return;
            }

            var map = player.actions.FindActionMap(layout.map);
            look = map?.FindAction(layout.look);
            if (look == null)
            {
                Debug.LogWarning("Player's Look action changed. Check the Mouse & Keys setup.", this);
                return;
            }

            settings = MousePreferences.Load(layout);
            ApplyPaths(map);
            look.performed += Sample;
            look.canceled += Clear;
        }

        private void ApplyPaths(InputActionMap map)
        {
            // Validate the entire change set first so a missing slot cannot split a swap.
            for (int i = 0; i < layout.slots.Length; i++)
            {
                var slot = layout.slots[i];
                string path = settings.paths[i];
                if (MouseBindingLayout.Canonical(slot.original) == MouseBindingLayout.Canonical(path)) continue;
                var action = map.FindAction(slot.action);
                int index = layout.Resolve(action, i);
                if (index < 0)
                {
                    changes.Clear();
                    Debug.LogWarning("Player bindings changed. Keeping the project's controls for this session.", this);
                    return;
                }
                changes.Add(new Change { action = action, index = index, before = action.bindings[index], path = path });
            }

            try
            {
                foreach (var change in changes)
                {
                    var binding = change.before;
                    binding.overridePath = change.path;
                    change.action.ApplyBindingOverride(change.index, binding);
                    ++applied;
                }
            }
            catch (Exception error)
            {
                RestorePaths();
                Debug.LogWarning("Could not apply the new bindings. " + error.Message, this);
            }
        }

        private void Sample(InputAction.CallbackContext context)
        {
            freshMouse = context.control?.device is Mouse;
            if (freshMouse) sample = context.ReadValue<Vector2>();
            else remainder = Vector2.zero;
        }

        private void Clear(InputAction.CallbackContext _) => freshMouse = false;

        private void LateUpdate()
        {
            if (!freshMouse) return;
            freshMouse = false;
            // Respect zeroing by gameplay code, and never scale a previous frame's adjusted delta.
            if (!player || !player.inputIsActive || !inputs || !inputs.isActiveAndEnabled ||
                !inputs.cursorInputForLook || !look.enabled || inputs.look != sample)
            {
                remainder = Vector2.zero;
                return;
            }
            // FirstPersonController rejects a look vector below this squared magnitude.
            // Accumulate fractional movement, then consume it once when it crosses the threshold.
            var adjusted = remainder + settings.Scale(sample, zoomVignette && zoomVignette.activeInHierarchy);
            if (adjusted.sqrMagnitude < LookThresholdSquared)
            {
                remainder = adjusted;
                inputs.LookInput(Vector2.zero);
                return;
            }
            remainder = Vector2.zero;
            inputs.LookInput(adjusted);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            freshMouse = false;
            remainder = Vector2.zero;
        }

        private void OnDisable()
        {
            freshMouse = false;
            remainder = Vector2.zero;
            if (look != null)
            {
                look.performed -= Sample;
                look.canceled -= Clear;
                look = null;
            }
            RestorePaths();
        }

        private void RestorePaths()
        {
            while (applied > 0)
            {
                var item = changes[--applied];
                if (item.index < item.action.bindings.Count &&
                    item.action.bindings[item.index].overridePath == item.path)
                    item.action.ApplyBindingOverride(item.index, item.before);
            }
            changes.Clear();
        }

#if UNITY_EDITOR
        public void Configure(PlayerInput source, StarterAssetsInputs target, GameObject scope, MouseBindingLayout bindings)
        {
            player = source;
            inputs = target;
            zoomVignette = scope;
            layout = bindings;
        }
#endif
    }
}
