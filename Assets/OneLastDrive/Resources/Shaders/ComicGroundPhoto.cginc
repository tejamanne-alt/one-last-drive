// One Last Drive: the owner's ground photographs laid over the painted ground and road near the car (owner, 29 Nov 2026:
// "added images for all items under Ground: soil, gravel and grass ... use them effectively in the demo levels").
// Plain HLSL with no Unity includes (shared with the cloud preview). Bound by GroundPhotos.cs:
//   _OLD_GroundTex, _OLD_GroundNrm  the photo tiles and their relief, one array layer each (tools/textures/ground_tiles.py)
//   _OLD_GroundTile[16]             per layer: x its size in metres, y how much of its own colour shows, z rows follow the field's,
//                                   w stained (its blotches taken out close by too: GroundPlan.Tile)
//   _OLD_GroundOn                   x 1 when they're bound (else the ground stays painted)
//   _OLD_RoadLayers                 the layers of x the asphalt (the road's, and a town's car parks), y the shoulder
// and, by DriveSession, _OLD_Wet: x how wet the ground and road are after rain, 0 dry to 1 (LevelDef.Wet: pages 3 and 4).

#ifndef OLD_GROUND_PHOTO_INCLUDED
#define OLD_GROUND_PHOTO_INCLUDED

Texture2DArray _OLD_GroundTex;
Texture2DArray _OLD_GroundNrm;
SamplerState sampler_OLD_GroundTex;
float4 _OLD_GroundTile[16];
float4 _OLD_GroundOn;
float4 _OLD_RoadLayers;
float4 _OLD_Wet;

// How much of a photo's close-up shows at a pixel covering px metres: all of it under 3 cm, none past 9 cm. (Its texture
// itself stays at every distance, its mipmaps averaging it away; its colour and relief fade with this.)
float OLD_PhotoNear(float px)
{
    return saturate(1.5 - px / 0.06);
}

// A smooth noise (0..1) over a photo's own tiles, to pick its takes by.
float OLD_PhotoHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_PhotoNoise(float2 q)
{
    float2 i = floor(q), f = q - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OLD_PhotoHash(i), OLD_PhotoHash(i + float2(1.0, 0.0)), f.x),
                lerp(OLD_PhotoHash(i + float2(0.0, 1.0)), OLD_PhotoHash(i + float2(1.0, 1.0)), f.x), f.y);
}

// A ground photo over a painted colour. p: the point in metres in the photo's own frame (x along its rows, for a row
// layer), dpx and dpy its change to the next pixel across and down (taken before any branch: inside one the GPU's
// own are undefined where a 2x2 block of pixels splits, and the tile would sparkle along a field's edge); near:
// OLD_PhotoNear. Each patch of ground takes the photo from another place (below), so its repeat doesn't show. The
// photo's texture multiplies the paint (its own variation about its average); close by its own colours show too (a
// green blade in the straw, a red grain in the grit), as differences from its average laid on the paint at the
// paint's brightness, so the level's palette and grade hold. slope: adds the photo's relief, dh/dp, for the caller to
// bend the normal with.
float3 OLD_GroundPhoto(float3 col, float layer, float2 p, float2 dpx, float2 dpy, float near, inout float2 slope)
{
    if (_OLD_GroundOn.x < 0.5 || layer < -0.5)
        return col;
    float4 tile = _OLD_GroundTile[(int)layer];
    float2 uv1 = p / tile.x, dx1 = dpx / tile.x, dy1 = dpy / tile.x;
    // Each patch of ground, under a tile across, takes the photo from another place: a smooth noise over the tiles,
    // stepped eight times over its range, picks an offset into the photo, and one take cross-fades into the next, its
    // brighter grains lasting longer, as stones lie over each other. A row layer moves only along its rows. The takes
    // were the tile itself and the tile turned 37 degrees, mixed by a noise 4.3 m across: over a stretch that size the
    // photo repeated every tile, and from the drone the asphalt's few dark stains and its crack, 1 m apart, stood in a
    // grid down the road like bubble wrap (page 8 at 1,500 m; with the tile at 2 m the grid's spacing doubled). Offsets
    // stepped by that slow noise only broke the grid up in places (preview, 15 Dec 2026).
    float take = OLD_PhotoNoise(uv1 * 1.3) * 8.0;
    float ia = floor(take);
    float2 rowMask = tile.z < 0.5 ? float2(1.0, 1.0) : float2(1.0, 0.0);
    float2 uvA = uv1 + sin(float2(3.0, 7.0) * ia) * rowMask;
    float2 uvB = uv1 + sin(float2(3.0, 7.0) * (ia + 1.0)) * rowMask;
    float3 cA = _OLD_GroundTex.SampleGrad(sampler_OLD_GroundTex, float3(uvA, layer), dx1, dy1).rgb;
    float3 cB = _OLD_GroundTex.SampleGrad(sampler_OLD_GroundTex, float3(uvB, layer), dx1, dy1).rgb;
    float w = smoothstep(0.3, 0.7, take - ia - 0.3 * dot(cA - cB, float3(0.3, 0.55, 0.15)));
    float3 c = lerp(cA, cB, w);
    float3 mean = _OLD_GroundTex.SampleLevel(sampler_OLD_GroundTex, float3(0.5, 0.5, layer), 10.0).rgb;   // its 1x1 mip
    // Its blotches (a stain, a patch of grit, a tuft, over a tenth of a metre) divided out past arm's reach, and on a
    // stained photo (tile.w: the town lot's oil) by half close by too: they repeat with the tile, every metre or two,
    // and from a height read as a grid of dots (the drone saw them over page 7's lots, 14 Dec 2026). Its grain stays;
    // the painted ground's own mottle varies it from there on. A row layer keeps them: its furrows are its blotches.
    // A stained photo's few big stains go too wherever its tile covers less than about 130 pixels square, however
    // fine the pixel: the drone over page 2's diner lot at 150 m, a pixel 3 cm across, still saw a cluster of oil
    // spots every 2 m (15 Dec 2026). (By its area on screen: seen low along the road a tile is short but wide.)
    if (tile.z < 0.5)
    {
        float tilePx = rsqrt(max(abs(dx1.x * dy1.y - dx1.y * dy1.x), 1e-12));
        float keep = near * lerp(1.0, smoothstep(80.0, 180.0, tilePx), tile.w);
        float3 coarse = lerp(_OLD_GroundTex.SampleLevel(sampler_OLD_GroundTex, float3(uvA, layer), 5.0).rgb,
                             _OLD_GroundTex.SampleLevel(sampler_OLD_GroundTex, float3(uvB, layer), 5.0).rgb, w);
        c *= lerp(float3(1.0, 1.0, 1.0), mean / max(coarse, 0.02), 1.0 - keep * (1.0 - 0.5 * tile.w));
    }
    float3 detail = col * c / max(mean, 0.02);
    float lumPaint = dot(col, float3(0.3, 0.55, 0.15));
    float lumMean = dot(mean, float3(0.3, 0.55, 0.15));
    // Its colours about its average, not its average itself: where the photo's average is another colour than the paint
    // (page 8's red dirt under a dusty brown desert), the ground within 20 m of the camera took the photo's and stood
    // as an orange band along the road that moved with the car (preview, 15 Dec 2026).
    float3 own = max(col + (c - mean) * (lumPaint / max(lumMean, 0.02)), 0.0);
    if (near > 0.001)
    {
        float3 n = lerp(_OLD_GroundNrm.SampleGrad(sampler_OLD_GroundTex, float3(uvA, layer), dx1, dy1).rgb,
                        _OLD_GroundNrm.SampleGrad(sampler_OLD_GroundTex, float3(uvB, layer), dx1, dy1).rgb, w) * 2.0 - 1.0;
        slope += -n.xy / max(n.z, 0.35) * 0.5 * near;
    }
    return lerp(detail, own, tile.y * near);
}

#endif
