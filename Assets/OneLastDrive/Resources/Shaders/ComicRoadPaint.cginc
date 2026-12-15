// One Last Drive: the road, painted per pixel in its own metres (ComicRoad.shader). Plain HLSL with no Unity
// includes, so tools/shaders compiles it on its own.
//
// The road fills half the screen, and it was one flat colour with plastic strips for lines (owner, 29 Nov 2026:
// "cinema realistic with a comic tone"). Real two-lane blacktop, as drive-2099's roads research measured it:
//   - tone patches where it was resurfaced, and rectangular repairs sealed in fresher, darker tar;
//   - two tyre-polished tracks down each lane and an oil band between them;
//   - cracks down its joints and across it, sealed with tar, a crumbling edge, and the stone's grain close to the
//     camera (the owner's photographs of old chip-seal and shoulder gravel, ComicGroundPhoto.cginc; 29 Nov 2026: "use
//     them effectively");
//   - white edge lines and the yellow centre dashes (3.5 m on, 5.5 m off), worn where the tyres cross them;
//   - shoulders of mottled gravel with their own wheel ruts; in a town, the blacktop on out to a concrete gutter at
//     the curb (the sidewalk beyond is the ground's: OLD_PaintFrontage).
//   - down a channel (page 9's Los Angeles River), the channel's concrete bed, lanes and shoulders alike, no lines on
//     it: the bed the ground beside it lays too (ComicChannelPaint.cginc).
// uv: x metres across from the centre line (right +), y metres along. kind: 0 asphalt, 1 a gravel shoulder, 2 plus
// its width a town's shoulder, -1 a channel's bed (RoadSurface).
// halfWidth: the asphalt's half width, negative for a road with no centre line. slope: the surface's relief, dh/duv,
// for OLD_RoadBend.

#ifndef OLD_ROAD_PAINT_INCLUDED
#define OLD_ROAD_PAINT_INCLUDED

float4 _OLD_LaneLineC;     // the centre line's yellow (linear)

#include "ComicGroundPhoto.cginc"
#include "ComicChannelPaint.cginc"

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

// A crack's wander off its line, metres: small kinks on a slow bend.
float OLD_Jag(float t)
{
    return 0.08 * (OLD_RoadNoise(float2(t / 0.5, 1.7)) - 0.5) + 0.3 * (OLD_RoadNoise(float2(t / 3.0, 3.9)) - 0.5);
}

// How much of a pixel a crack's band of sealer covers: d metres off its middle, w its half width. Finer than a pixel
// it spreads to one and fades by as much, so far off it thins away instead of breaking into specks.
float OLD_CrackLine(float d, float w)
{
    float s = max(w, fwidth(d) * 1.5);
    return (1.0 - smoothstep(s * 0.5, s, abs(d))) * (w / s);
}

float3 OLD_PaintRoad(float3 base, float2 uv, float kind, float halfWidth, inout float2 slope)
{
    float across = uv.x, along = uv.y;
    float hw = abs(halfWidth);
    float2 dx = ddx(uv), dy = ddy(uv);
    float px = 0.5 * (abs(dx.x) + abs(dy.x) + abs(dx.y) + abs(dy.y));  // metres a pixel covers here: detail fades with it
    float pnear = OLD_PhotoNear(px);
    float seed = OLD_RoadNoise(uv / 4.3);

    if (kind < -0.5)
    {
        slope = float2(0.0, 0.0);
        return OLD_ChannelBed(across, along, px);
    }
    if (kind > 1.5)
    {
        // A town's shoulder: the blacktop, patched as the lanes are, to a gutter pan of concrete 0.45 m wide at the
        // curb in its 3 m sections, its joint with the asphalt sealed dark, grit and leaves along the curb where the
        // water runs. (Page 9's were gravel strips between the lanes and the sidewalks; Unity tour4, 14 Dec 2026.)
        float toCurb = abs(across) - hw - (kind - 2.0);               // metres past the curb (negative: on the road)
        float3 col = base * (0.9 + 0.18 * smoothstep(0.42, 0.58, OLD_RoadNoise(float2(along / 47.0, across / 6.0 + 3.0))));
        col = OLD_GroundPhoto(col, _OLD_RoadLayers.x, uv, dx, dy, pnear, seed, slope);
        float aa = px * 0.75 + 0.005;
        float pan = smoothstep(-0.45 - aa, -0.45 + aa, toCurb);
        float fine = saturate(1.5 - px * 6.0);                        // lines under a pixel fade, not speckle
        float seam = (1.0 - smoothstep(0.0, 0.03 + aa, abs(toCurb + 0.45))) * fine;
        float cut = (1.0 - smoothstep(0.0, 0.015 + aa, abs(frac(along / 3.0) - 0.5) * 3.0)) * fine;
        float flow = (1.0 - smoothstep(0.0, 0.16, -toCurb)) * (0.4 + 0.6 * OLD_RoadNoise(float2(along / 1.7, 9.0)));
        float3 gutter = float3(0.36, 0.35, 0.33) * (0.9 + 0.12 * OLD_RoadNoise(uv * float2(3.0, 0.8)));
        gutter *= (1.0 - 0.25 * cut) * (1.0 - 0.3 * flow);
        slope *= 1.0 - pan;
        return lerp(col, gutter, pan) * (1.0 - 0.35 * seam);
    }
    if (kind > 0.5)
    {
        // The shoulder: gravel, mottled, with a wheel rut where cars have pulled over; its stones the photo's.
        float g = OLD_RoadNoise(uv * float2(2.5, 1.2)) * 0.6 + OLD_RoadNoise(uv * 9.0) * 0.4;
        float3 col = base * (0.82 + 0.32 * g);
        float rut = 1.0 - smoothstep(0.15, 0.45, abs(abs(across) - (hw + 1.1)));
        col *= 1.0 - 0.12 * rut;
        return OLD_GroundPhoto(col, _OLD_RoadLayers.y, uv, dx, dy, pnear, seed, slope);
    }

    float3 col = base;
    // Resurfaced in patches: broad tone shifts 30-80 m long.
    float patch = OLD_RoadNoise(float2(along / 47.0, across / 6.0 + 3.0));
    col *= 0.9 + 0.18 * smoothstep(0.42, 0.58, patch);
    // Repairs: now and then a rectangle sealed in fresher, darker tar across part of a lane, the old road's grain
    // still showing through, its saw-cut edge sealed with a thin line of crack sealer. (It was one flat tone with a
    // knife-sharp edge, and read in the game's night frame as a rectangle laid on the road; 30 Nov 2026.)
    float cell = floor(along / 23.0);
    float h = OLD_RoadHash(float2(cell, 7.3));
    if (h > 0.55)
    {
        float c0 = (OLD_RoadHash(float2(cell, 1.9)) - 0.5) * hw * 1.4;
        float w0 = 0.8 + 1.6 * OLD_RoadHash(float2(cell, 4.1));
        float a0 = cell * 23.0 + 4.0 + 10.0 * OLD_RoadHash(float2(cell, 9.7));
        float l0 = 1.5 + 5.0 * OLD_RoadHash(float2(cell, 2.3));
        // How far inside the rectangle (metres, negative outside), and a pixel's width in metres to soften its edge.
        float inner = min(w0 - abs(across - c0), l0 * 0.5 - abs(along - a0 - l0 * 0.5));
        float aa = fwidth(along) + fwidth(across) + 0.005;
        float inside = smoothstep(-aa, aa, inner);
        float seam = inside * (1.0 - smoothstep(0.03, 0.06 + aa, inner));
        col *= lerp(1.0, 0.8 + 0.1 * OLD_RoadNoise(uv * 5.0), inside);
        col *= 1.0 - 0.3 * seam;
    }
    // Two lanes, each with two tyre-polished tracks and an oil band between them.
    float lane = hw * 0.5;
    float lc = across >= 0.0 ? lane : -lane;
    float t = abs(across - lc);
    float tracks = 1.0 - smoothstep(0.25, 0.55, abs(t - 0.85));
    col *= 1.0 - 0.13 * tracks;
    float oil = (1.0 - smoothstep(0.15, 0.45, t)) * (0.6 + 0.4 * OLD_RoadNoise(float2(along / 3.0, across * 2.0)));
    col *= 1.0 - 0.1 * oil;
    // Cracks as an old two-lane road has them, each jagged and sealed with a band of tar: the joint down the middle
    // and the edges' in stretches, and cold cracks across, every 8 m or so, some the whole way, some part of it. (They
    // were where a stretched noise crossed its middle, and wandered over the lanes in loops like a pen's scribble,
    // seen from page 2's and page 4's drone shots; 14 Dec 2026.)
    float joint = across - 0.2 * (OLD_RoadNoise(float2(along / 37.0, 2.0)) - 0.5) - OLD_Jag(along);
    float cracks = OLD_CrackLine(joint, 0.04) * smoothstep(0.4, 0.55, OLD_RoadNoise(float2(along / 41.0, 4.6)));
    float side = across >= 0.0 ? 1.0 : -1.0;
    float edgeD = abs(across) - (hw - 0.8) - 0.3 * OLD_RoadNoise(float2(along / 23.0, 6.0 + side * 3.0)) - OLD_Jag(along + side * 50.0);
    cracks = max(cracks, OLD_CrackLine(edgeD, 0.03) * smoothstep(0.55, 0.7, OLD_RoadNoise(float2(along / 29.0, 5.0 + side * 2.7))));
    float row = floor(along / 8.0);
    float from = OLD_RoadHash(float2(row, 3.3)) > 0.5 ? 1.0 : -1.0;
    float reach = 2.0 * hw * (0.35 + 0.9 * OLD_RoadHash(float2(row, 4.4)));   // from one edge; past 2 hw, right across
    float at = (row + 0.15 + 0.7 * OLD_RoadHash(float2(row, 6.6))) * 8.0 + across * (OLD_RoadHash(float2(row, 8.8)) - 0.5) * 0.2;
    float span = 1.0 - smoothstep(reach - 0.5, reach, from * across + hw);
    cracks = max(cracks, OLD_CrackLine(along - at - OLD_Jag(across + row * 13.0), 0.035) * span * step(0.3, OLD_RoadHash(float2(row, 5.5))));
    col *= 1.0 - 0.45 * cracks * saturate(1.5 - px * 8.0);
    // The edge crumbling into the shoulder.
    float edge = smoothstep(hw - 0.35, hw, abs(across)) * OLD_RoadNoise(uv * 4.0);
    col = lerp(col, base * 1.25, edge * 0.6);
    // The stone in the asphalt, close to the camera: the photo's chips of aggregate, worn pale on top, in the binder.
    col = OLD_GroundPhoto(col, _OLD_RoadLayers.x, uv, dx, dy, pnear, seed, slope);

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

// The road after rain (_OLD_Wet.x; pages 3 and 4): the blacktop darker and glossy, mirroring the sky more the
// lower the eye looks along it, drying unevenly; water standing in the tyre tracks, along the crowned road's edges
// and in its low spots, flat, a mirror to a low eye; from above only a little darker than the wet road round them
// (what shows through water is the road under it, and 2% of the sky), not black: drawn black, the drone saw ink
// blots down the lanes. The shoulder's gravel dark, with puddles in its ruts. Darkens the
// paint, flattens the relief under water, and turns mat, the dry road's material for OLD_ShadeSurface (roughness,
// F0, how much it mirrors the sky, metal), into the wet one.
// (Owner, 14 Dec 2026: "Game should be an artful escape." The rain pages' road was drawn dry, dusty and matte.)
float4 OLD_RoadWet(float2 uv, float kind, float halfWidth, float4 mat, inout float3 albedo, inout float2 slope)
{
    float wet = saturate(_OLD_Wet.x);
    if (wet < 0.01)
        return mat;
    float across = uv.x, along = uv.y;
    float hw = abs(halfWidth);
    // Where water lies: long narrow pools in the tyre tracks and along the edges, seldom in the open lane (broad
    // blotches across the lane read as camouflage, not rain).
    float n = OLD_RoadNoise(float2(across / 1.1, along / 6.5)) * 0.7 + OLD_RoadNoise(uv / 0.8 + 17.0) * 0.3;
    float low;
    bool gravel = kind > 0.5 && kind < 1.5;
    if (gravel)
        low = 0.3 * (1.0 - smoothstep(0.15, 0.45, abs(abs(across) - (hw + 1.1))));      // the shoulder's rut
    else
    {
        float lane = hw * 0.5;
        float t = abs(across - (across >= 0.0 ? lane : -lane));
        low = 0.26 * (1.0 - smoothstep(0.2, 0.45, abs(t - 0.85))) + 0.2 * smoothstep(hw - 0.9, hw - 0.3, abs(across));
        if (kind > 1.5) low += 0.2 * smoothstep(-0.7, -0.2, abs(across) - hw - (kind - 2.0));   // the gutter, running
    }
    float aa = fwidth(n) * 1.5 + 0.01;
    float puddle = smoothstep(0.82 - aa, 0.82 + aa, n + low) * wet;
    // Drying unevenly: some stretches glossier than others.
    float dry = OLD_RoadNoise(float2(across / 3.0 + 40.0, along / 11.0));
    float lum = dot(albedo, float3(0.3, 0.55, 0.15));
    if (gravel)
    {
        albedo *= lerp(1.0, 0.68, wet);
        mat.x = lerp(mat.x, 0.62, wet);
        mat.z = lerp(mat.z, 0.3, wet);
    }
    else
    {
        // Wet blacktop darkens most; the painted lines, sealed, a little.
        albedo *= lerp(1.0, lerp(0.58, 0.84, saturate(lum * 2.5)), wet);
        mat.x = lerp(mat.x, 0.3 + 0.22 * dry, wet);
        mat.z = lerp(mat.z, 0.8 - 0.25 * dry, wet);
    }
    mat.y = lerp(mat.y, 0.02, wet);                  // water's reflectance face on
    albedo *= lerp(1.0, 0.8, puddle);
    mat.x = lerp(mat.x, 0.04, puddle);
    mat.z = lerp(mat.z, 1.0, puddle);
    slope *= 1.0 - puddle;
    return mat;
}

// The road's normal bent by its relief (slope: dh/duv, uv in metres). The road's mesh has no tangents, so the
// directions of uv's x and y on the surface come from how wp and uv change across the pixel.
float3 OLD_RoadBend(float3 N, float3 wp, float2 uv, float2 slope)
{
    float3 dp1 = ddx(wp), dp2 = ddy(wp);
    float2 du1 = ddx(uv), du2 = ddy(uv);
    float3 p2 = cross(dp2, N), p1 = cross(N, dp1);
    float side = dot(dp1, p2) < 0.0 ? -1.0 : 1.0;
    float3 tx = (p2 * du1.x + p1 * du2.x) * side;      // the way uv's x grows along the surface
    float3 ty = (p2 * du1.y + p1 * du2.y) * side;
    tx *= rsqrt(max(dot(tx, tx), 1e-12));
    ty *= rsqrt(max(dot(ty, ty), 1e-12));
    return normalize(N - slope.x * tx - slope.y * ty);
}

#endif
