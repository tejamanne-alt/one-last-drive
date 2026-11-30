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
//   _OLD_LandDetail   x rows, furrows and the close detail on (1 on every tier), y field edge ink, z rock strata, w unused
//   _OLD_CropLayer[8] x the ground photo under each crop (ComicGroundPhoto.cginc; -1 none)
//   _OLD_LandLayers   the photos of x the verges and margins, y lawns, z town lots, w gravel roads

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
float4 _OLD_CropLayer[8];
float4 _OLD_LandLayers;

#include "ComicGroundPhoto.cginc"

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

// Smooth value noise with its slope: x the value 0..1, yz its derivatives along p.
float3 OLD_ValueNoiseD(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float2 du = 6.0 * f * (1.0 - f);
    float a = OLD_LandHash(i);
    float b = OLD_LandHash(i + float2(1.0, 0.0));
    float c = OLD_LandHash(i + float2(0.0, 1.0));
    float d = OLD_LandHash(i + float2(1.0, 1.0));
    float k = a - b - c + d;
    return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y,
                  du.x * (b - a + k * u.y), du.y * (c - a + k * u.x));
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

// Grass as it is close by (owner, 29 Nov 2026: "Each and every ... grass ... should be cinematic and realistic"):
// blades in clumps, each clump leaning its own way, dark gaps between them and paler, drier tips; gone where a
// blade would be under a pixel or so. near: 1 close by, 0 far. Returns the colour; adds the clumps' relief to hg
// (the height's slope along g, metres per metre).
float3 OLD_GrassDetail(float3 base, float2 g, float near, inout float2 hg)
{
    // Blades: streaks a few centimetres wide and a hand long, each clump of them leaning its own way.
    float lean = OLD_ValueNoise(g / 1.3) * 6.2831853;
    float2 dir = float2(cos(lean), sin(lean));
    float2 q = float2(dot(g, dir), dot(g, float2(-dir.y, dir.x)));
    float bladeNear = saturate(1.5 - fwidth(q.y / 0.04) * 1.5) * near;
    float blades = OLD_ValueNoise(float2(q.x / 0.22, q.y / 0.04)) * 0.6 + OLD_ValueNoise(float2(q.x / 0.14, q.y / 0.025) + 9.1) * 0.4;
    // Clumps, small, and gentle shade between them (dark blotches a hand wide read as camouflage, 29 Nov 2026).
    float3 clump = OLD_ValueNoiseD(g / 0.2);
    float shade = lerp(1.0, 0.74 + 0.36 * clump.x, near);
    // Patches drier and paler, others still green: a verge is never one colour (on the phone it read as one flat tan,
    // 29 Nov 2026), but no hand-wide blotches either (camouflage, 29 Nov 2026).
    float dry = smoothstep(0.45, 0.8, OLD_ValueNoise(g / 2.3 + 3.3));
    float green = smoothstep(0.55, 0.82, OLD_ValueNoise(g / 0.9 + 1.7)) * (1.0 - dry);
    float3 hue = lerp(base, base * float3(1.16, 1.07, 0.8), dry);
    hue = lerp(hue, hue * float3(0.82, 1.06, 0.74), green * 0.7);
    float3 col = hue * shade * lerp(1.0, 0.76 + 0.5 * smoothstep(0.3, 0.8, blades), bladeNear);
    hg += clump.yz / 0.2 * 0.012 * near;
    return col;
}

// The ground's colour at a world position, and its normal bent by the ground's small relief (furrows and ridges,
// clods, grass clumps) for the light to rake across: a flat colour under a low sun read as paint (29 Nov 2026).
// mask: x the highway verge, y a lawn (farmyard), z town ground, w rough country. N: the surface's normal in, bent
// out (its y also says how steep: steep ground shows rock). ink: how much field-edge ink to lay over it.
float3 OLD_PaintGround(float3 wp, float4 mask, inout float3 N, out float ink)
{
    float up = N.y;
    float2 hg = float2(0.0, 0.0);           // the relief's slope along g (metres per metre)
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
    float fieldLayer = _OLD_CropLayer[0].x;
    float found = 0.0;
    [unroll]
    for (int i = 0; i < 8; i++)
    {
        float take = (found < 0.5 && id < _OLD_CropUpTo[i].x) ? 1.0 : 0.0;
        baseC = lerp(baseC, _OLD_CropBase[i], take);
        rowC = lerp(rowC, _OLD_CropRow[i], take);
        fieldLayer = lerp(fieldLayer, _OLD_CropLayer[i].x, take);
        found = max(found, take);
    }

    // The owner's photographs of the ground close by (ComicGroundPhoto.cginc; 29 Nov 2026: "use them effectively in
    // the demo levels"): how much of them shows here, and where their own rows lie along the field's.
    float2 gdx = ddx(g), gdy = ddy(g);
    float pnear = OLD_PhotoNear(max(abs(gdx.x) + abs(gdy.x), abs(gdx.y) + abs(gdy.y))) * _OLD_LandDetail.x;
    float photoOn = _OLD_GroundOn.x;
    float rowPhoto = (photoOn > 0.5 && fieldLayer > -0.5) ? _OLD_GroundTile[(int)max(fieldLayer, 0.0)].z : 0.0;
    float seed = OLD_ValueNoise(g / 4.3);

    // Rows the long way of the strip, drawn 1.6 times their real spacing (true to scale they melt into one colour
    // from a car's roof height), fading to their average where they'd be finer than a pixel or two. They are ridges
    // as much as colour: the low sun lights one side of each and shades the other.
    float spacing = max(baseC.w, 0.05) * 1.6;
    // A plough's rows aren't ruled lines (29 Nov 2026, "even the soil ... real and cinematic"): they wander a little
    // and rise and fall along their length.
    float wander = (OLD_ValueNoise(g / 9.0) - 0.5) * 0.45 + (OLD_ValueNoise(g / 2.6 + 4.1) - 0.5) * 0.12;
    float phase = lerp(g.x, g.y, stackV) / spacing + wander;
    float fw = fwidth(phase);
    float stripe = abs(frac(phase) - 0.5) * 2.0;
    float rowMask = smoothstep(0.2, 0.8, stripe);
    float rows = baseC.w > 0.01 ? 1.0 : 0.0;
    float rowAmp = rows * saturate(1.5 - fw * 1.3) * _OLD_LandDetail.x;
    rowAmp *= 1.0 - 0.75 * pnear * rowPhoto;     // close by, the photo's own rows and furrows take over
    float3 col = lerp(baseC.rgb, rowC.rgb, lerp(0.5, lerp(0.5, rowMask, 0.75), rowAmp) * rows);
    // (Ridges 6% of the spacing high: at 13% a sun 11 degrees up striped the fields like corduroy.)
    float rise = 0.6 + 0.8 * OLD_ValueNoise(g / 4.0 + 7.7);
    float ridge = -0.06 * rise * baseC.w * 3.14159265 / spacing * sin(phase * 6.2831853) * rowAmp;    // d(height)/d(across)
    // Dust settles pale on the crests, the furrows keep the darker soil.
    float crest = (0.5 + 0.5 * cos(phase * 6.2831853)) * rowAmp;
    float lum = dot(col, float3(0.3, 0.55, 0.15));
    col = lerp(col, lerp(col, float3(lum, lum, lum), 0.5) * 1.18, crest * 0.28);
    hg += lerp(float2(ridge, 0.0), float2(0.0, ridge), stackV);

    // Mottle: wet and dry patches, thin and thick growth, at several sizes, gentler than before (at 35% in two
    // sizes it read as camouflage).
    float mot = OLD_ValueNoise(g / 60.0) * 0.45 + OLD_ValueNoise(g / 17.0) * 0.35 + OLD_ValueNoise(g / 5.0) * 0.2;
    col *= 1.0 + (mot - 0.5) * 0.24 * rowC.w;
    if (baseC.w <= 0.01) col = lerp(col, rowC.rgb, smoothstep(0.6, 0.8, mot) * rowC.w * 0.8);
    col *= (0.95 + 0.08 * id) * (0.95 + 0.1 * OLD_ValueNoise(g / 190.0));

    // Close by, the soil itself: clods and grit, in colour and in relief; grass where the field has no rows. (Painted
    // where the photos don't reach: they take over close by.)
    float near = saturate(1.6 - fwidth(g.x / 0.12) * 2.0) * _OLD_LandDetail.x * (1.0 - 0.8 * pnear * photoOn);
    float3 clod = OLD_ValueNoiseD(g / 0.3);
    float grit = OLD_ValueNoise(g / 0.05);
    col *= 1.0 + ((clod.x - 0.5) * 0.22 + (grit - 0.5) * 0.12) * near;
    hg += clod.yz / 0.3 * 0.035 * near;
    // Pebbles: pale and dark stones scattered through the soil.
    float pebLight = smoothstep(0.86, 0.93, OLD_ValueNoise(g / 0.07 + 2.3));
    float pebDark = smoothstep(0.88, 0.95, OLD_ValueNoise(g / 0.06 + 8.9));
    float lumP = dot(col, float3(0.3, 0.55, 0.15));
    col = lerp(col, float3(lumP, lumP, lumP) * 1.45, pebLight * 0.6 * near * rows);
    col = lerp(col, col * 0.55, pebDark * 0.5 * near * rows);
    if (baseC.w <= 0.01) col = OLD_GrassDetail(col, g, near, hg);
    // The field's own ground in the photo, its rows along the field's (x along them, y across).
    if (saturate(mask.x) + saturate(mask.z) < 0.99)
    {
        float2 slopeF = float2(0.0, 0.0);
        bool turn = rowPhoto > 0.5 && stackV < 0.5;
        col = OLD_GroundPhoto(col, fieldLayer, turn ? g.yx : g, turn ? gdx.yx : gdx, turn ? gdy.yx : gdy, pnear, seed, slopeF);
        hg += turn ? slopeF.yx : slopeF;
    }

    // A grass margin round every field and an ink line at its edge, gone in the distance.
    float ew = fwidth(edge);
    float2 hgM = hg;
    float3 margin = OLD_GrassDetail(_OLD_LandMargin.rgb * (0.9 + 0.2 * mot), g, near, hgM);
    float inMargin = 1.0 - smoothstep(1.8, 2.6, edge);
    if (inMargin > 0.01) margin = OLD_GroundPhoto(margin, _OLD_LandLayers.x, g, gdx, gdy, pnear, seed, hgM);
    col = lerp(col, margin, inMargin);
    hg = lerp(hg, hgM, inMargin);
    ink = (1.0 - smoothstep(0.0, ew * 1.5 + 0.04, edge)) * saturate(2.0 - ew * 0.6) * _OLD_LandDetail.y;

    // Gravel section roads on the mile lines, with their mown verges and two wheel tracks.
    float mile = 4.0 * sec;
    float2 r = abs(g - round(g / mile) * mile);
    float roadDist = min(r.x, r.y);
    float gh = _OLD_LandGravel.w;
    float rw = fwidth(roadDist) + 0.02;
    float vergeBand = 1.0 - smoothstep(gh + 2.0, gh + 3.0, roadDist);
    float2 hgV = float2(0.0, 0.0);
    float3 roadVerge = OLD_GrassDetail(_OLD_LandVerge.rgb * (0.92 + 0.16 * mot), g, near, hgV);
    if (vergeBand > 0.01) roadVerge = OLD_GroundPhoto(roadVerge, _OLD_LandLayers.x, g, gdx, gdy, pnear, seed, hgV);
    col = lerp(col, roadVerge, vergeBand);
    hg = lerp(hg, hgV, vergeBand);
    float gravel = 1.0 - smoothstep(gh - rw, gh + rw, roadDist);
    float tracks = (1.0 - smoothstep(0.25, 0.45, abs(roadDist - 1.0))) * saturate(1.5 - rw * 2.0);
    float3 grav = _OLD_LandGravel.rgb * (0.94 + 0.12 * mot) * (1.0 - 0.16 * tracks) * (1.0 + (grit - 0.5) * 0.3 * near);
    float2 hgG = float2(0.0, 0.0);
    if (gravel > 0.01) grav = OLD_GroundPhoto(grav, _OLD_LandLayers.w, g, gdx, gdy, pnear, seed, hgG);
    col = lerp(col, grav, gravel);
    hg = lerp(hg, hg * 0.3 + hgG, gravel);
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
    float3 lot = _OLD_LandLot.rgb * (0.85 + 0.3 * mot);
    float2 hgT = float2(0.0, 0.0);
    if (town > 0.01) lot = OLD_GroundPhoto(lot, _OLD_LandLayers.z, g, gdx, gdy, pnear, seed, hgT);
    col = lerp(col, lot, town);
    float2 hgL = float2(0.0, 0.0);
    float3 lawn = OLD_GrassDetail(_OLD_LandLawn.rgb * (0.9 + 0.2 * mot), g, near * 0.6, hgL);
    if (mask.y > 0.01) lawn = OLD_GroundPhoto(lawn, _OLD_LandLayers.y, g, gdx, gdy, pnear, seed, hgL);
    col = lerp(col, lawn, saturate(mask.y));
    hg = lerp(hg, hgL, saturate(mask.y));
    float3 verge = _OLD_LandVerge.rgb * (1.0 + (mot - 0.5) * _OLD_LandVerge.w);
    verge = lerp(verge, verge * float3(1.2, 1.06, 0.72), smoothstep(0.5, 0.72, OLD_ValueNoise(g / 9.0)) * 0.7);
    // Close by, the grass itself (L1's and L10's dry verges): blades, clumps, straw patches (OLD_GrassDetail).
    float2 hgH = float2(0.0, 0.0);
    verge = OLD_GrassDetail(verge, g, near, hgH);
    if (mask.x > 0.01) verge = OLD_GroundPhoto(verge, _OLD_LandLayers.x, g, gdx, gdy, pnear, seed, hgH);
    float2 slab = abs(frac(g / 1.6) - 0.5) * 1.6;
    float joint = 1.0 - smoothstep(0.0, fwidth(g.x / 1.6) * 1.6 + 0.03, min(slab.x, slab.y));
    float3 pave = min(_OLD_LandLot.rgb * 1.3, 1.0) * (0.95 + 0.08 * mot) * (1.0 - 0.18 * joint);
    col = lerp(col, lerp(verge, pave, town), saturate(mask.x));
    hg = lerp(hg, hgH * (1.0 - town), saturate(mask.x));
    hg = lerp(hg, hgT, town * (1.0 - saturate(mask.y)) * (1.0 - saturate(mask.x)));     // the lot's own relief, not the pavement's
    ink *= 1.0 - saturate(mask.x + mask.y + mask.z);

    // The relief's slope, from the survey grid's axes back to the world's, bends the normal.
    float2 hw = float2(hg.x * c + hg.y * s, -hg.x * s + hg.y * c);
    N = normalize(N + float3(-hw.x, 0.0, -hw.y));
    return col;
}

#endif
