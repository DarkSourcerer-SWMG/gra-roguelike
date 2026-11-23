// Full-screen PS1 look, run by a Full Screen Pass Renderer Feature after post-processing.
// Renders the frame as if it were _VerticalResolution pixels tall (point-sampled, so edges shimmer
// like real low-res hardware), then cuts the colour down to _ColorLevels steps per channel with a
// 4x4 ordered (Bayer) dither, which gives the characteristic crosshatched gradients and fog.
// Quantising happens in gamma space, like the console's 15-bit framebuffer.
Shader "Custom/PSX Screen"
{
    Properties
    {
        _VerticalResolution ("Vertical Resolution", Float) = 240
        _ColorLevels ("Color Levels Per Channel", Float) = 32
        _DitherStrength ("Dither Strength", Range(0, 1)) = 1
        _DitherScale ("Dither Pixel Size", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "PSX"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _VerticalResolution;
            float _ColorLevels;
            float _DitherStrength;
            float _DitherScale;

            static const float Bayer4x4[16] =
            {
                 0,  8,  2, 10,
                12,  4, 14,  6,
                 3, 11,  1,  9,
                15,  7, 13,  5
            };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // low-res grid that keeps the screen's aspect ratio
                float2 res = float2(_VerticalResolution * _ScreenParams.x / _ScreenParams.y, _VerticalResolution);
                float2 cell = floor(input.texcoord * res);
                float2 uv = (cell + 0.5) / res;
                half3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;

                // ordered dither + colour quantisation in gamma space
                int2 p = int2(fmod(floor(cell / max(_DitherScale, 1.0)), 4.0));
                float threshold = Bayer4x4[p.y * 4 + p.x] / 16.0 - 0.5;
                float levels = max(_ColorLevels - 1.0, 1.0);
                half3 gamma = LinearToSRGB(saturate(color));
                gamma = floor(gamma * levels + 0.5 + threshold * _DitherStrength) / levels;

                return half4(SRGBToLinear(saturate(gamma)), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
