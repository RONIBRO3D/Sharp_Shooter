using SharpShooter.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.Gameplay
{
    // ActiveWeapon captures the unzoomed lens in its own Awake. Set the lens first,
    // then leave the weapon, zoom, recoil and end-state cameras in control.
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class GameplayDisplaySettings : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera playerFollowCamera;
        [SerializeField] private Image brightnessLayer;
        [SerializeField] private Shader brightnessShader;

        private Material runtimeMaterial;
        private Canvas displayCanvas;
        private static readonly int Gain = Shader.PropertyToID("_Gain");

        private void Awake()
        {
            displayCanvas = GetComponent<Canvas>();
            var settings = DisplayPreferences.Load(new DisplayPreferences
            {
                fieldOfView = 40,
                brightness = 100
            });

            if (playerFollowCamera)
            {
                var lens = playerFollowCamera.Lens;
                lens.FieldOfView = Mathf.Clamp(settings.fieldOfView, 30, 90);
                playerFollowCamera.Lens = lens;
            }
            else
            {
                Debug.LogError("Gameplay Display is missing PlayerFollowCamera.", this);
            }

            PrepareBrightness(settings.brightness);
        }

        private void PrepareBrightness(int percent)
        {
            // With neutral brightness the extra canvas stays disabled and has no material.
            if (percent == 100) return;
            if (!brightnessLayer || !brightnessShader || !brightnessShader.isSupported)
            {
                Debug.LogWarning("Gameplay brightness is unavailable. Keeping the original image.", this);
                return;
            }

            float gain = Mathf.Clamp(percent, 50, 150) / 100f;
            if (QualitySettings.activeColorSpace == ColorSpace.Gamma)
                gain = Mathf.Pow(gain, 1f / 2.2f);

            runtimeMaterial = new Material(brightnessShader)
            {
                name = "Sharp Shooter Gameplay Brightness (runtime)",
                hideFlags = HideFlags.DontSave
            };
            runtimeMaterial.SetFloat(Gain, gain);
            brightnessLayer.material = runtimeMaterial;
        }

        private void OnEnable()
        {
            bool useLayer = runtimeMaterial != null && brightnessLayer != null;
            if (brightnessLayer) brightnessLayer.enabled = useLayer;
            if (displayCanvas) displayCanvas.enabled = useLayer;
        }

        private void OnDisable()
        {
            if (displayCanvas) displayCanvas.enabled = false;
            if (brightnessLayer) brightnessLayer.enabled = false;
        }

        private void OnDestroy()
        {
            if (runtimeMaterial) Destroy(runtimeMaterial);
        }

#if UNITY_EDITOR
        public void Configure(CinemachineCamera cameraToUse, Image layer, Shader shader)
        {
            playerFollowCamera = cameraToUse;
            brightnessLayer = layer;
            brightnessShader = shader;
        }
#endif
    }
}
