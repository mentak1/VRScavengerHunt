Shader "VRScavengerHunt/Force Field"
{
    Properties
    {
        [Header(Colors)]
        [HDR] _Color("Field Color", Color) = (0.1, 0.5, 2, 1)
        [HDR] _HexColor("Hex Grid Color", Color) = (0.4, 1.2, 3, 1)
        _BaseAlpha("Base Opacity", Range(0, 1)) = 0.08

        [Header(Hex Grid)]
        _HexScale("Hex Scale", Range(1, 60)) = 12
        _HexWidth("Hex Line Width", Range(0.005, 0.3)) = 0.06
        _HexPulseSpeed("Hex Pulse Speed", Range(0, 5)) = 1.2
        _HexPulseScale("Hex Pulse Scale", Range(0.1, 5)) = 0.8

        [Header(Energy Flow)]
        _FlowSpeed("Scroll Speed", Range(0, 3)) = 0.3
        _NoiseScale("Energy Noise Scale", Range(0.5, 20)) = 4
        _NoiseStrength("Energy Noise Strength", Range(0, 2)) = 0.8

        [Header(Sweep Band)]
        _SweepSpeed("Sweep Speed", Range(0, 3)) = 0.4
        _SweepWidth("Sweep Width", Range(0.01, 0.5)) = 0.08
        _SweepStrength("Sweep Strength", Range(0, 4)) = 1.5

        [Header(Edges)]
        _FresnelPower("Fresnel Power", Range(0.5, 8)) = 2.5
        _FresnelStrength("Fresnel Strength", Range(0, 4)) = 1.5
        _IntersectDistance("Intersection Distance", Range(0.001, 1)) = 0.15
        _IntersectStrength("Intersection Strength", Range(0, 6)) = 3

        [Header(Impact)]
        [HDR] _ImpactColor("Impact Color", Color) = (2, 3, 4, 1)
        _ImpactRadius("Impact Radius", Range(0, 3)) = 0.5
        _ImpactIntensity("Impact Intensity", Range(0, 1)) = 0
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
            Name "ForceField"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _HexColor;
                half _BaseAlpha;
                float _HexScale;
                float _HexWidth;
                float _HexPulseSpeed;
                float _HexPulseScale;
                float _FlowSpeed;
                float _NoiseScale;
                float _NoiseStrength;
                float _SweepSpeed;
                float _SweepWidth;
                float _SweepStrength;
                float _FresnelPower;
                float _FresnelStrength;
                float _IntersectDistance;
                float _IntersectStrength;
                half4 _ImpactColor;
                float _ImpactRadius;
                float _ImpactIntensity;
            CBUFFER_END

            // Impact point in world space; set from script via Shader.SetGlobalVector or MaterialPropertyBlock.
            float4 _ImpactPoint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.screenPos = ComputeScreenPos(p.positionCS);
                return OUT;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3 - 2 * f);
                float n = 0;
                [unroll] for (int z = 0; z < 2; z++)
                [unroll] for (int y = 0; y < 2; y++)
                [unroll] for (int x = 0; x < 2; x++)
                {
                    float3 o = float3(x, y, z);
                    float h = hash21(i.xy + o.xy + (i.z + o.z) * 17.0);
                    float3 w = lerp(1 - f, f, o);
                    n += h * w.x * w.y * w.z;
                }
                return n;
            }

            // Returns (distance to hex edge, cell id hash).
            float2 hexGrid(float2 uv)
            {
                const float2 r = float2(1, 1.7320508);
                const float2 h = r * 0.5;
                float2 a = fmod(uv, r) - h;
                float2 b = fmod(uv - h + r, r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float2 id = uv - gv;
                float2 q = abs(gv);
                float d = max(dot(q, normalize(float2(1, 1.7320508))), q.x);
                return float2(0.5 - d, hash21(id));
            }

            // Triplanar-style hex projection so it works on any mesh without UVs.
            float2 hexTriplanar(float3 pos, float3 n)
            {
                float3 w = pow(abs(n), 4);
                w /= (w.x + w.y + w.z + 1e-5);
                float2 hx = hexGrid(pos.zy);
                float2 hy = hexGrid(pos.xz);
                float2 hz = hexGrid(pos.xy);
                return hx * w.x + hy * w.y + hz * w.z;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 n = normalize(IN.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float t = _Time.y;

                // Hex pattern
                float3 pos = IN.positionWS * _HexScale;
                float2 hex = hexTriplanar(pos, n);
                float edge = 1 - smoothstep(0, _HexWidth, hex.x);
                float pulse = 0.5 + 0.5 * sin(t * _HexPulseSpeed + hex.y * 6.2831 + dot(IN.positionWS, 1) * _HexPulseScale);
                float cellFill = pulse * pulse * 0.25;

                // Scrolling energy noise
                float3 np = IN.positionWS * _NoiseScale + float3(0, -t * _FlowSpeed, t * _FlowSpeed * 0.5);
                float energy = noise3(np) * 0.65 + noise3(np * 2.3 + 7.1) * 0.35;
                energy = saturate(energy * _NoiseStrength + (1 - _NoiseStrength) * 0.5);

                // Vertical sweep band in object space
                float sweepPos = frac(t * _SweepSpeed);
                float h = IN.positionOS.y * 0.5 + 0.5;
                float sweep = smoothstep(_SweepWidth, 0, abs(frac(h - sweepPos + 0.5) - 0.5)) * _SweepStrength;

                // Fresnel rim
                float fres = pow(1 - saturate(dot(n, viewDir)), _FresnelPower) * _FresnelStrength;

                // Depth intersection glow
                float2 suv = IN.screenPos.xy / IN.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float surfDepth = IN.screenPos.w;
                float intersect = saturate(1 - (sceneDepth - surfDepth) / _IntersectDistance) * _IntersectStrength;

                // Impact ripple
                float dist = distance(IN.positionWS, _ImpactPoint.xyz);
                float ring = smoothstep(0.15, 0, abs(dist - _ImpactRadius * (1 - _ImpactIntensity)) ) ;
                float impact = (ring + saturate(1 - dist / max(_ImpactRadius, 1e-3))) * _ImpactIntensity;

                float3 col = _Color.rgb * (energy * 0.6 + fres + cellFill);
                col += _HexColor.rgb * edge * (0.4 + energy + sweep);
                col += _HexColor.rgb * sweep * 0.3;
                col += _HexColor.rgb * intersect;
                col += _ImpactColor.rgb * impact;

                float alpha = saturate(_BaseAlpha + energy * 0.1 + fres * 0.5 + edge * 0.6 + sweep * 0.3 + intersect * 0.5 + impact);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
