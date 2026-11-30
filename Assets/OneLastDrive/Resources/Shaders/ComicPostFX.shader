// One Last Drive: the film and the print (Built-in RP, OnRenderImage), on the camera's HDR image.
//   Pass 0  composite: motion blur from the centre at speed, bloom, then film (ComicPrint.cginc's OLD_Film: exposure,
//           ACES tone curve, the state's grade, vignette, grain), then the print (OLD_Comic, tuned to the owner's
//           L11_key_art_comic: flat rich colour, ink lines from the picture and from depth and normals, hatching and
//           solid black in the shadow, a dot screen, paper with a worn edge), then the game's beats over it: the
//           colour plates jumping out of register on an impact, speed lines while boosting, the hurt vignette (smooth), the
//           impact flash, and the faded print for pause and fail.
//   Pass 1  bloom prefilter: quarter-res downsample of what's brighter than the threshold (soft knee).
//   Pass 2  bloom blur: 5-tap box at _BlurOffset texels.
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
    // The print reads the picture's lightness round a pixel as the film will show it (print space, about gamma 2),
    // and the scene's depth and normals for its edges.
    #define OLD_PRINT_LUMA(uv) sqrt(OLD_Luma(OLD_ToneMap(tex2D(_MainTex, uv).rgb * _FilmA.x)))
    #if defined(OLD_EDGES)
        #define OLD_DEPTH_NORMAL(uv, d, n) DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), d, n)
    #endif
    #include "ComicPrint.cginc"

    sampler2D _GlowTex;

    float4 _InkColor;
    float4 _PaperColor;
    float4 _BlurOffset;
    float _Motion;          // 0..1: the car's speed, for the motion blur
    float _BloomThreshold;
    float _Flash;
    float _Speed;
    float _Hurt;
    float _Desat;
    float _InkAmt;
    float _TimeX;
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

    float Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

    float4 fragComposite(v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        float2 pixel = uv * _ScreenParams.xy;
        float aspect = _ScreenParams.x / _ScreenParams.y;
        float print = max(_OLD_PrintScale, 1.0);
        float k = max(1.0, _ScreenParams.y / 1080.0) * print;
        float3 col = tex2D(_MainTex, uv).rgb;

        // Speed: the frame smears outward from the centre, as a camera's shutter sees it; more while boosting.
        float blur = saturate(_Motion) * 0.016 + saturate(_Speed) * 0.022;
        if (blur > 0.0005)
        {
            float2 dir = (uv - 0.5) * blur;
            float3 acc = col;
            for (int t = 1; t <= 5; t++) acc += tex2D(_MainTex, uv - dir * (t / 5.0)).rgb;
            col = acc / 6.0;
        }

        // An impact: the colour plates jump out of register for an instant, the comic's beat.
        if (_Flash > 0.02)
        {
            float2 mo = float2(0.8, 0.5) * _Flash * 5.0 * abs(_MainTex_TexelSize.xy) * k;
            col.r = tex2D(_MainTex, uv + mo).r;
            col.b = tex2D(_MainTex, uv - mo).b;
        }

        float3 bloom = float3(0.0, 0.0, 0.0);
        #if defined(OLD_BLOOM)
            bloom = tex2D(_GlowTex, uv).rgb;
        #endif
        col = OLD_Film(col, bloom, uv, pixel, aspect, _TimeX);

        float edge = 0.0;
        #if defined(OLD_EDGES)
            float2 uvDepth = uv;
            #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uvDepth.y = 1.0 - uvDepth.y;
            #endif
            float ek = max(1.0, _ScreenParams.y / 1080.0) * max(1.0, _OLD_PrintScale * 0.8);
            edge = OLD_SceneEdges(uvDepth, abs(_MainTex_TexelSize.xy), ek) * _InkAmt;
        #endif
        if (_ComicA.x > 0.001)
        {
            // The print, in print space; the scene's own edges join its ink lines.
            float3 pc = OLD_Comic(sqrt(col), uv, pixel, abs(_MainTex_TexelSize.xy), _ScreenParams.y, aspect, edge);
            col = pc * pc;
        }
        else
        {
            col = lerp(col, _InkColor.rgb, edge);
        }

        // Speed lines streaking in from the frame edges while boosting.
        if (_Speed > 0.001)
        {
            float2 d = uv - 0.5;
            d.x *= aspect;
            float r = length(d);
            float ang = atan2(d.y, d.x);
            float seg = ang * (48.0 / 6.2831853);
            float id = floor(seg);
            float h = Hash11(id * 1.37 + floor(_TimeX * 14.0) * 7.1);
            float thin = 1.0 - smoothstep(0.06, 0.12, abs(frac(seg) - 0.5));
            float lineMask = step(0.62, h) * thin * smoothstep(0.32 + h * 0.15, 0.78, r);
            col = lerp(col, _InkColor.rgb, lineMask * saturate(_Speed) * 0.6);
        }

        // Hurt: the frame's edges darkening and reddening as the car is wrecked, smooth as a lens's, the middle clear.
        // (It was a halftone ink vignette: on the phone its dots reached nearly to the middle and covered the whole
        // frame in speckle while the engine smoked; owner's playtest at High, 30 Nov 2026.)
        if (_Hurt > 0.001)
        {
            float2 d = uv - 0.5;
            d.x *= aspect;
            float v = smoothstep(0.55, 1.15, length(d)) * saturate(_Hurt);
            col = lerp(col, col * float3(0.42, 0.12, 0.1), v * 0.8);
        }

        // The impact flash, and the faded print for pause and fail.
        col = lerp(col, float3(1.0, 0.98, 0.94), saturate(_Flash) * 0.8);
        float maxPaper = max(max(_PaperColor.r, _PaperColor.g), max(_PaperColor.b, 0.01));
        float lum = Luma(col);
        col = lerp(col, lum * (_PaperColor.rgb / maxPaper), saturate(_Desat));
        return float4(col, 1.0);
    }

    float4 fragPrefilter(v2f_img i) : SV_Target
    {
        float2 o = abs(_MainTex_TexelSize.xy);
        float3 c = (tex2D(_MainTex, i.uv + float2(-o.x, -o.y)).rgb + tex2D(_MainTex, i.uv + float2(o.x, -o.y)).rgb +
                    tex2D(_MainTex, i.uv + float2(-o.x, o.y)).rgb + tex2D(_MainTex, i.uv + float2(o.x, o.y)).rgb) * 0.25;
        // Only what's brighter than the threshold blooms, eased in over a soft knee; fireflies are clamped.
        float br = max(c.r, max(c.g, c.b));
        float knee = _BloomThreshold * 0.5;
        float soft = clamp(br - _BloomThreshold + knee, 0.0, 2.0 * knee);
        soft = soft * soft / (4.0 * knee + 0.0001);
        float contrib = max(soft, br - _BloomThreshold) / max(br, 0.0001);
        return float4(min(c * contrib, 24.0), 1.0);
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
            #pragma multi_compile_local __ OLD_BLOOM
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
