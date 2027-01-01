using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SharpShooter.Finish
{
    // The same value type is used by the settings draft and both scenes.
    // Row numbers follow the visual order of the approved Graphics page.
    [Serializable]
    public struct GraphicsProfile
    {
        public const int Preset = 0, Scale = 1, Method = 2, Detail = 3, Shadows = 4, Post = 5, Limit = 6;
        public const int None = 0, FXAA = 1, SMAA = 2, MSAA = 3;
        public static readonly int[] Caps = {30,60,90,120,144,165,240,-1};
#if UNITY_EDITOR
        public const string Key = "SharpShooter.Graphics.Editor.v1";
#elif UNITY_WEBGL
        public const string Key = "SharpShooter.Graphics.Web.v1";
#else
        public const string Key = "SharpShooter.Graphics.Player.v1";
#endif
        public static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        public int version, scale, method, detail, shadows, post, frameIndex;

        public static GraphicsProfile Defaults => Make(2,7);
        public static GraphicsProfile Make(int level, int cap)
        {
            return new GraphicsProfile
            {
                version = 1, frameIndex = cap,
                scale = level == 0 ? 75 : level == 1 ? 90 : 100,
                method = level == 0 ? FXAA : SMAA, detail = level,
                shadows = level + 1, post = level + 1
            };
        }

        public bool Same(GraphicsProfile b) => scale == b.scale && method == b.method &&
            detail == b.detail && shadows == b.shadows && post == b.post && frameIndex == b.frameIndex;

        public int PresetIndex
        {
            get
            {
                for (int i=0; i<3; i++) if (Same(Make(i,frameIndex))) return i;
                return -1;
            }
        }

        public int Get(int row)
        {
            switch (row)
            {
                case Preset: return PresetIndex;
                case Scale: return scale;
                case Method: return method;
                case Detail: return detail;
                case Shadows: return shadows;
                case Post: return post;
                case Limit: return frameIndex;
                default: throw new ArgumentOutOfRangeException(nameof(row));
            }
        }

        public void Set(int row, int value)
        {
            switch (row)
            {
                case Preset: this = Make(Mathf.Clamp(value,0,2),frameIndex); break;
                case Scale: scale = Mathf.Clamp(value,50,125); break;
                case Method:
                    if (method == value) return;
                    method = value;
                    detail = value == MSAA ? 1 : value == SMAA ? 2 : 0;
                    break;
                case Detail: detail = value; break;
                case Shadows: shadows = value; break;
                case Post: post = value; break;
                case Limit: frameIndex = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(row));
            }
        }

        public bool Valid => version == 1 && scale >= 50 && scale <= 125 && scale % 5 == 0 &&
            method >= None && method <= MSAA && detail >= 0 && detail <= 2 &&
            (method >= SMAA || detail == 0) && shadows >= 0 && shadows <= 3 &&
            post >= 0 && post <= 3 && frameIndex >= 0 && frameIndex < Caps.Length;

        public static GraphicsProfile Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return Defaults;
            try
            {
                var p = JsonUtility.FromJson<GraphicsProfile>(PlayerPrefs.GetString(Key));
                if (p.Valid) return p;
            }
            catch (ArgumentException) { }
            Debug.LogWarning("The stored graphics settings are invalid. Using High.");
            return Defaults;
        }

        // Probe the active target. Unsupported sample counts are never passed to URP.
        public static int SupportedSamples()
        {
            var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!asset) return 1;
            var format = asset.supportsHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            var descriptor = new RenderTextureDescriptor(128,128,format,24);
            for (int samples=8; samples>=2; samples/=2)
            {
                descriptor.msaaSamples = samples;
                if (SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor) == samples)
                    return samples;
            }
            return 1;
        }

        public void FitDevice(int maximum)
        {
            if (method != MSAA) return;
            if (maximum < 2) { Set(Method,FXAA); return; }
            detail = Mathf.Min(detail, maximum >= 8 ? 2 : maximum >= 4 ? 1 : 0);
        }
    }
}
