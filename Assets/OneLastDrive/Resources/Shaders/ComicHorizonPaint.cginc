// One Last Drive: the far land's colour (ComicHorizon.shader's rings, Game/LandView.cs's Horizon). Plain HLSL with no
// Unity includes, so tools/preview draws the same.
//
// Owner, 29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks ... should be cinematic and realistic." The
// horizon's layers were flat cut-outs of one colour each, and Oklahoma's buttes read as cardboard. Each ring is still a
// silhouette at its true distance (its profile's height by azimuth, HorizonPlan), but now lit as the land it stands
// for, from the profile's height and slope at each point and the sun's direction:
//   - a city's towers (kind 3; page 1's Chicago): flat facades facing the eye, dark against the sky, scattered lit
//     windows, the sides turned to the sun a shade lighter (they drew as rock walls until 30 Nov 2026);
//   - buttes and mesas (kind 2): a pale talus apron at the foot, cliff walls banded with strata and cut by gullies,
//     a dark caprock at the top; flanks lit or shaded by which way they face the sun, a bright rim when it's behind;
//   - tree lines (kind 1): lumpy crowns, lit on top and dark at their feet, gaps between them;
//   - swells (kind 0): gentle slopes lit by the sun, with patchy fields;
// then all of it fades into the haze by its layer's distance, the low ground more. At night the sun's strength (w)
// falls toward 0 and each ring goes back to its plain silhouette colour.

#ifndef OLD_HORIZON_PAINT_INCLUDED
#define OLD_HORIZON_PAINT_INCLUDED

float4 _OLD_SunTowardC;     // xyz toward the sun (or moon), w how strongly it lights the far land (0..1)
float4 _OLD_SunColC;        // its colour (linear, about 1 at its brightest channel)

float OLD_HHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_HNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OLD_HHash(i), OLD_HHash(i + float2(1.0, 0.0)), u.x),
                lerp(OLD_HHash(i + float2(0.0, 1.0)), OLD_HHash(i + float2(1.0, 1.0)), u.x), u.y);
}

// How much of a detail repeating every `period` (in some unit) to keep where a pixel spans `fw` of the same unit: all of
// it from 5 pixels a repeat, none under 2. A ring 7 km off spans 1.5 to 3 m a pixel; drawn finer than that, the cliffs'
// strata and gullies broke into regular stripes across the mesas (the owner's screenshot of page 5, 14 Dec 2026: "the
// starting point background isn't realistic").
float OLD_HKeep(float period, float fw)
{
    return saturate((period / max(fw, 1e-4) - 2.0) / 3.0);
}

// Three octaves of noise, each faded to its middle where it's finer than the pixel (fw: a pixel's span in p's units).
float OLD_HFbm(float2 p, float fw)
{
    return 0.5 + (OLD_HNoise(p) - 0.5) * 0.5 * OLD_HKeep(1.0, fw)
               + (OLD_HNoise(p * 2.03 + 7.1) - 0.5) * 0.3 * OLD_HKeep(1.0 / 2.03, fw)
               + (OLD_HNoise(p * 4.11 + 3.7) - 0.5) * 0.2 * OLD_HKeep(1.0 / 4.11, fw);
}

// base: the ring's silhouette colour (linear, before haze); haze, hazeAmt: the haze's colour and how far into it this
// ring goes; az01: azimuth 0..1; h: metres above the land's base here; top: the profile's height here (metres);
// slope: the profile's rise per metre along the ring; dir: the horizontal direction out from the eye; kind: as above;
// dist: the ring's true distance (metres).
float3 OLD_HorizonColor(float3 base, float3 haze, float hazeAmt, float az01, float h, float top, float slope,
                        float3 dir, float kind, float dist)
{
    float3 up = float3(0.0, 1.0, 0.0);
    float3 along = float3(dir.z, 0.0, -dir.x);           // the way the azimuth grows
    float s = az01 * dist * 6.2831853;                    // metres along the ring at its true distance
    float u = saturate(h / max(top, 0.5));                // 0 at its foot, 1 at its top edge
    // A pixel's span along the ring and up it, in metres (outside the branches below, as derivatives must be).
    float fs = fwidth(s), fh = fwidth(h);
    float3 albedo = base;
    float3 n;
    float rimEdge = smoothstep(0.9, 1.0, u);

    if (kind > 2.5)
    {
        // A city's towers: flat facades facing the eye; a tower's edge, where the profile steps, turned to the side.
        n = normalize(-dir + along * clamp(-slope * 3.0, -1.2, 1.2));
        float2 cell = float2(floor(s * 0.25), floor(h * 0.3));
        float window = step(0.5, frac(s * 0.25)) * step(0.45, frac(h * 0.3)) * step(0.78, OLD_HNoise(cell))
                     * min(OLD_HKeep(4.0, fs), OLD_HKeep(3.3, fh));
        albedo = base * 0.6 + float3(1.0, 0.8, 0.5) * window * 0.3 * (1.0 - rimEdge);
    }
    else if (kind > 1.5)
    {
        // Buttes and mesas. Only the high ground has walls: the low swells between them are all talus and grass.
        float cliff = smoothstep(14.0, 34.0, top);
        float talusTop = 0.42 + 0.16 * (OLD_HFbm(float2(s * 0.004, 1.7), fs * 0.004) - 0.5);
        float wall = smoothstep(talusTop - 0.05, talusTop + 0.05, u) * cliff;
        float gully = OLD_HFbm(float2(s * 0.05, h * 0.012), max(fs * 0.05, fh * 0.012));
        float3 nWall = normalize(-dir + along * (-slope * 0.9 + (gully - 0.5) * 1.4));
        float3 nTalus = normalize(-dir * 0.55 + up * 0.8 + along * (-slope * 0.5));
        n = normalize(lerp(nTalus, nWall, wall));
        // The wall's strata, its gullies' shade, the caprock's dark band; the talus paler, dusted.
        float bands = 0.86 + 0.14 * OLD_HKeep(5.7, fh) * sin(h * 1.1 + OLD_HFbm(float2(s * 0.003, 3.1), fs * 0.003) * 6.0)
                    + 0.06 * OLD_HKeep(1.1, fh) * (OLD_HNoise(float2(s * 0.01, h * 0.9)) - 0.5);
        float gullyShade = 1.0 - 0.4 * smoothstep(0.52, 0.72, gully);
        float cap = smoothstep(0.86, 0.93, u) * cliff;
        float3 wallCol = albedo * bands * gullyShade * lerp(1.0, 0.72, cap);
        float3 talusCol = albedo * (1.08 + 0.12 * (OLD_HFbm(float2(s * 0.02, h * 0.05), max(fs * 0.02, fh * 0.05)) - 0.5));
        albedo = lerp(talusCol, wallCol, wall);
    }
    else if (kind > 0.5)
    {
        // Tree lines: crowns in lumps along the line, lit from above, dark where they meet the ground.
        float clump = OLD_HFbm(float2(s * 0.09, h * 0.14), max(fs * 0.09, fh * 0.14));
        n = normalize(-dir * 0.6 + up * (0.25 + 0.9 * u) + along * (clump - 0.5) * 1.6);
        albedo *= lerp(0.55, 1.12, pow(u, 0.7)) * (0.85 + 0.3 * clump);
    }
    else
    {
        // Swells: gentle slopes, fields and pasture in patches.
        n = normalize(-dir * 0.5 + up * 0.85 + along * (-slope * 0.6));
        albedo *= 0.92 + 0.16 * OLD_HFbm(float2(s * 0.008, u * 3.0), fs * 0.008);
    }

    // The light: around the silhouette's own colour (its average), the lit side brighter and warmer, the shade
    // darker and cooler; a thin bright rim along the top when the sun is behind it.
    float3 L = _OLD_SunTowardC.xyz;
    float lit = saturate(dot(n, L));
    float3 warm = lerp(float3(1.0, 1.0, 1.0), _OLD_SunColC.rgb, 0.45);
    float3 lightK = lerp(float3(0.62, 0.66, 0.78), 1.35 * warm, lit);
    float3 col = albedo * lerp(float3(1.0, 1.0, 1.0), lightK, _OLD_SunTowardC.w);
    float behind = pow(saturate(dot(dir, L) * 1.2), 3.0);
    col += base * warm * rimEdge * behind * 0.6 * _OLD_SunTowardC.w;
    // Aerial perspective: the ring's distance, and a little more down low where the air is thickest.
    float hz = saturate(hazeAmt + (1.0 - hazeAmt) * 0.12 * (1.0 - u));
    return lerp(col, haze, hz);
}

#endif
