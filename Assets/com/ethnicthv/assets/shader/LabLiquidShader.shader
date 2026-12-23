Shader "Chemlab/LabLiquid"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0.6, 0.8, 1, 0.5)
        _SurfaceLight ("Surface Light", Range(0, 1)) = 0.25
        _Shade ("Shade", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _SurfaceLight;
                half _Shade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half surface = step(0.9, normal.y);
                half lit = saturate(dot(normal, GetMainLight().direction) * 0.5 + 0.5);
                half3 color = _BaseColor.rgb * lerp(1 - _Shade, 1, lit);
                return half4(lerp(color, 1, surface * _SurfaceLight), saturate(_BaseColor.a + surface * _SurfaceLight * 0.5));
            }
            ENDHLSL
        }
    }
}
