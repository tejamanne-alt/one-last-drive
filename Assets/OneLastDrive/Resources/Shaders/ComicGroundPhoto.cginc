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

// A ground photo over a painted colour. p: the point in metres in the photo's own frame (x along its rows, for a row
// layer), dpx and dpy its change to the next pixel across and down (taken before any branch: inside one the GPU's
// own are undefined where a 2x2 block of pixels splits, and the tile would sparkle along a field's edge); near:
// OLD_PhotoNear; seed: a slow noise (0..1) that mixes two samples of it, the second moved (and, without rows, turned)
// so its repeat doesn't show. The photo's texture multiplies the paint (its own variation about its average); close
// by its own colours show too (a green blade in the straw, a red grain in the grit), as differences from its average
// laid on the paint at the paint's brightness, so the level's palette and grade hold. slope: adds the photo's relief,
// dh/dp, for the caller to bend the normal with.
float3 OLD_GroundPhoto(float3 col, float layer, float2 p, float2 dpx, float2 dpy, float near, float seed, inout float2 slope)
{
    if (_OLD_GroundOn.x < 0.5 || layer < -0.5)
        return col;
    float4 tile = _OLD_GroundTile[(int)layer];
    float2 uv1 = p / tile.x, dx1 = dpx / tile.x, dy1 = dpy / tile.x;
    float2 uv2 = uv1 + float2(0.41, 0.0), dx2 = dx1, dy2 = dy1;
    if (tile.z < 0.5)
    {
        // Turned 37 degrees and scaled a little: its repeat falls out of step with the first sample's.
        float2x2 turn = float2x2(0.727, -0.548, 0.548, 0.727);
        uv2 = mul(turn, uv1) + 0.29;
        dx2 = mul(turn, dx1);
        dy2 = mul(turn, dy1);
    }
    float w = smoothstep(0.3, 0.7, seed);
    float3 c = lerp(_OLD_GroundTex.SampleGrad(sampler_OLD_GroundTex, float3(uv1, layer), dx1, dy1).rgb,
                    _OLD_GroundTex.SampleGrad(sampler_OLD_GroundTex, float3(uv2, layer), dx2, dy2).rgb, w);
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
        float3 coarse = lerp(_OLD_GroundTex.SampleLevel(sampler_OLD_GroundTex, float3(uv1, layer), 5.0).rgb,
                             _OLD_GroundTex.SampleLevel(sampler_OLD_GroundTex, float3(uv2, layer), 5.0).rgb, w);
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
        float3 n = lerp(_OLD_GroundNrm.SampleGrad(sampler_OLD_GroundTex, float3(uv1, layer), dx1, dy1).rgb,
                        _OLD_GroundNrm.SampleGrad(sampler_OLD_GroundTex, float3(uv2, layer), dx2, dy2).rgb, w) * 2.0 - 1.0;
        slope += -n.xy / max(n.z, 0.35) * 0.5 * near;
    }
    return lerp(detail, own, tile.y * near);
}

#endif
