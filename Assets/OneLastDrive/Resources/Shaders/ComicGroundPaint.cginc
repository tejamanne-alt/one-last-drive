// One Last Drive: the land, painted per pixel from world position (ComicGround.shader).
//
// Plain HLSL with no Unity includes, so it can be compiled on its own (tools/shaders/check_ground.sh).
// The fields come from the same numbers as Landscape.FieldAt in Core/Land.cs: the survey grid turned by
// _OLD_LandGrid.xy, quarter-mile cells cut into one to three strips, a crop picked from the style's table, rows the
// long way of the strip, gravel section roads on the mile lines. Keep the two in step.
//
// Globals (set by LandPainter.Bind):
//   _OLD_LandGrid     x cos, y sin of the grid's turn, z the cell (402.336 m, a quarter mile), w the land's seed
//   _OLD_CropUpTo[8]  x: running share of the crop table (unused entries 2)
//   _OLD_CropBase[8]  rgb the crop's ground, w its row spacing in metres (0: no rows)
//   _OLD_CropRow[8]   rgb its rows or furrows, w how mottled it is
//   _OLD_LandVerge    rgb the mown verge along the highway and the farm roads, w the verge's mottle
//   _OLD_LandGravel   rgb a gravel farm road, w its half width
//   _OLD_LandMargin   rgb the grass strip round a field
//   _OLD_LandLawn     rgb a farmyard's or a house's lawn
//   _OLD_LandLot      rgb town ground: lots, yards, cinders
//   _OLD_LandWild     rgb rough country: scrub and rock (the buttes)
//   _OLD_LandDetail   x rows and furrows on (0 on the Low tier), y field edge ink, z rock strata, w unused

#ifndef OLD_GROUND_PAINT_INCLUDED
#define OLD_GROUND_PAINT_INCLUDED

float4 _OLD_LandGrid;
float4 _OLD_CropUpTo[8];
float4 _OLD_CropBase[8];
float4 _OLD_CropRow[8];
float4 _OLD_LandVerge;
float4 _OLD_LandGravel;
float4 _OLD_LandMargin;
float4 _OLD_LandLawn;
float4 _OLD_LandLot;
float4 _OLD_LandWild;
float4 _OLD_LandDetail;

// Dave Hoskins' hash without sine (Landscape.Hash12).
float OLD_LandHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_LandH(float a, float b, float salt)
{
    float seed = _OLD_LandGrid.w;
    return OLD_LandHash(float2(a + seed * 17.13 + salt * 3.7, b - seed * 7.71 + salt * 11.3));
}

// Smooth value noise, 0..1.
float OLD_ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = OLD_LandHash(i);
    float b = OLD_LandHash(i + float2(1.0, 0.0));
    float c = OLD_LandHash(i + float2(0.0, 1.0));
    float d = OLD_LandHash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// The ground's colour at a world position. mask: x the highway verge, y a lawn (farmyard), z town ground, w rough
// country. up: the surface normal's y (steep ground shows rock). ink: how much field-edge ink to lay over it.
float3 OLD_PaintGround(float3 wp, float4 mask, float up, out float ink)
{
    float c = _OLD_LandGrid.x;
    float s = _OLD_LandGrid.y;
    float sec = _OLD_LandGrid.z;
    float2 g = float2(wp.x * c - wp.z * s, wp.x * s + wp.z * c);

    // The field: its cell, its strip, its crop.
    float2 cell = floor(g / sec);
    float2 l = g - cell * sec;
    float stackV = OLD_LandH(cell.x, cell.y, 0.0) < 0.5 ? 1.0 : 0.0;
    float n = 1.0 + floor(OLD_LandH(cell.x, cell.y, 1.0) * 2.999);
    float w = sec / n;
    float across = lerp(l.x, l.y, stackV);
    float k = floor(across / w);
    float inStrip = across - k * w;
    float edge = min(min(l.x, sec - l.x), min(l.y, sec - l.y));
    edge = min(edge, min(inStrip, w - inStrip));
    float id = OLD_LandH(cell.x * 4.0 + k * (1.0 - stackV), cell.y * 4.0 + k * stackV, 2.0);

    float4 baseC = _OLD_CropBase[0];
    float4 rowC = _OLD_CropRow[0];
    float found = 0.0;
    [unroll]
    for (int i = 0; i < 8; i++)
    {
        float take = (found < 0.5 && id < _OLD_CropUpTo[i].x) ? 1.0 : 0.0;
        baseC = lerp(baseC, _OLD_CropBase[i], take);
        rowC = lerp(rowC, _OLD_CropRow[i], take);
        found = max(found, take);
    }

    // Rows the long way of the strip, drawn 2.2 times their real spacing (true to scale they melt into one colour
    // from a car's roof height: a comic draws them bolder), fading to their average where they'd be finer than a
    // pixel or two.
    float spacing = max(baseC.w, 0.05) * 2.2;
    float phase = lerp(g.x, g.y, stackV) / spacing;
    float fw = fwidth(phase);
    float stripe = abs(frac(phase) - 0.5) * 2.0;
    float rowMask = smoothstep(0.3, 0.7, stripe);
    float rowAmp = baseC.w > 0.01 ? saturate(1.5 - fw * 1.3) * _OLD_LandDetail.x : 0.0;
    float3 col = lerp(baseC.rgb, rowC.rgb, lerp(0.5, rowMask, rowAmp) * (baseC.w > 0.01 ? 1.0 : 0.0));

    // Mottle: wet and dry patches, thin and thick growth.
    float mot = OLD_ValueNoise(g / 23.0) * 0.6 + OLD_ValueNoise(g / 6.5) * 0.4;
    col *= 1.0 + (mot - 0.5) * 0.35 * rowC.w;
    if (baseC.w <= 0.01) col = lerp(col, rowC.rgb, smoothstep(0.55, 0.75, mot) * rowC.w);
    col *= 0.93 + 0.12 * id;

    // A grass margin round every field and an ink line at its edge, gone in the distance.
    float ew = fwidth(edge);
    col = lerp(col, _OLD_LandMargin.rgb * (0.9 + 0.2 * mot), 1.0 - smoothstep(1.8, 2.6, edge));
    ink = (1.0 - smoothstep(0.0, ew * 1.5 + 0.04, edge)) * saturate(2.0 - ew * 0.6) * _OLD_LandDetail.y;

    // Gravel section roads on the mile lines, with their mown verges and two wheel tracks.
    float mile = 4.0 * sec;
    float2 r = abs(g - round(g / mile) * mile);
    float roadDist = min(r.x, r.y);
    float gh = _OLD_LandGravel.w;
    float rw = fwidth(roadDist) + 0.02;
    float vergeBand = 1.0 - smoothstep(gh + 2.0, gh + 3.0, roadDist);
    col = lerp(col, _OLD_LandVerge.rgb * (0.92 + 0.16 * mot), vergeBand);
    float gravel = 1.0 - smoothstep(gh - rw, gh + rw, roadDist);
    float tracks = (1.0 - smoothstep(0.25, 0.45, abs(roadDist - 1.0))) * saturate(1.5 - rw * 2.0);
    float3 grav = _OLD_LandGravel.rgb * (0.94 + 0.12 * mot) * (1.0 - 0.16 * tracks);
    col = lerp(col, grav, gravel);
    ink *= 1.0 - vergeBand;

    // Rough country: scrub and rock, with strata on the steep sides.
    float3 wild = _OLD_LandWild.rgb * (0.85 + 0.3 * mot);
    float steep = 1.0 - smoothstep(0.6, 0.85, up);
    float strata = frac(wp.y / 3.4 + OLD_ValueNoise(g / 40.0) * 0.6);
    float band = smoothstep(0.0, 0.08, strata) * (1.0 - smoothstep(0.86, 0.94, strata));
    wild = lerp(wild, wild * lerp(0.72, 1.08, band), steep * _OLD_LandDetail.z);
    float wildAmt = saturate(max(mask.w, steep * mask.w * 2.0));
    col = lerp(col, wild, wildAmt);
    ink *= 1.0 - wildAmt;

    // What the view laid over the fields: town ground (lots and cinders), the lawns on it, and the highway's own
    // verge: mown grass gone to straw in patches out in the country, a concrete pavement in its slabs in a town.
    float town = saturate(mask.z);
    col = lerp(col, _OLD_LandLot.rgb * (0.85 + 0.3 * mot), town);
    col = lerp(col, _OLD_LandLawn.rgb * (0.9 + 0.2 * mot), saturate(mask.y));
    float3 verge = _OLD_LandVerge.rgb * (1.0 + (mot - 0.5) * _OLD_LandVerge.w);
    verge = lerp(verge, verge * float3(1.2, 1.06, 0.72), smoothstep(0.5, 0.72, OLD_ValueNoise(g / 9.0)) * 0.7);
    // Close by, the grass itself: tufts with dark gaps between and straw tips (L1's and L10's dry verges), gone
    // where a tuft would be under a couple of pixels.
    float tuft = OLD_ValueNoise(g / 0.42) * 0.6 + OLD_ValueNoise(g * float2(1.0 / 0.11, 1.0 / 0.3)) * 0.4;
    float tuftAmp = saturate(1.6 - fwidth(g.x / 0.42) * 2.0) * _OLD_LandDetail.x;
    verge *= lerp(1.0, 0.62 + 0.62 * smoothstep(0.25, 0.75, tuft), tuftAmp);
    float2 slab = abs(frac(g / 1.6) - 0.5) * 1.6;
    float joint = 1.0 - smoothstep(0.0, fwidth(g.x / 1.6) * 1.6 + 0.03, min(slab.x, slab.y));
    float3 pave = min(_OLD_LandLot.rgb * 1.3, 1.0) * (0.95 + 0.08 * mot) * (1.0 - 0.18 * joint);
    col = lerp(col, lerp(verge, pave, town), saturate(mask.x));
    ink *= 1.0 - saturate(mask.x + mask.y + mask.z);
    return col;
}

#endif
