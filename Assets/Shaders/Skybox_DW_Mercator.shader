// Panoramic skybox for flat-painted 2:1 panoramas.
// Skybox/Panoramic maps image rows linearly to elevation (equirectangular), which squashes
// anything painted high in the sky. This samples with a Mercator mapping instead, which is
// conformal: painted circles stay circular at any elevation. The image covers about +/-66.5
// degrees; above that it fades to _ZenithColor.
Shader "Skybox/DW Panoramic (Mercator)"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Panorama", 2D) = "grey" {}
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        _ZenithColor ("Zenith Color", Color) = (.07, .06, .05, 1)
        _ZenithFade ("Zenith Fade (degrees)", Range(0, 30)) = 8
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            half4 _ZenithColor;
            float _ZenithFade;

            // Image covers Mercator y in [-pi/2, pi/2] -> elevation atan(sinh(pi/2)) ~= 66.5 degrees.
            static const float MaxElevation = 1.16080;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(RotateAroundYInDegrees(v.vertex.xyz, _Rotation));
                o.dir = v.vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);

                // Same longitude convention as Skybox/Panoramic, so layouts line up.
                float u = 0.5 - atan2(d.z, d.x) / (2.0 * UNITY_PI);

                // Mercator: y = atanh(sin(elevation)).
                float s = clamp(d.y, -0.99999, 0.99999);
                float mercator = 0.5 * log((1.0 + s) / (1.0 - s));
                float v = saturate(0.5 + mercator / UNITY_PI);

                half4 tex = tex2Dlod(_MainTex, float4(u, v, 0, 0));
                half3 c = DecodeHDR(tex, _MainTex_HDR);

                float elevation = asin(s);
                float fade = smoothstep(MaxElevation - radians(_ZenithFade), MaxElevation, elevation);
                c = lerp(c, _ZenithColor.rgb, fade);

                c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;
                return half4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
