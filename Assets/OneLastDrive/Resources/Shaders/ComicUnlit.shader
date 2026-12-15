// One Last Drive: unlit vertex-colour shader for decals, particles and glows.
// One shader, configured per material by ComicMaterials:
//   Unlit(c)      opaque, polygon offset for ground decals (the oil slick has its own, ComicOil)
//   FX            alpha blend, a soft smoke texture (smoke, dust); FXChip the same with a radial falloff (debris)
//   FXRain        FXChip faded out nearer than 2 m (the rain's streaks)
//   FXAdditive    additive, a soft flame texture (fire, the boost flame, fireballs); writes alpha so the post glow
//                 picks it up; FXGlow the same with a radial falloff (pickup rings)
// The particles fade out close to the camera (_NearFade): a car's smoke trailing back past the chase camera filled
// the whole screen, and debris flying at it stood as quads as big as the screen (owner's playtest, 29 Nov 2026).
//   FXShaft       additive, alpha from vertex colour, soft where its wall is seen edge-on (_Soft), gone near the lens:
//                 a light's shaft in the air (page 7's searchlights)
//   Shade         alpha blend, black, alpha from vertex colour, polygon offset: shadows laid on the road
// Fog uses the same _OLD_FogParams globals as ComicToon.

Shader "OneLastDrive/ComicUnlit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ColorMask ("Color Mask (14 = RGB, 15 = RGBA)", Float) = 15
        _OffsetFactor ("Offset Factor", Float) = 0
        _OffsetUnits ("Offset Units", Float) = 0
        _Radial ("Radial falloff from UV", Float) = 0
        _NearFade ("Fade out nearer than (m)", Float) = 0
        _Soft ("As strong as it faces the eye (light shafts)", Float) = 0
        _Additive ("Additive (premultiply, fog to black)", Float) = 0
        _GlowMask ("Glow mask written to alpha", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            ColorMask [_ColorMask]
            Offset [_OffsetFactor], [_OffsetUnits]

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Radial;
            float _NearFade;
            float _Soft;
            float _Additive;
            float _GlowMask;

            float4 _OLD_FogColor;
            float4 _OLD_FogParams;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : TEXCOORD0;
                float4 uvFog : TEXCOORD1;   // xy uv, z fog amount, w near fade
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float dist = distance(wp, _WorldSpaceCameraPos.xyz);
                float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
                float f = saturate((dist - _OLD_FogParams.x) / range);
                // Nothing at the camera, all of it from 3.5 times _NearFade on (0: no fade).
                float nearFade = _NearFade > 0.0 ? saturate((dist - _NearFade) / (_NearFade * 2.5)) : 1.0;
                // A shaft of light is a glowing volume drawn as its wall: seen edge-on that wall is the volume's thin
                // rim, seen face-on it is looking through the thick of it.
                if (_Soft > 0.5)
                {
                    float k = abs(dot(normalize(UnityObjectToWorldNormal(v.normal)), (_WorldSpaceCameraPos.xyz - wp) / max(dist, 1e-4)));
                    o.color.a *= k * k;
                }
                o.uvFog = float4(TRANSFORM_TEX(v.uv, _MainTex), f * f * (3.0 - 2.0 * f) * _OLD_FogParams.z, nearFade);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uvFog.xy) * i.color * _Color;
                if (_Radial > 0.5)
                {
                    float r = length(i.uvFog.xy * 2.0 - 1.0);
                    float k = saturate(1.0 - r);
                    c.a *= k * (2.0 - k);
                }
                c.a *= i.uvFog.w;
                float fog = i.uvFog.z;
                if (_Additive > 0.5)
                {
                    c.rgb *= c.a * (1.0 - fog);
                    float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                    c.a = saturate(lum) * _GlowMask;
                }
                else
                {
                    c.rgb = lerp(c.rgb, _OLD_FogColor.rgb, fog);
                }
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
