// One Last Drive: river water and the open sea (ComicWater.shader; the look preview's look/water.hlsl draws it too).
// Opaque and light enough for the phone:
//   - the sky mirrored toward the horizon (a Fresnel blend to the sky's top and horizon colours, the same globals the
//     sky and ground use), a darker, browner body looking down into it;
//   - slow ripples running downstream (two layers of value noise in metres, the Vermilion's 1.9 m across and 1.7 m
//     along on every river) that break the mirror into bands, and the sun's glints on them. They fade where a ripple
//     is smaller than a pixel, leaving long soft swells 40 m across and 120 m along: laid by the river's width, page 3's
//     1.4 km Mississippi ran its ripples 100 m across and streaked from the bridge like a ploughed field (preview,
//     14 Dec 2026);
//   - a paler, muddier band where it meets the banks (uv.x 0 and 1 are its edges).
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
    // The sun's glints on the ripples.
    float3 L = normalize(_OLD_SunTowardC.xyz + float3(0.0, 0.0001, 0.0));
    float glint = pow(saturate(dot(R, L)), 160.0) * _OLD_SunTowardC.w;
    col += _OLD_SunColC.rgb * glint * 2.2;
    // Fogged as the land is (OLD_FogAmountAt), so the water's far reaches fade with their banks.
    return lerp(col, _OLD_FogColor.rgb, OLD_FogAmountAt(wp, cam));
}

#endif
