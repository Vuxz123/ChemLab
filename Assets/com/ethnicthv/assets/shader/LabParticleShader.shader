Shader "Chemlab/LabParticle"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Ring ("Cloud or Bubble", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Ring;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _BaseColor;
                output.uv = input.uv * 2 - 1;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half distance = length(input.uv);
                half cloud = pow(saturate(1 - distance), 1.5);
                half edge = saturate((1 - distance) * 8);
                half shine = saturate(1 - 4 * length(input.uv - half2(-0.35, 0.4)));
                half bubble = edge * saturate(0.15 + 0.85 * pow(distance, 4) + shine);
                half3 color = lerp(input.color.rgb, 1, shine * _Ring);
                return half4(color, input.color.a * lerp(cloud, bubble, _Ring));
            }
            ENDHLSL
        }
    }
}
