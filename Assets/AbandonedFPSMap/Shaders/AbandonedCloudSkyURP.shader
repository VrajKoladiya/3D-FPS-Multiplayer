Shader "AbandonedFPSMap/AbandonedCloudSkyURP"
{
    Properties
    {
        _SkyZenithColor("Sky Zenith Color", Color) = (0.20, 0.34, 0.56, 1)
        _SkyHorizonColor("Sky Horizon Color", Color) = (0.56, 0.62, 0.68, 1)
        _GroundColor("Lower Hemisphere Color", Color) = (0.48, 0.52, 0.54, 1)
        _CloudLitColor("Cloud Lit Top Color", Color) = (0.96, 0.97, 0.99, 1)
        _CloudShadowColor("Cloud Shadow Belly Color", Color) = (0.42, 0.48, 0.55, 1)
        _SunColor("Sun Tint", Color) = (1.0, 0.93, 0.80, 1)
        _CloudCoverage("Cloud Coverage", Range(0.2, 0.85)) = 0.52
        _CloudSoftness("Cloud Edge Softness", Range(0.05, 0.5)) = 0.22
        _CloudScale("Cloud Scale", Range(0.2, 4.0)) = 1.15
        _WindSpeed("Cloud Drift Speed (XY)", Vector) = (0.008, 0.004, 0, 0)
        _Exposure("Sky Exposure", Range(0.5, 2.5)) = 1.18
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyZenithColor;
                half4 _SkyHorizonColor;
                half4 _GroundColor;
                half4 _CloudLitColor;
                half4 _CloudShadowColor;
                half4 _SunColor;
                float _CloudCoverage;
                float _CloudSoftness;
                float _CloudScale;
                float4 _WindSpeed;
                half _Exposure;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbmClouds(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int i = 0; i < 5; i++)
                {
                    v += amp * noise2D(p);
                    p = mul(rot, p) * 2.05 + float2(17.1, 31.7);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                Light mainLight = GetMainLight();
                float3 sunDir = normalize(mainLight.direction);

                float horizon = saturate(dir.y);
                half3 sky = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, pow(horizon, 0.55));

                // Sun disc & atmospheric scattering halo
                float sunDot = saturate(dot(dir, sunDir));
                float sunGlow = pow(sunDot, 12.0) * 0.45 + pow(sunDot, 220.0) * 2.2;
                sky += _SunColor.rgb * (half)sunGlow;

                // Planar cloud dome projection with height curl
                if (dir.y > 0.005)
                {
                    float denom = max(dir.y, 0.075);
                    float2 uv = (dir.xz / denom) * (0.45 * _CloudScale) + _Time.y * _WindSpeed.xy;

                    float nMain = fbmClouds(uv);
                    float nDetail = fbmClouds(uv * 2.35 + float2(4.2, -3.1));
                    float density = nMain * 0.72 + nDetail * 0.28;

                    float threshold = 1.0 - _CloudCoverage;
                    float cloudAlpha = smoothstep(threshold, threshold + _CloudSoftness, density);

                    // Self-shadow offset toward sun direction for 3D puffy cloud look
                    float2 sunOff = sunDir.xz * 0.085;
                    float nSun = fbmClouds(uv + sunOff) * 0.72 + nDetail * 0.28;
                    float selfLight = saturate((density - nSun) * 3.2 + 0.55);

                    half3 cloudCol = lerp(_CloudShadowColor.rgb, _CloudLitColor.rgb, (half)selfLight);
                    // Silver lining near sun
                    cloudCol += _SunColor.rgb * (half)(pow(sunDot, 6.0) * 0.45 * (1.0 - cloudAlpha * 0.4));

                    // Fade clouds smoothly into horizon haze
                    float horizonFade = smoothstep(0.005, 0.16, dir.y);
                    sky = lerp(sky, cloudCol, (half)(cloudAlpha * horizonFade * 0.92));
                }

                // Smoothly blend below-horizon hemisphere into matching wasteland mist
                half3 lower = lerp(_GroundColor.rgb, _SkyHorizonColor.rgb, smoothstep(-0.35, 0.02, dir.y));
                half3 finalCol = lerp(lower, sky, smoothstep(-0.02, 0.03, dir.y));

                return half4(finalCol * _Exposure, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
