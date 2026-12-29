Shader "Sharp Shooter/Gameplay Brightness"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Gain ("Brightness", Range(0.5, 1.5)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        ColorMask RGB

        // dst * max(gain-1,0) + dst * (1-max(1-gain,0)) = dst * gain.
        // Both source factors stay in [0,1]. No screen copy or white wash.
        Blend DstColor OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            half _Gain;

            float4 Vert(float4 position : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(position);
            }

            half4 Frag() : SV_Target
            {
                half extra = saturate(_Gain - 1.0h);
                half reduce = saturate(1.0h - _Gain);
                return half4(extra, extra, extra, reduce);
            }
            ENDCG
        }
    }
    Fallback Off
}
