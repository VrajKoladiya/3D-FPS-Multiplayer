Shader "AbandonedFPSMap/AbandonedMistURP"
{
    Properties
    {
        _BaseMap("Mist Texture (RGBA)", 2D) = "white" {}
        _BaseColor("Tint Color", Color) = (0.72, 0.76, 0.80, 0.34)
        _ScrollSpeed("Drift Speed (XY, ZW)", Vector) = (0.025, 0.008, -0.018, 0.012)
        _Softness("Edge Softness", Range(0.5, 4.0)) = 1.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _ScrollSpeed;
                half _Softness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv1 = IN.uv + _Time.y * _ScrollSpeed.xy;
                float2 uv2 = IN.uv * 1.35 + _Time.y * _ScrollSpeed.zw;

                half4 t1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1);
                half4 t2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2);

                // Radial edge fade so mist cards blend softly without hard plane borders
                float2 d = IN.uv * 2.0 - 1.0;
                float edge = saturate(1.0 - dot(d, d));
                edge = pow(edge, _Softness);

                half3 col = lerp(t1.rgb, t2.rgb, 0.5h) * _BaseColor.rgb;
                half alpha = (t1.a * 0.6h + t2.a * 0.4h) * _BaseColor.a * (half)edge;
                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
