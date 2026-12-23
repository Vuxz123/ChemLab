Shader "Chemlab/LabGlass"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0.8, 0.9, 1, 0.1)
        _RimColor ("Rim Color", Color) = (0.95, 0.98, 1, 0.8)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _Shine ("Shine", Range(0, 1)) = 0.5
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
                half4 _RimColor;
                half _RimPower;
                half _Shine;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 light = GetMainLight().direction;

                // The glass is thicker, and so easier to see, where it turns away
                half rim = pow(1 - saturate(dot(normal, view)), _RimPower);
                half shine = _Shine * pow(saturate(dot(normal, normalize(light + view))), 60);
                half4 color = lerp(_BaseColor, _RimColor, rim);
                return half4(color.rgb + shine, saturate(color.a + shine));
            }
            ENDHLSL
        }
    }
}
