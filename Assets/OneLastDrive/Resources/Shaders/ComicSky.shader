// One Last Drive: the sky. One shader with three modes, set per material by SkyRig:
//   _Mode 0  dome: a smooth gradient from the horizon's haze to the zenith, the sun's glow scattered round it, clouds
//            lit from its side, the sun burning past white (HDR: the post pass blooms and tone-maps it) or the moon,
//            and the Milky Way's glow at night. It was banded in five flat steps with halftone dots between them and
//            an ink ring round the sun, which read as a printed cartoon (owner, 29 Nov 2026: "cinema realistic with a
//            comic tone").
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
        _MoonMode ("Moon", Float) = 0
        _Stars ("Stars visibility", Float) = 0
        _StarsBoost ("Stars boost", Float) = 0
        _MilkyNormal ("Milky Way plane normal", Vector) = (0,0,1,0)
        _MilkyCore ("Milky Way core direction", Vector) = (0,0,1,0)
        _LineColor ("Constellation line", Color) = (0.95,0.96,1,1)
        _Fade ("Fade", Float) = 1
        _Draw ("Draw-on progress", Float) = 1
        _Mode ("Mode (0 dome, 1 stars, 2 lines)", Float) = 0
        _Clouds ("Clouds (kind, cover, darkness, height km)", Vector) = (0,0.5,0.3,3)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        // (SkyRig sets the queue: after the solid scenery, so the sky is worked out only where it shows.)
        Tags { "Queue"="AlphaTest+51" "RenderType"="Background" "PreviewType"="Skybox" "IgnoreProjector"="True" }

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
            #include "ComicSkyPaint.cginc"

            float _StarsBoost;
            float4 _LineColor;
            float _Fade, _Draw, _Mode;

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
            };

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
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);

                if (_Mode < 0.5)
                {
                    return float4(OLD_SkyDome(d, _Time.y), 0.0);
                }
                else if (_Mode < 1.5)
                {
                    // Stars: soft core plus a 4-point sparkle on the bright ones; alpha feeds the glow. The core is two
                    // pixels across at half its peak at the least, whatever the quad's size on screen (px: the quad's
                    // uv a pixel), a little dimmer the more it is widened: a faint star's quad is under six pixels
                    // across, and its core drew one pixel (Unity check of page 6 at 1,500 m, 15 Dec 2026: no
                    // one-pixel specks). On a quad big enough it is the core it was, half its peak 0.18 out.
                    float2 uv = i.uv.xy;
                    float r = length(uv);
                    float px = max(fwidth(uv.x), fwidth(uv.y));
                    float sig = max(0.22, 1.2 * px);
                    float core = exp(-r * r / (sig * sig)) * (0.22 / sig);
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
                    float chalk = 0.7 + 0.3 * OLD_SkyHash(float3(floor(along * 400.0), floor(i.uv.y * 3.0), 7.0));
                    float a = edge * drawn * chalk * _Fade * i.color.a;
                    return float4(_LineColor.rgb * i.color.rgb, a);
                }
            }
            ENDCG
        }
    }
    FallBack Off
}
