// One Last Drive: unlit vertex-colour shader for decals, particles and glows.
// One shader, configured per material by ComicMaterials:
//   Unlit(c)      opaque, polygon offset for ground decals (oil slicks, paint)
//   FX            alpha blend, radial falloff, halftone-dithered soft edge (smoke, dust, sparks)
//   FXAdditive    additive glow, radial falloff (boost flame, sparks); writes alpha so the post glow picks it up
//   FXAdditiveFlat additive glow without the radial falloff, alpha from vertex colour (headlight cones)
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
        _Dither ("Halftone dithered edge", Float) = 0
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
            float _Dither;
            float _Additive;
            float _GlowMask;

            float4 _OLD_FogColor;
            float4 _OLD_FogParams;
            float _OLD_HalftoneDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : TEXCOORD0;
                float3 uvFog : TEXCOORD1;   // xy uv, z fog amount
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float OLD_Halftone(float2 pixel, float coverage)
            {
                float cell = max(3.0, _ScreenParams.y * _OLD_HalftoneDensity);
                float2 p = float2(pixel.x + pixel.y, pixel.y - pixel.x) * (0.70710678 / cell);
                float2 f = frac(p) - 0.5;
                float d = length(f);
                float r = sqrt(saturate(coverage)) * 0.72;
                float aa = 0.75 / cell;
                return (1.0 - smoothstep(r - aa, r + aa, d)) * saturate(coverage * 24.0);
            }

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
                o.uvFog = float3(TRANSFORM_TEX(v.uv, _MainTex), f * f * (3.0 - 2.0 * f) * _OLD_FogParams.z);
                o.screenPos = ComputeScreenPos(o.pos);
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
                if (_Dither > 0.5)
                {
                    float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;
                    float m = OLD_Halftone(pixel, c.a);
                    c.a = max(m, step(0.97, c.a)) * step(0.02, c.a);
                }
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
