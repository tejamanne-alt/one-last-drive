// One Last Drive: river water (Game/WaterView.cs; Core/Land.cs RiverDef), for page 2's Vermilion and page 3's
// Mississippi (docs/NINE_LEVELS.md). Opaque and light enough for the phone:
//   - the sky mirrored toward the horizon (a Fresnel blend to the sky's top and horizon colours, the same globals the
//     sky and ground use), a darker, browner body looking down into it;
//   - slow ripples running downstream (two layers of value noise along the river, uv.y in metres) that break the
//     mirror into bands, and the sun's glints on them;
//   - a paler, muddier band where it meets the banks (uv.x 0 and 1 are its edges).
// The open sea (_Sea 1, RiverDef.Sea: page 9's Pacific) has its waves the same size every way, in metres across the
// world, and no banks: a river's ripples, laid by its width and length, ran 3 m one way and 860 m the other across a
// 6 km sea and streaked it (Unity check, 2 Dec 2026).
// The film pass (ComicPostFX) inks its edges and dots its shadows with the rest of the frame. Fog as ComicToon's.
// Writes 0 alpha: no glow.
Shader "OneLastDrive/ComicWater"
{
    Properties
    {
        _Deep ("Body colour", Color) = (0.12, 0.17, 0.13, 1)
        _Shallow ("By the banks", Color) = (0.36, 0.35, 0.26, 1)
        _Flow ("Flow, m/s", Float) = 0.6
        _Sea ("Open sea", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Deep, _Shallow;
            float _Flow;
            float _Sea;
            float4 _OLD_FogColor, _OLD_FogParams;
            float4 _OLD_SkyTopC, _OLD_SkyHorizonC, _OLD_SunTowardC, _OLD_SunColC;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float3 uvFog : TEXCOORD1;   // xy uv (across 0..1, along in metres), z fog
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float dist = distance(o.wp, _WorldSpaceCameraPos.xyz);
                float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
                float f = saturate((dist - _OLD_FogParams.x) / range);
                o.uvFog = float3(v.uv, f * f * (3.0 - 2.0 * f) * _OLD_FogParams.z);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.wp);
                float t = _Time.y;
                // Ripples running downstream, stretched along the flow.
                float2 p = float2(i.uvFog.x * 7.0, i.uvFog.y * 0.3 - t * _Flow * 0.3);
                p = lerp(p, i.wp.xz * 0.2 + float2(t * 0.06, t * 0.04), _Sea);
                float n1 = Noise(p * 2.0), n2 = Noise(p * 5.3 + 17.0 + float2(t * 0.15, 0.0));
                float3 N = normalize(float3((n1 - 0.5) * 0.28 + (n2 - 0.5) * 0.12, 1.0, (n2 - 0.5) * 0.3));
                float facing = saturate(dot(N, V));
                // The mirror held to six parts in ten even at a grazing look, and the sky darkened in it, as a river's
                // brown-green water darkens what it mirrors: at the full sky the Vermilion read from the crane as a pale
                // grey wash, a gravel bed, not water (Unity check, 30 Nov 2026).
                float fres = 0.05 + 0.55 * pow(1.0 - facing, 5.0);
                float3 R = reflect(-V, N);
                float3 sky = lerp(_OLD_SkyHorizonC.rgb, _OLD_SkyTopC.rgb, saturate(R.y * 1.6)) * 0.8;
                float bank = smoothstep(0.3, 0.5, abs(i.uvFog.x - 0.5)) * (1.0 - _Sea);
                float3 body = lerp(_Deep.rgb, _Shallow.rgb, bank);
                float3 col = lerp(body, sky, fres * (1.0 - bank * 0.6));
                // The sun's glints on the ripples.
                float3 L = normalize(_OLD_SunTowardC.xyz + float3(0.0, 0.0001, 0.0));
                float glint = pow(saturate(dot(R, L)), 160.0) * _OLD_SunTowardC.w;
                col += _OLD_SunColC.rgb * glint * 2.2;
                col = lerp(col, _OLD_FogColor.rgb, i.uvFog.z);
                return float4(col, 0.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
