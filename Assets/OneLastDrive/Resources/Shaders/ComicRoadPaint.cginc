// One Last Drive: the road, painted per pixel in its own metres (ComicRoad.shader). Plain HLSL with no Unity
// includes, so tools/shaders compiles it on its own.
//
// The road fills half the screen, and it was one flat colour with plastic strips for lines (owner, 29 Nov 2026:
// "cinema realistic with a comic tone"). Real two-lane blacktop, as drive-2099's roads research measured it:
//   - tone patches where it was resurfaced, and rectangular repairs sealed in fresher, darker tar;
//   - two tyre-polished tracks down each lane and an oil band between them;
//   - hairline cracks across and along it, a crumbling edge, and the stone's grain close to the camera;
//   - white edge lines and the yellow centre dashes (3.5 m on, 5.5 m off), worn where the tyres cross them;
//   - shoulders of mottled gravel with their own wheel ruts.
// uv: x metres across from the centre line (right +), y metres along. kind: 0 asphalt, 1 shoulder.
// halfWidth: the asphalt's half width, negative for a road with no centre line.

#ifndef OLD_ROAD_PAINT_INCLUDED
#define OLD_ROAD_PAINT_INCLUDED

float4 _OLD_LaneLineC;     // the centre line's yellow (linear)

float OLD_RoadHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_RoadNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = OLD_RoadHash(i);
    float b = OLD_RoadHash(i + float2(1.0, 0.0));
    float c = OLD_RoadHash(i + float2(0.0, 1.0));
    float d = OLD_RoadHash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// Stones in the mix, round: the nearest of a jittered grid's points (one hashed value per floor() cell came out as a
// grid of flat squares, 6 cm across, on the phone's 2868-pixel screen; owner, 29 Nov 2026: "The grass, soil, and
// buildings are not good. Their textures are very bad"). p in cells. x: distance to the stone's middle in cells,
// y: the stone's own random value.
float2 OLD_Stones(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float best = 8.0, id = 0.0;
    [unroll] for (int y = -1; y <= 1; y++)
    {
        [unroll] for (int x = -1; x <= 1; x++)
        {
            float2 o = float2(x, y);
            float2 c = i + o;
            float2 d = o + float2(OLD_RoadHash(c), OLD_RoadHash(c + 17.3)) * 0.8 + 0.1 - f;
            float dd = dot(d, d);
            if (dd < best) { best = dd; id = OLD_RoadHash(c + 41.7); }
        }
    }
    return float2(sqrt(best), id);
}

// How much a stone field shows: its stones anti-aliased by the pixel's size in cells (aa), and the whole field fading
// to its average where a stone would be under two pixels. Returns the tone to multiply by (1: no change).
float OLD_StoneTone(float2 st, float aa, float radius, float contrast, float binder)
{
    float stone = 1.0 - smoothstep(radius - aa, radius + aa, st.x);
    float tone = lerp(1.0 - binder, 1.0 + (st.y - 0.5) * contrast, stone);
    float mean = lerp(1.0 - binder, 1.0, radius * radius * 3.1);
    return lerp(tone, mean, smoothstep(0.25, 0.5, aa));
}

// A thin dark line where a noise field crosses its middle: a crack. width in noise units, anti-aliased.
float OLD_Crack(float2 p, float width)
{
    float n = OLD_RoadNoise(p) * 0.65 + OLD_RoadNoise(p * 2.3 + 11.0) * 0.35;
    float d = abs(n - 0.5);
    float aa = fwidth(n) + 0.0001;
    return 1.0 - smoothstep(width, width + aa * 1.5, d);
}

float3 OLD_PaintRoad(float3 base, float2 uv, float kind, float halfWidth)
{
    float across = uv.x, along = uv.y;
    float hw = abs(halfWidth);
    float px = 0.5 * (fwidth(along) + fwidth(across));  // metres a pixel covers here: detail fades with it

    if (kind > 0.5)
    {
        // The shoulder: gravel, mottled, with a wheel rut where cars have pulled over. Stones 3-4 cm, pale and dark,
        // in a finer grit.
        float g = OLD_RoadNoise(uv * float2(2.5, 1.2)) * 0.6 + OLD_RoadNoise(uv * 9.0) * 0.4;
        float3 col = base * (0.82 + 0.32 * g);
        col *= OLD_StoneTone(OLD_Stones(uv * 28.0), px * 28.0, 0.36, 0.7, 0.1);
        col *= OLD_StoneTone(OLD_Stones(uv * 90.0 + 5.3), px * 90.0, 0.32, 0.4, 0.05);
        float rut = 1.0 - smoothstep(0.15, 0.45, abs(abs(across) - (hw + 1.1)));
        return col * (1.0 - 0.12 * rut);
    }

    float3 col = base;
    // Resurfaced in patches: broad tone shifts 30-80 m long.
    float patch = OLD_RoadNoise(float2(along / 47.0, across / 6.0 + 3.0));
    col *= 0.9 + 0.18 * smoothstep(0.42, 0.58, patch);
    // Repairs: now and then a rectangle sealed in fresher, darker tar across part of a lane.
    float cell = floor(along / 23.0);
    float h = OLD_RoadHash(float2(cell, 7.3));
    if (h > 0.55)
    {
        float c0 = (OLD_RoadHash(float2(cell, 1.9)) - 0.5) * hw * 1.4;
        float w0 = 0.8 + 1.6 * OLD_RoadHash(float2(cell, 4.1));
        float a0 = cell * 23.0 + 4.0 + 10.0 * OLD_RoadHash(float2(cell, 9.7));
        float l0 = 1.5 + 5.0 * OLD_RoadHash(float2(cell, 2.3));
        float inside = step(abs(across - c0), w0) * step(abs(along - a0 - l0 * 0.5), l0 * 0.5);
        col = lerp(col, base * 0.72, inside);
    }
    // Two lanes, each with two tyre-polished tracks and an oil band between them.
    float lane = hw * 0.5;
    float lc = across >= 0.0 ? lane : -lane;
    float t = abs(across - lc);
    float tracks = 1.0 - smoothstep(0.25, 0.55, abs(t - 0.85));
    col *= 1.0 - 0.13 * tracks;
    float oil = (1.0 - smoothstep(0.15, 0.45, t)) * (0.6 + 0.4 * OLD_RoadNoise(float2(along / 3.0, across * 2.0)));
    col *= 1.0 - 0.1 * oil;
    // Cracks: long ones down the joints, short ones across, thin as a hair.
    float cracks = OLD_Crack(float2(across * 0.9, along * 0.08), 0.012) * smoothstep(0.55, 0.7, OLD_RoadNoise(float2(along / 19.0, 1.3)));
    cracks = max(cracks, OLD_Crack(float2(along * 0.35, across * 0.12 + 5.0), 0.01) * smoothstep(0.6, 0.75, OLD_RoadNoise(float2(along / 13.0, 8.1))));
    col *= 1.0 - 0.35 * cracks * saturate(1.5 - px * 8.0);
    // The edge crumbling into the shoulder.
    float edge = smoothstep(hw - 0.35, hw, abs(across)) * OLD_RoadNoise(uv * 4.0);
    col = lerp(col, base * 1.25, edge * 0.6);
    // The stone in the asphalt, close to the camera: chips of aggregate about 1.5 cm across, worn pale on top, in the
    // dark binder.
    col *= OLD_StoneTone(OLD_Stones(uv * 60.0), px * 60.0, 0.34, 0.6, 0.08);

    // The lines: white at both edges, the yellow centre dashes, worn where the tyres cross them.
    float wear = smoothstep(0.25, 0.7, OLD_RoadNoise(uv * float2(3.0, 0.7))) * 0.55 + 0.3 * OLD_RoadNoise(uv * 11.0);
    float lineAa = fwidth(across) * 0.75 + 0.002;
    float edgeLine = 1.0 - smoothstep(0.07 - lineAa, 0.07 + lineAa, abs(abs(across) - (hw - 0.37)));
    col = lerp(col, float3(0.78, 0.77, 0.73), edgeLine * (1.0 - wear * 0.6));
    if (halfWidth > 0.0)
    {
        float dash = step(frac(along / 9.0), 3.5 / 9.0);
        float centre = (1.0 - smoothstep(0.09 - lineAa, 0.09 + lineAa, abs(across))) * dash;
        col = lerp(col, _OLD_LaneLineC.rgb, centre * (1.0 - wear * 0.5));
    }
    return col;
}

#endif
