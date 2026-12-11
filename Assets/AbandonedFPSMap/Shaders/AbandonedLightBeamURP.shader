Shader "AbandonedFPSMap/AbandonedLightBeamURP"
{
    Properties
    {
        _BaseColor("Beam Color", Color) = (1.0, 0.88, 0.68, 0.14)
        _FresnelPower("Edge Softness Power", Range(0.5, 6.0)) = 2.4
        _FadeStart("Top Intensity", Range(0.0, 2.0)) = 1.0
        _FadeEnd("Bottom Fade", Range(0.0, 2.0)) = 0.12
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

        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _FresnelPower;
                half _FadeStart;
                half _FadeEnd;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 n = normalize(IN.normalWS);
                half fresnel = pow(saturate(abs(dot(n, viewDir))), _FresnelPower);
                half verticalFade = lerp(_FadeStart, _FadeEnd, saturate(IN.uv.y));
                half alpha = _BaseColor.a * fresnel * verticalFade;
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
