Shader "Hidden/MentaMasters/MinimapLighting"
{
    Properties
    {
        _Brightness ("Brightness", Float) = 1.25
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "MinimapLighting"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Brightness;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                // Lift dark materials before applying a gentle gamma adjustment so
                // under-lit map surfaces become readable without changing other cameras.
                color.rgb = pow(saturate(color.rgb + 0.025h), 0.8h) * _Brightness;
                return color;
            }
            ENDHLSL
        }
    }
}
