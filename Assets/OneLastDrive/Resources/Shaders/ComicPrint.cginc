// One Last Drive: the film and the comic print (ComicPostFX.shader). Plain HLSL with no Unity includes, so
// tools/shaders compiles it on its own and tools/preview runs the same code on stills.
//
// The owner's target is two pictures in art/references/look (owner, 29 Nov 2026: "I need this exact comicbook
// vibe"): L1_key_art is the world as it renders (photoreal golden hour), and L11_key_art_comic is the same picture
// printed as a comic, the filter's target (docs/art/look-sheet.md, L11). Seen side by side, the print:
//   - carries its colour as bright, flat, saturated tints: the dark red door prints as orange-red, the brown road as
//     tan, the pale lilac sky as violet-blue round orange clouds;
//   - carries its darks in black ink instead: lines wherever the picture has an edge or a streak, pen hatching in
//     the shadows and cross-hatching in the deepest, solid black in the darkest;
//   - screens all its colour in fine dots, the inks' colours intermixed;
//   - is printed a hair out of register, on paper with a grain, worn at the edges and creased at the corners.
// OLD_Film takes the camera's HDR to the screen like film (exposure, ACES tone curve, the state's grade, vignette,
// grain); OLD_Comic then prints that as L11 does, by _ComicA.x (0 the plain film, 1 the full print).
// OLD_Comic works in "print space" (gamma-encoded, as a picture file is) and reads the picture's lightness round a
// pixel through OLD_PRINT_LUMA(uv), which the includer defines over its own source.

#ifndef OLD_COMIC_PRINT_INCLUDED
#define OLD_COMIC_PRINT_INCLUDED

float4 _FilmA;      // x exposure, y contrast, z saturation, w grain
float4 _FilmB;      // x vignette, y bloom amount, z split-tone amount, w unused
float4 _ShadowTone; // rgb: where the shadows lean (cool)
float4 _LightTone;  // rgb: where the light leans (warm)
float4 _GradeTint;  // rgb: the state's tint

float4 _ComicA;     // x amount (0 film, 1 print), y the print's tone curve (0..1), z colour, w dot size (of screen height)
float4 _ComicB;     // x line strength, y line sensitivity, z hatching, w shadow: the lightness hatching starts under
float4 _ComicC;     // x paper, y worn edge width (fraction of the short side), z misregistration (px at 1080), w creases
float4 _InkTone;    // rgb: the ink (print space)
float4 _PaperTone;  // rgb: the paper (print space)

float OLD_Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

float OLD_FilmHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_PrintNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = OLD_FilmHash(i), b = OLD_FilmHash(i + float2(1.0, 0.0));
    float c = OLD_FilmHash(i + float2(0.0, 1.0)), d = OLD_FilmHash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// ACES filmic curve (Narkowicz 2015), linear HDR in, display-linear 0..1 out.
float3 OLD_ToneMap(float3 x)
{
    x *= 0.6;
    return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
}

// The grade, on display-linear colour: tint, saturation, contrast round the middle, cool shadows and warm light.
float3 OLD_Grade(float3 c)
{
    c *= _GradeTint.rgb;
    float l = OLD_Luma(c);
    c = lerp(float3(l, l, l), c, _FilmA.z);
    float3 p = sqrt(max(c, 0.0));
    p = (p - 0.45) * _FilmA.y + 0.45;
    c = max(p, 0.0) * max(p, 0.0);
    l = OLD_Luma(c);
    float3 tone = lerp(_ShadowTone.rgb, _LightTone.rgb, smoothstep(0.04, 0.55, l));
    c *= lerp(float3(1.0, 1.0, 1.0), tone, _FilmB.z);
    return saturate(c);
}

// Everything from HDR to the screen's colour (display-linear), before the print.
float3 OLD_Film(float3 hdr, float3 bloom, float2 uv, float2 pixel, float aspect, float time)
{
    float3 c = (hdr + bloom * _FilmB.y) * _FilmA.x;
    c = OLD_ToneMap(c);
    c = OLD_Grade(c);
    // A lens's falloff toward the corners.
    float2 d = uv - 0.5;
    d.x *= aspect;
    c *= 1.0 - smoothstep(0.35, 0.95, length(d)) * _FilmB.x;
    // Film grain, a little more in the shadows, moving every frame.
    float g = OLD_FilmHash(floor(pixel) + frac(time * 23.0) * 517.0) - 0.5;
    c += g * _FilmA.w * (0.045 - 0.025 * OLD_Luma(c));
    return saturate(c);
}

// ---- The print (L11) -----------------------------------------------------------------------------------------

#ifndef OLD_PRINT_LUMA
    #define OLD_PRINT_LUMA(uv) 0.5
#endif

// The ink an edge or a streak in the picture puts down: the difference of two blurs of its lightness (XDoG,
// Winnemoeller 2012), dark where a pixel is darker than its surroundings. texel: one pixel in uv; k: line width.
float OLD_InkLines(float2 uv, float2 texel, float k)
{
    float2 o = texel * 0.5 * k;
    float small = (OLD_PRINT_LUMA(uv + float2(-o.x, -o.y)) + OLD_PRINT_LUMA(uv + float2(o.x, -o.y)) +
                   OLD_PRINT_LUMA(uv + float2(-o.x, o.y)) + OLD_PRINT_LUMA(uv + float2(o.x, o.y))) * 0.25;
    float2 r = texel * 2.2 * k;
    float large = (OLD_PRINT_LUMA(uv + float2(r.x, 0.0)) + OLD_PRINT_LUMA(uv - float2(r.x, 0.0)) +
                   OLD_PRINT_LUMA(uv + float2(0.0, r.y)) + OLD_PRINT_LUMA(uv - float2(0.0, r.y)) +
                   OLD_PRINT_LUMA(uv + r * 0.7071) + OLD_PRINT_LUMA(uv - r * 0.7071) +
                   OLD_PRINT_LUMA(uv + float2(r.x, -r.y) * 0.7071) + OLD_PRINT_LUMA(uv + float2(-r.x, r.y) * 0.7071)) * 0.125;
    large = lerp(large, small, 0.25);
    float d = small - large * 0.985;
    // Soft threshold: nothing on flat tone, full ink once a pixel is clearly darker than round it.
    return smoothstep(-0.002, -0.002 - 0.03 / max(_ComicB.y, 0.01), d);
}

// Pen hatching at one angle (radians), spacing in pixels; width 0..1 of the spacing, so darker tone inks thicker.
float OLD_Hatch(float2 pixel, float angle, float spacing, float width)
{
    float2 dir = float2(cos(angle), sin(angle));
    float wob = (OLD_PrintNoise(pixel * 0.02 + angle * 7.0) - 0.5) * 0.7;          // a hand's slight waver
    float v = dot(pixel, dir) / spacing + wob;
    float d = abs(frac(v) - 0.5) * spacing;
    float hw = width * spacing * 0.5;
    return 1.0 - smoothstep(hw - 0.6, hw + 0.6, d);
}

// The dots of one ink: a screen of round dots at an angle, each sized to cover `amount` of its cell and nudged off
// the grid a little, as a real print's are (a perfect grid beats into a pattern on screen).
float OLD_Dots(float2 pixel, float angle, float cell, float amount, float seed)
{
    float c = cos(angle), s = sin(angle);
    float2 p = float2(c * pixel.x - s * pixel.y, s * pixel.x + c * pixel.y) / cell;
    float2 i = floor(p);
    float2 j = float2(OLD_FilmHash(i + seed * 13.1), OLD_FilmHash(i.yx + seed * 7.7)) - 0.5;
    float2 f = p - i - 0.5 - j * 0.55;
    float r = sqrt(saturate(amount)) * (0.5 + 0.2 * OLD_FilmHash(i * 1.3 + seed));
    float aa = 0.9 / cell;
    return 1.0 - smoothstep(r - aa, r + aa, length(f));
}

// How much darker a pixel is than the picture round it, 0 (as light) to 1 (black against light): the big black
// shapes a comic puts its shadows in, under the car and in the arches. Relative, so a night picture, dark all over,
// still keeps its shadows apart from the rest. texel: one pixel in uv.
float OLD_Shadow(float2 uv, float2 texel, float k, out float here, out float wide)
{
    here = OLD_PRINT_LUMA(uv);
    float2 r = texel * 9.0 * k, r2 = texel * 22.0 * k;
    wide = (OLD_PRINT_LUMA(uv + float2(r.x, 0.0)) + OLD_PRINT_LUMA(uv - float2(r.x, 0.0)) +
                  OLD_PRINT_LUMA(uv + float2(0.0, r.y)) + OLD_PRINT_LUMA(uv - float2(0.0, r.y)) +
                  OLD_PRINT_LUMA(uv + float2(r2.x, r2.y)) + OLD_PRINT_LUMA(uv - float2(r2.x, r2.y)) +
                  OLD_PRINT_LUMA(uv + float2(r2.x, -r2.y)) + OLD_PRINT_LUMA(uv + float2(-r2.x, r2.y))) * 0.125;
    float rel = here / max(wide, 0.02);
    return 1.0 - smoothstep(0.35, 0.92, rel);
}

#ifdef OLD_DEPTH_NORMAL
float _EdgeNormal;      // normal difference that starts an ink line
float _EdgeDepth;       // bend in inverse depth that starts one (0 on flat surfaces, about 1 across a silhouette)
float _CamFar;          // the camera's far plane, metres (depth comes as a share of it)

// The scene's own edges, from its depth and view normals (OLD_DEPTH_NORMAL(uv, depth01, normal), defined by the
// includer): a Roberts cross. Returns ink 0..1. texel one pixel in uv; k the line's width in pixels.
float OLD_SceneEdges(float2 uv, float2 texel, float k)
{
    float2 o = texel * k;
    float dc, d0, d1, d2, d3;
    float3 nc, n0, n1, n2, n3;
    OLD_DEPTH_NORMAL(uv, dc, nc);
    OLD_DEPTH_NORMAL(uv + float2(-o.x, o.y), d0, n0);
    OLD_DEPTH_NORMAL(uv + float2(o.x, -o.y), d1, n1);
    OLD_DEPTH_NORMAL(uv + float2(o.x, o.y), d2, n2);
    OLD_DEPTH_NORMAL(uv + float2(-o.x, -o.y), d3, n3);
    float dn = length(n0 - n1) + length(n2 - n3);
    dc = max(dc, 1e-5); d0 = max(d0, 1e-5); d1 = max(d1, 1e-5); d2 = max(d2, 1e-5); d3 = max(d3, 1e-5);
    // Depth: the second difference of inverse depth along each diagonal. It is zero on any flat surface however
    // steeply it is seen (a road or a field running to the horizon never inks), and large across a silhouette,
    // whichever side of it the centre falls on.
    float dd = max(abs(dc / d0 + dc / d1 - 2.0), abs(dc / d2 + dc / d3 - 2.0));
    float e = max(smoothstep(_EdgeNormal, _EdgeNormal * 1.6, dn), smoothstep(_EdgeDepth, _EdgeDepth * 1.8, dd));
    // Thinner with distance, in metres from the nearest sample (a near object keeps its silhouette against the far
    // background); the picture's own lines (OLD_InkLines) carry on into the distance.
    float metres = min(dc, min(min(d0, d1), min(d2, d3))) * _CamFar;
    return e * (1.0 - smoothstep(35.0, 140.0, metres) * 0.7);
}
#endif

// Prints a picture as the comic does. c: its colour at this pixel (print space); uv and pixel where; texel one
// pixel in uv; screenH the screen's height in pixels; edge: ink from the scene's depth and normals (0 on stills).
float3 OLD_Comic(float3 c, float2 uv, float2 pixel, float2 texel, float screenH, float aspect, float edge)
{
    float amount = saturate(_ComicA.x);
    if (amount <= 0.001) return c;
    float k = max(1.0, screenH / 1080.0);                 // pixels per pixel of a 1080-line screen
    float l = OLD_Luma(c);

    // The colour, as L11 prints L1's (measured patch by patch, 29 Nov 2026): the darks lifted (0.15 -> 0.22), the
    // middle kept, the highlights pressed down (0.75 -> 0.55), so the colour sits in flat, printable tints and the ink
    // carries the dark; and richer, the pale colours most (the pale sky prints rose, the peach clouds salmon).
    // And clearer: each tone pulled away from the picture round it, so a cloud stands off its sky and the car off
    // the field behind it.
    float here, wide;
    float shadeRel = OLD_Shadow(uv, texel, k, here, wide);
    float lt = lerp(l, 0.08 + 1.05 * l - 0.5 * l * l, _ComicA.y);
    lt = saturate(lt + clamp((here - wide) * 0.9, -0.15, 0.15) * _ComicA.y);     // a lamp in the dark stays its colour
    float3 chroma = c - l;
    float boost = 1.0 + (_ComicA.z - 1.0) * (1.4 - saturate(length(chroma) * 2.5) * 0.8);
    float3 col = saturate(lt + chroma * boost);

    // The dots: one screen, the colour printed as darker, cooler dots on a lighter, warmer tint of itself, the dots
    // growing as the tone darkens; so the sky prints blue-violet dots among orange, the door dark red among red.
    // Strongest in the middle tones and the sky; the darks are the ink's.
    float cell = max(2.0, screenH * _ComicA.w);
    float cover = 0.12 + 0.45 * (1.0 - lt);
    float dotMask = OLD_Dots(pixel, 0.785, cell, cover, 1.0);
    float3 tintDark = col * float3(0.64, 0.68, 0.92);
    float3 tintLight = saturate((col - cover * tintDark) / (1.0 - cover) * float3(1.03, 1.0, 0.95));   // the mean stays
    col = lerp(col, lerp(tintLight, tintDark, dotMask), 0.75 * smoothstep(0.06, 0.25, lt));

    // The ink: lines wherever the picture has an edge or a streak, and the scene's own edges (depth and normals).
    float lines = max(OLD_InkLines(uv, texel, k) * _ComicB.x, edge);

    // Shadow, as the picture's own darker shapes: hatched where it begins, cross-hatched deeper in, solid black at
    // its heart and wherever the picture is near black. A dark colour on its own, like the red door, isn't shadow.
    float shade = max(shadeRel, 1.0 - smoothstep(0.0, _ComicB.w, l));
    float spacing = 3.2 * k;
    float hatch = OLD_Hatch(pixel, 1.05, spacing, 0.22 + 0.3 * shade) * smoothstep(0.05, 0.35, shade);
    hatch = max(hatch, OLD_Hatch(pixel, -0.5, spacing * 1.15, 0.2 + 0.25 * shade) * smoothstep(0.4, 0.7, shade));
    hatch *= _ComicB.z;
    float solid = smoothstep(0.72, 0.9, shade);
    float inkAmt = saturate(max(max(lines, hatch), solid));

    // A hair out of register: the ink and the yellow plate sit slightly apart.
    float mis = _ComicC.z * k;
    float3 printed = lerp(col, _InkTone.rgb, inkAmt);
    printed.b = lerp(printed.b, _InkTone.b, saturate(OLD_InkLines(uv + texel * float2(mis, -mis * 0.6), texel, k) * _ComicB.x * 0.35));

    // The paper: its grain, and its cream showing where the print is thin.
    float grain = OLD_PrintNoise(pixel * 0.7) * 0.6 + OLD_PrintNoise(pixel * 0.11 + 13.0) * 0.4;
    printed *= lerp(1.0, 0.93 + 0.1 * grain, _ComicC.x);
    printed = lerp(printed, printed * _PaperTone.rgb, _ComicC.x * 0.5 * OLD_Luma(printed));

    // The card's worn edge: rounded, chipped corners and a thin border of bare paper, and the odd crease.
    float2 q = (uv - 0.5) * float2(aspect, 1.0);
    float2 hb = float2(aspect, 1.0) * 0.5;
    float w = _ComicC.y;
    float rad = w * 2.2;
    float2 dq = abs(q) - (hb - w - rad);
    float sd = length(max(dq, 0.0)) + min(max(dq.x, dq.y), 0.0) - rad;
    // Chips bite into the picture here and there, more at the corners.
    float2 qa = q * 220.0;
    float chips = pow(OLD_PrintNoise(qa) * 0.7 + OLD_PrintNoise(qa * 3.1) * 0.3, 3.0) * w * 1.6;
    chips *= 1.0 + 2.0 * smoothstep(0.75, 0.98, abs(uv.x * 2.0 - 1.0)) * smoothstep(0.7, 0.98, abs(uv.y * 2.0 - 1.0));
    float border = smoothstep(-0.0012, 0.0006, sd + chips);
    float burn = smoothstep(-w * 5.0, 0.0, sd) * 0.4;       // the edges browned with age
    printed = lerp(printed, printed * float3(0.78, 0.62, 0.48), burn * _ComicC.x);
    float crease = 0.0;
    if (_ComicC.w > 0.001)
    {
        // Two creases, each running in from a corner a short way.
        float2 a0 = hb * float2(0.92, -0.84), b0 = hb * float2(0.62, -1.02);
        float2 a1 = hb * float2(-0.97, 0.7), b1 = hb * float2(-1.02, 0.92);
        float2 pa = q - a0, ba = b0 - a0;
        float t0 = saturate(dot(pa, ba) / dot(ba, ba));
        float d0 = length(pa - ba * t0) + (OLD_PrintNoise(q * 140.0) - 0.5) * 0.0025;
        float2 pb = q - a1, bb = b1 - a1;
        float t1 = saturate(dot(pb, bb) / dot(bb, bb));
        float d1 = length(pb - bb * t1) + (OLD_PrintNoise(q * 140.0 + 5.0) - 0.5) * 0.0025;
        crease = (1.0 - smoothstep(0.0006, 0.0018, min(d0, d1))) * _ComicC.w;
    }
    printed = lerp(printed, _PaperTone.rgb, max(border, crease) * _ComicC.x);

    return lerp(c, saturate(printed), amount);
}

#endif
