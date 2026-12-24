Shader "Chemlab/LabChalk"
{
    // Letters of TextMesh Pro, written with a chalk: rough edges, and holes where the board is too deep for the chalk
    Properties
    {
        _FaceColor ("Color", Color) = (1, 1, 1, 1)
        _Grain ("Grain of the board", 2D) = "gray" {}
        _GrainSize ("Size of the grain texture, in units", Float) = 7
        _Roughness ("Roughness of the edges", Range(0, 6)) = 1.7
        _Thickness ("Extra thickness", Range(-2, 4)) = 1.7
        _Cover ("How much of the board the chalk covers", Range(0, 1)) = 0.76

        // Set by TextMesh Pro
        [HideInInspector] _MainTex ("Font Atlas", 2D) = "white" {}
        [HideInInspector] _TextureWidth ("", Float) = 1024
        [HideInInspector] _TextureHeight ("", Float) = 1024
        [HideInInspector] _GradientScale ("", Float) = 8
        [HideInInspector] _WeightNormal ("", Float) = 0
        [HideInInspector] _WeightBold ("", Float) = 0.5
        [HideInInspector] _ScaleRatioA ("", Float) = 1
        [HideInInspector] _ScaleRatioB ("", Float) = 1
        [HideInInspector] _ScaleRatioC ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);

            CBUFFER_START(UnityPerMaterial)
                half4 _FaceColor;
                float4 _MainTex_ST;
                float4 _Grain_ST;
                float _GrainSize;
                float _Roughness;
                float _Thickness;
                float _Cover;
                float _TextureWidth;
                float _TextureHeight;
                float _GradientScale;
                float _WeightNormal;
                float _WeightBold;
                float _ScaleRatioA;
                float _ScaleRatioB;
                float _ScaleRatioC;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 place : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.color = input.color * _FaceColor;
                output.uv = input.uv;
                //Note: the grain belongs to the board, so it is the same for small and large letters
                output.place = input.position.xy / _GrainSize;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, input.place).r;
                // In pixels of the atlas, positive inside of the letter
                float inside = (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a - 0.5) * 2 * _GradientScale;
                float rough = inside + _Thickness + (grain - 0.5) * 2 * _Roughness;
                float2 pixel = fwidth(input.uv) * float2(_TextureWidth, _TextureHeight);
                half letter = saturate(rough / max(0.5 * (pixel.x + pixel.y), 0.0001) + 0.5);
                half chalk = lerp(0.25, 1, smoothstep(1 - _Cover - 0.2, 1 - _Cover + 0.15, grain));
                return half4(input.color.rgb, input.color.a * letter * chalk);
            }
            ENDHLSL
        }
    }
}
