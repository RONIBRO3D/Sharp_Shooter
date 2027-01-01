using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SharpShooter.Finish
{
    // Installed on the menu canvas (frame cap only) and on a MainLevel root.
    // Use a private runtime copy only when pipeline settings actually differ.
    [DefaultExecutionOrder(-12500), DisallowMultipleComponent]
    public sealed class ArenaGraphics : MonoBehaviour
    {
        [SerializeField] bool menu;
        [SerializeField] GameObject browserHint;
        [SerializeField] UniversalAdditionalCameraData world, weapon;
        [SerializeField] Volume arenaVolume;
        RenderPipelineAsset previous;
        UniversalRenderPipelineAsset instance;
#if UNITY_STANDALONE && !UNITY_EDITOR
        int oldFrameRate, oldVsync;
        bool ownsRate;
#endif
        bool ownsCamera;
        CameraState worldState, weaponState;
        float volumeWeight;
        VolumeProfile ownedProfile;
        bool profileOwned;

        struct CameraState
        {
            internal bool msaa, shadows, post;
            internal AntialiasingMode method;
            internal AntialiasingQuality quality;
            internal static CameraState Read(UniversalAdditionalCameraData data)
            {
                return new CameraState { msaa = data.GetComponent<Camera>().allowMSAA,
                    shadows = data.renderShadows, post = data.renderPostProcessing,
                    method = data.antialiasing, quality = data.antialiasingQuality };
            }
            internal void Write(UniversalAdditionalCameraData data)
            {
                if (!data) return;
                data.GetComponent<Camera>().allowMSAA = msaa;
                data.renderShadows = shadows;
                data.renderPostProcessing = post;
                data.antialiasing = method;
                data.antialiasingQuality = quality;
            }
        }

        public void ApplyLimit(GraphicsProfile p)
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (!ownsRate)
            {
                oldFrameRate = Application.targetFrameRate;
                oldVsync = QualitySettings.vSyncCount;
                ownsRate = true;
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = GraphicsProfile.Caps[p.frameIndex];
#endif
        }

        void OnEnable()
        {
            GraphicsProfile p = GraphicsProfile.Load();
            ApplyLimit(p);
            if (menu)
            {
                if (browserHint) browserHint.SetActive(GraphicsProfile.Web);
                return;
            }
            var original = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!original || !world || !weapon || !arenaVolume)
            {
                Debug.LogWarning("Arena Graphics is missing a URP, camera or volume reference.",this);
                return;
            }
            if (p.method == GraphicsProfile.MSAA) p.FitDevice(GraphicsProfile.SupportedSamples());
            int samples = p.method == GraphicsProfile.MSAA ? 2 << p.detail : 1;
            float scale = p.scale * .01f;
            if (p.shadows != 3 || original.msaaSampleCount != samples || !Mathf.Approximately(original.renderScale,scale))
            {
                previous = QualitySettings.renderPipeline;
                instance = Instantiate(original);
                instance.hideFlags = HideFlags.DontSave;
                instance.name = original.name + " (Sharp Shooter runtime)";
                instance.renderScale = scale;
                instance.msaaSampleCount = samples;
                if (p.shadows != 3)
                {
                    int budget = p.shadows == 2 ? 1024 : 512;
                    instance.mainLightShadowmapResolution = Mathf.Min(original.mainLightShadowmapResolution,budget);
                    instance.additionalLightsShadowmapResolution = Mathf.Min(original.additionalLightsShadowmapResolution,budget);
                    instance.shadowDistance = Mathf.Min(original.shadowDistance, p.shadows == 0 ? 0f : p.shadows == 1 ? 18f : 36f);
                    instance.shadowCascadeCount = Mathf.Min(original.shadowCascadeCount, p.shadows == 2 ? 2 : 1);
                }
                QualitySettings.renderPipeline = instance;
            }
            worldState = CameraState.Read(world);
            weaponState = CameraState.Read(weapon);
            volumeWeight = arenaVolume.weight;
            ownsCamera = true;
            var setup = new CameraState
            {
                msaa = samples > 1, shadows = p.shadows > 0,
                method = p.method == GraphicsProfile.FXAA ? AntialiasingMode.FastApproximateAntialiasing :
                    p.method == GraphicsProfile.SMAA ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None,
                quality = p.detail == 0 ? AntialiasingQuality.Low :
                    p.detail == 1 ? AntialiasingQuality.Medium : AntialiasingQuality.High
            };
            // URP takes stack settings from the base. Only the final camera runs the effects.
            setup.post = false;
            setup.Write(world);
            setup.post = p.post > 0 || setup.method != AntialiasingMode.None;
            setup.Write(weapon);
            if (p.post == 0) arenaVolume.weight = 0f;
            else if (p.post < 3) AdjustEffects(p.post);
        }

        // An independent profile also keeps other scenes and Play Mode re-entry clean.
        VolumeProfile priorProfile;
        void AdjustEffects(int tier)
        {
            priorProfile = arenaVolume.HasInstantiatedProfile() ? arenaVolume.profile : null;
            var src = priorProfile ? priorProfile : arenaVolume.sharedProfile;
            if (!src) return;
            ownedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            ownedProfile.hideFlags = HideFlags.DontSave;
            foreach (var component in src.components)
            {
                if (!component) continue;
                var copy = Instantiate(component);
                copy.hideFlags = HideFlags.DontSave;
                ownedProfile.components.Add(copy);
            }
            if (ownedProfile.TryGet<Bloom>(out var bloom))
            {
                bloom.intensity.Override(bloom.intensity.value * (tier == 1 ? .28f : .63f));
                bloom.highQualityFiltering.Override(false);
                bloom.maxIterations.Override(tier == 1 ? 3 : 5);
            }
            if (tier == 1 && ownedProfile.TryGet<Vignette>(out var vignette)) vignette.active = false;
            arenaVolume.profile = ownedProfile;
            profileOwned = true;
        }

        void OnDisable()
        {
            if (ownsCamera)
            {
                worldState.Write(world);
                weaponState.Write(weapon);
                if (arenaVolume)
                {
                    arenaVolume.weight = volumeWeight;
                    if (profileOwned && arenaVolume.HasInstantiatedProfile() && arenaVolume.profile == ownedProfile)
                        arenaVolume.profile = priorProfile;
                }
                if (ownedProfile)
                {
                    foreach (var c in ownedProfile.components) if (c) Destroy(c);
                    Destroy(ownedProfile);
                    ownedProfile = null;
                }
                profileOwned = ownsCamera = false;
            }
            if (instance)
            {
                if (QualitySettings.renderPipeline == instance) QualitySettings.renderPipeline = previous;
                Destroy(instance);
                instance = null;
            }
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (ownsRate)
            {
                QualitySettings.vSyncCount = oldVsync;
                Application.targetFrameRate = oldFrameRate;
                ownsRate = false;
            }
#endif
        }
#if UNITY_EDITOR
        public void Configure(bool onlyMenu, UniversalAdditionalCameraData main, UniversalAdditionalCameraData last, Volume volume, GameObject hint=null)
        {
            menu = onlyMenu;
            browserHint = hint;
            world = main;
            weapon = last;
            arenaVolume = volume;
        }
#endif
    }
}
