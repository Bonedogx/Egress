// Stylized procedural skybox for URP. Driven by AtmosphereModule (Procedural sky mode); style settings
// (sizes, softness, cloud scale) live on the material, time/weather values are set by the module.
Shader "Blackbox/Weather/StylizedSky"
{
    Properties
    {
        [Header(Sky Gradient)]
        _TopColor ("Top Color", Color) = (0.2, 0.5, 0.95, 1)
        _HorizonColor ("Horizon Color", Color) = (0.65, 0.82, 0.98, 1)
        _BottomColor ("Bottom Color", Color) = (0.35, 0.4, 0.45, 1)
        _HorizonFalloff ("Horizon Falloff", Range(0.1, 2)) = 0.5

        [Header(Sun)]
        _SunDirection ("Sun Direction", Vector) = (0, 1, 0, 0)
        _SunColor ("Sun Color (a = visibility)", Color) = (1, 0.95, 0.8, 1)
        _SunBrightness ("Sun Brightness", Range(0, 10)) = 2
        _SunSize ("Sun Size (radians)", Range(0.005, 0.25)) = 0.045
        _SunSoftness ("Sun Edge Softness", Range(0, 1)) = 0.2
        _SunGlow ("Sun Glow", Range(0, 2)) = 0.5

        [Header(Moon)]
        _MoonDirection ("Moon Direction", Vector) = (0, -1, 0, 0)
        _MoonColor ("Moon Color (a = visibility)", Color) = (0.6, 0.7, 1, 0)
        _MoonSize ("Moon Size (radians)", Range(0.005, 0.25)) = 0.04

        [Header(Clouds)]
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudShadeColor ("Cloud Shade Color", Color) = (0.6, 0.65, 0.75, 1)
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.3
        _CloudScale ("Cloud Scale", Range(0.2, 6)) = 1.6
        _CloudSoftness ("Cloud Edge Softness", Range(0.01, 0.5)) = 0.1
        _CloudShading ("Cloud Shading", Range(0, 1)) = 0.8
        _CloudHorizonFade ("Cloud Horizon Fade", Range(0.01, 0.5)) = 0.15
        _CloudOffset ("Cloud Offset", Vector) = (0, 0, 0, 0)

        [Header(Stars)]
        _StarsIntensity ("Stars Intensity", Range(0, 2)) = 0
        _StarsDensity ("Stars Density", Range(10, 200)) = 80
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "StylizedSky"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _HorizonColor;
                float4 _BottomColor;
                float _HorizonFalloff;
                float4 _SunDirection;
                float4 _SunColor;
                float _SunBrightness;
                float _SunSize;
                float _SunSoftness;
                float _SunGlow;
                float4 _MoonDirection;
                float4 _MoonColor;
                float _MoonSize;
                float4 _CloudColor;
                float4 _CloudShadeColor;
                float _CloudCoverage;
                float _CloudScale;
                float _CloudSoftness;
                float _CloudShading;
                float _CloudHorizonFade;
                float4 _CloudOffset;
                float _StarsIntensity;
                float _StarsDensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Hash31(float3 p)
            {
                return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + 17.1;
                    a *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);
                float h = dir.y;

                // Gradient: horizon -> top above, horizon -> bottom below.
                float3 above = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(h), _HorizonFalloff));
                float3 below = lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-h * 4.0));
                float3 col = h >= 0.0 ? above : below;

                float skyMask = smoothstep(-0.02, 0.03, h);

                // Clouds (projected onto a plane overhead, toon-lit towards the sun).
                float2 uv = dir.xz / (max(h, 0.0) + 0.2);
                float2 cloudUV = uv * _CloudScale + _CloudOffset.xy;
                float density = Fbm(cloudUV);
                float threshold = lerp(0.88, 0.25, _CloudCoverage);
                float cloudAlpha = smoothstep(threshold, threshold + _CloudSoftness, density)
                                 * smoothstep(0.0, _CloudHorizonFade, h);
                float towardSun = Fbm(cloudUV + _SunDirection.xz * 0.15);
                float lit = saturate((density - towardSun) * 4.0 + 0.55);
                float3 cloudCol = lerp(_CloudShadeColor.rgb, _CloudColor.rgb, lerp(1.0, lit, _CloudShading));

                // Stars.
                float3 sp = dir * _StarsDensity;
                float3 id = floor(sp);
                float3 rnd = float3(Hash31(id), Hash31(id + 7.13), Hash31(id + 19.7));
                float starOn = step(0.965, Hash31(id + 31.3));
                float star = starOn * smoothstep(0.16, 0.0, length(frac(sp) - rnd));
                col += star * _StarsIntensity * skyMask * (1.0 - cloudAlpha);

                // Moon.
                float moonAngle = acos(clamp(dot(dir, _MoonDirection.xyz), -1.0, 1.0));
                float moon = 1.0 - smoothstep(_MoonSize * 0.85, _MoonSize, moonAngle);
                col = lerp(col, _MoonColor.rgb, moon * skyMask * saturate(_MoonColor.a) * (1.0 - cloudAlpha));

                // Sun disc.
                float sunAngle = acos(clamp(dot(dir, _SunDirection.xyz), -1.0, 1.0));
                float disc = 1.0 - smoothstep(_SunSize * (1.0 - _SunSoftness), _SunSize, sunAngle);
                col += _SunColor.rgb * _SunBrightness * disc * skyMask * saturate(_SunColor.a) * (1.0 - cloudAlpha * 0.85);

                // Clouds over the sky and discs.
                col = lerp(col, cloudCol, cloudAlpha);

                // Sun glow sits on top so it can light the clouds and the horizon.
                float glowMask = smoothstep(-0.2, 0.05, h);
                col += _SunColor.rgb * exp(-sunAngle * 5.0) * _SunGlow * 0.3 * glowMask * saturate(_SunColor.a);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}