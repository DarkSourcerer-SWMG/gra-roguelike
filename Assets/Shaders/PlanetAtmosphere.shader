// Additive rim glow for a planet's atmosphere: bright at the edge (fresnel) and on the sunlit side.
Shader "Custom/Planet Atmosphere"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.6, 0.35, 1)
        _Power ("Rim Power", Range(0.5, 8)) = 3
        _Intensity ("Intensity", Range(0, 5)) = 1.6
        _NightGlow ("Night Side Glow", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "Atmosphere"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power;
                half _Intensity;
                half _NightGlow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = pow(1.0 - saturate(dot(n, v)), _Power);
                Light sun = GetMainLight();
                half lit = saturate(dot(n, sun.direction) * 0.8 + 0.35);
                half k = rim * _Intensity * max(lit, _NightGlow);
                return half4(_Color.rgb * k, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
