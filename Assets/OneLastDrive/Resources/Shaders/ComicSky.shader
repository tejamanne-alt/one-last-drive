// One Last Drive: the sky. One shader with three modes, set per material by SkyRig:
//   _Mode 0  dome: Ben-Day banded gradient, sun or moon disc with an ink ring, horizon haze,
//            and the Milky Way as a faint halftone band at night.
//   _Mode 1  stars: small camera-facing quads, twinkling, with a 4-point sparkle on bright ones.
//   _Mode 2  constellation lines: chalk ribbons that draw themselves on (_Draw) and fade (_Fade).
// The dome follows the camera (SkyRig.Follow), so object-space position = view direction.

Shader "OneLastDrive/ComicSky"
{
    Properties
    {
        _SkyTop ("Top", Color) = (0.25,0.5,0.8,1)
        _SkyHorizon ("Horizon", Color) = (0.9,0.9,0.8,1)
        _SkyGround ("Below horizon", Color) = (0.6,0.55,0.5,1)
        _HazeColor ("Horizon haze (fog colour)", Color) = (0.9,0.9,0.8,1)
        _SunDir ("Direction toward sun or moon", Vector) = (0,0.5,0.8,0)
        _DiscColor ("Disc colour", Color) = (1,0.95,0.8,1)
        _DiscCos ("Disc cos(radius)", Float) = 0.9985
        _RingCos ("Ink ring cos(radius)", Float) = 0.998
        _HaloCos ("Halo cos(radius)", Float) = 0.99
        _MoonMode ("Moon", Float) = 0
        _Stars ("Stars visibility", Float) = 0
        _StarsBoost ("Stars boost", Float) = 0
        _MilkyNormal ("Milky Way plane normal", Vector) = (0,0,1,0)
        _InkColor ("Ink", Color) = (0.1,0.1,0.15,1)
        _LineColor ("Constellation line", Color) = (0.95,0.96,1,1)
        _Fade ("Fade", Float) = 1
        _Draw ("Draw-on progress", Float) = 1
        _Mode ("Mode (0 dome, 1 stars, 2 lines)", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "IgnoreProjector"="True" }

        Pass
        {
            ZWrite Off
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _SkyTop, _SkyHorizon, _SkyGround, _HazeColor;
            float4 _SunDir, _DiscColor;
            float _DiscCos, _RingCos, _HaloCos, _MoonMode;
            float _Stars, _StarsBoost;
            float4 _MilkyNormal;
            float4 _InkColor, _LineColor;
            float _Fade, _Draw, _Mode;
            float _OLD_HalftoneDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                float4 color : TEXCOORD1;
                float4 uv : TEXCOORD2;      // xy uv, zw uv2 (phase, sparkle)
                float4 screenPos : TEXCOORD3;
            };

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Halftone(float2 pixel, float coverage)
            {
                float cell = max(3.0, _ScreenParams.y * max(_OLD_HalftoneDensity, 0.0035));
                float2 p = float2(pixel.x + pixel.y, pixel.y - pixel.x) * (0.70710678 / cell);
                float2 f = frac(p) - 0.5;
                float d = length(f);
                float r = sqrt(saturate(coverage)) * 0.6;
                float aa = 0.75 / cell;
                return (1.0 - smoothstep(r - aa, r + aa, d)) * saturate(coverage * 24.0);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Pin the sky to the far plane so it draws whatever the camera's far clip distance is.
                #if defined(UNITY_REVERSED_Z)
                    o.pos.z = o.pos.w * 0.000001;
                #else
                    o.pos.z = o.pos.w * 0.999999;
                #endif
                o.dir = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz);
                o.color = v.color;
                o.uv = float4(v.uv, v.uv2);
                o.screenPos = ComputeScreenPos(o.pos);
                return o;
            }

            float3 Dome(float3 d, float2 pixel)
            {
                float y = d.y;
                float3 col;
                if (y >= 0.0)
                {
                    // Gradient in five flat bands with halftone steps between them.
                    float t = pow(saturate(y), 0.55) * 5.0;
                    float level = floor(t);
                    float f = t - level;
                    float stepMask = Halftone(pixel, smoothstep(0.55, 1.0, f));
                    float k = saturate((level + stepMask) / 5.0);
                    col = lerp(_SkyHorizon.rgb, _SkyTop.rgb, k);
                }
                else
                {
                    col = lerp(_SkyHorizon.rgb, _SkyGround.rgb, saturate(-y * 5.0));
                }

                // Haze where the sky meets the land: the same colour as the fog, so terrain fades in.
                col = lerp(col, _HazeColor.rgb, exp(-abs(y) * 11.0) * 0.85);

                // Milky Way: a halftone band of pale dots at night.
                float3 mn = normalize(_MilkyNormal.xyz + float3(0.0, 0.0, 0.00001));
                float milky = exp(-pow(dot(d, mn) / 0.17, 2.0));
                float clump = Hash13(floor(d * 48.0));
                float cover = milky * _Stars * 0.38 * (0.55 + 0.45 * clump) * smoothstep(-0.02, 0.25, y);
                col += Halftone(pixel, cover) * float3(0.32, 0.34, 0.46) * _Stars;

                // Sun or moon: a flat disc with an ink ring and a halftone halo.
                float3 sd = normalize(_SunDir.xyz + float3(0.0, 0.00001, 0.0));
                float c = dot(d, sd);
                float aa = 0.00012;
                float halo = smoothstep(_HaloCos, _RingCos, c);
                col = lerp(col, lerp(col, _DiscColor.rgb, 0.55), Halftone(pixel, halo * 0.6) * (1.0 - _MoonMode * 0.5));
                float ring = smoothstep(_RingCos - aa, _RingCos + aa, c);
                float disc = smoothstep(_DiscCos - aa, _DiscCos + aa, c);
                col = lerp(col, _InkColor.rgb, ring * (1.0 - disc));
                float3 discCol = _DiscColor.rgb;
                if (_MoonMode > 0.5)
                {
                    float crater = Hash13(floor(d * 900.0));
                    discCol = lerp(discCol, discCol * 0.72, Halftone(pixel, smoothstep(0.55, 0.95, crater) * 0.8));
                }
                col = lerp(col, discCol, disc);
                return col;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;

                if (_Mode < 0.5)
                {
                    return float4(Dome(d, pixel), 0.0);
                }
                else if (_Mode < 1.5)
                {
                    // Stars: soft core plus a 4-point sparkle on the bright ones; alpha feeds the glow.
                    float2 uv = i.uv.xy;
                    float r = length(uv);
                    float core = saturate(1.0 - r * 1.6);
                    core *= core;
                    float sparkle = max(saturate(1.0 - abs(uv.x) * 7.0) * saturate(1.0 - abs(uv.y)),
                                        saturate(1.0 - abs(uv.y) * 7.0) * saturate(1.0 - abs(uv.x)));
                    float phase = i.uv.z;
                    float tw = 0.72 + 0.28 * sin(_Time.y * (1.7 + phase * 3.1) + phase * 6.2831);
                    float bright = i.color.a;
                    float horizon = smoothstep(-0.02, 0.18, d.y);
                    float k = (core + sparkle * i.uv.w) * bright * tw * _Stars * (1.0 + _StarsBoost) * _Fade * horizon;
                    return float4(i.color.rgb * k, saturate(k) * 0.6);
                }
                else
                {
                    // Constellation lines in chalk: draw on from the first star, rough-edged.
                    float along = i.uv.x;
                    float across = abs(i.uv.y);
                    float edge = 1.0 - smoothstep(0.45, 1.0, across);
                    float drawn = smoothstep(_Draw + 0.002, _Draw - 0.015, along);
                    float chalk = 0.7 + 0.3 * Hash13(float3(floor(along * 400.0), floor(i.uv.y * 3.0), 7.0));
                    float a = edge * drawn * chalk * _Fade * i.color.a;
                    return float4(_LineColor.rgb * i.color.rgb, a);
                }
            }
            ENDCG
        }
    }
    FallBack Off
}
