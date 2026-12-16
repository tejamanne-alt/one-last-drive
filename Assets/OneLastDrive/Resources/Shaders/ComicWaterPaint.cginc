// One Last Drive: river water and the open sea (ComicWater.shader; the look preview's look/water.hlsl draws it too).
// Opaque and light enough for the phone:
//   - the sky mirrored toward the horizon (a Fresnel blend to the sky's top and horizon colours, the same globals the
//     sky and ground use), a darker, browner body looking down into it;
//   - slow ripples running downstream (two layers of value noise in metres, the Vermilion's 1.9 m across and 1.7 m
//     along on every river) that break the mirror into bands, and the sun's glints on them. They fade where a ripple
//     is smaller than a pixel, leaving long soft swells 40 m across and 120 m along: laid by the river's width, page 3's
//     1.4 km Mississippi ran its ripples 100 m across and streaked from the bridge like a ploughed field (preview,
//     14 Dec 2026);
//   - a paler, muddier band where it meets the banks (uv.x 0 and 1 are its edges);
//   - on the sea, surf on the beach (OLD_Surf).
// The open sea (_Sea 1, RiverDef.Sea: page 9's Pacific) has its waves the same size every way, in metres across the
// world, and no banks: a river's ripples, laid by its width and length, ran 3 m one way and 860 m the other across a
// 6 km sea and streaked it (Unity check, 2 Dec 2026).
// Needs ComicLight.cginc (the fog and the sky's colours).
#ifndef OLD_WATER_PAINT
#define OLD_WATER_PAINT

float4 _Deep, _Shallow;
float _Flow;
float _Sea;
float4 _OLD_SunTowardC, _OLD_SunColC;

float OLD_WaterHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float OLD_WaterNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OLD_WaterHash(i), OLD_WaterHash(i + float2(1, 0)), f.x),
                lerp(OLD_WaterHash(i + float2(0, 1)), OLD_WaterHash(i + float2(1, 1)), f.x), f.y);
}

// The sea's surf on its beach (page 9: the Pacific met the sand in a hard line, review of 14 Dec 2026): breakers coming
// in every 14 m over the last 60 m, each a crest of white water with its foam trailing out behind it, in long lines
// broken here and there (9 m pieces read as a road's dashed line from above), and the swash running up the sand at the
// edge. edge: metres to the water's edge; along: metres along the shore. 0..1.
// Where a band would be under a couple of pixels (no specks) the surf zone is its bands' average, a pale reach of foam
// (from the pier's deck, 200 m off, the bands faded out and the sea met the sand in a hard line again: 14 Dec 2026).
float OLD_Surf(float edge, float along, float t)
{
    float px = fwidth(edge);
    float u = frac(edge / 14.0 + t * 0.2 + 0.3 * OLD_WaterNoise(float2(along / 70.0, 2.0))) - 0.5;   // 0 at the crest
    float crest = u < 0.0 ? exp(-u * u * 49.0) : exp(-u * 9.0) * (0.75 + 0.25 * OLD_WaterNoise(float2(along / 3.0, edge / 3.0)));
    float broken = smoothstep(0.2, 0.55, OLD_WaterNoise(float2(along / 38.0, edge / 14.0 + t * 0.05)));
    float far = smoothstep(0.4, 1.0, px);
    float breakers = lerp(crest * broken, 0.22 + 0.1 * OLD_WaterNoise(float2(along / 40.0, 1.0)), far)
                   * (1.0 - smoothstep(12.0, 60.0, edge));
    float swash = 1.0 - smoothstep(0.0, 2.0 + 2.0 * OLD_WaterNoise(float2(along / 7.0 + t * 0.05, 3.0)), edge);
    return saturate(max(breakers * 0.8, swash * (1.0 - smoothstep(0.6, 1.5, px))));
}

// The water at wp, uv across (x 0..1), along (y, metres) and half its width (z, metres), seen from cam at time t
// (seconds): its colour, fogged.
float3 OLD_PaintWater(float3 wp, float3 uv, float3 cam, float t)
{
    float3 V = normalize(cam - wp);
    // Metres across from the middle and along, running downstream; the sea's the same every way.
    float2 m = lerp(float2((uv.x - 0.5) * 2.0 * uv.z, uv.y - t * _Flow), wp.xz + float2(t * 0.3, t * 0.2), _Sea);
    float2 p = lerp(float2(m.x * 0.26, m.y * 0.3), m * 0.2, _Sea);
    // Each layer's strength by how many pixels a ripple spans (1 when it spans several, 0 when it's under one).
    float2 fw = fwidth(p);
    float px = max(fw.x, fw.y);
    float k1 = 1.0 - smoothstep(0.15, 0.6, px * 2.0), k2 = 1.0 - smoothstep(0.15, 0.6, px * 5.3);
    float n1 = OLD_WaterNoise(p * 2.0), n2 = OLD_WaterNoise(p * 5.3 + 17.0 + float2(t * 0.15, 0.0));
    float n3 = OLD_WaterNoise(lerp(float2(m.x / 40.0, m.y / 120.0), m / 60.0, _Sea) + 5.0);
    float3 N = normalize(float3((n1 - 0.5) * 0.28 * k1 + (n2 - 0.5) * 0.12 * k2, 1.0, (n2 - 0.5) * 0.3 * k2 + (n3 - 0.5) * 0.12));
    float facing = saturate(dot(N, V));
    // The mirror held to six parts in ten even at a grazing look, and the sky darkened in it, as a river's
    // brown-green water darkens what it mirrors: at the full sky the Vermilion read from the crane as a pale
    // grey wash, a gravel bed, not water (Unity check, 30 Nov 2026).
    float fres = 0.05 + 0.55 * pow(1.0 - facing, 5.0);
    float3 R = reflect(-V, N);
    float3 sky = lerp(_OLD_SkyHorizonC.rgb, _OLD_SkyTopC.rgb, saturate(R.y * 1.6)) * 0.8;
    float bank = smoothstep(0.3, 0.5, abs(uv.x - 0.5)) * (1.0 - _Sea);
    float3 body = lerp(_Deep.rgb, _Shallow.rgb, bank);
    float3 col = lerp(body, sky, fres * (1.0 - bank * 0.6));
    // The sun's glints on the ripples: the sun's disc mirrored, gone as it is lost in cloud (_OLD_SunSoft; the sky's
    // own mirror above carries its light then). Page 3's rain deck asks for "broad highlights, no glints", and the
    // Mississippi still drew a clear sun's glints, scattered white flecks beside the bridge (drone, 15 Dec 2026).
    // (Spread as broad as ComicLight spreads a highlight, it lit the whole river from above and showed the ripples'
    // noise as a grid of blocks.)
    float3 L = normalize(_OLD_SunTowardC.xyz + float3(0.0, 0.0001, 0.0));
    float glint = pow(saturate(dot(R, L)), 160.0) * _OLD_SunTowardC.w * (1.0 - smoothstep(0.1, 0.4, _OLD_SunSoft));
    col += _OLD_SunColC.rgb * glint * 2.2;
    // The surf, lit by the sky and the low sun.
    float surf = _Sea * OLD_Surf((0.5 - abs(uv.x - 0.5)) * 2.0 * uv.z, uv.y, t);
    col = lerp(col, _OLD_SkyHorizonC.rgb * 0.95 + _OLD_SunColC.rgb * 0.12, surf);
    // Fogged as the land is (OLD_FogAmountAt), so the water's far reaches fade with their banks.
    return lerp(col, _OLD_FogColor.rgb, OLD_FogAmountAt(wp, cam));
}

#endif
