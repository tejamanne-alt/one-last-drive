// One Last Drive: full-screen print pass (Built-in RP, OnRenderImage).
//   Pass 0  composite: colour plates out of register, ink lines from depth+normals (OLD_EDGES),
//           glow from emissive alpha mask (OLD_GLOW), vibrant illustration colour, a fine stipple
//           and pen hatching through the shade (like a printed comic illustration), state grade,
//           paper tint and grain, speed lines, hurt vignette, impact flash, desaturate. Ink lines
//           fade out with distance so far fields don't fill with ink. Print details scale with
//           _OLD_PrintScale (about 2 on phones) so they keep a readable physical size.
//   Pass 1  glow prefilter: quarter-res downsample of colour x alpha (the emissive mask).
//   Pass 2  glow blur: 5-tap box at _BlurOffset texels.

Shader "Hidden/OneLastDrive/ComicPostFX"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _CameraDepthNormalsTexture;
    sampler2D _GlowTex;

    float4 _InkColor;
    float4 _PaperColor;
    float4 _GradeTint;
    float4 _BlurOffset;
    float _GradeSat;
    float _Flash;
    float _Speed;
    float _Hurt;
    float _Desat;
    float _Halftone;
    float _InkAmt;
    float _Misreg;
    float _Grain;
    float _GlowAmt;
    float _TimeX;
    float _EdgeNormal;
    float _EdgeDepth;
    float _CamFar;          // the camera's far plane in metres (set by ComicPostFX; Blit resets _ProjectionParams)
    float _OLD_HalftoneDensity;
    float _OLD_PrintScale;

    float Hash12(float2 p)
    {
        float3 p3 = frac(float3(p.xyx) * 0.1031);
        p3 += dot(p3, p3.yzx + 33.33);
        return frac((p3.x + p3.y) * p3.z);
    }

    float Hash11(float p)
    {
        p = frac(p * 0.1031);
        p *= p + 33.33;
        p *= p + p;
        return frac(p);
    }

    float ValueNoise(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        float2 u = f * f * (3.0 - 2.0 * f);
        float a = Hash12(i);
        float b = Hash12(i + float2(1, 0));
        float c = Hash12(i + float2(0, 1));
        float d = Hash12(i + float2(1, 1));
        return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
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

    float Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

    #if defined(OLD_EDGES)
    void DecodeAt(float2 uv, out float depth, out float3 normal)
    {
        DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, normal);
    }

    // Roberts cross on depth and view normals. Returns ink coverage 0..1.
    float InkEdge(float2 uv)
    {
        float2 o = abs(_MainTex_TexelSize.xy) * max(1.0, _ScreenParams.y / 1080.0) * max(1.0, _OLD_PrintScale * 0.8);
        float dc, d0, d1, d2, d3;
        float3 nc, n0, n1, n2, n3;
        DecodeAt(uv, dc, nc);
        DecodeAt(uv + float2(-o.x, o.y), d0, n0);
        DecodeAt(uv + float2(o.x, -o.y), d1, n1);
        DecodeAt(uv + float2(o.x, o.y), d2, n2);
        DecodeAt(uv + float2(-o.x, -o.y), d3, n3);
        float dn = length(n0 - n1) + length(n2 - n3);
        dc = max(dc, 1e-5); d0 = max(d0, 1e-5); d1 = max(d1, 1e-5); d2 = max(d2, 1e-5); d3 = max(d3, 1e-5);
        // Depth: the second difference of inverse depth along each diagonal. It is zero on any
        // flat surface however steeply it is seen (a road or a field running to the horizon never
        // inks), and large across a silhouette, whichever side of it the centre falls on.
        float dd = max(abs(dc / d0 + dc / d1 - 2.0), abs(dc / d2 + dc / d3 - 2.0));
        float e = max(smoothstep(_EdgeNormal, _EdgeNormal * 1.6, dn), smoothstep(_EdgeDepth, _EdgeDepth * 1.8, dd));
        // Fade the ink out with distance, in metres from the nearest sample (so a near object
        // keeps its silhouette against the far background); far fields stay light and hazy.
        float metres = min(dc, min(min(d0, d1), min(d2, d3))) * _CamFar;
        return e * (1.0 - smoothstep(35.0, 140.0, metres));
    }
    #endif

    float4 fragComposite(v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        float2 pixel = uv * _ScreenParams.xy;
        float print = max(_OLD_PrintScale, 1.0);
        float k = max(1.0, _ScreenParams.y / 1080.0) * print;

        float3 col;
        #if defined(OLD_MISREG)
            // The colour plates printed slightly out of register.
            float2 mo = float2(0.8, 0.5) * _Misreg * abs(_MainTex_TexelSize.xy) * k;
            float4 center = tex2D(_MainTex, uv);
            col.r = tex2D(_MainTex, uv + mo).r;
            col.g = center.g;
            col.b = tex2D(_MainTex, uv - mo).b;
        #else
            col = tex2D(_MainTex, uv).rgb;
        #endif

        #if defined(OLD_GLOW)
            col += tex2D(_GlowTex, uv).rgb * _GlowAmt;
        #endif

        // Vibrant illustration colour: saturation lifted most where it is low (vibrance), and a
        // gentle S-curve on the mid-tones that leaves the shadows open.
        float lum = Luma(col);
        float chroma = max(max(col.r, col.g), col.b) - min(min(col.r, col.g), col.b);
        col = lerp(float3(lum, lum, lum), col, 1.0 + _Halftone * (0.15 + 0.4 * (1.0 - saturate(chroma * 2.0))));
        col = saturate(col);
        col = lerp(col, col * col * (3.0 - 2.0 * col), 0.22 * _Halftone);
        // Printed-illustration texture: a fine stipple through the mid-tones and shade, and pen
        // hatching in the deeper shade, both on a grid that matches the objects' own dots.
        lum = Luma(col);
        float shade = saturate((0.62 - lum) / 0.5);
        col *= 1.0 - Halftone(pixel, shade * 0.45) * 0.2 * _Halftone;
        float hatchSpacing = max(3.0, _ScreenParams.y * max(_OLD_HalftoneDensity, 0.002) * 0.8);
        float hv = frac((pixel.x - pixel.y) / hatchSpacing);
        float stroke = 1.0 - smoothstep(0.5, 1.3, abs(hv - 0.5) * hatchSpacing);
        float deep = saturate((0.34 - lum) / 0.26);
        col = lerp(col, col * 0.62 + _InkColor.rgb * 0.1, stroke * deep * 0.55 * _Halftone);

        #if defined(OLD_EDGES)
            float2 uvDepth = uv;
            #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uvDepth.y = 1.0 - uvDepth.y;
            #endif
            // Ink plate drawn a hair off the colour plate.
            float2 inkShift = float2(-0.5, 0.5) * _Misreg * abs(_MainTex_TexelSize.xy) * k;
            float ink = InkEdge(uvDepth + inkShift) * _InkAmt;
            col = lerp(col, _InkColor.rgb, ink);
        #endif

        // Grade per state: tint and saturation.
        col *= _GradeTint.rgb;
        lum = Luma(col);
        col = lerp(float3(lum, lum, lum), col, _GradeSat);

        // Paper: warm the whites a little, then grain and fibres.
        float maxPaper = max(max(_PaperColor.r, _PaperColor.g), max(_PaperColor.b, 0.01));
        col *= lerp(float3(1, 1, 1), _PaperColor.rgb / maxPaper, 0.07 * _Grain);
        float2 paperPx = pixel / print;
        float grain = Hash12(floor(paperPx));
        float fibre = ValueNoise(paperPx * 0.045) * 0.6 + ValueNoise(paperPx * 0.011) * 0.4;
        col *= lerp(1.0, (0.96 + 0.04 * grain) * (0.97 + 0.03 * fibre), _Grain);

        // Speed lines streaking in from the frame edges while boosting.
        if (_Speed > 0.001)
        {
            float2 d = uv - 0.5;
            d.x *= _ScreenParams.x / _ScreenParams.y;
            float r = length(d);
            float ang = atan2(d.y, d.x);
            float seg = ang * (48.0 / 6.2831853);
            float id = floor(seg);
            float h = Hash11(id * 1.37 + floor(_TimeX * 14.0) * 7.1);
            float thin = 1.0 - smoothstep(0.06, 0.12, abs(frac(seg) - 0.5));
            float lineMask = step(0.62, h) * thin * smoothstep(0.32 + h * 0.15, 0.78, r);
            col = lerp(col, _InkColor.rgb, lineMask * saturate(_Speed) * 0.75);
        }

        // Hurt: a halftone ink vignette closing in, tinged red.
        if (_Hurt > 0.001)
        {
            float2 d = uv - 0.5;
            d.x *= _ScreenParams.x / _ScreenParams.y;
            float r = length(d);
            float v = smoothstep(0.38, 0.85, r) * saturate(_Hurt);
            float dotsV = Halftone(pixel, v);
            col = lerp(col, _InkColor.rgb * float3(1.6, 0.55, 0.5) + float3(0.12, 0.0, 0.0), dotsV * 0.9);
        }

        // Impact flash and the faded-print look for pause/fail.
        col = lerp(col, _PaperColor.rgb * 1.08, saturate(_Flash));
        lum = Luma(col);
        col = lerp(col, lum * (_PaperColor.rgb / maxPaper), saturate(_Desat));

        return float4(col, 1.0);
    }

    float4 fragPrefilter(v2f_img i) : SV_Target
    {
        float2 o = abs(_MainTex_TexelSize.xy);
        float4 a = tex2D(_MainTex, i.uv + float2(-o.x, -o.y));
        float4 b = tex2D(_MainTex, i.uv + float2(o.x, -o.y));
        float4 c = tex2D(_MainTex, i.uv + float2(-o.x, o.y));
        float4 d = tex2D(_MainTex, i.uv + float2(o.x, o.y));
        float3 g = a.rgb * a.a + b.rgb * b.a + c.rgb * c.a + d.rgb * d.a;
        return float4(g * 0.25, 1.0);
    }

    float4 fragBlur(v2f_img i) : SV_Target
    {
        float2 o = abs(_MainTex_TexelSize.xy) * _BlurOffset.xy;
        float3 s = tex2D(_MainTex, i.uv).rgb * 0.36;
        s += tex2D(_MainTex, i.uv + float2(o.x, o.y)).rgb * 0.16;
        s += tex2D(_MainTex, i.uv + float2(-o.x, o.y)).rgb * 0.16;
        s += tex2D(_MainTex, i.uv + float2(o.x, -o.y)).rgb * 0.16;
        s += tex2D(_MainTex, i.uv + float2(-o.x, -o.y)).rgb * 0.16;
        return float4(s, 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "COMPOSITE"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragComposite
            #pragma multi_compile_local __ OLD_EDGES
            #pragma multi_compile_local __ OLD_GLOW
            #pragma multi_compile_local __ OLD_MISREG
            ENDCG
        }

        Pass
        {
            Name "GLOW_PREFILTER"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragPrefilter
            ENDCG
        }

        Pass
        {
            Name "GLOW_BLUR"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragBlur
            ENDCG
        }
    }
    FallBack Off
}
