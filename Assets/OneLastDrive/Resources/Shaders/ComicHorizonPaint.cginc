// One Last Drive: the far land's colour (ComicHorizon.shader's rings, Game/LandView.cs's Horizon). Plain HLSL with no
// Unity includes, so tools/preview draws the same.
//
// Owner, 29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks ... should be cinematic and realistic." The
// horizon's layers were flat cut-outs of one colour each, and Oklahoma's buttes read as cardboard. Each ring is still a
// silhouette at its true distance (its profile's height by azimuth, HorizonPlan), but now lit as the land it stands
// for, from the profile's height and slope at each point and the sun's direction:
//   - a city (kind 3; page 1's Chicago and its mills): each building its own make, glass or stone, seen corner-on with
//     one face to the sun and one in shade, lit rooms, plant floors; fires along its foot when it burns;
//   - buttes and mesas (kind 2): a pale talus apron at the foot, chuted under the gullies, cliff walls banded with
//     strata and cut by gullies, a dark caprock at the top; flanks lit or shaded by which way they face the sun, a
//     bright rim when it's behind;
//   - tree lines (kind 1): lumpy crowns, lit on top and dark at their feet, gaps between them;
//   - swells (kind 0): gentle slopes lit by the sun, with patchy fields; a range's mountains cut into lit spurs;
// then all of it fades into the haze by its layer's distance, the low ground more. At night the sun's strength (w)
// falls toward 0 and each ring goes back to its plain silhouette colour.

#ifndef OLD_HORIZON_PAINT_INCLUDED
#define OLD_HORIZON_PAINT_INCLUDED

float4 _OLD_SunTowardC;     // xyz toward the sun (or moon), w how strongly it lights the far land (0..1)
float4 _OLD_SunColC;        // its colour (linear, about 1 at its brightest channel)
float4 _OLD_Smoke;          // a burning city's smoke (Palette's LookPreset.Smoke): bearings from, to (degrees), columns, darkness
float _HorizonCell;         // a city's slot, degrees (HorizonPlan.Layer.Cell): which building a pixel is on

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
// slope: the profile's rise per metre along the ring; faces: how its faces fall from the crest (HorizonPlan.Faces);
// dir: the horizontal direction out from the eye; kind: as above; dist: the ring's true distance (metres).
float3 OLD_HorizonColor(float3 base, float3 haze, float hazeAmt, float az01, float h, float top, float slope,
                        float4 faces, float3 dir, float kind, float dist)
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
    float3 L = _OLD_SunTowardC.xyz;
    float backlit = 0.0, glow = 0.0;     // a range against the sun: its shade deeper, its faces lit by the sky's glow

    if (kind > 2.5)
    {
        // A city: each building in its own slot round the ring (HorizonPlan's Towers and Mills), its own make, glass
        // or stone, lighter or darker. Most are seen corner-on, two faces, one turned to each side, so the low sun
        // lights one and leaves the other in shade; a third stand square to the eye. Rooms lit here and there in pairs
        // of floors, a darker band of plant floors every 40 to 70 m, glass mirroring the haze. (One flat facade colour
        // for the whole city read as grey cut-outs in the Unity tour of 14 Dec 2026, against frame 1's detailed skyline.)
        float cu = az01 * 360.0 / max(_HorizonCell, 0.01);
        float id = floor(cu), fx = frac(cu);
        float tone = OLD_HHash(float2(id, 7.3)), glass = step(0.55, OLD_HHash(float2(id, 2.9)));
        float side = (fx < 0.3 + 0.4 * OLD_HHash(float2(id, 5.1)) ? -0.8 : 0.8) * step(0.33, OLD_HHash(float2(id, 8.7)));
        n = normalize(-dir + along * (side + clamp(-slope * 3.0, -1.2, 1.2)));
        float keep = min(OLD_HKeep(6.0, fs), OLD_HKeep(7.6, fh));
        float lights = step(0.93, OLD_HHash(float2(floor(s / 6.0), floor(h / 7.6)) + id * 13.0))
                     * step(0.3, frac(s / 6.0)) * step(0.35, frac(h / 7.6)) * keep;
        float bandP = 40.0 + 30.0 * OLD_HHash(float2(id, 1.9));
        float band = step(0.93, frac(h / bandP + tone)) * OLD_HKeep(bandP * 0.07, fh);
        float3 face = lerp(base * (0.42 + 0.3 * tone), haze * 0.6 + base * 0.2, glass * 0.3);
        // (The rooms dim and amber, few: at 1 in 5 and near white they speckled the towers with dots, which the owner
        // has ruled out.)
        albedo = face * (1.0 - 0.35 * band) * (1.0 + float3(0.5, 0.22, 0.0) * lights * (1.0 - rimEdge));
    }
    else if (kind > 1.5)
    {
        // Buttes and mesas. Only the high ground has walls: the low swells between them are all talus and grass.
        float cliff = smoothstep(14.0, 34.0, top);
        // The cliff's foot climbs into the gullies' mouths as cones of scree and falls under the buttresses between.
        // (Level but for a slow wander, it ran along the far mesas as a ruled line over a flat pink band, a stage
        // curtain's: page 8's high camera at 1,500 m, 15 Dec 2026.)
        float talusTop = 0.42 + 0.16 * (OLD_HFbm(float2(s * 0.004, 1.7), fs * 0.004) - 0.5)
                       + 0.16 * (OLD_HFbm(float2(s * 0.03, 5.3), fs * 0.03) - 0.5);
        float wall = smoothstep(talusTop - 0.05, talusTop + 0.05, u) * cliff;
        float gully = OLD_HFbm(float2(s * 0.05, h * 0.012), max(fs * 0.05, fh * 0.012));
        // The wall's gullies run on down the talus as chutes, straight down the fall line, one bank to the light and
        // one away, dying out into the apron at the foot.
        float2 qr = float2(s * 0.05, h * 0.004);
        float fr = max(fs * 0.05, fh * 0.004);
        float rill = (OLD_HFbm(qr + float2(0.2, 0.0), fr) - OLD_HFbm(qr - float2(0.2, 0.0), fr))
                   * cliff * smoothstep(0.0, talusTop, u);
        float3 nWall = normalize(-dir + along * (-slope * 0.9 + (gully - 0.5) * 1.4));
        float3 nTalus = normalize(-dir * 0.55 + up * 0.8 + along * (-slope * 0.5 + clamp(rill * 4.0, -0.7, 0.7)));
        n = normalize(lerp(nTalus, nWall, wall));
        // The wall's strata, its gullies' shade, the caprock's dark band; the talus paler, dusted.
        // Beds of uneven thickness, some bold and some faint, warped and pinching out along the wall. (A sine of one
        // period, 5.7 m, drew even stripes like a screen's scanlines across page 7's and 8's far mesas; preview,
        // 14 Dec 2026.)
        float hb = h / 11.0 + OLD_HFbm(float2(s * 0.003, 3.1), fs * 0.003) * 3.0;
        float bands = 0.88 + 0.26 * OLD_HKeep(11.0, fh) * (OLD_HNoise(float2(hb, 7.0)) - 0.5)
                    + 0.12 * OLD_HKeep(3.7, fh) * (OLD_HNoise(float2(hb * 3.0, s * 0.004)) - 0.5);
        float gullyShade = 1.0 - 0.4 * smoothstep(0.52, 0.72, gully);
        float cap = smoothstep(0.86, 0.93, u) * cliff;
        float3 wallCol = albedo * bands * gullyShade * lerp(1.0, 0.72, cap);
        // The talus, dusted paler, but darker just under the cliff where the fresh fall lies and the wall shades it.
        float under = smoothstep(talusTop - 0.16, talusTop - 0.03, u) * cliff;
        float3 talusCol = albedo * (1.04 + 0.12 * (OLD_HFbm(float2(s * 0.02, h * 0.05), max(fs * 0.02, fh * 0.05)) - 0.5))
                        * (1.0 - 0.22 * under);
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
        // Swells: gentle slopes, fields and pasture in patches. A range's mountains (its crest far above the swells),
        // as frame 7's Sandias stand at first light: each summit with a spur falling under it, one flank turned up the
        // range and one down it, widening as it falls, and a ravine under each saddle (HorizonPlan.Faces: a face takes
        // the run of the crest over it, the larger scales the deeper it is below it), the spurs' backs catching the sky and the
        // ravines dark, gullies streaking the faces down the fall line. (Lit by the profile's own slope alone, the faces
        // were one flat tone, and a slanted noise for spurs drew even hatching across them; preview, 15 Dec 2026.)
        // Foothills (a crest a few hundred metres up) stay rounded: broad faces, no gullies, which on a low ridge stood
        // in a row like a curtain's folds (preview, 15 Dec 2026).
        float mtn = smoothstep(60.0, 220.0, top);
        float rugged = smoothstep(250.0, 700.0, top);
        float d = max(top - h, 0.0);
        float fall = lerp(0.1 * faces.x + 0.35 * faces.y + 0.55 * faces.z, 0.45 * faces.x + 0.35 * faces.y + 0.2 * faces.z,
                          rugged * (1.0 - smoothstep(0.0, 500.0, d)));
        float rib = clamp(lerp(faces.w, faces.w * 0.5, smoothstep(100.0, 600.0, d)) / 35.0, -1.0, 1.0);
        float gully = OLD_HFbm(float2(s * 0.016 + h * 0.004, h * 0.007), max(fs * 0.016, fh * 0.007));
        // Lesser spurs and ravines between them down the fall line, slanting a little as they fall: each turned by
        // which side of a fold in the noise it is on.
        float2 q = float2(s * 0.012 + d * 0.0012, d * 0.0035);
        float fq = max(fs * 0.012, fh * 0.0035);
        float rill = OLD_HFbm(q + float2(0.12, 0.0), fq) - OLD_HFbm(q - float2(0.12, 0.0), fq);
        float turn = lerp(-slope * 0.6, clamp(-fall * 2.4 + rugged * ((gully - 0.5) * 0.6 + rill * 5.0), -2.2, 2.2), mtn);
        n = normalize(-dir * 0.5 + up * lerp(0.85, 0.42 + 0.16 * rib, mtn) + along * turn);
        albedo *= (0.92 + 0.16 * OLD_HFbm(float2(s * 0.008, u * 3.0), fs * 0.008))
                * (1.0 + mtn * (0.14 * rib - 0.28 * rugged * smoothstep(0.56, 0.74, gully)));
        // Seen against a low sun, the faces the eye sees get none of it: slate in their shade, and only the flanks
        // turned to the left lit pink, by the glow of the dawn's sky and cloud there, the high ground most (frame 7's
        // Sandias at first light, the sun behind them).
        backlit = mtn * saturate(dot(dir, L) * 1.6) * saturate(1.0 - L.y * 2.5);
        float3 Lg = normalize(up * 0.35 - dir * 0.1 - along * 0.95);
        glow = backlit * saturate(dot(n, Lg) * 1.4 - 0.4) * smoothstep(0.15, 0.75, u);
    }

    // The light: around the silhouette's own colour (its average), the lit side brighter and warmer, the shade
    // darker and cooler; a thin bright rim along the top when the sun is behind it.
    float lit = max(saturate(dot(n, L)), glow);
    float3 warm = lerp(float3(1.0, 1.0, 1.0), _OLD_SunColC.rgb, 0.45);
    float3 lightK = lerp(lerp(float3(0.62, 0.66, 0.78), float3(0.12, 0.17, 0.4), backlit), (1.35 + 0.35 * glow) * lerp(warm, _OLD_SunColC.rgb, 0.6 * glow), lit);
    float3 col = albedo * lerp(float3(1.0, 1.0, 1.0), lightK, _OLD_SunTowardC.w);
    float behind = pow(saturate(dot(dir, L) * 1.2), 3.0);
    col += base * warm * rimEdge * behind * 0.6 * _OLD_SunTowardC.w;
    // A burning city (LookPreset.Smoke over its bearings): fires glowing along its foot, in patches.
    if (kind > 2.5 && _OLD_Smoke.z > 0.5)
    {
        float azd = az01 * 360.0;
        float inside = smoothstep(_OLD_Smoke.x - 4.0, _OLD_Smoke.x, azd) * smoothstep(_OLD_Smoke.y + 4.0, _OLD_Smoke.y, azd);
        float fire = smoothstep(0.5, 0.8, OLD_HNoise(float2(s * 0.012, 2.0))) * exp(-abs(h) / 40.0);
        col += float3(1.0, 0.42, 0.12) * fire * inside * 0.8;
    }
    // Aerial perspective: the ring's distance, and a little more down low where the air is thickest. A ring that is
    // the plain going on, a tree line (kind 1) or the low swell at the land's own edge (kind 0 within its 3 km), stands
    // in the land's air, so it is never clearer than the land at its distance, as far out as the land is drawn
    // (LandTiles' 3 km). Under page 3's overcast (haze 30 m to 1.1 km) the tree lines at their fixed 0.42 drew as a
    // clear olive slab over land already gone to haze, and pages 4 and 5's swell as a flat olive stripe under their
    // hills (preview from 1,500 m up, 15 Dec 2026). Hills, mesas and towers keep their own haze, standing above it.
    if ((kind > 0.5 && kind < 1.5) || (kind < 0.5 && dist <= 3000.0))
        hazeAmt = max(hazeAmt, OLD_FogAmountAtDist(min(dist, 3000.0)));
    float hz = saturate(hazeAmt + (1.0 - hazeAmt) * 0.12 * (1.0 - u));
    return lerp(col, haze, hz);
}

#endif
