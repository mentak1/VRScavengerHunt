Shader "VRScavengerHunt/Radioactive Sludge"
{
    Properties
    {
        [Header(Colors)]
        _ShallowColor("Shallow Color", Color) = (0.35, 0.8, 0.1, 0.8)
        _DeepColor("Deep Color", Color) = (0.05, 0.2, 0.02, 1)
        _SludgeColor("Sludge Blotch Color", Color) = (0.25, 0.22, 0.05, 1)
        _SludgeAmount("Sludge Blotch Amount", Range(0, 1)) = 0.4
        _SludgeContrast("Sludge Blotch Contrast", Range(0.5, 8)) = 3
        _DepthDistance("Depth Color Distance", Range(0.05, 10)) = 1.5
        _Opacity("Base Opacity", Range(0, 1)) = 0.85
        _OpacityDepth("Opacity Gain With Depth", Range(0, 1)) = 0.15

        [Header(Flow)]
        _FlowDirection("Flow Direction (XY)", Vector) = (1, 0.3, 0, 0)
        _FlowSpeed("Flow Speed", Range(0, 2)) = 0.1
        _NoiseScale("Noise Scale", Range(0.05, 10)) = 1.2
        _NoiseOctaves("Noise Detail (Octaves)", Range(1, 6)) = 4
        _Turbulence("Turbulence (Domain Warp)", Range(0, 2)) = 0.6
        _TurbulenceSpeed("Turbulence Speed", Range(0, 2)) = 0.2

        [Header(Waves)]
        _WaveHeight("Wave Height", Range(0, 0.5)) = 0.04
        _WaveFrequency("Wave Frequency", Range(0.1, 10)) = 1.5
        _WaveSpeed("Wave Speed", Range(0, 5)) = 0.8
        _WaveSteepness("Wave Choppiness", Range(0, 1)) = 0.3

        [Header(Surface)]
        _NormalStrength("Ripple Normal Strength", Range(0, 5)) = 1
        _Smoothness("Smoothness", Range(0, 1)) = 0.85
        _Viscosity("Viscosity (Dulls Highlights)", Range(0, 1)) = 0.3
        _SpecColor2("Specular Color", Color) = (0.8, 1, 0.6, 1)
        _FresnelColor("Fresnel Rim Color", Color) = (0.6, 1, 0.3, 1)
        _FresnelPower("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelStrength("Fresnel Strength", Range(0, 3)) = 0.8
        _ReflectionStrength("Environment Reflection", Range(0, 1)) = 0.5

        [Header(Glow)]
        [HDR] _GlowColor("Glow Color", Color) = (0.3, 2, 0.2, 1)
        _GlowStrength("Glow Strength", Range(0, 5)) = 1
        _GlowThreshold("Glow Vein Threshold", Range(0, 1)) = 0.6
        _GlowSharpness("Glow Vein Sharpness", Range(1, 20)) = 5
        _PulseSpeed("Pulse Speed", Range(0, 10)) = 1.5
        _PulseAmount("Pulse Amount", Range(0, 1)) = 0.4

        [Header(Bubbles)]
        _BubbleColor("Bubble Color", Color) = (0.7, 1, 0.4, 1)
        _BubbleScale("Bubble Density", Range(1, 40)) = 12
        _BubbleSize("Bubble Size", Range(0.05, 0.5)) = 0.22
        _BubbleSpeed("Bubble Rise Speed", Range(0, 2)) = 0.25
        _BubbleFrequency("Bubble Pop Frequency", Range(0, 5)) = 1
        _BubbleAmount("Bubble Amount", Range(0, 1)) = 0.5

        [Header(Edge Foam)]
        _FoamColor("Foam Color", Color) = (0.7, 1, 0.3, 1)
        _FoamDistance("Foam Distance", Range(0.01, 2)) = 0.3
        _FoamNoiseScale("Foam Noise Scale", Range(0.5, 20)) = 6
        _FoamSpeed("Foam Speed", Range(0, 2)) = 0.3
        _FoamAmount("Foam Amount", Range(0, 1)) = 0.8

        [Header(Fog)]
        [Toggle] _ReceiveFog("Receive Fog", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _SludgeColor;
                half _SludgeAmount, _SludgeContrast, _DepthDistance, _Opacity, _OpacityDepth;
                float4 _FlowDirection;
                half _FlowSpeed, _NoiseScale, _NoiseOctaves, _Turbulence, _TurbulenceSpeed;
                half _WaveHeight, _WaveFrequency, _WaveSpeed, _WaveSteepness;
                half _NormalStrength, _Smoothness, _Viscosity, _FresnelPower, _FresnelStrength, _ReflectionStrength;
                half4 _SpecColor2, _FresnelColor;
                half4 _GlowColor;
                half _GlowStrength, _GlowThreshold, _GlowSharpness, _PulseSpeed, _PulseAmount;
                half4 _BubbleColor;
                half _BubbleScale, _BubbleSize, _BubbleSpeed, _BubbleFrequency, _BubbleAmount;
                half4 _FoamColor;
                half _FoamDistance, _FoamNoiseScale, _FoamSpeed, _FoamAmount;
                half _ReceiveFog;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n + 19.19));
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p, float octaves)
            {
                float sum = 0, amp = 0.5, norm = 0;
                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    float w = saturate(octaves - i);
                    sum += ValueNoise(p) * amp * w;
                    norm += amp * w;
                    p = p * 2.03 + 17.7;
                    amp *= 0.5;
                }
                return sum / max(norm, 1e-4);
            }

            // Domain-warped, flowing sludge field in 0..1.
            float SludgeField(float2 xz, float t)
            {
                float2 flow = _FlowDirection.xy * _FlowSpeed * t;
                float2 p = xz * _NoiseScale + flow;
                float tt = t * _TurbulenceSpeed;
                float2 warp = float2(Fbm(p + float2(0, tt), _NoiseOctaves),
                                     Fbm(p + float2(5.2, 1.3 - tt), _NoiseOctaves)) - 0.5;
                return Fbm(p + warp * _Turbulence * 3.0, _NoiseOctaves);
            }

            float WaveHeightAt(float2 xz, float t)
            {
                float f = _WaveFrequency;
                float s = _WaveSpeed * t;
                float h = sin(dot(xz, float2(0.8, 0.6)) * f + s)
                        + 0.6 * sin(dot(xz, float2(-0.5, 0.85)) * f * 1.7 + s * 1.3)
                        + 0.3 * sin(dot(xz, float2(0.2, -0.98)) * f * 3.1 + s * 1.9);
                // Noise term breaks up the regular sine look.
                h += (ValueNoise(xz * f * 0.7 + s * 0.3) - 0.5) * 2.0 * _WaveSteepness * 3.0;
                return h * _WaveHeight;
            }

            float Bubbles(float2 uv, float t, out float rim)
            {
                uv.y -= t * _BubbleSpeed;
                float2 g = uv * _BubbleScale;
                float2 id = floor(g);
                float2 f = frac(g) - 0.5;
                float2 r = Hash22(id);
                float2 center = (r - 0.5) * 0.5;
                // Each cell cycles grow -> pop with its own phase.
                float phase = frac(t * _BubbleFrequency * (0.3 + r.x * 0.7) + r.y);
                float size = _BubbleSize * smoothstep(0.0, 0.7, phase) * (1.0 - smoothstep(0.9, 1.0, phase));
                float d = length(f - center);
                float body = 1.0 - smoothstep(size * 0.85, size, d);
                rim = smoothstep(size * 0.6, size * 0.95, d) * body;
                return body;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS.y += WaveHeightAt(posWS.xz, _Time.y);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float t = _Time.y;
                float2 xz = IN.positionWS.xz;

                // Normal from the height field of waves + sludge ripples.
                float e = 0.02;
                float h0 = WaveHeightAt(xz, t) + SludgeField(xz, t) * 0.02 * _NormalStrength;
                float hx = WaveHeightAt(xz + float2(e, 0), t) + SludgeField(xz + float2(e, 0), t) * 0.02 * _NormalStrength;
                float hz = WaveHeightAt(xz + float2(0, e), t) + SludgeField(xz + float2(0, e), t) * 0.02 * _NormalStrength;
                float3 N = normalize(float3(-(hx - h0) / e, 1.0, -(hz - h0) / e));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                if (dot(V, float3(0, 1, 0)) < 0) N.y = -N.y; // Seen from below.

                // Depth-based color and shoreline.
                float2 suv = IN.screenPos.xy / IN.screenPos.w;
                float rawDepth = SampleSceneDepth(suv);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEye = IN.screenPos.w;
                float depth = max(sceneEye - waterEye, 0);
                float depthT = saturate(depth / _DepthDistance);

                half3 col = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Dark sludge blotches.
                float field = SludgeField(xz, t);
                float blotch = saturate((field - 0.5) * _SludgeContrast + 0.5) * _SludgeAmount;
                col = lerp(col, _SludgeColor.rgb, blotch);

                // Glowing veins along noise ridges, pulsing.
                float ridge = 1.0 - abs(field * 2.0 - 1.0);
                float vein = saturate((ridge - _GlowThreshold) * _GlowSharpness);
                float pulse = 1.0 - _PulseAmount + _PulseAmount * (0.5 + 0.5 * sin(t * _PulseSpeed + field * 6.2831));
                half3 glow = _GlowColor.rgb * _GlowStrength * (vein * (1.0 - blotch * 0.7) + 0.15) * pulse;

                // Bubbles.
                float2 buv = xz + _FlowDirection.xy * _FlowSpeed * t * 0.5;
                float bRim;
                float bBody = Bubbles(buv, t, bRim);
                half3 bubbleCol = _BubbleColor.rgb * (0.4 + bRim * 1.2) * _BubbleAmount;
                col = lerp(col, bubbleCol, bBody * _BubbleAmount * 0.7);
                glow += _GlowColor.rgb * bRim * bBody * _BubbleAmount * 0.5;

                // Edge foam.
                float foamMask = 1.0 - saturate(depth / _FoamDistance);
                float2 fuv = xz * _FoamNoiseScale + float2(t * _FoamSpeed, -t * _FoamSpeed * 0.7);
                float foamNoise = Fbm(fuv, 3);
                float foam = saturate(foamMask * foamMask * 2.0 + foamMask - (1.0 - foamNoise) * 0.9) * _FoamAmount;
                col = lerp(col, _FoamColor.rgb, saturate(foam));

                // Lighting.
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light L = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, L.direction));
                half3 lit = col * (L.color * ndl * L.shadowAttenuation + SampleSH(N));

                float3 H = normalize(L.direction + V);
                float gloss = _Smoothness * (1.0 - _Viscosity * 0.8);
                float specPow = exp2(1.0 + gloss * 10.0);
                half3 spec = _SpecColor2.rgb * L.color * pow(saturate(dot(N, H)), specPow)
                           * (specPow + 8.0) / 25.0 * L.shadowAttenuation * gloss;

                half3 refl = GlossyEnvironmentReflection(reflect(-V, N), 0.3 * (1.0 - _Smoothness), 1.0);
                float fres = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half3 rim = _FresnelColor.rgb * fres * _FresnelStrength;

                half3 final = lit + spec + refl * _ReflectionStrength * (0.04 + fres) + rim + glow;

                half alpha = saturate(_Opacity + _OpacityDepth * depthT + fres * 0.2 + foam + bRim * bBody * 0.3);
                alpha *= saturate(depth * 20.0 + 0.1);

                if (_ReceiveFog > 0.5)
                    final = MixFog(final, IN.fogFactor);

                return half4(final, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
