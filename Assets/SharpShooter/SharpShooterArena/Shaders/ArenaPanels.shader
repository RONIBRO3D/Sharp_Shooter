Shader "Sharp Shooter/Gameplay Panels"
{
    Properties
    {
        [MainColor] _BaseColor ("Paint", Color) = (0.45,0.57,0.70,1)
        [Enum(Flat,0,Pillar,1,Stairs,2)] _Projection ("Projection", Float) = 0
        _PanelSize ("Panel size or step height (m)", Range(0.1,4)) = 1
        _Seam ("Seam half width (tile fraction)", Range(0,0.035)) = 0.008
        _Gloss ("Gloss", Range(0,1)) = 0.5
        _Steel ("Metal finish", Range(0,1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Back
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Projection;
            float _PanelSize;
            float _Seam;
            float _Gloss;
            float _Steel;
        CBUFFER_END

        struct VertexInput
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };
        struct Interpolators
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            float fog : TEXCOORD3;
        };
        Interpolators ArenaVertex(VertexInput input)
        {
            Interpolators output;
            output.positionOS = input.positionOS.xyz;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.fog = ComputeFogFactor(output.positionCS.z);
            return output;
        }
        half4 NoColor(Interpolators input) : SV_Target { return 0; }
        ENDHLSL

        Pass
        {
            Name "ArenaForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ArenaVertex
            #pragma fragment ArenaFragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ArenaSurface.hlsl"

            float3 ShadeArenaLight(ArenaSurface surface, float3 viewDir, Light source)
            {
                float3 energy = source.color * (source.distanceAttenuation * source.shadowAttenuation);
                return ArenaDirect(surface, viewDir, source.direction, energy);
            }

            half4 ArenaFragment(Interpolators input) : SV_Target
            {
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 viewDir = inputData.viewDirectionWS;
                ArenaSurface surface = ArenaPrepare(input.positionWS, input.positionOS,
                    inputData.normalWS, _BaseColor.rgb, _PanelSize, _Seam, _Gloss, _Steel, _Projection);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowUV = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowUV = TransformWorldToShadowCoord(input.positionWS);
                #endif
                float3 direct = ShadeArenaLight(surface, viewDir, GetMainLight(shadowUV));
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                    const half4 mask = half4(1,1,1,1);
                    #if USE_CLUSTER_LIGHT_LOOP
                        UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex)
                        {
                            Light extra = GetAdditionalLight(lightIndex, inputData.positionWS, mask);
                            direct += ShadeArenaLight(surface, viewDir, extra);
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light extra = GetAdditionalLight(lightIndex, inputData.positionWS, mask);
                        direct += ShadeArenaLight(surface, viewDir, extra);
                    LIGHT_LOOP_END
                #endif

                float3 fill = ArenaAmbient(surface, viewDir);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    direct *= ao.directAmbientOcclusion;
                    fill *= ao.indirectAmbientOcclusion;
                #endif
                return half4(MixFog((fill + direct) * surface.cavity, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ArenaShadowVertex
            #pragma fragment NoColor
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            Interpolators ArenaShadowVertex(VertexInput input)
            {
                Interpolators output = ArenaVertex(input);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 dir = normalize(_LightPosition - output.positionWS);
                #else
                    float3 dir = _LightDirection;
                #endif
                float3 biased = ApplyShadowBias(output.positionWS, output.normalWS, dir);
                output.positionCS = TransformWorldToHClip(biased);
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #endif
                return output;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ArenaVertex
            #pragma fragment NoColor
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ArenaVertex
            #pragma fragment ArenaNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            half4 ArenaNormals(Interpolators input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 encoded = PackNormalOctQuadEncode(normalWS);
                    return half4(PackFloat2To888(saturate(encoded*0.5+0.5)), 0);
                #else
                    return half4(normalWS, 0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
