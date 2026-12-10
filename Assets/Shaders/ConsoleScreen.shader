// Retro CRT console screen that draws the gameplay HUD (minus the minimap) procedurally.
// Text cannot be rasterised in a shader, so numbers use seven-segment digits and the item
// checklist is shown as rows of checkboxes. Values are driven by ConsoleScreenDriver.
Shader "VRScavengerHunt/Console Screen"
{
    Properties
    {
        [Header(Colors)]
        [HDR] _ScreenColor("Primary Color", Color) = (0.2, 1.6, 0.5, 1)
        [HDR] _WarnColor("Warning Color", Color) = (2.0, 0.35, 0.15, 1)
        [HDR] _AccentColor("Accent Color", Color) = (0.3, 1.2, 2.0, 1)
        _BackgroundColor("Background", Color) = (0.01, 0.03, 0.02, 1)
        _Aspect("Screen Aspect (W/H)", Float) = 1.7778

        [Header(CRT)]
        _Curvature("Curvature", Range(0, 0.3)) = 0.08
        _ScanlineCount("Scanline Count", Range(60, 600)) = 240
        _ScanlineStrength("Scanline Strength", Range(0, 1)) = 0.35
        _Vignette("Vignette", Range(0, 2)) = 0.8
        _FlickerStrength("Flicker", Range(0, 0.2)) = 0.04
        _NoiseStrength("Noise", Range(0, 0.2)) = 0.03
        _Brightness("Brightness", Range(0, 3)) = 1
        _GhostStrength("Unlit Segment Ghosting", Range(0, 0.3)) = 0.07

        [Header(Session Data)]
        _Score("Score", Float) = 0
        _Seconds("Remaining Seconds", Float) = 0
        [Toggle] _HasTimer("Has Timer", Float) = 1
        _Collected("Collected", Float) = 0
        _Total("Total", Float) = 0
        _Health01("Health 0-1", Range(0, 1)) = 1
        _Stamina01("Stamina 0-1", Range(0, 1)) = 1
        _Difficulty("Difficulty (0=Practice..3=Hard)", Range(0, 3)) = 0
        _ItemCount("Checklist Item Count", Range(0, 12)) = 0
        _FoundMask("Checklist Found Bitmask", Float) = 0
        _MessageFlash("Collection Flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ConsoleScreen"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ScreenColor;
                half4 _WarnColor;
                half4 _AccentColor;
                half4 _BackgroundColor;
                float _Aspect;
                float _Curvature;
                float _ScanlineCount;
                float _ScanlineStrength;
                float _Vignette;
                float _FlickerStrength;
                float _NoiseStrength;
                float _Brightness;
                float _GhostStrength;
                float _Score;
                float _Seconds;
                float _HasTimer;
                float _Collected;
                float _Total;
                float _Health01;
                float _Stamina01;
                float _Difficulty;
                float _ItemCount;
                float _FoundMask;
                float _MessageFlash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                ZERO_INITIALIZE(Varyings, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Anti-aliased filled rectangle.
            float Rect(float2 p, float2 lo, float2 hi)
            {
                float aa = 0.0025;
                float2 m = smoothstep(lo - aa, lo + aa, p) * (1.0 - smoothstep(hi - aa, hi + aa, p));
                return m.x * m.y;
            }

            float Outline(float2 p, float2 lo, float2 hi, float t)
            {
                return saturate(Rect(p, lo, hi) - Rect(p, lo + t, hi - t));
            }

            // Segment bits: a=top, b=top-right, c=bottom-right, d=bottom, e=bottom-left, f=top-left, g=middle.
            int DigitMask(int d)
            {
                int masks[10] = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
                return masks[clamp(d, 0, 9)];
            }

            // q is in cell space (0..1 on both axes).
            float Segments(float2 q, int mask)
            {
                const float t = 0.09;
                const float m = 0.1;
                float s = 0;
                s += ((mask >> 0) & 1) * Rect(q, float2(m + t, 1 - m - t), float2(1 - m - t, 1 - m));
                s += ((mask >> 1) & 1) * Rect(q, float2(1 - m - t, 0.5 + t * 0.5), float2(1 - m, 1 - m - t));
                s += ((mask >> 2) & 1) * Rect(q, float2(1 - m - t, m + t), float2(1 - m, 0.5 - t * 0.5));
                s += ((mask >> 3) & 1) * Rect(q, float2(m + t, m), float2(1 - m - t, m + t));
                s += ((mask >> 4) & 1) * Rect(q, float2(m, m + t), float2(m + t, 0.5 - t * 0.5));
                s += ((mask >> 5) & 1) * Rect(q, float2(m, 0.5 + t * 0.5), float2(m + t, 1 - m - t));
                s += ((mask >> 6) & 1) * Rect(q, float2(m + t, 0.5 - t * 0.5), float2(1 - m - t, 0.5 + t * 0.5));
                return saturate(s);
            }

            // Draws one digit cell; returns (lit, ghost).
            float2 DrawDigit(float2 p, float2 origin, float2 size, int mask)
            {
                float2 q = (p - origin) / size;
                if (q.x < 0 || q.x > 1 || q.y < 0 || q.y > 1)
                {
                    return 0;
                }
                return float2(Segments(q, mask), Segments(q, 0x7F));
            }

            // Draws an n-digit number, leading zeros shown unlit.
            float2 DrawNumber(float2 p, float2 origin, float2 size, int digits, float value)
            {
                float2 result = 0;
                int v = (int)max(0, round(value));
                [unroll(8)]
                for (int i = 0; i < digits; i++)
                {
                    int place = digits - 1 - i;
                    int div = (int)round(pow(10.0, place));
                    int d = (v / div) % 10;
                    bool visible = v >= div || place == 0;
                    float2 cell = DrawDigit(p, origin + float2(i * size.x * 1.15, 0), size, visible ? DigitMask(d) : 0);
                    result = max(result, cell);
                }
                return result;
            }

            float Colon(float2 p, float2 origin, float2 size, float on)
            {
                float2 q = (p - origin) / size;
                float aspect = size.y / size.x;
                float2 k = float2(1, aspect);
                float r = 0.07;
                float a = 1 - smoothstep(r, r + 0.02, length((q - float2(0.5, 0.32)) * k));
                a = max(a, 1 - smoothstep(r, r + 0.02, length((q - float2(0.5, 0.68)) * k)));
                return a * on;
            }

            float Bar(float2 p, float2 lo, float2 hi, float fill)
            {
                float outline = Outline(p, lo, hi, 0.004);
                float pad = 0.008;
                float2 flo = lo + pad;
                float2 fhi = float2(lerp(flo.x, hi.x - pad, saturate(fill)), hi.y - pad);
                return saturate(outline + Rect(p, flo, fhi));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;

                // Barrel distortion.
                float2 c = uv * 2 - 1;
                c *= 1 + _Curvature * dot(c.yx, c.yx);
                float2 suv = c * 0.5 + 0.5;
                if (suv.x < 0 || suv.x > 1 || suv.y < 0 || suv.y > 1)
                {
                    return half4(0, 0, 0, 1);
                }

                float A = _Aspect;
                float2 p = float2(suv.x * A, suv.y); // height-normalised layout space

                half3 primary = _ScreenColor.rgb;
                half3 warn = _WarnColor.rgb;
                half3 accent = _AccentColor.rgb;

                half3 col = 0;
                float ghost = _GhostStrength;

                // Frame.
                col += primary * Outline(p, float2(0.015, 0.02), float2(A - 0.015, 0.98), 0.004) * 0.6;

                float leftX = 0.07;
                float rightX = A * 0.55;
                float rightEnd = A - 0.07;

                // Score.
                float2 digitSize = float2(0.075, 0.18);
                float2 score = DrawNumber(p, float2(leftX, 0.74), digitSize, 7, _Score);
                col += primary * (score.x + score.y * ghost);
                col += primary * Rect(p, float2(leftX, 0.935), float2(leftX + 0.12, 0.945)) * 0.8; // score tag

                // Timer.
                float tx = rightEnd - 4 * digitSize.x * 1.15 - 0.05;
                float blink = step(0.5, frac(_Seconds));
                if (_HasTimer > 0.5)
                {
                    float total = max(0, ceil(_Seconds));
                    float mins = floor(total / 60);
                    float secs = fmod(total, 60);
                    float2 t = DrawNumber(p, float2(tx, 0.74), digitSize, 2, mins);
                    t = max(t, DrawNumber(p, float2(tx + 2 * digitSize.x * 1.15 + 0.07, 0.74), digitSize, 2, secs));
                    float colon = Colon(p, float2(tx + 2 * digitSize.x * 1.15 - 0.005, 0.74), float2(0.075, 0.18), max(blink, 0.35));
                    half3 tcol = total <= 30 ? warn : primary;
                    col += tcol * (t.x + colon + t.y * ghost);
                }
                else
                {
                    // Untimed (practice): dashes.
                    float2 d = 0;
                    [unroll(4)]
                    for (int i = 0; i < 4; i++)
                    {
                        float xo = tx + i * digitSize.x * 1.15 + (i >= 2 ? 0.07 : 0);
                        d = max(d, DrawDigit(p, float2(xo, 0.74), digitSize, 0x40));
                    }
                    col += primary * (d.x + d.y * ghost);
                }
                col += primary * Rect(p, float2(tx, 0.935), float2(tx + 0.12, 0.945)) * 0.8; // time tag

                // Objects collected / total.
                float2 objSize = float2(0.055, 0.14);
                float2 o = DrawNumber(p, float2(leftX, 0.5), objSize, 2, _Collected);
                float2 ot = DrawNumber(p, float2(leftX + 2 * objSize.x * 1.15 + 0.07, 0.5), objSize, 2, _Total);
                float slash = saturate(Rect(p, float2(leftX + 2 * objSize.x * 1.15 + 0.005, 0.52), float2(leftX + 2 * objSize.x * 1.15 + 0.06, 0.53)));
                col += accent * (o.x + ot.x + slash + (o.y + ot.y) * ghost);
                float progress = _Total > 0 ? _Collected / _Total : 0;
                col += accent * Bar(p, float2(leftX, 0.4), float2(leftX + 0.5, 0.45), progress);

                // Health and stamina.
                half3 healthCol = lerp(warn, primary, smoothstep(0.2, 0.5, _Health01));
                col += healthCol * Bar(p, float2(leftX, 0.24), float2(leftX + 0.5, 0.31), _Health01);
                col += healthCol * Rect(p, float2(leftX - 0.03, 0.24), float2(leftX - 0.015, 0.31));
                col += accent * Bar(p, float2(leftX, 0.1), float2(leftX + 0.5, 0.17), _Stamina01);
                col += accent * Rect(p, float2(leftX - 0.03, 0.1), float2(leftX - 0.015, 0.17));

                // Difficulty pips (Practice..Hard).
                [unroll(4)]
                for (int d = 0; d < 4; d++)
                {
                    float x0 = rightX + d * 0.11;
                    float lit = d <= round(_Difficulty) ? 1 : ghost * 2;
                    half3 dcol = d == 3 ? warn : (d == 2 ? accent : primary);
                    col += dcol * lit * Rect(p, float2(x0, 0.63), float2(x0 + 0.09, 0.69));
                }

                // Checklist: two columns of up to six rows.
                float colW = (rightEnd - rightX) * 0.5;
                int count = (int)round(_ItemCount);
                [unroll(12)]
                for (int i = 0; i < 12; i++)
                {
                    if (i >= count)
                    {
                        break;
                    }
                    int column = i / 6;
                    int row = i % 6;
                    float x0 = rightX + column * colW;
                    float y1 = 0.56 - row * 0.085;
                    bool found = fmod(floor(_FoundMask / exp2(i)), 2) > 0.5;
                    float2 lo = float2(x0, y1 - 0.06);
                    float2 hi = float2(x0 + 0.06, y1);
                    col += primary * Outline(p, lo, hi, 0.006);
                    if (found)
                    {
                        col += primary * Rect(p, lo + 0.015, hi - 0.015);
                    }
                    // Placeholder name line: dimmer once found.
                    col += primary * Rect(p, float2(x0 + 0.09, y1 - 0.035), float2(x0 + colW - 0.05, y1 - 0.025)) * (found ? 0.25 : 0.7);
                }

                // Collection message banner.
                float banner = Rect(p, float2(rightX, 0.02), float2(rightEnd, 0.075)) * _MessageFlash;
                col += accent * banner * (0.5 + 0.5 * blink);

                // CRT effects.
                float scan = 0.5 + 0.5 * sin(suv.y * _ScanlineCount * 6.28318);
                col *= 1 - _ScanlineStrength * scan;
                float flicker = 1 + _FlickerStrength * sin(_Time.y * 60.0);
                col *= flicker;
                float noise = Hash21(suv * 512 + floor(_Time.y * 24)) - 0.5;
                col += noise * _NoiseStrength;
                float2 vc = suv * 2 - 1;
                col *= saturate(1 - _Vignette * dot(vc, vc) * 0.35);

                half3 bg = _BackgroundColor.rgb * (1 - 0.3 * scan);
                col = max(col, 0) + bg;
                return half4(col * _Brightness, 1);
            }
            ENDHLSL
        }
    }
}
