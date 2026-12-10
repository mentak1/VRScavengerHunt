Shader "Hidden/PerCameraDirectionalLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "SRPDefaultUnlit"="True" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _BaseColor;
            float4 _PerCameraLightColor;
            float3 _PerCameraLightDir;
            float _PerCameraLightIntensity;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 L = normalize(_PerCameraLightDir);
                float NdotL = saturate(dot(n, -L));
                float3 lit = _PerCameraLightColor.rgb * (_PerCameraLightIntensity * NdotL);
                float3 baseCol = _BaseColor.rgb;
                float3 ambient = baseCol * 0.12;
                return half4(baseCol * lit + ambient, 1.0);
            }

            ENDHLSL
        }
    }
}
