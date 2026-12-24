// Draws a thing a little larger, where it was not marked before. The width is the same at every distance.
Shader "Chemlab/LabHighlightOutline"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 0.8, 0.3, 1)
        _Width ("Width in Pixels at 1080p", Float) = 3
        _Bit ("Stencil Bit", Integer) = 64
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth Test", Integer) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+101" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_DepthTest]
            Cull Off
            Stencil
            {
                Ref [_Bit]
                ReadMask [_Bit]
                WriteMask [_Bit]
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Width;
                int _Bit;
                int _DepthTest;
            CBUFFER_END

            float4 vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float4 position = TransformObjectToHClip(positionOS.xyz);
                float2 direction = TransformWorldToHClipDir(TransformObjectToWorldNormal(normalOS)).xy * _ScreenParams.xy;
                direction /= max(length(direction), 1e-4);
                position.xy += direction * _Width * (_ScreenParams.y / 1080) * 2 / _ScreenParams.xy * position.w;
                return position;
            }

            half4 frag() : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
