// One Last Drive: the land, painted per pixel from world position (ComicGround.shader).
//
// Plain HLSL with no Unity includes, so it can be compiled on its own (tools/shaders/check_ground.sh).
// The fields come from the same numbers as Landscape.FieldAt in Core/Land.cs: the survey grid turned by
// _OLD_LandGrid.xy, quarter-mile cells cut into one to three strips, a crop picked from the style's table, rows the
// long way of the strip, gravel section roads on the mile lines; in open desert, patches by a smooth noise and no
// field edges or roads. Keep the two in step.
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
//   _OLD_LandLot      rgb town ground: lots, yards, cinders; w 1 on a page with a city (its streets: OLD_PaintCity)
//   _OLD_LandWild     rgb rough country: scrub and rock (the buttes); w 1 where it is rock and scrub country (the red
//                     plains, the desert, the coast), 0 where it is only a river's banks and bluffs in farm country
//                     (Landscape.WildScrub)
//   _OLD_LandSand     rgb a sea's beach, dry; w the sea's level (-10000: no sea)
//   _OLD_LandDetail   x rows, furrows and the close detail on (1 on every tier), y field edge ink, z rock strata,
//                     w open land (Landscape.Open: no fields or farm roads; scrub dotted over the ground): 1 the
//                       desert's bare ground, 2 the coast's dry grass (Landscape.OpenKind)
//   _OLD_CropLayer[8] x the ground photo under each crop (ComicGroundPhoto.cginc; -1 none), y how much of it stands up
//                       (Crops.Stands: the light through it, OLD_GrassThrough)
//   _OLD_LandLayers   the photos of x the verges and margins, y lawns, z town lots, w gravel roads
//   _OLD_Frontage     a town's frontage on the highway (Landscape.Frontage, OLD_PaintFrontage): x the curb and y the
//                     front row, metres from the centre line; z the style, 0 the Midwest's, 1 adobe, 2 the coast's;
//                     w 0 no towns, 1 towns, 2 a downtown
//   _OLD_Channel      a concrete channel the main road runs down (Landscape.Channel, OLD_PaintChannel): x and y from and
//                     to along the main road (x = y: none), z its walls' toe, metres from the centre line, w its banks' height
//   _OLD_ChannelBank  its banks (Landscape.ChannelBank), metres from the centre line: x the rim where deepest, y and z
//                     the river path's edges, w where the town begins
//   _OLD_LandCap      an escarpment's cap rock (Landscape.Cap, OLD_PaintRock): x the high plain's level, the bed's top;
//                     y its depth (0: none); z the low plain's level; w the way its face looks, radians from north
//   _OLD_LandWash     the desert's dry washes (Landscape.WashParams, OLD_Wash): xy their run on the grid, z the spacing
//                     between them (0: none), w the land's seed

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
float4 _OLD_LandSand;
float4 _OLD_LandDetail;
float4 _OLD_CropLayer[8];
float4 _OLD_LandLayers;
float4 _OLD_Frontage;
float4 _OLD_Channel;
float4 _OLD_ChannelBank;
float4 _OLD_LandCap;
float4 _OLD_LandWash;

#include "ComicGroundPhoto.cginc"
#include "ComicChannelPaint.cginc"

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

// Open country's patch number at a grid point g (Landscape.OpenPatch, the same sum): a noise 230 m across pushed about
// by two finer ones, 75 and 19 m across, so a patch's edge wanders and frays (unwarped, page 9's land read as a map of
// ovals from the high camera; 15 Dec 2026).
float OLD_OpenPatch(float2 g, float landSeed)
{
    float2 w = (float2(OLD_ValueNoise(g / 75.0 + float2(3.1, 0.0)), OLD_ValueNoise(g / 75.0 + float2(0.0, 5.3))) - 0.5) * 0.44
             + (float2(OLD_ValueNoise(g / 19.0 + float2(0.0, 7.7)), OLD_ValueNoise(g / 19.0 + float2(1.9, 0.0))) - 0.5) * 0.12;
    return OLD_ValueNoise(float2(g.x / 230.0 + landSeed * 1.7, g.y / 230.0 - landSeed * 2.3) + w);
}

// The desert's dry washes at grid point g (Landscape.WashAt, the same sum): x the bed, y the banks, z metres from its
// middle across (signed), w its bed's half width. Across them they lie a spacing apart, swayed together by a noise 600 m
// long, then each meanders on its own (150 m and 40 m, salted by which wash it is), its banks ragged every few metres;
// along each, its width (1 to 14 m) and whether it runs at all change. (From page 8's high camera the floor was one even
// orange sheet dotted evenly with bushes; then, with one sway for all, the washes ran side by side as even grey dirt
// roads; preview, 16 Dec 2026.) soft: how far the bed's edge blurs either side, metres (Core's 0.5; more where a pixel
// is wider, so a far one fades, not flickers).
float4 OLD_Wash(float2 g, float soft)
{
    float sp = _OLD_LandWash.z, ca = _OLD_LandWash.x, sa = _OLD_LandWash.y;
    float u = (-g.x * sa + g.y * ca) / sp, v = g.x * ca + g.y * sa;
    float t0 = u + 0.7 * (OLD_ValueNoise(float2(v / 600.0 + _OLD_LandWash.w * 1.3, u * 0.3)) - 0.5);
    float idx = floor(t0 + 0.5);
    float wig = 0.44 * (OLD_ValueNoise(float2(v / 150.0 + 5.1, idx * 3.7)) - 0.5) + 0.1 * (OLD_ValueNoise(float2(v / 40.0 + 9.2, idx * 5.3)) - 0.5);
    float across = (t0 - idx - wig) * sp;
    float run = smoothstep(0.3, 0.5, OLD_ValueNoise(float2(v / 900.0 + 7.3, idx * 2.1 + 3.9)));
    float side = across > 0.0 ? 7.0 : 0.0;
    float rag = 1.6 * (OLD_ValueNoise(float2(v / 14.0 + 4.4, idx * 2.9 + side)) - 0.5) + 0.6 * (OLD_ValueNoise(float2(v / 4.5 + 2.2, idx * 3.1 + side)) - 0.5);
    float hw = (0.8 + 4.5 * smoothstep(0.3, 0.7, OLD_ValueNoise(float2(v / 380.0 + 2.7, idx * 1.7 + 0.5)))
              + 2.5 * smoothstep(0.3, 0.7, OLD_ValueNoise(float2(v / 110.0 + 6.1, idx * 4.3))) + rag) * run;
    float a = abs(across);
    float bed = (1.0 - smoothstep(hw - soft, hw + soft, a)) * smoothstep(0.2, 0.6, run);
    float bank = run * (1.0 - smoothstep(hw + 1.0, hw + 14.0, a)) * (1.0 - bed);
    return float4(bed, bank, across, hw);
}

// Open country's scrub close by (the desert's creosote and bursage; on the coast, chaparral): one bush to a cell,
// anywhere in the middle of it, its own size, a ragged edge; thick in stands and thin in clearings, as a slow noise
// says how many cells have one. Each a ball of leaves standing on the ground, seen and lit as one: it hides the ground
// behind it, it is lit on the sun's side, and it casts its shadow. (It was a value noise cut at its middle, whose
// islands join into a maze: from the high camera page 8's desert was leopard print, dark blotches metres across with
// hard edges; Unity batch82, 15 Dec 2026. Flat dark discs in the middle of every cell then read as polka dots, and
// with a shadow beside them as pits: nothing said they stood up off the ground.)

// The scrub's cell (metres), how far a bush may stand from its cell's middle (a share of the cell), its size, and the
// longest slant (metres along g per metre up) a bush can be seen or lit along. A bush's edge is at most 0.85 m * size
// * 1.21 (its rag) from its foot; seen along a slant p from g its foot is within that * sqrt(1 + p^2) of g plus p times
// its middle's height, which is 0.575 m * size give or take 0.275; so the four cells nearest that place hold every
// bush that can cover or shade g as long as the slant is no longer than this (its foot at least (1 - jitter) * cell
// short of the next cell but one).
float4 OLD_ScrubCell(float grassy)
{
    return float4(lerp(2.6, 2.1, grassy), lerp(0.25, 0.2, grassy), lerp(1.0, 1.1, grassy), lerp(1.2, 0.75, grassy));
}

// One bush, in cell c, seen from g along slant p (toward the camera or the sun, metres along g per metre up): x how
// much the ray from g passes through it (its edge softened over a pixel), yzw where it first meets it (from the
// bush's middle, in its radii: the leaves' normal there; xy along g, z up). thr: the share of cells with a bush;
// rag: its edge pushed in and out; px: a pixel's footprint on the ground.
float4 OLD_ScrubBush(float2 g, float2 c, float4 k, float thr, float2 p, float rag, float px)
{
    float h1 = OLD_LandHash(c + 11.1), h2 = OLD_LandHash(c * 1.7 - 5.3);
    float h3 = frac((h1 + h2) * 43.7), u = frac(h1 * 17.9 + h2 * 5.3);
    float2 at = (c + 0.5 + (float2(h1, h2) - 0.5) * 2.0 * k.y) * k.x;
    // Many small, a few big: 0.3 to 0.85 m round; where the share is over one and a half (a wash's banks), most big.
    // (Near the share's cut a bush grows smaller rather than being cut in two by it.)
    float r = max((0.3 + 0.55 * lerp(u * u, sqrt(u), saturate(thr * 2.0 - 3.0))) * k.z * smoothstep(h3, h3 + 0.12, thr), 0.01);
    // The ray (g + p z, z) nearest the bush's middle (at, r), and how far off it passes, in radii.
    float3 v = float3(p, 1.0);
    float z = dot(float3(at - g, r), v) / dot(v, v);
    float3 off = float3(g + p * z - at, z - r) / r;
    off.xy /= rag;
    float e = length(off);
    float soft = min(px / r, 0.4) * 0.75 + 0.03;
    // (A ray that would meet it only below the ground, z < 0, passes it by. One under eight pixels across fades out, gone
    // at four: the print inks a dark speck that small solid.)
    return float4((1.0 - smoothstep(1.0 - 2.0 * soft, 1.0, e)) * step(0.0, z) * saturate(r / px * 0.5 - 1.0),
                  off + normalize(v) * sqrt(max(1.0 - e * e, 0.0)));
}

// A slant toward the camera or the sun (dir: xy along g, z up), cut to the longest the cells allow (OLD_ScrubCell).
float2 OLD_ScrubSlant(float4 k, float3 dir)
{
    float2 p = dir.xy / max(dir.z, 0.05);
    return p * min(1.0, k.w / max(length(p), 1e-4));
}

// The scrub at g: x how much bush covers it, y how much of their shadow, z how far up the bush it sees (0 at its
// foot, 1 its top); slope: the leaves' slope where it does (metres per metre along g, for the light). grassy: the coast's
// chaparral, shoulder to shoulder, not the desert's creosote metres apart. thr: the share of cells with a bush.
// view, sun: toward the camera and the sun (xy along g, z up). px: a pixel's footprint on the ground.
float3 OLD_Scrub(float2 g, float grassy, float thr, float3 view, float3 sun, float px, out float2 slope)
{
    float4 k = OLD_ScrubCell(grassy);
    float mid = 0.575 * k.z;
    float rag = 0.85 + 0.3 * OLD_ValueNoise(g / 0.35 + 6.1) + 0.12 * (OLD_ValueNoise(g / 0.09 + 2.7) - 0.5) * saturate(1.5 - px / 0.06);
    // What the camera sees at g: the bush it meets first (the most of it), else the ground.
    float2 p = OLD_ScrubSlant(k, view);
    float2 c = floor((g + p * mid) / k.x - 0.5);
    float4 best = OLD_ScrubBush(g, c, k, thr, p, rag, px);
    float4 b = OLD_ScrubBush(g, c + float2(1.0, 0.0), k, thr, p, rag, px);
    best = b.x > best.x ? b : best;
    b = OLD_ScrubBush(g, c + float2(0.0, 1.0), k, thr, p, rag, px);
    best = b.x > best.x ? b : best;
    b = OLD_ScrubBush(g, c + float2(1.0, 1.0), k, thr, p, rag, px);
    best = b.x > best.x ? b : best;
    slope = -best.yz / max(best.w, 0.25);
    // Whether a bush stands between g and the sun.
    float shade = 0.0;
    if (sun.z > 0.0)
    {
        float2 q = OLD_ScrubSlant(k, sun);
        float2 cs = floor((g + q * mid) / k.x - 0.5);
        shade = max(max(OLD_ScrubBush(g, cs, k, thr, q, rag, px).x, OLD_ScrubBush(g, cs + float2(1.0, 0.0), k, thr, q, rag, px).x),
                    max(OLD_ScrubBush(g, cs + float2(0.0, 1.0), k, thr, q, rag, px).x, OLD_ScrubBush(g, cs + float2(1.0, 1.0), k, thr, q, rag, px).x));
        shade *= saturate(sun.z * 8.0);
    }
    return float3(best.x, shade, saturate(best.w * 0.5 + 0.5));
}

// The share of the ground under the scrub's bushes (x) and their shadows (y), seen from straight above (a bush
// 0.82 m^2 on average, its shadow 0.92 m wide by its slant beyond it): what the bushes fade to where they would be
// a few pixels across.
float2 OLD_ScrubShare(float grassy, float thr, float3 sun)
{
    float4 k = OLD_ScrubCell(grassy);
    float n = saturate(thr) * 0.95 * k.z / (k.x * k.x);
    return n * float2(0.82 * k.z, 0.92 * 0.575 * k.z * length(OLD_ScrubSlant(k, sun)) * saturate(sun.z * 8.0));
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

// One side of the rock's vertical detail, seen along one world axis: h runs across the face, y up it. Returns x the
// desert varnish (dark streaks hanging from a bed's top), y a joint (a vertical crack), z the talus' rills, w the
// tone of the block between two joints (0 to 1), each faded to its average where it would be under a couple of
// pixels (fh: a pixel's width along h, in metres).
float4 OLD_RockFace(float h, float y, float fh)
{
    float hang = frac(y / 9.0 + OLD_ValueNoise(float2(h / 23.0, 1.7)) * 0.8);    // 0 at a bed's top, down to 1 at its foot
    float streak = smoothstep(0.52, 0.78, OLD_ValueNoise(float2(h / 1.6, y / 30.0)));
    streak = lerp(streak, 0.25, saturate(fh / 0.6 - 0.5));
    float varnish = streak * smoothstep(0.3, 0.75, OLD_ValueNoise(float2(h / 8.0, y / 14.0 + 5.1))) * (1.0 - hang * 0.6);
    // Joints as sandstone splits: unevenly, 1 to 14 m apart, each its own width, near plumb, running down through a
    // few beds and stopping; the blocks between them weathered a shade apart. (Every 7.5 m and all alike, they drew as
    // the seams of a board fence along page 8's canyon; preview, 15 Dec 2026.) Each 5 m along the wall may hold one.
    float hw = h + 2.2 * OLD_ValueNoise(float2(h / 31.0, y / 40.0 + 2.2));          // (it wandered 5 m over a cliff)
    float k0 = floor(hw / 5.0);
    float d = 1e3, kj = k0, wj = 0.1, left = -1e3, kl = k0 - 3.0;
    [unroll] for (int i = -2; i <= 1; i++)
    {
        float k = k0 + i;
        float at = (k + 0.1 + 0.8 * OLD_LandH(k, 3.0, 12.0)) * 5.0;
        if (OLD_LandH(k, 3.0, 11.0) < 0.72)
        {
            if (abs(hw - at) < d) { d = abs(hw - at); kj = k; wj = 0.05 + 0.17 * OLD_LandH(k, 3.0, 13.0); }
            if (at <= hw && at > left) { left = at; kl = k; }
        }
    }
    float crack = (1.0 - smoothstep(wj, wj + fh * 1.5, d)) * smoothstep(0.35, 0.55, OLD_ValueNoise(float2(kj * 3.1, y / 11.0)));
    crack *= saturate(0.5 / fh - 0.6);
    float block = lerp(0.5, OLD_LandH(kl, 4.0, 14.0), saturate(2.0 / fh - 0.5));
    float rill = (OLD_ValueNoise(float2(h / 1.3, y / 14.0)) - 0.5) * saturate(0.6 / fh - 0.4)
               + (OLD_ValueNoise(float2(h / 5.0, y / 40.0)) - 0.5) * 0.7;
    return float4(varnish, crack, rill, block);
}

// Rough country's rock, the buttes', the mesas' and the canyon's, painted by how steep it is (owner, 14 Dec 2026:
// "Improve the landscape art for all the levels ... Don't miss the details of each asset"):
//   cliffs (the cap rock, near sheer): paler, in beds of uneven thickness, 2 to 8 m, graded into each other and
//     thinning along the wall; cut by vertical joints; desert varnish hanging in dark streaks from the beds' tops;
//   talus (the slope under a cliff): darker and redder, rilled straight down, dotted with scrub;
//   ledges, tops and the apron at a wall's foot: red ground with the same scrub, so the rock's ground runs on
//   into the slope without a seam. (The desert floor's own patches, a few hundred metres across, run up the walls
//   in hard-edged blocks of red, olive and cream: not used here.)
// A vertical streak has to run straight down whichever way the wall faces, so the face's detail is worked out along
// x and along z and blended by the way the face is turned. Until 14 Dec 2026 the rock was one colour in faint bands,
// and the canyon's walls read as orange plasticine. (Before that a hard dark ledge every 3.4 m drew as contour lines
// ruled across every butte, Unity check of page 8.) fw: a pixel's size in metres along x, y and z, taken by the caller
// (a derivative inside a branch is undefined on some phones' GPUs). scrub: 1 the scrub drawn, 0 none (a river's bank).
float3 OLD_PaintRock(float3 wp, float2 g, float3 N, float mot, float foot, float3 fw, float scrub)
{
    float up = N.y;
    float3 base = _OLD_LandWild.rgb * (0.85 + 0.3 * mot);
    float cliff = 1.0 - smoothstep(0.42, 0.62, up);
    float talus = (1.0 - smoothstep(0.72, 0.9, up)) * (1.0 - cliff);
    // An escarpment (_OLD_LandCap; page 6's caprock, the Llano Estacado's edge over the plain below): its cap a bed of
    // caliche, chalk white beside the red, its top quarter; under it the red slopes rilled straight down however gently
    // they fall, the banks between the switchbacks too. A bed lies at the one height wherever the face is, wavering a
    // metre or two (a metre left its foot ruled straight along the rim). (Until 15 Dec 2026 the face was the buttes' red ground and scrub, one flat red from the road at night;
    // preview, 6:3800.) Not on the level: a rill along x or z across flat ground is a stripe.
    float cap = 0.0, capFoot = 0.0, scarp = 0.0;
    if (_OLD_LandCap.y > 0.0)
    {
        capFoot = _OLD_LandCap.x - _OLD_LandCap.y + 2.4 * (OLD_ValueNoise(g / 45.0) - 0.5) + 0.9 * (OLD_ValueNoise(g / 9.0 + 2.6) - 0.5);
        float soft = 0.3 + fw.y;
        cap = smoothstep(capFoot - soft, capFoot + soft, wp.y) * (1.0 - smoothstep(_OLD_LandCap.x + 0.5, _OLD_LandCap.x + 3.0, wp.y));
        scarp = smoothstep(_OLD_LandCap.z + 1.0, _OLD_LandCap.z + 5.0, wp.y) * (1.0 - cap);
        talus = max(talus, scarp * (1.0 - smoothstep(0.95, 0.995, up)) * (1.0 - cliff));
    }

    // Scrub in loose clusters (dark olive, as frame 8's), most bushes small and a few a metre and a half across, each
    // its own depth of shade; where a bush would be under a few pixels, its share of the ground. (All one size and
    // shade, near one to a 2.4 m square, the talus under page 8's cliffs was spotted like a leopard; preview,
    // 15 Dec 2026.)
    float thick = smoothstep(0.35, 0.8, OLD_ValueNoise(g / 19.0 + 4.4));
    float2 cell = floor(g / 2.4);
    float2 hc = float2(OLD_LandH(cell.x, cell.y, 5.0), OLD_LandH(cell.x, cell.y, 6.0));
    float rs = OLD_LandH(cell.x, cell.y, 7.0);
    float r = 0.22 + 0.62 * rs * rs;
    float dist = length(g - (cell + 0.12 + 0.76 * hc) * 2.4);
    float aa = foot * 0.75 + 0.05;
    float bush = (1.0 - smoothstep(r - aa, r + aa, dist)) * step(OLD_LandH(cell.x, cell.y, 8.0), thick * thick * 0.75)
               * (0.5 + 0.5 * OLD_LandH(cell.x, cell.y, 9.0));
    bush = lerp(bush, 0.06 * thick, saturate(foot / 0.3 - 0.5)) * scrub;
    float3 ground = lerp(base, base * float3(0.5, 0.56, 0.42), bush * 0.85 * (1.0 - cliff));
    if (cliff + talus + cap + scarp < 0.01) return ground;

    // The beds, dipping gently across the country.
    float bedY = wp.y + 5.0 * OLD_ValueNoise(g / 70.0);
    float fy = max(fw.y, 1e-3);
    float lens = (g.x + g.y) / 160.0;
    float bed = (OLD_ValueNoise(float2(bedY / 5.0, lens)) - 0.5) * saturate((5.0 / fy - 2.0) / 3.0)
              + (OLD_ValueNoise(float2(bedY / 1.9, lens + 7.3)) - 0.5) * 0.5 * saturate((1.9 / fy - 2.0) / 3.0);

    float2 w2 = N.xz * N.xz;
    float wz = w2.x / max(w2.x + w2.y, 1e-4);         // a face turned to x runs along z
    float4 fx = OLD_RockFace(wp.x, bedY, max(fw.x, 1e-3));
    float4 fz = OLD_RockFace(wp.z + 311.0, bedY, max(fw.z, 1e-3));
    float4 face = lerp(fx, fz, wz);
    // Joints and their blocks from the one projection the face is turned to, crossing over between 40 and 50 degrees:
    // blended evenly, a wall at 45 degrees took both sets, and its face was scored with crossed arcs (preview, page 8
    // at 2600 m, once the cap rock stood flat, 15 Dec 2026).
    // Only on faces within about 20 degrees of sheer: a joint runs along x or z, so on a sloping face turned partly
    // aside it ran slantwise, in long diagonal stripes (preview, page 8's lower walls, 15 Dec 2026). On a real slope
    // the joints are under the scree anyway.
    float2 pick = float2(smoothstep(0.4, 0.6, 1.0 - wz), smoothstep(0.4, 0.6, wz)) * (1.0 - smoothstep(0.2, 0.36, up));
    face.yw = fx.yw * pick.x + fz.yw * pick.y + float2(0.0, 0.5) * (1.0 - pick.x - pick.y);

    // Cliff: buff sandstone over the red (a little paler and less orange than the slope), its beds cream and rust by
    // turns, then the joints and the varnish. (The walls drew pale cream in the Unity tour of 14 Dec 2026, where frame
    // 8's cliffs are warm orange-red. Toning them down here didn't cure it: the land's colours were reaching Unity's
    // shaders unconverted, ComicMaterials.Linear.)
    float lum = dot(base, float3(0.3, 0.59, 0.11));
    float3 rock = lerp(base, lum * float3(1.2, 1.0, 0.8), 0.2) * 1.12;
    rock *= 1.0 + 0.3 * bed * _OLD_LandDetail.z;
    rock = lerp(rock, rock * float3(1.06, 1.08, 1.14), saturate(bed * 3.0) * _OLD_LandDetail.z);
    rock *= (1.0 + 0.16 * (face.w - 0.5)) * (1.0 - 0.38 * face.y);
    rock = lerp(rock, base * float3(0.42, 0.36, 0.36), face.x * 0.75);
    // Talus: the red slope under it, darker and redder, rilled straight down.
    float3 slope = ground * float3(0.97, 0.84, 0.82) * (1.0 + 0.45 * face.z) * (1.0 + 0.18 * bed * _OLD_LandDetail.z);
    float3 col = lerp(lerp(ground, slope, talus), rock, cliff);
    if (cap + scarp < 0.01) return col;

    // The red beds under the cap (the Dockum's mudstones): brick red and maroon by turns with paler sandy beds between,
    // a metre to five thick and wavering, soft-edged (hard ones rule contour lines across a slope); gullies 8 m or so
    // apart running down the face the way it looks (x/z streaks ran slantwise across the banks), dark in their own
    // shadow between paler ribs; and dry grass in patches 30 m across on the ground between, so the slopes don't read
    // as one sheet of red sand (preview by day, 6:3800, 15 Dec 2026).
    float2 dn = float2(sin(_OLD_LandCap.w), cos(_OLD_LandCap.w));
    float gn = OLD_ValueNoise(float2(dot(wp.xz, float2(-dn.y, dn.x)) / 8.0, dot(wp.xz, dn) / 70.0 + 5.3));
    float steep = 1.0 - smoothstep(0.95, 0.995, up);
    float gully = smoothstep(0.52, 0.74, gn) * steep, rib = smoothstep(0.42, 0.24, gn) * steep;
    float sandy = smoothstep(0.08, 0.3, bed), mud = smoothstep(-0.06, -0.28, bed);
    float patch = smoothstep(0.48, 0.74, OLD_ValueNoise(g / 28.0 + 9.7)) * (1.0 - cliff);
    float3 beds = lerp(float3(1.0, 1.0, 1.0), float3(1.35, 1.25, 1.12), sandy * 0.9) * lerp(float3(1.0, 1.0, 1.0), float3(0.72, 0.6, 0.62), mud * 0.8);
    float3 worn = col * beds * (1.0 - 0.55 * gully) * (1.0 + 0.12 * rib);
    col = lerp(col, lerp(worn, worn * float3(0.6, 0.7, 0.42), patch * 0.85), scarp);

    // The cap: caliche in nodular beds with darker seams between, pitted, split by the joints where sheer; a shadow
    // under its lip; and the slope's top few metres under it streaked pale with the rubble washed down the rills.
    float3 caliche = lum * float3(2.05, 1.95, 1.72) * (0.92 + 0.16 * OLD_ValueNoise(g / 3.0)) * (1.0 + 0.35 * bed * _OLD_LandDetail.z);
    caliche *= (1.0 + 0.16 * (face.w - 0.5)) * (1.0 - 0.38 * face.y * cliff);
    float below = capFoot - wp.y;
    float lip = (1.0 - smoothstep(0.0, 0.7 + 2.0 * fw.y, below)) * step(0.0, below);
    float wash = (1.0 - smoothstep(0.0, 7.0, below)) * step(0.0, below) * saturate(0.45 + 1.2 * face.z);
    col *= 1.0 - 0.3 * lip;
    col = lerp(col, caliche * 0.7, wash * 0.45);
    return lerp(col, caliche, cap);
}

// The sea's beach (RiverDef.ShoreRise: 3 m over the water at its back, BeachRise; page 9's Santa Monica, where grass and
// cottonwoods ran to the water's edge until 14 Dec 2026): pale dry sand, mottled, wind-rippled close by; a line of dry
// weed and shells at the high-water mark; darker, smooth wet sand where the swash runs up, out wet for the caller to
// make a mirror of (the swash's film of water holds the sky: the wet band read as flat mauve paint from the pier, 14 Dec
// 2026). h: metres over the water.
float3 OLD_PaintSand(float2 g, float h, float mot, float near, inout float2 hg, out float wet)
{
    float3 dry = _OLD_LandSand.rgb * (0.93 + 0.14 * mot) * (0.96 + 0.08 * OLD_ValueNoise(g / 1.3));
    float ph = (g.y + 1.6 * OLD_ValueNoise(g / 7.0)) / 0.5 * 6.2831853;     // ripples half a metre apart, wavering
    dry *= 1.0 + 0.06 * sin(ph) * near;
    float2 rip = float2(0.0, 0.1 * cos(ph) * near);
    wet = 1.0 - smoothstep(0.3, 0.75, h + 0.15 * OLD_ValueNoise(g / 9.0));
    float wrack = 1.0 - smoothstep(0.0, 0.1, abs(h - 0.95 - 0.2 * OLD_ValueNoise(g / 15.0)));
    // (In clumps a few metres long, soft-edged: 0.8 m blobs read as a line of handwriting from above, 14 Dec 2026.)
    dry *= 1.0 - 0.22 * wrack * smoothstep(0.3, 0.7, OLD_ValueNoise(g / 2.5)) * (0.7 + 0.3 * OLD_ValueNoise(g / 0.7));
    // What a low sun picks out across the beach from a car's height, where the sand was one flat sheet (Unity check,
    // 14 Dec 2026): sand trodden into hummocks a few metres across, churned greyer in patches; the last tide's sand
    // still damp below the wrack; two older high-water lines further up, fainter; a lifeguard truck's two ruts along
    // the beach. Placed in metres from the water (xm: the beach rises BeachRise (1 - e^(-x/40)), Land.ShoreRise), each
    // fading as it gets finer than a pixel or two.
    float xm = -40.0 * log(saturate(1.0 - h / 3.0) + 0.002);
    float fx = fwidth(xm) + 1e-3;
    float up = smoothstep(12.0, 24.0, xm);                                     // above the tide's reach
    float churn = smoothstep(0.4, 0.75, OLD_ValueNoise(g / 4.0 + 21.0) * 0.65 + OLD_ValueNoise(g / 11.0 + 3.0) * 0.35);
    dry *= 1.0 - 0.1 * churn * up;
    dry *= 1.0 - 0.12 * (1.0 - smoothstep(13.0, 16.0, xm + 2.0 * OLD_ValueNoise(g / 9.0)));     // damp
    float old1 = 1.0 - smoothstep(0.0, 0.35 + fx, abs(xm - 23.0 - 5.0 * OLD_ValueNoise(g / 18.0 + 4.0)));
    float old2 = 1.0 - smoothstep(0.0, 0.45 + fx, abs(xm - 33.0 - 6.0 * OLD_ValueNoise(g / 23.0 + 9.0)));
    dry *= 1.0 - (0.12 * old1 + 0.08 * old2) * smoothstep(0.3, 0.7, OLD_ValueNoise(g / 3.0 + 1.0)) * saturate(1.5 - fx);
    float lane = abs(xm - 52.0 - 10.0 * OLD_ValueNoise(g / 45.0 + 2.0));
    float ruts = 1.0 - smoothstep(0.15, 0.15 + fx, abs(lane - 0.9));
    dry *= 1.0 - 0.16 * ruts * saturate(1.5 - fx * 1.5);
    float2 humps = (OLD_ValueNoiseD(g / 5.0 + 9.0).yz / 5.0 * 0.2 + OLD_ValueNoiseD(g / 13.0 + 2.0).yz / 13.0 * 0.35)
                 * up * saturate(1.5 - fwidth(g.x) * 0.4);                     // (0.2 m and 0.35 m high)
    hg = lerp(rip + humps, hg * 0.2, wet);
    return lerp(dry, _OLD_LandSand.rgb * float3(0.52, 0.5, 0.48), wet);
}

// A city street's patches where it was dug up, 16 m by 16 m along it: in one stretch in four a trench cut across,
// 0.8 to 1.6 m wide, curb to curb; in one in four a lane relaid for 3 to 10 m. Square-edged, as a saw cuts them, the
// newer blacktop a little darker, its sealed seam darker still. (Patches as soft round noise read as puddles or ink
// blots down the street from the drone: page 1 at 3,600 m, 16 Dec 2026.) across: signed metres off the centre line;
// street: which street; curb: its half width; px: a pixel's footprint. x: the patch, y: its seam.
float2 OLD_StreetPatch(float across, float along, float street, float curb, float px)
{
    float cell = floor(along / 16.0);
    float h0 = OLD_LandHash(float2(cell, street + 31.0)), h1 = OLD_LandHash(float2(cell + 7.1, street)),
          h2 = OLD_LandHash(float2(street - 3.7, cell));
    float trench = step(h0, 0.25);
    float len = lerp(lerp(3.0, 10.0, h1), lerp(0.8, 1.6, h1), trench);
    float mid = cell * 16.0 + 1.0 + (14.0 - len) * h2 + 0.5 * len;
    float halfW = lerp(0.5 * (curb - 0.8), curb, trench);
    float centre = lerp((step(0.375, h0) * 2.0 - 1.0) * (0.2 + halfW), 0.0, trench);
    float2 o = abs(float2(along - mid, across - centre)) - float2(0.5 * len, halfW);
    float box = max(o.x, o.y);                                         // metres outside its edge (inside: negative)
    float on = step(h0, 0.5);
    float fill = (1.0 - smoothstep(-px, px, box)) * on;
    float seam = (1.0 - smoothstep(0.06, 0.06 + px, abs(box))) * on * saturate(1.5 - px * 8.0);
    return float2(fill, seam);
}

// A city's ground (Landscape.CityAt on a page with LandDef.CityFrom: page 1's South Side), on TownPlan.LayCity's grid:
// streets on the block lines a sixteenth of a mile apart east to west (g.x) and an eighth north to south (g.y), 20 m
// from lot line to lot line: asphalt 9.6 m across between the curbs, a grass parkway (the street trees stand in it),
// the walk; on the half-mile streets (Towns: the corner blocks) asphalt out to the walk. Down each block's middle, north
// to south, its alley; between, the yards, worn grass round the houses. Where the walks and parkways are under a pixel
// or two they give way to their mix, and far off the whole to its average, so no ruled hairlines run across the city.
// (Owner, 14 Dec 2026: "Don't miss the details of each asset". Between the rows the ground was one bare grey plain.)
// foot: a pixel's footprint on the ground in metres; lot: the town ground's own colour, its photo on it (the yards'
// bare ground); tar, hgTar: the streets' blacktop (the road's asphalt photo) and its relief; hg: its relief, flat on
// the walks.
float3 OLD_PaintCity(float2 g, float sec, float foot, float mot, float near, float3 lot, float3 tar, float2 hgTar,
                     inout float2 hg)
{
    float2 block = float2(sec * 0.25, sec * 0.5);
    float2 q = g / block;
    float2 idx = round(q);
    float2 d = abs(q - idx) * block;                                   // metres to the nearest street's centre line
    float2 wide = step(frac(idx / float2(8.0, 4.0) + 0.01), 0.02);     // the half-mile streets
    float2 curb = lerp(4.8, 7.6, wide);
    float px = max(foot, 0.02);
    float2 street2 = 1.0 - smoothstep(curb - px, curb + px, d);
    float2 zone2 = 1.0 - smoothstep(9.4 - px, 9.4 + px, d);            // curb to lot line: parkway and walk
    float2 walk2 = zone2 * smoothstep(7.8 - px, 7.8 + px, d + wide * 1.0);
    float street = max(street2.x, street2.y);
    float zone = max(zone2.x, zone2.y);
    float alley = 1.0 - smoothstep(3.3 - px, 3.3 + px, abs(frac(q.x) - 0.5) * block.x);
    float fine = smoothstep(0.6, 1.6, px);                             // walks and parkways under a pixel or two
    float walk = max(walk2.x, walk2.y) * (1.0 - fine);

    // The paving's tones from the town ground's own colour, not its photo (the dirt's pits and grit on a walk).
    float3 base = _OLD_LandLot.rgb * (0.85 + 0.3 * mot);
    float lum = dot(base, float3(0.3, 0.55, 0.15));
    // Asphalt, patched where it was dug up (OLD_StreetPatch, along whichever street this is); concrete walks in their
    // slabs; the alley's concrete, darker down its middle.
    float2 acr = (q - idx) * block;                                    // signed metres off each street's centre line
    float ns = step(d.x / curb.x, d.y / curb.y);                       // 1 on a north to south street
    float4 st = lerp(float4(acr.y, g.x, idx.y, curb.y), float4(acr.x, g.y, idx.x + 57.0, curb.x), ns);
    float2 patchA = OLD_StreetPatch(st.x, st.y, st.z, st.w, px);
    float3 asphalt = tar * (1.0 - 0.15 * patchA.x) * (1.0 - 0.25 * patchA.y);
    float2 slab = abs(frac(g / 1.5) - 0.5) * 1.5;
    float joint = (1.0 - smoothstep(0.0, px + 0.03, min(slab.x, slab.y))) * saturate(1.5 - px * 3.0);
    float3 concrete = min(base * 1.28, 1.0) * (0.95 + 0.08 * mot) * (1.0 - 0.16 * joint);
    float drain = (1.0 - smoothstep(0.0, 0.6 + px, abs(frac(q.x) - 0.5) * block.x)) * saturate(1.5 - px);
    float3 alleyC = lum * float3(0.74, 0.74, 0.76) * (0.94 + 0.12 * mot) * (1.0 - 0.15 * drain);
    // Grass, gone thin and brown in patches where it's walked and parked on; the yards' bare ground the lot's own. On
    // the coast (page 9's Los Angeles) lawns watered all summer, worn only here and there: half the lot's tan, they
    // were the golden grass the rows stood in from the high camera (15 Dec 2026).
    float coast = step(1.5, _OLD_Frontage.z);
    float2 hgG = hg;
    float3 grass = OLD_GrassDetail(lerp(_OLD_LandLawn.rgb, lot, 0.5 - 0.35 * coast) * (0.9 + 0.2 * mot), g, near, hgG);
    float worn = smoothstep(0.35, 0.65, OLD_ValueNoise(g / 6.0 + 13.0) * 0.7 + OLD_ValueNoise(g / 1.7 + 5.0) * 0.3);
    float3 yard = lerp(grass, lot, worn * (0.75 - 0.5 * coast));
    float3 parkway = lerp(grass, concrete, 0.35 * fine);              // (the walk in it, under a pixel)

    float3 col = lerp(yard, parkway, zone);
    col = lerp(col, alleyC, alley);
    col = lerp(col, concrete, walk);
    float gutter = (1.0 - smoothstep(0.0, 0.25 + px, min(abs(d.x - curb.x), abs(d.y - curb.y)))) * saturate(1.5 - px * 3.0);
    col = lerp(col, asphalt * (1.0 - 0.3 * gutter), street);
    // Far off, the average of it all by the ground each takes.
    float3 avg = asphalt * 0.15 + concrete * 0.07 + grass * 0.05 + alleyC * 0.06 + yard * 0.67;
    col = lerp(col, avg, smoothstep(3.0, 9.0, px));
    float paved = max(max(street, walk), alley * (1.0 - zone));
    hg = lerp(lerp(hg, hgG, 1.0 - worn * 0.75), float2(0.0, 0.0), paved);
    hg = lerp(hg, hgTar, street * (1.0 - smoothstep(3.0, 9.0, px)));
    return col;
}

// How far past a line e is (0 before, 1 after), softened over a pixel (aa: half a pixel, metres).
float OLD_Past(float e, float edge, float aa) { return smoothstep(edge - aa, edge + aa, e); }

// A town's frontage on the highway, laid in the road's own metres (the strip beside the road carries them: RoadStrip):
// e metres past the curb, along the road. From the road out: the curb; a planted strip, worn grass (the coast's wide
// enough for its palms and lights); the walk in its slabs; then to the front row a house's lawn, or a shop's car park,
// its stalls nosing in to the building, with a bed of ice plant before it on the coast. Adobe (page 7's Old Town): a
// brick walk in running bond, then packed earth. A downtown: the walk to the shop fronts, brick along the curb.
// (Owner, 14 Dec 2026: "Don't miss the details of each asset"; it was a bare pale apron of slabs on the survey grid,
// at an angle to the road on page 7, with gravel shoulders between it and the lanes.)
// rw: fwidth of (e, along), taken outside any branch; foot: a pixel's footprint in metres; lot, lawn: the town's
// ground and lawn colours; yard: how much lawn (mask.y), hgLawn its relief; tar, hgTar: the car parks' blacktop (the
// road's asphalt photo, not the lot's dirt: over the dirt they read as pitted rock from above) and its relief; hg: the
// frontage's relief out.
float3 OLD_PaintFrontage(float e, float along, float2 rw, float2 g, float foot, float mot, float near, float3 lot,
                         float3 lawn, float yard, float2 hgLawn, float3 tar, float2 hgTar, out float2 hg)
{
    float front = _OLD_Frontage.y - _OLD_Frontage.x;
    float adobe = step(0.5, _OLD_Frontage.z) * step(_OLD_Frontage.z, 1.5);
    float coast = step(1.5, _OLD_Frontage.z);
    float downtown = step(1.5, _OLD_Frontage.w) * (1.0 - adobe);
    float ae = rw.x * 0.75 + 0.003, aa = rw.y * 0.75 + 0.003;
    float fine = saturate(1.5 - foot * 3.0);                       // joints and lines under a pixel fade, not speckle
    float plant = coast > 0.5 ? 3.2 : adobe > 0.5 ? 0.15 : downtown > 0.5 ? 1.0 : 1.2;   // the planted strip's (brick's) edge
    float walkTo = adobe > 0.5 ? 2.6 : downtown > 0.5 ? front : plant + 1.6;       // the walk's
    float depth = min(5.5, front - walkTo);
    float stalls = front - depth;

    // Concrete, a tone per slab, the joints scored across every 1.5 m (a downtown's walk in squares).
    float3 conc = min(_OLD_LandLot.rgb * 1.22, 1.0) * (0.95 + 0.08 * mot);
    float2 sq = float2(along / 1.5, (e - 1.0) / 1.5 * downtown);
    float2 toJ = (0.5 - abs(frac(sq) - 0.5)) * 1.5;
    float joint = (1.0 - smoothstep(0.0, 0.012 + aa, toJ.x)) + downtown * (1.0 - smoothstep(0.0, 0.012 + ae, toJ.y));
    float3 walk = conc * (0.96 + 0.08 * OLD_LandHash(floor(sq) + 7.0)) * (1.0 - 0.18 * saturate(joint) * fine);
    // Brick in running bond, 0.4 by 0.2 m, a tone each; far off, their average.
    float2 b = float2(along / 0.4, e / 0.2);
    b.x += 0.5 * step(0.5, frac(b.y * 0.5));
    float2 toM = (0.5 - abs(frac(b) - 0.5)) * float2(0.4, 0.2);
    float fineB = saturate(1.5 - foot * 10.0);
    float mortar = (1.0 - smoothstep(0.008, 0.008 + max(aa, ae), min(toM.x, toM.y))) * fineB;
    float3 brickC = lerp(lot, float3(0.5, 0.31, 0.25), 0.45) * (0.95 + 0.1 * mot);
    float3 brick = lerp(brickC * lerp(1.0, 0.86 + 0.28 * OLD_LandHash(floor(b) + 3.0), fineB), lot * 1.08, mortar * 0.7);
    // Grass, worn thin where it's walked on and parked against; the coast's beds of ice plant, red in patches.
    float2 hgG = float2(0.0, 0.0);
    float3 grass = OLD_GrassDetail(lerp(_OLD_LandLawn.rgb, lot, 0.4) * (0.9 + 0.2 * mot), g, near, hgG);
    float worn = smoothstep(0.4, 0.7, OLD_ValueNoise(g / 5.0 + 13.0) * 0.7 + OLD_ValueNoise(g / 1.5 + 5.0) * 0.3);
    grass = lerp(grass, lot * 0.95, worn * 0.6);
    float clumps = OLD_ValueNoise(g / 0.35) * 0.6 + OLD_ValueNoise(g / 0.9 + 4.0) * 0.4;
    float3 ice = lerp(_OLD_LandLawn.rgb, lot, 0.3) * float3(0.62, 0.78, 0.6) * (0.7 + 0.5 * clumps);
    ice = lerp(ice, lot * float3(0.75, 0.42, 0.38), 0.4 * smoothstep(0.55, 0.8, OLD_ValueNoise(g / 1.1 + 2.0)));
    // The car park: asphalt, its stall lines across every 2.75 m, worn, and a stain where each car's engine stands.
    float u = frac(along / 2.75);
    float stall = floor(along / 2.75);
    float toLine = min(u, 1.0 - u) * 2.75;
    float lw = max(0.05, aa * 1.5);
    float lineC = (1.0 - smoothstep(lw * 0.5, lw, toLine)) * (0.05 / lw) * OLD_Past(e, stalls + 0.3, ae) * (1.0 - OLD_Past(e, front - 0.4, ae));
    lineC *= 1.0 - 0.6 * smoothstep(0.4, 0.8, OLD_ValueNoise(float2(along / 0.6, e / 0.9)));
    float stain = (1.0 - smoothstep(0.25, 0.8, length(float2((u - 0.5) * 2.75 * 1.3, e - (front - 1.5)))));
    stain *= step(0.35, OLD_LandHash(float2(stall, 5.0))) * (0.6 + 0.4 * OLD_ValueNoise(float2(along, e) / 0.4)) * OLD_Past(e, stalls, ae);
    float3 park = lerp(tar * (1.0 - 0.35 * stain), float3(0.78, 0.77, 0.72), lineC * fine);

    // Laid out from the road.
    float3 col = conc * 1.08;                                                   // the curb's top
    col = lerp(col, coast + (1.0 - adobe) * (1.0 - downtown) > 0.5 ? grass : brick, OLD_Past(e, 0.15, ae));
    col = lerp(col, adobe > 0.5 ? brick : walk, OLD_Past(e, plant, ae));
    float3 beyond = adobe > 0.5 ? lot : downtown > 0.5 ? conc : lerp(ice, park, coast > 0.5 ? OLD_Past(e, stalls, ae) : 1.0);
    col = lerp(col, beyond, OLD_Past(e, walkTo, ae));
    float3 back = adobe > 0.5 ? lot : lerp(downtown > 0.5 ? conc : tar, lot, smoothstep(front + 1.0, front + 8.0, e));
    col = lerp(col, back, OLD_Past(e, front, ae));
    // A house's lawn, its edge kept crisp (half lawn, half car park read as stall lines on the grass).
    float lawnK = smoothstep(0.45, 0.55, yard) * OLD_Past(e, walkTo, ae) * (1.0 - adobe);
    col = lerp(col, lawn, lawnK);
    // The curb's face, a dark line along the gutter.
    col *= 1.0 - 0.45 * (1.0 - smoothstep(0.0, 0.035 + ae, abs(e))) * fine;
    float grassK = (coast + (1.0 - adobe) * (1.0 - downtown) > 0.5 ? OLD_Past(e, 0.15, ae) * (1.0 - OLD_Past(e, plant, ae)) : 0.0);
    grassK = max(grassK, coast * OLD_Past(e, walkTo, ae) * (1.0 - OLD_Past(e, stalls, ae)) * 0.6);
    float parkK = (1.0 - adobe) * (1.0 - downtown) * OLD_Past(e, coast > 0.5 ? stalls : walkTo, ae)
                * (1.0 - smoothstep(front + 1.0, front + 8.0, e)) * (1.0 - lawnK);
    hg = lerp(lerp(hgG * grassK, hgTar * (1.0 - lineC * fine), parkK), hgLawn, lawnK);
    return col;
}

// A town's yards (Towns.Build lays each house's lawn round it and on back to the block's middle), in the road's metres:
// d out from the centre line, along it, side its sign. The lots of a tract are one width, 15 to 19 m, the next tract's
// another, and each lawn its own, watered or gone to straw (now and then on the coast a bed of gravel). Behind the
// houses, a fence down each side and one across the back where the front row's yards meet those of the row facing the
// first back street (TownPlan.FirstBack, 96 m out); a concrete patio behind most houses; on the coast a swimming pool
// in a third of the yards. The front yards stay open to the street. (From the high camera a town's blocks were the lot's
// bare dirt, then one green carpet; 15 Dec 2026.) rw: fwidth of (d, along), outside any branch; coast: 1 on the coast
// (block walls, not wood, and the pools); lawn, lot: the lawn's and the town ground's colours; hg: the relief, flat on
// concrete and water.
float3 OLD_PaintYard(float d, float along, float side, float2 rw, float foot, float mot, float coast, float3 lawn,
                     float3 lot, inout float2 hg)
{
    const float firstBack = 96.0;
    const float depth = 14.0;                                   // a house's depth, porch and all
    float front = _OLD_Frontage.y;
    float mid = 0.5 * (front + firstBack - 4.0);                // the back street's curb is at 92 m
    float row = step(mid, d);                                   // 0 the front row's yards, 1 the back row's
    float wall = lerp(front + depth, firstBack - 7.5 - depth, row);    // the house's back wall
    float behind = abs(d - wall);                               // metres behind it, in the yard
    float inYard = lerp(step(wall, d), step(d, wall), row);
    float tract = floor(along / 300.0);
    float w = 15.0 + 4.0 * OLD_LandHash(float2(tract, side * 3.0 + row));
    float k = floor(along / w);
    float u = along - k * w;
    float2 id = float2(k + tract * 0.37, side * 7.0 + row * 3.0);
    float h1 = OLD_LandHash(id + 1.0), h2 = OLD_LandHash(id + 2.0), h3 = OLD_LandHash(id + 3.0);
    float px = max(rw.x, rw.y) * 0.75 + 0.003;                  // half a pixel, metres

    // The lawn, the lot's own.
    float3 straw = lerp(lawn, lot * float3(1.12, 1.02, 0.8), 0.5);
    float3 gravel = lot * float3(1.08, 1.05, 1.0) * (0.92 + 0.16 * mot);
    float3 col = lerp(lawn * (0.9 + 0.2 * h2), lerp(lawn, straw, 0.4 + 0.6 * h2), step(0.64, h1));
    col = lerp(col, lerp(straw, gravel, coast), step(0.9, h1));
    float3 conc = min(_OLD_LandLot.rgb * 1.22, 1.0) * (0.95 + 0.08 * mot);

    // A patio behind the house, most of the lot's width.
    float2 pq = abs(float2(u - w * 0.47, behind - 1.9)) - float2(w * 0.27, 1.9);
    float patio = (1.0 - smoothstep(-px, px, max(pq.x, pq.y))) * step(0.3, h2) * inYard;
    col = lerp(col, conc, patio);
    // The pool, 7.6 by 4 m with rounded corners, beyond the patio: pale coping and a deck round it, the water turquoise,
    // paler at the edges where it's shallow and the plaster shows.
    float2 qq = abs(float2(u - w * 0.5 - (h1 - 0.5) * 3.0, behind - 8.5)) - float2(3.1, 1.3);
    float sdf = length(max(qq, 0.0)) + min(max(qq.x, qq.y), 0.0) - 0.7;
    float has = coast * step(h3, 0.36) * inYard;
    float deck = (1.0 - smoothstep(1.1 - px, 1.1 + px, sdf)) * has;
    float pool = (1.0 - smoothstep(-px, px, sdf)) * has;
    float3 water = lerp(float3(0.42, 0.78, 0.8), float3(0.14, 0.5, 0.6), smoothstep(-0.2, -1.4, sdf));
    col = lerp(col, conc * 1.06, deck);
    col = lerp(col, water, pool);
    // The fences: down each side and across the back, block walls on the coast, wood elsewhere; far off, their share of
    // the pixel.
    float fw = lerp(0.1, 0.2, coast);
    float lw = max(fw, px * 2.0);
    float toFence = min(min(u, w - u), abs(d - mid) + (1.0 - inYard) * 100.0);
    float fence = (1.0 - smoothstep(lw * 0.5, lw * 0.5 + px, toFence)) * (fw / lw) * inYard;
    col = lerp(col, lerp(float3(0.36, 0.28, 0.2), conc * 0.96, coast), fence);
    hg *= 1.0 - max(max(patio, deck), fence);
    return col;
}

// A concrete channel the road runs down (Landscape.ChannelDepth: page 9's Los Angeles River), out to where the town
// begins on its banks. across, along: the road's metres; y: the ground's height. The bed (OLD_ChannelBed, as the road
// lays it) out to the walls' toe, a low-flow stream along the foot of the left wall, its edges green with algae; the
// walls (OLD_ChannelWall) up to their coping at the banks' height; on the banks a strip of bare dirt along the rim, the
// river path's asphalt with its faded yellow centre dashes, dry weeds out to the town. rw: fwidth of (across, along),
// taken outside any branch; verge, lot: the weeds' and the town ground's colours; water: the stream (OLD_GroundWater);
// hg: the relief, flat on concrete.
float3 OLD_PaintChannel(float across, float along, float y, float2 rw, float2 g, float foot, float mot, float near,
                        float3 verge, float3 lot, out float water, out float2 hg)
{
    float a = abs(across), side = across < 0.0 ? -1.0 : 1.0;
    float e = a - _OLD_Channel.z, top = _OLD_Channel.w;
    float px = max(rw.x, 0.002), ae = rw.x * 0.75 + 0.003;
    float fine = saturate(1.5 - px * 4.0);
    water = 0.0;
    hg = float2(0.0, 0.0);

    // The bed, and the stream along the left wall's foot, wandering a little, a fringe of algae either side of it.
    float3 col = OLD_ChannelBed(across, along, px);
    float bank = -0.2 - 1.3 - 0.4 * (OLD_ValueNoise(float2(along / 13.0, 3.0)) - 0.5) - 0.15 * OLD_ValueNoise(float2(along / 2.3, 5.0));
    float stream = OLD_Past(e, bank, ae) * (1.0 - OLD_Past(e, -0.15, ae)) * step(side, 0.0);
    float algae = (1.0 - smoothstep(0.0, 0.35 + ae, abs(e - bank))) * step(side, 0.0) * (0.6 + 0.4 * OLD_ValueNoise(float2(along / 0.9, 1.0)));
    col = lerp(col, col * float3(0.6, 0.68, 0.5), saturate(algae + (1.0 - smoothstep(-0.8, -0.1, e)) * 0.4));   // (damp at either foot)
    col = lerp(col, float3(0.12, 0.14, 0.09), stream);
    water = stream;

    // The walls, below the banks' height.
    float wall = OLD_Past(e, 0.0, ae) * (1.0 - smoothstep(top - 0.06, top - 0.01, y));
    if (wall > 0.001)
    {
        float3 w = OLD_ChannelWall(e, along, side, px);
        // The coping along the top, smoother and paler, a shadowed lip under it.
        float cope = smoothstep(top - 0.42, top - 0.36, y);
        float lip = (1.0 - smoothstep(0.0, 0.05 + ae, abs(y - (top - 0.39)) * 2.0)) * fine;
        w = lerp(w, OLD_CHANNEL_CONCRETE * 1.08, cope) * (1.0 - 0.35 * lip);
        col = lerp(col, w, wall);
    }

    // On the banks: bare dirt along the rim, the path, the weeds.
    float onBank = OLD_Past(e, 0.0, ae) * smoothstep(top - 0.06, top - 0.01, y);
    if (onBank > 0.001)
    {
        float lum = dot(lot, float3(0.3, 0.55, 0.15));
        float3 dirt = lot * float3(0.86, 0.8, 0.72) * (0.9 + 0.2 * OLD_ValueNoise(g / 0.7));
        float3 tar = lum * float3(0.47, 0.46, 0.47) * (0.92 + 0.16 * mot);
        float dash = step(frac(along / 6.0), 0.5);
        float mid = 0.5 * (_OLD_ChannelBank.y + _OLD_ChannelBank.z);
        float lineC = OLD_ChanLine(a - mid, 0.05, px) * dash * (1.0 - 0.4 * OLD_ValueNoise(float2(along / 0.5, 2.0)));
        tar = lerp(tar, float3(0.5, 0.37, 0.1), lineC);
        float3 b = lerp(dirt, verge, OLD_Past(a, _OLD_ChannelBank.x + 0.6, ae) * 0.4);
        b = lerp(b, tar, OLD_Past(a, _OLD_ChannelBank.y, ae) * (1.0 - OLD_Past(a, _OLD_ChannelBank.z, ae)));
        float weeds = OLD_Past(a, _OLD_ChannelBank.z + 0.4, ae);
        b = lerp(b, lerp(verge, dirt, 0.3 * smoothstep(0.5, 0.8, OLD_ValueNoise(g / 3.0))), weeds);
        col = lerp(col, b, onBank);
        hg = float2(0.0, 0.0);
    }
    return col;
}

// The ground's colour at a world position, and its normal bent by the ground's small relief (furrows and ridges,
// clods, grass clumps) for the light to rake across: a flat colour under a low sun read as paint (29 Nov 2026).
// mask: x the highway verge, y a lawn (farmyard), z town ground, w rough country. road: metres across from the main
// road's centre line and along it (beside the road only: RoadStrip; elsewhere across is 10000). N: the surface's normal
// in, bent out (its y also says how steep: steep ground shows rock). ink: how much field-edge ink to lay over it.
// water: where water stands after rain (_OLD_Wet), 0..1, for the caller's material (OLD_GroundWater). blades: how much
// of it is grass standing up, 0..1, for the light through it (OLD_GrassThrough). L: toward the light, V toward the
// camera (the scrub's bushes stand up between them).
float3 OLD_PaintGround(float3 wp, float4 mask, float2 road, float3 L, float3 V, inout float3 N, out float ink, out float water,
                       out float blades)
{
    float up = N.y;
    float2 roadW = fwidth(road);            // (out here, not in a branch)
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
    // Open country (Landscape.FieldAt): patches a few hundred metres across with frayed edges, no field edges.
    float open = step(0.5, _OLD_LandDetail.w);
    float grassy = step(1.5, _OLD_LandDetail.w);     // the coast's hills: grass between the chaparral, not bare ground
    float bare = open * (1.0 - grassy);              // the desert's bare ground
    if (open > 0.5) id = OLD_OpenPatch(g, _OLD_LandGrid.w);
    edge = lerp(edge, 1000.0, open);

    float4 baseC = _OLD_CropBase[0];
    float4 rowC = _OLD_CropRow[0];
    float fieldLayer = _OLD_CropLayer[0].x;
    float stands = _OLD_CropLayer[0].y;
    float found = 0.0;
    [unroll]
    for (int i = 0; i < 8; i++)
    {
        float take = (found < 0.5 && id < _OLD_CropUpTo[i].x) ? 1.0 : 0.0;
        baseC = lerp(baseC, _OLD_CropBase[i], take);
        rowC = lerp(rowC, _OLD_CropRow[i], take);
        fieldLayer = lerp(fieldLayer, _OLD_CropLayer[i].x, take);
        stands = lerp(stands, _OLD_CropLayer[i].y, take);
        found = max(found, take);
    }
    // Open country's ground changes over metres, not at a line, as a field's does: each cover weighs in over a band
    // either side of its limits, its bushes thinning out with it. (Page 8's red dirt lay on the scrub like spilled paint
    // from the high camera; 15 Dec 2026.) The weights add up to 1; the photo layer stays the one picked above.
    if (open > 0.5)
    {
        float4 sumB = float4(0.0, 0.0, 0.0, 0.0), sumR = float4(0.0, 0.0, 0.0, 0.0);
        float sumS = 0.0, lo = -1.0;
        [unroll]
        for (int j = 0; j < 8; j++)
        {
            float up = _OLD_CropUpTo[j].x;
            float wj = smoothstep(lo - 0.04, lo + 0.04, id) - smoothstep(up - 0.04, up + 0.04, id);
            sumB += _OLD_CropBase[j] * wj;
            sumR += _OLD_CropRow[j] * wj;
            sumS += _OLD_CropLayer[j].y * wj;
            lo = up;
        }
        baseC = sumB;
        rowC = sumR;
        stands = sumS;
    }

    // The owner's photographs of the ground close by (ComicGroundPhoto.cginc; 29 Nov 2026: "use them effectively in
    // the demo levels"): how much of them shows here, and where their own rows lie along the field's.
    float2 gdx = ddx(g), gdy = ddy(g);
    float pnear = OLD_PhotoNear(max(abs(gdx.x) + abs(gdy.x), abs(gdx.y) + abs(gdy.y))) * _OLD_LandDetail.x;
    float photoOn = _OLD_GroundOn.x;
    float rowPhoto = (photoOn > 0.5 && fieldLayer > -0.5) ? _OLD_GroundTile[(int)max(fieldLayer, 0.0)].z : 0.0;

    // Rows the long way of the strip, drawn 1.6 times their real spacing (true to scale they melt into one colour
    // from a car's roof height), fading to their average where they'd be finer than a pixel or two. They are ridges
    // as much as colour: the low sun lights one side of each and shades the other.
    float spacing = max(baseC.w, 0.05) * 1.6;
    // A plough's rows aren't ruled lines (29 Nov 2026, "even the soil ... real and cinematic"): they wander a little
    // and rise and fall along their length. But they wander as a planter is driven: the whole field's rows bend
    // together over tens of metres, each pass of twelve rows a little off its neighbour, each row its own small
    // wobble. Wandering in 9 m waves across the rows as well as along them, from 30 m up the stubble lay in sand
    // ripples, a fingerprint over the field (preview, page 2 at 2,600 m, 15 Dec 2026).
    float alongRow = lerp(g.y, g.x, stackV);
    float acrossRow = lerp(g.x, g.y, stackV);
    // (Not `pass`: a word Unity's compiler keeps for itself, so ComicGround failed to build from 15 Dec 2026 and every
    // page's land fell back to ComicToon in the game; the checker's Unity build, 16 Dec 2026.)
    float planterPass = floor(acrossRow / (spacing * 12.0));
    float wander = (OLD_ValueNoise(float2(alongRow / 60.0, acrossRow / 400.0)) - 0.5) * 1.2
                 + (OLD_ValueNoise(float2(alongRow / 25.0, planterPass * 7.3)) - 0.5) * 0.25
                 + (OLD_ValueNoise(float2(alongRow / 3.0, acrossRow / spacing + 4.1)) - 0.5) * 0.08;
    float phase = acrossRow / spacing + wander;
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

    // After rain (_OLD_Wet.x, pages 3 and 4) water stands in the fields' low spots: along the furrows of a ploughed
    // field, filling them deeper the lower the ground, in the lowest a sheet over the rows; on grass only in the
    // lowest hollows. Far off, where the furrows are finer than a pixel, as their share of the ground.
    // (Owner, 14 Dec 2026: "Game should be an artful escape." The floodplain had been drawn dry under the rain.)
    float lowG = OLD_ValueNoise(g / 45.0 + 31.0) * 0.75 + OLD_ValueNoise(g / 12.0 + 3.0) * 0.25;
    // (The lines of water give way to their average while a furrow is still a few pixels apart: finer, they drew as
    // white hairlines ruled across the field.)
    float fill = smoothstep(0.62, 0.8, lowG) * 0.5;
    float sheet = smoothstep(0.84, 0.86 + fwidth(lowG), lowG);
    float trough = 0.5 - 0.5 * cos(phase * 6.2831853);
    float rowSharp = saturate(1.2 - fw * 2.5);
    float edgeW = 0.08 + fw * 2.0;
    // Pools a few metres long down each furrow, not unbroken lines (those read as a zebra crossing).
    float pool = smoothstep(0.35, 0.65, OLD_ValueNoise(float2(alongRow / 3.5, floor(phase) * 0.37)));
    float fillHere = fill * pool;
    float inFurrow = lerp(fill * 0.4, smoothstep(1.0 - fillHere - edgeW, 1.0 - fillHere + edgeW, trough) * step(0.01, fillHere), rowSharp);
    water = max(rows * inFurrow, sheet * lerp(0.6, 1.0, rows));

    // Mottle: wet and dry patches, thin and thick growth, at several sizes, gentler than before (at 35% in two
    // sizes it read as camouflage).
    float mot = OLD_ValueNoise(g / 60.0) * 0.45 + OLD_ValueNoise(g / 17.0) * 0.35 + OLD_ValueNoise(g / 5.0) * 0.2;
    col *= 1.0 + (mot - 0.5) * 0.24 * rowC.w;
    // (Not in open desert: its patches 5 to 60 m across drew as camouflage there in the Unity check of 1 Dec 2026; the
    // scrub below does the desert's patterning.)
    if (baseC.w <= 0.01) col = lerp(col, rowC.rgb, smoothstep(0.6, 0.8, mot) * rowC.w * 0.8 * (1.0 - open));
    col *= (0.95 + 0.08 * id) * (0.95 + 0.1 * OLD_ValueNoise(g / 190.0));
    // The desert's scrub: creosote and bursage a metre or so across every few metres, olive on the red ground, each
    // with its shadow (OLD_Scrub). Far off, where a bush would be a few pixels across, their share of the ground; seen
    // low, standing bushes hide the ground between them and their shadows behind them, so the flatter the view (the
    // longer a pixel's footprint against its width) the more they cover: up to two thirds. (Flat dots at a third all
    // the way read as camouflage in the side-on panel, 1 Dec 2026.) A cover's mottle says how thick it grows, and a
    // slow noise thins it to clearings and thickens it to stands. The coast's chaparral grows shoulder to shoulder
    // (from the high camera page 9's read as bare brown ground with a few bushes on it, 15 Dec 2026).
    // (A pixel's footprint along the ground's longer axis: along g.x alone, a road running with the grid seen side-on
    // measured near at every distance, and the scrub drew as streaks.)
    float foot = max(abs(gdx.x) + abs(gdy.x), abs(gdx.y) + abs(gdy.y));
    // The desert's dry washes (OLD_Wash; not on the rock): no scrub in their sand, and thick along their banks.
    float4 wash = float4(0.0, 0.0, 0.0, 0.0);
    if (_OLD_LandWash.z > 0.5 && bare > 0.5)
    {
        wash = OLD_Wash(g, 0.5 + foot);
        wash.xy *= 1.0 - smoothstep(0.2, 0.6, saturate(mask.w));
    }
    // Single bushes only while they are a dozen pixels across or more (14 at 7 cm a pixel), gone by five: the print
    // inks anything a few pixels across that is darker than round it, and smaller they printed as black specks on
    // page 8's butte foot (preview, 15 Dec 2026).
    float bushFine = smoothstep(0.07, 0.2, foot);
    // (The footprint on the ground itself, not on the map: on a slope turned to the camera the map's is squeezed
    // up the slope, as if seen edge-on, and the cover ran solid; the canyon talus's foot was a band of olive, page 8's
    // chase at 1,500 m, 15 Dec 2026. Flat ground has the same either way.)
    float3 wdx = ddx(wp), wdy = ddy(wp);
    float aniso = clamp(max(length(wdx), length(wdy)) / max(min(length(wdx), length(wdy)), 1e-5), 1.0, 8.0);
    float3 sunG = float3(L.x * c - L.z * s, L.x * s + L.z * c, L.y);
    float3 viewG = float3(V.x * c - V.z * s, V.x * s + V.z * c, V.y);
    float stand = OLD_ValueNoise(g / 26.0 + 3.3) * 0.7 + OLD_ValueNoise(g / 7.0 + 1.9) * 0.3;
    float thr = lerp(lerp(0.5, 1.15, stand), lerp(0.8, 1.1, stand), grassy) * rowC.w;
    // Seen lower than the cells let a bush be drawn standing (OLD_ScrubCell's longest slant: 40 degrees up in the
    // desert, 53 on the coast), a bush is drawn as its share of the ground, the single bushes thinning out rather than
    // fading to ghosts; close by, where the ground's photo shows, the scenery's own bushes stand instead. A small one,
    // a few dozen pixels across, may be seen lower: squashed, it doesn't show. (Cut at 25 degrees up whatever their
    // size, the big bushes seen from between were drawn as from 40 and squashed flat: green lily pads round page 8's
    // trackside camera, 8 m up; preview, 15 Dec 2026.) How small a bush looks is measured by a pixel's width across
    // the view, which a standing bush is seen at whatever the ground does: measured by its length along the ground,
    // which grows as the ground turns away, bushes 100 pixels across lay flat as olive pads on a slope falling away
    // from page 8's outcrop 10 m off (preview, from 7 m at eye height, 15 Dec 2026). Nor are they drawn where a bush
    // would be a hundred pixels across or more (a pixel under a centimetre), from any height: that close a painted bush
    // is a smooth ball with blotches on it, and the scenery's own bushes stand there. They thin out going in, as at the
    // other limits. (Under page 8's crane, 8 m up at 1,500 m, one lay 300 pixels across as a blurred lime blob beside
    // the sharp rocks and grass; preview, 16 Dec 2026. The drone, 24 m up, sees them at 70 pixels at most.)
    float slantK = length(viewG.xy) / max(viewG.z, 0.05) / OLD_ScrubCell(grassy).w;
    float wide = min(length(wdx), length(wdy));         // a pixel's width across the view, metres
    float upright = (1.0 - smoothstep(1.0, 1.25, slantK / lerp(1.0, 1.8, smoothstep(0.015, 0.03, wide))))
                  * smoothstep(0.007, 0.011, wide);
    float avgW = max(bushFine, (1.0 - upright) * (1.0 - pnear));
    // None on the highway's verge, a town's ground, its lawns or bare rock: they thin out at their edges, laid over the
    // finished ground (fading under the verge's paint they drew as ghosts of discs). The desert's verge keeps some: it
    // is its own ground, the right of way thinned, not mown.
    float keepV = 1.0 - smoothstep(0.2, 0.7, saturate(mask.x) * (1.0 - 0.6 * bare) + saturate(mask.y) + saturate(mask.z) + saturate(max(mask.w, (1.0 - smoothstep(0.6, 0.85, up)) * mask.w * 2.0)));
    thr *= keepV;
    // Thick along a wash's banks, and in the three metres or so at the sand's edge a bush in every cell, most of them big
    // (OLD_ScrubBush: a share over one and a half): the bushes painted standing (seen from above) line it at any
    // distance; as their share of the ground only far off, where the scenery's brush has thinned out: seen low close
    // by, that cover drew them as dark grey strips either side of the sand (preview, page 8's chase, 16 Dec 2026).
    // (Thickened far off alone, page 8's drone saw banks no thicker than the flats, Unity wash135; and thickened by a
    // share of the flats' fifth, only a thin row of small ones on one bank; preview, 16 Dec 2026.)
    float thrOne = thr;
    if (_OLD_LandWash.z > 0.5)
    {
        float lineW = saturate(2.0 * wash.y) * (1.0 - smoothstep(2.5, 4.5, abs(wash.z) - wash.w));
        thrOne = lerp(thr * (1.0 + 0.75 * wash.y), 2.5 * keepV, lineW) * (1.0 - wash.x);
        thr *= (1.0 - wash.x) * (1.0 + 0.75 * wash.y * smoothstep(0.06, 0.3, wide));
    }
    float3 scrub = float3(0.0, 0.0, 1.0);
    float2 slopeB = float2(0.0, 0.0);
    if (open > 0.5 && bushFine < 0.99) scrub = OLD_Scrub(g, grassy, thrOne * upright, viewG, sunG, foot, slopeB);
    float2 share = OLD_ScrubShare(grassy, thr, sunG);
    // (Shadows only where the sun reaches the ground: on a slope turned from it they doubled its shade.)
    float sunlit = saturate(dot(N, L) * 3.0) * open;
    float shadeOne = scrub.y * (1.0 - scrub.x) * sunlit, shadeAll = share.y / aniso * sunlit;
    float coverAll = (1.0 - pow(1.0 - share.x, aniso)) * open;
    // Each crown is clusters of leaves, lit on top and dark in the gaps between, gone where they'd be under a pixel or
    // so, and dark low down where the light doesn't reach in; far off, its own shade in its colour. One bush greener,
    // the next greyer. (Laid over the ground below, photo and all: under the photo close by they drew as ghosts.) The
    // scrub's own colour whatever the cover: open country's first is its scrub (Landscape.CropTable); in the red
    // dirt's colour a bush was the ground's, a ghost of a disc.
    float3 leaf = OLD_ValueNoiseD(g / 0.2 + 4.7);
    float leafOn = saturate(2.0 - foot / 0.08);
    float3 bushC = _OLD_CropRow[0].rgb * 2.8 * lerp(float3(0.9, 1.08, 0.9), float3(1.1, 1.0, 1.08), OLD_ValueNoise(g / 1.1 + 8.3))
                 * lerp(1.0, 0.65 + 0.7 * leaf.x, leafOn);
    float3 bushOne = bushC * lerp(0.65, 1.0, sqrt(scrub.z)), bushAll = bushC * 0.32;
    float2 hgB = slopeB + leaf.yz / 0.2 * 0.25 * leafOn;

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
    float stony = max(rows, bare);     // ploughed soil, and the desert's bare ground
    blades = stands * (1.0 - bare);
    col = lerp(col, float3(lumP, lumP, lumP) * 1.45, pebLight * 0.6 * near * stony);
    col = lerp(col, col * 0.55, pebDark * 0.5 * near * stony);
    if (baseC.w <= 0.01 && (open < 0.5 || grassy > 0.5)) col = OLD_GrassDetail(col, g, near, hg);
    // The field's own ground in the photo, its rows along the field's (x along them, y across); the desert's verge too,
    // which is its own ground.
    if (saturate(mask.x) * (1.0 - bare) + saturate(mask.z) < 0.99)
    {
        float2 slopeF = float2(0.0, 0.0);
        bool turn = rowPhoto > 0.5 && stackV < 0.5;
        col = OLD_GroundPhoto(col, fieldLayer, turn ? g.yx : g, turn ? gdx.yx : gdx, turn ? gdy.yx : gdy, pnear, slopeF);
        hg += turn ? slopeF.yx : slopeF;
    }
    // A wash's sand, pale tan beside the red dirt (the photo's grain kept), streaked along the bed where the last flood
    // ran, with gravel bars, and a dusting of it a few metres over the banks. (Grey and crisp-edged on bare ground, the
    // beds read as dirt roads; preview, 16 Dec 2026.)
    if (wash.x + wash.y > 0.001)
    {
        float2 alongD = _OLD_LandWash.xy, acrossD = float2(-alongD.y, alongD.x);
        float alongW = dot(g, alongD);
        float lumW = dot(col, float3(0.3, 0.55, 0.15));
        float3 sandW = lerp(col * 1.35, lumW * float3(1.75, 1.42, 1.08), 0.55) * (0.9 + 0.2 * OLD_ValueNoise(float2(alongW / 11.0, wash.z / 0.8)));
        // (Gravel bars long and faint: round and dark, they read as blots from the drone; preview, 16 Dec 2026.)
        sandW = lerp(sandW, sandW * 0.78, smoothstep(0.6, 0.8, OLD_ValueNoise(float2(alongW / 9.0 + 3.7, wash.z / 0.9))) * 0.6);
        // In a wide bed, the low-water channel winding down it, a metre or so of darker, coarser sand.
        float thread = wash.z - wash.w * 1.2 * (OLD_ValueNoise(float2(alongW / 35.0 + 1.7, wash.w * 0.3)) - 0.5);
        sandW *= 1.0 - 0.2 * (1.0 - smoothstep(0.3, 0.9 + foot, abs(thread))) * smoothstep(2.5, 4.5, wash.w);
        float dust = wash.y * (1.0 - smoothstep(0.0, 4.0, abs(wash.z) - wash.w));
        // Far off, where the scenery's brush along them has thinned out, the banks' brush as its share of the ground,
        // and the bed's narrow sand under it fading: a wash seen far off is a dark line of trees (alone, the pale beds
        // ran across the far flats as dirt roads; preview, 16 Dec 2026). Far by a pixel's width across the view: by
        // its length along the ground, the chase camera's banks 30 m off were far, dark grey strips either side of
        // the sand.
        float farW = smoothstep(0.06, 0.3, wide);
        col = lerp(col, lerp(col * (1.0 - 0.14 * wash.y), bushC * 0.4, 0.45 * wash.y), farW);
        col = lerp(col, sandW, max(wash.x * (1.0 - 0.7 * farW), 0.35 * dust * (1.0 - farW)));
        blades *= 1.0 - wash.x;
        // Its banks are cut down to the sand, a quarter of a metre at a narrow bed to two thirds at a wide one: the
        // bank between the sand and the sun shades the sand at its foot, as far out as the sun's slant says, edged
        // hard at the bank and as dark as the bushes' shadows. (Drawn as the ground's normal tipped 37 degrees over the
        // bank's 0.7 m, the bank turned from the moon drew as a solid black strip and the one turned to it as a
        // blue-grey kerb on page 7's night, and on page 8's drone the shade was a soft band that read as a rut; Unity
        // wash135, 16 Dec 2026.)
        float sunAcross = dot(sunG.xy, acrossD) * sign(wash.z);       // > 0: the sun is beyond this side's bank
        float inBed = wash.w - abs(wash.z);                            // metres in from the bank
        float reach = min((0.2 + 0.05 * wash.w) * max(sunAcross, 0.0) / max(sunG.z, 0.15), 2.5);
        float bankSh = smoothstep(-0.05 - foot, 0.05 + foot, inBed) * (1.0 - smoothstep(reach - 0.1 - foot, reach + 0.1 + foot, inBed))
                     * saturate(wash.w / 0.6);
        col *= 1.0 - 0.5 * bankSh * sunlit;
    }

    // A grass margin round every field and an ink line at its edge, gone in the distance.
    float ew = fwidth(edge);
    float2 hgM = hg;
    float3 margin = OLD_GrassDetail(_OLD_LandMargin.rgb * (0.9 + 0.2 * mot), g, near, hgM);
    float inMargin = 1.0 - smoothstep(1.8, 2.6, edge);
    if (inMargin > 0.01) margin = OLD_GroundPhoto(margin, _OLD_LandLayers.x, g, gdx, gdy, pnear, hgM);
    col = lerp(col, margin, inMargin);
    hg = lerp(hg, hgM, inMargin);
    blades = lerp(blades, 1.0, inMargin);
    water *= 1.0 - inMargin;
    ink = (1.0 - smoothstep(0.0, ew * 1.5 + 0.04, edge)) * saturate(2.0 - ew * 0.6) * _OLD_LandDetail.y;

    // Gravel section roads on the mile lines, with their mown verges and two wheel tracks.
    float mile = 4.0 * sec;
    float2 r = abs(g - round(g / mile) * mile);
    float roadDist = lerp(min(r.x, r.y), 1000.0, open);    // none in open desert
    float gh = _OLD_LandGravel.w;
    float rw = fwidth(roadDist) + 0.02;
    float vergeBand = 1.0 - smoothstep(gh + 2.0, gh + 3.0, roadDist);
    float2 hgV = float2(0.0, 0.0);
    float3 roadVerge = OLD_GrassDetail(_OLD_LandVerge.rgb * (0.92 + 0.16 * mot), g, near, hgV);
    if (vergeBand > 0.01) roadVerge = OLD_GroundPhoto(roadVerge, _OLD_LandLayers.x, g, gdx, gdy, pnear, hgV);
    col = lerp(col, roadVerge, vergeBand);
    hg = lerp(hg, hgV, vergeBand);
    blades = lerp(blades, 1.0, vergeBand);
    water *= 1.0 - vergeBand;
    float gravel = 1.0 - smoothstep(gh - rw, gh + rw, roadDist);
    float tracks = (1.0 - smoothstep(0.25, 0.45, abs(roadDist - 1.0))) * saturate(1.5 - rw * 2.0);
    float3 grav = _OLD_LandGravel.rgb * (0.94 + 0.12 * mot) * (1.0 - 0.16 * tracks) * (1.0 + (grit - 0.5) * 0.3 * near);
    float2 hgG = float2(0.0, 0.0);
    if (gravel > 0.01) grav = OLD_GroundPhoto(grav, _OLD_LandLayers.w, g, gdx, gdy, pnear, hgG);
    col = lerp(col, grav, gravel);
    hg = lerp(hg, hg * 0.3 + hgG, gravel);
    blades *= 1.0 - gravel;
    // Puddles strung along a farm road's wheel tracks.
    float rut = smoothstep(0.6, 0.68, OLD_ValueNoise(g / 2.5 + 5.0) + tracks * 0.12);
    water = lerp(water, rut, gravel);
    ink *= 1.0 - vergeBand;

    // Rough country: scrub and rock (OLD_PaintRock).
    float wildAmt = saturate(max(mask.w, (1.0 - smoothstep(0.6, 0.85, up)) * mask.w * 2.0));
    float3 fwRock = fwidth(wp);
    if (wildAmt > 0.001)
    {
        float3 wild = OLD_PaintRock(wp, g, N, mot, foot, fwRock, _OLD_LandWild.w);
        float weedy = 0.0;      // (rock and scrub country: none)
        // In farm country the rough ground is a river's banks and the bluffs' woods (Landscape.Wild): weeds and rank
        // grass in drifts a few metres to twenty across, run together and frayed, worn to bare mud between them and on
        // the steep. The rock country's scrub, flat dark discs on a 2.4 m grid, stood on the Mississippi's bank as a row
        // of ink blots from the drone (preview, page 3 at 3,100 m, 16 Dec 2026).
        if (_OLD_LandWild.w < 0.5)
        {
            float2 wg = g + (OLD_ValueNoise(g / 6.0 + 1.3) - 0.5) * 7.0;
            weedy = smoothstep(0.38, 0.62, OLD_ValueNoise(wg / 13.0 + 2.2) * 0.7 + OLD_ValueNoise(wg / 3.4 + 6.6) * 0.3)
                        * smoothstep(0.6, 0.85, up);
            float2 hgW = hg;
            float3 weeds = OLD_GrassDetail(lerp(_OLD_LandMargin.rgb, _OLD_LandWild.rgb, 0.3) * (0.88 + 0.24 * mot), g, near, hgW);
            wild = lerp(wild, weeds, weedy);
            hg = lerp(hg, hgW, weedy * wildAmt);
        }
        col = lerp(col, wild, wildAmt);
        blades = lerp(blades, weedy, wildAmt);
    }
    // The sea's beach, its rough ground under the sand up to its back (OLD_PaintSand).
    float sandH = wp.y - _OLD_LandSand.w;
    float sand = saturate(mask.w) * (1.0 - smoothstep(2.4, 3.3, sandH)), sandWet = 0.0;
    if (sand > 0.001)
    {
        float2 hgS = hg;
        col = lerp(col, OLD_PaintSand(g, sandH, mot, near, hgS, sandWet), sand);
        hg = lerp(hg, hgS, sand);
        blades *= 1.0 - sand;
    }
    ink *= 1.0 - wildAmt;
    water *= (1.0 - wildAmt) * (1.0 - open) * (1.0 - saturate(mask.x + mask.y + mask.z));

    // What the view laid over the fields: town ground (lots and cinders), the lawns on it, and the highway's own
    // verge: mown grass gone to straw in patches out in the country, a concrete pavement in its slabs in a town.
    float town = saturate(mask.z);
    float3 lot = _OLD_LandLot.rgb * (0.85 + 0.3 * mot);
    float2 hgT = float2(0.0, 0.0), hgA = float2(0.0, 0.0);
    // A town's blacktop (a city's streets, the car parks: OLD_PaintFrontage): the road's asphalt photo at the town
    // ground's own brightness.
    float3 tar = dot(_OLD_LandLot.rgb, float3(0.3, 0.55, 0.15)) * float3(0.5, 0.49, 0.5) * (0.92 + 0.16 * mot);
    if (town > 0.01)
    {
        lot = OLD_GroundPhoto(lot, _OLD_LandLayers.z, g, gdx, gdy, pnear, hgT);
        tar = OLD_GroundPhoto(tar, _OLD_RoadLayers.x, g, gdx, gdy, pnear, hgA);
    }
    if (town > 0.01 && _OLD_LandLot.w > 0.5) lot = OLD_PaintCity(g, sec, foot, mot, near, lot, tar, hgA, hgT);
    col = lerp(col, lot, town);
    float2 hgL = float2(0.0, 0.0);
    float3 lawn = OLD_GrassDetail(_OLD_LandLawn.rgb * (0.9 + 0.2 * mot), g, near * 0.6, hgL);
    if (mask.y > 0.01) lawn = OLD_GroundPhoto(lawn, _OLD_LandLayers.y, g, gdx, gdy, pnear, hgL);
    // A town's houses' yards lot by lot (OLD_PaintYard), where the road's metres reach; not adobe's packed earth. Only
    // towns lay lawns (TownPlan), so no town-ground gate: its ragged edge cut the lots into blotches.
    if (mask.y > 0.01 && _OLD_Frontage.w > 0.5 && abs(_OLD_Frontage.z - 1.0) > 0.5 && abs(road.x) < 1000.0)
        lawn = OLD_PaintYard(abs(road.x), road.y, sign(road.x), roadW, foot, mot, step(1.5, _OLD_Frontage.z), lawn, lot, hgL);
    blades = lerp(blades * (1.0 - town), 0.6, saturate(mask.y));     // a lawn mown short
    col = lerp(col, lawn, saturate(mask.y));
    hg = lerp(hg, hgL, saturate(mask.y));
    float3 verge;
    float2 hgH = float2(0.0, 0.0);
    if (bare < 0.5)
    {
        verge = _OLD_LandVerge.rgb * (1.0 + (mot - 0.5) * _OLD_LandVerge.w);
        verge = lerp(verge, verge * float3(1.2, 1.06, 0.72), smoothstep(0.5, 0.72, OLD_ValueNoise(g / 9.0)) * 0.7);
        // Close by, the grass itself (L1's and L10's dry verges): blades, clumps, straw patches (OLD_GrassDetail).
        verge = OLD_GrassDetail(verge, g, near, hgH);
        if (mask.x > 0.01) verge = OLD_GroundPhoto(verge, _OLD_LandLayers.x, g, gdx, gdy, pnear, hgH);
    }
    else
    {
        // The desert grows no verge: the highway's right of way is its own ground, greyed a little by the road's
        // dust, its stones and relief kept, the scrub thinned on it but not cleared (frame 8: dusty ground, bushes to
        // the asphalt's edge). Painted as a grass verge, its straw tints turned it a vivid orange band along page 8's
        // road from the high camera, (185,106,39) beside the open ground's (142,89,48) (preview, 15 Dec 2026).
        float lumD = dot(col, float3(0.3, 0.55, 0.15));
        verge = lerp(col, lumD * float3(1.06, 0.98, 0.88), 0.3) * 1.05;
        hgH = hg;
    }
    float2 slab = abs(frac(g / 1.6) - 0.5) * 1.6;
    float joint = 1.0 - smoothstep(0.0, fwidth(g.x / 1.6) * 1.6 + 0.03, min(slab.x, slab.y));
    float3 pave = min(_OLD_LandLot.rgb * 1.3, 1.0) * (0.95 + 0.08 * mot) * (1.0 - 0.18 * joint);
    // Beside the highway in a town, its frontage (OLD_PaintFrontage) out to the front row and a little past it, where
    // the road's shoulders run to a curb (Landscape.KerbAt: the same test of town ground). The pavement ends where the
    // town does, across the band: faded out with the town's ground over the 80 m past its end, its slabs lay over the
    // verge's grass as a ghost (page 9's last drift, between Los Angeles and Santa Monica; preview, 15 Dec 2026).
    float band = saturate(mask.x);
    float paved = smoothstep(0.86, 0.94, town);
    float2 hgP = float2(0.0, 0.0);
    if (_OLD_Frontage.w > 0.5 && abs(road.x) < 1000.0 && paved > 0.0)
    {
        float e = abs(road.x) - _OLD_Frontage.x;
        pave = OLD_PaintFrontage(e, road.y, roadW, g, foot, mot, near, lot, lawn, saturate(mask.y), hgL, tar, hgA, hgP);
        band = max(band, paved * (1.0 - smoothstep(_OLD_Frontage.y + 0.5, _OLD_Frontage.y + 8.0, abs(road.x))));
    }
    col = lerp(col, lerp(verge, pave, paved), band);
    blades = lerp(blades, (1.0 - bare) * (1.0 - paved), band);
    hg = lerp(hg, lerp(hgH, hgP, paved), band);
    hg = lerp(hg, hgT, town * (1.0 - saturate(mask.y)) * (1.0 - band));     // the lot's own relief, not the pavement's
    // The scrub over all of it, and its shadows.
    col = lerp(lerp(col * (1.0 - 0.5 * shadeOne), bushOne, scrub.x * open), lerp(col * (1.0 - 0.5 * shadeAll), bushAll, coverAll), avgW);
    hg = lerp(hg, hgB, scrub.x * open * (1.0 - avgW));
    ink *= 1.0 - saturate(mask.x + mask.y + mask.z);

    // Standing water: dark over the soil, and flat; the caller makes it a mirror (OLD_GroundWater).
    water *= saturate(_OLD_Wet.x);
    col *= 1.0 - 0.55 * water;
    hg *= 1.0 - water;
    blades *= 1.0 - water;
    // The beach's wet sand mirrors the sky too (already dark and smooth: OLD_PaintSand).
    water = max(water, sand * sandWet * 0.85);

    // A concrete channel the road runs down, out to where the town begins on its banks (OLD_PaintChannel).
    float chan = 0.0;
    if (_OLD_Channel.y > _OLD_Channel.x && abs(road.x) < 1000.0 && road.y >= _OLD_Channel.x && road.y <= _OLD_Channel.y)
        chan = 1.0 - smoothstep(_OLD_ChannelBank.w - 1.0, _OLD_ChannelBank.w + 2.0, abs(road.x));
    if (chan > 0.001)
    {
        float waterC;
        float2 hgC;
        col = lerp(col, OLD_PaintChannel(road.x, road.y, wp.y, roadW, g, foot, mot, near, verge, lot, waterC, hgC), chan);
        hg = lerp(hg, hgC, chan);
        water = lerp(water, waterC, chan);
        blades *= 1.0 - chan;
        ink *= 1.0 - chan;
    }

    // The relief's slope, from the survey grid's axes back to the world's, bends the normal.
    float2 hw = float2(hg.x * c + hg.y * s, -hg.x * s + hg.y * c);
    N = normalize(N + float3(-hw.x, 0.0, -hw.y));
    // After rain soil, grass and paving are a fifth darker, as wet ground is.
    return col * lerp(1.0, 0.8, saturate(_OLD_Wet.x));
}

// The ground's material for OLD_ShadeSurface (roughness, F0, how much it mirrors the sky, metal): the road's matte
// one (part 6), and where water stands (OLD_PaintGround's water) a muddy pool, rippled by the rain, mirroring the sky.
float4 OLD_GroundWater(float3 dry, float water)
{
    return lerp(float4(dry, 0.0), float4(0.1, 0.02, 0.7, 0.0), water);
}

// The light through grass standing up (OLD_PaintGround's blades), looking toward a low sun across it, as the leaves
// take it (ComicFoliage): strongest seen along the ground, where the blades stand side on, and gone looking down on
// them or with the sun high. Times the albedo, the light and its shadow. Lit as bare paint, page 5's pasture lay as
// dark slate at last light beside its verge's tufts, which glowed pink: a bed of flowers on bare ground (preview, 16 Dec
// 2026; owner, 14 Dec 2026: "Game should be an artful escape").
float OLD_GrassThrough(float3 V, float3 L, float blades)
{
    return pow(saturate(dot(V, -L)), 3.0) * pow(1.0 - saturate(V.y), 4.0) * 0.35 * blades;
}

#endif
