using System;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SharpShooter.Gameplay
{
    // Prepare any extra gamepad bindings before PlayerInput initializes and before
    // GameplayMouseSettings resolves its own action IDs in Start.
    [DefaultExecutionOrder(-16000), DisallowMultipleComponent]
    public sealed class GameplayControllerSettings : MonoBehaviour
    {
        [SerializeField] private PlayerInput player;
        [SerializeField] private StarterAssetsInputs inputs;
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private InputActionAsset source;
        [SerializeField] private ControllerLayout layout;

        private ControllerPreferences settings;
        private InputActionAsset runtime;
        private InputAction look;
        private Gamepad lastPad;
        private bool started, wroteStick, lastFromPad;
        private Vector2 written;
        private int mouseFrame = -1;

        private void Awake()
        {
            if (!source || !player || !inputs || !controller || layout == null || layout.defaults == null)
            {
                Debug.LogWarning("Check the controller references on Player.", this);
                enabled = false;
                return;
            }
            settings = ControllerPreferences.Load(layout);
            if (!layout.NeedsCopy(settings.buttons)) return;
            try
            {
                runtime = layout.BuildCopy(source, settings.buttons);
                player.actions = runtime;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Keeping the original player controls. " + e.Message, this);
                enabled = false;
            }
        }

        private void Start()
        {
            started = true;
            Listen();
        }

        private void OnEnable()
        {
            if (started) Listen();
        }

        private void Listen()
        {
            look = player.actions?.FindActionMap(layout.mapName)?.FindAction("Look");
            if (look == null)
            {
                Debug.LogWarning("Controller setup could not find Look in the player's action map.", this);
                return;
            }
            look.performed += SourceChanged;
        }

        private void SourceChanged(InputAction.CallbackContext context)
        {
            if (context.control?.device is Gamepad pad)
            {
                lastPad = pad;
                lastFromPad = true;
                mouseFrame = -1;
                return;
            }
            // Never clear a new mouse sample when switching away from the controller.
            lastFromPad = false;
            wroteStick = false;
            mouseFrame = Time.frameCount;
        }

        private Gamepad PairedPad()
        {
            if (!string.IsNullOrEmpty(layout.scheme))
            {
                if (!string.Equals(player.currentControlScheme, layout.scheme, StringComparison.OrdinalIgnoreCase))
                    return null;
            }
            else if (!lastFromPad) return null;
            Gamepad first = null;
            foreach (var device in player.devices)
                if (device is Gamepad pad && pad.added && pad.enabled)
                {
                    if (pad == lastPad) return pad;
                    if (first == null) first = pad;
                }
            return first;
        }

        private void LateUpdate()
        {
            if (look == null || !look.enabled || !Application.isFocused || !player || !player.isActiveAndEnabled ||
                !player.inputIsActive || !controller || !controller.isActiveAndEnabled ||
                !inputs || !inputs.isActiveAndEnabled || !inputs.cursorInputForLook || mouseFrame == Time.frameCount)
            {
                Release();
                return;
            }
            var pad = PairedPad();
            if (pad == null) { Release(); return; }

            // Read the paired stick every frame, including while held still. Using its raw
            // value avoids stacking our dead zone on the Input System's built-in one.
            var stick = layout.leftHanded ? pad.leftStick : pad.rightStick;
            written = settings.Look(stick.ReadUnprocessedValue());
            inputs.LookInput(written);
            wroteStick = true;
        }

        private void Release()
        {
            if (wroteStick && inputs && inputs.look == written) inputs.LookInput(Vector2.zero);
            wroteStick = false;
        }

        private void OnDisable()
        {
            Release();
            if (look != null) look.performed -= SourceChanged;
            look = null;
            lastPad = null;
            lastFromPad = false;
        }

        private void OnDestroy()
        {
            if (runtime) Destroy(runtime);
        }

#if UNITY_EDITOR
        public void Configure(PlayerInput input, StarterAssetsInputs values, FirstPersonController motor,
            InputActionAsset asset, ControllerLayout bindings)
        {
            player = input;
            inputs = values;
            controller = motor;
            source = asset;
            layout = bindings;
        }
#endif
    }
}
