// One slice of the industrial smog that fills the void below the towers. Stack several horizontal
// quads with this material: opacity and colour come from the slice's world height (thin and warm at
// _TopY, opaque and dark at _BottomY), so every slice shares one material. Two scrolling noise
// samples make it drift, and the slice fades out near geometry behind it (scene depth texture) so
// it blends into tower walls instead of cutting a hard line across them.
Shader "Custom/Smog Layer"
{
    Properties
    {
        _NoiseTex ("Noise", 2D) = "white" {}
        _TopColor ("Top Color", Color) = (0.42, 0.29, 0.19, 1)
        _BottomColor ("Bottom Color", Color) = (0.13, 0.09, 0.07, 1)
        _TopY ("Top Height", Float) = -5
        _BottomY ("Bottom Height", Float) = -80
        _TopOpacity ("Top Opacity", Range(0, 1)) = 0.12
        _NoiseScale ("Noise Scale", Float) = 0.012
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.85
        _ScrollSpeed ("Scroll Speed (xy, zw)", Vector) = (0.004, 0.0015, -0.0025, 0.003)
        _Softness ("Edge Softness (m)", Float) = 6
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _TopColor;
                half4 _BottomColor;
                float _TopY;
                float _BottomY;
                half _TopOpacity;
                float _NoiseScale;
                half _NoiseStrength;
                float4 _ScrollSpeed;
                float _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float viewDepth : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.viewDepth = -TransformWorldToView(o.positionWS).z;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 0 at the top of the smog, 1 at the bottom
                float t = saturate((_TopY - input.positionWS.y) / (_TopY - _BottomY));

                // Offset by height so stacked slices don't show the same pattern
                float2 uv = input.positionWS.xz * _NoiseScale + input.positionWS.y * 0.137;
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv + _Time.y * _ScrollSpeed.xy).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv * 2.3 + _Time.y * _ScrollSpeed.zw).r;
                half density = smoothstep(0.25, 0.75, n1 * 0.65 + n2 * 0.35);

                half alpha = lerp(_TopOpacity, 1.0, t * t);
                alpha *= lerp(1.0 - _NoiseStrength * (1.0 - t), 1.0, density);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                alpha *= saturate((sceneDepth - input.viewDepth) / _Softness);

                half3 color = lerp(_TopColor.rgb, _BottomColor.rgb, t) * lerp(0.7, 1.25, density);
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
