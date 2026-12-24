// Marks where a highlighted thing is on the screen, and tints it once. The outline is drawn around the marked part.
Shader "Chemlab/LabHighlightMask"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 0)
        _Bit ("Stencil Bit", Integer) = 64
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth Test", Integer) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }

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
                int _Bit;
                int _DepthTest;
            CBUFFER_END

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 frag() : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
