// One Last Drive: a concrete flood channel (page 9's Los Angeles River: Landscape.ChannelDepth), painted per pixel in
// the main road's own metres, across from its centre line and along it. The road (ComicRoadPaint.cginc, kind -1) and the
// ground beside it (ComicGroundPaint.cginc, OLD_PaintChannel) both lay the bed from OLD_ChannelBed, so its slabs and
// joints run on unbroken from one mesh to the other. Plain HLSL with no Unity includes (tools/shaders compiles it).
//
// The river as it runs through the city: a bed of concrete poured in slabs, their joints sealed dark, a film of silt the
// floods leave streaked the way the water runs; walls cast in panels with a weep hole low in each and a stain run down
// from it, a dark band of old water and algae at their foot, and patches where tags were painted out, each a different
// grey. (Owner, 14 Dec 2026: "Game should be an artful escape. Don't miss the details of each asset". The stretch was a
// town street lined with jersey barriers.)

#ifndef OLD_CHANNEL_PAINT_INCLUDED
#define OLD_CHANNEL_PAINT_INCLUDED

// The concrete, linear: a pale warm grey, bleached by the sun but old (a town's gutter pans are as light and greyer).
// At 0.44, new concrete's, the channel burned near white in page 9's low sun from the high camera (diag/channel on
// 1ce176d, 15 Dec 2026); poured in the 1930s and weathered, it reflects about a third.
static const float3 OLD_CHANNEL_CONCRETE = float3(0.37, 0.355, 0.32);

float OLD_ChanHash(float2 p)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float OLD_ChanNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = OLD_ChanHash(i), b = OLD_ChanHash(i + float2(1.0, 0.0));
    float c = OLD_ChanHash(i + float2(0.0, 1.0)), d = OLD_ChanHash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// How much of a pixel a line covers: d metres off its middle, w its half width, px metres a pixel covers. Finer than a
// pixel it spreads to one and fades by as much, so far off the joints thin away instead of breaking into specks.
float OLD_ChanLine(float d, float w, float px)
{
    float s = max(w, px * 1.5);
    return (1.0 - smoothstep(s * 0.5, s, abs(d))) * (w / s);
}

// The bed at (across, along): slabs 4.5 m across and 6 m along, each its own tone, their joints sealed dark; silt in
// broad patches and in streaks down the flow, settled darker along the joints; paler where the sun has bleached it;
// close by, the concrete's grain. px: metres a pixel covers there.
float3 OLD_ChannelBed(float across, float along, float px)
{
    float2 q = float2(across / 4.5, along / 6.0);
    float2 toJ = (0.5 - abs(frac(q) - 0.5)) * float2(4.5, 6.0);         // metres to the nearest joint, across and along
    float3 col = OLD_CHANNEL_CONCRETE * (0.94 + 0.1 * OLD_ChanHash(floor(q) + 11.0));
    float silt = OLD_ChanNoise(float2(across / 5.0, along / 22.0)) * 0.6 + OLD_ChanNoise(float2(across / 0.6, along / 9.0)) * 0.4;
    float settle = (1.0 - smoothstep(0.0, 0.35, min(toJ.x, toJ.y))) * saturate(1.5 - px * 4.0);
    col = lerp(col, col * float3(0.78, 0.72, 0.62), saturate(smoothstep(0.42, 0.78, silt) * 0.85 + settle * 0.25));
    col *= 1.0 + 0.08 * smoothstep(0.55, 0.75, OLD_ChanNoise(float2(across / 11.0 + 5.0, along / 31.0)));
    float grain = OLD_ChanNoise(float2(across, along) / 0.06) * 0.6 + OLD_ChanNoise(float2(across, along) / 0.21) * 0.4;
    col *= 1.0 + (grain - 0.5) * 0.12 * saturate(1.5 - px * 20.0);
    // (The joints along it fainter than those across: at the same weight the bed drew as squared paper from above.)
    float joint = max(0.45 * OLD_ChanLine(toJ.x, 0.02, px), OLD_ChanLine(toJ.y, 0.025, px));
    return col * (1.0 - 0.3 * joint);
}

// A wall at e metres past its toe, measured across the ground (it rises half a metre a metre: Landscape.ChannelSlope),
// along the road, on the left (side -1) or the right (1); px metres a pixel covers. Cast in panels 6 m long, their joints
// down the slope; in each a weep hole 0.8 m up and a rust-brown stain run down from it, streaks of runoff from the top,
// the dark band of old water and algae at the foot; and patches where tags were painted out, a grey or a beige a shade
// off the concrete's, crisp edged as a roller leaves them, now and then one over another.
float3 OLD_ChannelWall(float e, float along, float side, float px)
{
    float u = along / 6.0;
    float panel = floor(u);
    float inP = (u - panel) * 6.0;                                       // metres into the panel
    float3 col = OLD_CHANNEL_CONCRETE * (0.95 + 0.08 * OLD_ChanHash(float2(panel, side * 7.0)));
    float grain = OLD_ChanNoise(float2(along, e) / 0.07) * 0.6 + OLD_ChanNoise(float2(along, e) / 0.25) * 0.4;
    col *= 1.0 + (grain - 0.5) * 0.12 * saturate(1.5 - px * 20.0);
    // Runoff from the top, in streaks down the slope, and the weep hole's stain, widening as it runs down to the toe.
    float runs = smoothstep(0.55, 0.85, OLD_ChanNoise(float2(along / 0.8, e / 9.0 + side * 3.0)));
    col *= 1.0 - 0.12 * runs * smoothstep(2.0, 12.0, e);
    float hole = 1.6;                                                    // (0.8 m up the wall)
    float below = saturate((hole - e) / hole);
    float stainW = 0.09 + 0.22 * below;
    float stain = (1.0 - smoothstep(stainW * 0.6, stainW, abs(inP - 3.0 + 0.1 * (OLD_ChanNoise(float2(e * 2.0, panel)) - 0.5))))
                * step(e, hole) * (0.5 + 0.5 * OLD_ChanHash(float2(panel, side * 3.0 + 1.0)));
    col = lerp(col, col * float3(0.72, 0.6, 0.48), stain * 0.6);
    // The hole itself, 0.2 m across; under a few pixels it fades rather than leave a speck.
    float r = 0.1, toHole = length(float2(inP - 3.0, (e - hole) * 1.118));
    col *= 1.0 - 0.75 * (1.0 - smoothstep(r - px, r + px, toHole)) * saturate(r / max(px, 1e-4) - 1.5);
    // Patches where tags were painted out: up to two a panel, each its own shade.
    [unroll]
    for (int k = 0; k < 2; k++)
    {
        float2 id = float2(panel, side * 5.0 + k * 17.0);
        if (OLD_ChanHash(id) < 0.55 + 0.25 * k) continue;
        float a0 = 0.3 + 2.2 * OLD_ChanHash(id + 1.0), a1 = 6.0 - 0.3 - 2.2 * OLD_ChanHash(id + 2.0);
        float e0 = 2.5 + 5.0 * OLD_ChanHash(id + 3.0), e1 = e0 + 2.5 + 5.0 * OLD_ChanHash(id + 4.0);
        float inside = min(min(inP - a0, a1 - inP), min(e - e0, e1 - e) * 0.5);
        float aa = px * 0.75 + 0.004;
        float patch = smoothstep(-aa, aa, inside);
        float pick = OLD_ChanHash(id + 5.0);
        float3 paint = pick < 0.4 ? float3(0.93, 0.93, 0.95) : pick < 0.75 ? float3(1.03, 0.99, 0.93) : float3(0.84, 0.84, 0.86);
        paint *= 1.0 + 0.04 * (OLD_ChanNoise(float2(along / 0.25, e / 3.0)) - 0.5);    // the roller's laps
        col = lerp(col, OLD_CHANNEL_CONCRETE * paint, patch);
    }
    // The foot: old water and algae, a ragged band up from the toe, dark and green.
    float band = 0.7 + 0.5 * OLD_ChanNoise(float2(along / 3.0, side * 9.0)) + 0.2 * OLD_ChanNoise(float2(along / 0.7, side));
    col = lerp(col, col * float3(0.62, 0.67, 0.56), (1.0 - smoothstep(band - 0.15, band + 0.15, e)) * 0.7);
    // The panels' joints, down the slope.
    float toJ = (0.5 - abs(frac(u) - 0.5)) * 6.0;
    return col * (1.0 - 0.3 * OLD_ChanLine(toJ, 0.025, px));
}

#endif
