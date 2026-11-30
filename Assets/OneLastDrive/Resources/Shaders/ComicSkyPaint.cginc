// One Last Drive: the sky dome's colour for a view direction (ComicSky.shader's mode 0). Plain HLSL with no Unity
// includes, so tools/preview draws the same sky.
//
// Golden light as the owner's look references have it (art/references/look: L1_key_art, L10, L2's Illinois frame):
// lilac-grey overhead, rose-peach through the middle, bright peach at the horizon and orange round a low sun; long
// streaks of altocumulus lit peach and pink on the sun's side, lilac where they're shaded; the land fading into a
// warm haze of the fog's colour. At night, the Milky Way's glow and a pale, mottled moon. The sun burns past white
// (HDR), for the post pass to bloom and tone-map.

#ifndef OLD_SKY_PAINT_INCLUDED
#define OLD_SKY_PAINT_INCLUDED

float4 _SkyTop, _SkyHorizon, _SkyGround, _HazeColor;
float4 _SunDir, _DiscColor;
float _DiscCos, _MoonMode;
float _Stars;
float4 _MilkyNormal;
float _CloudCover;

float OLD_SkyHash(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float OLD_SkyNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = OLD_SkyHash(float3(i, 1.7));
    float b = OLD_SkyHash(float3(i + float2(1.0, 0.0), 1.7));
    float c = OLD_SkyHash(float3(i + float2(0.0, 1.0), 1.7));
    float e = OLD_SkyHash(float3(i + float2(1.0, 1.0), 1.7));
    return lerp(lerp(a, b, u.x), lerp(c, e, u.x), u.y);
}

// Value noise in 3D: smooth everywhere on the sky, with no seam and no direction it stretches along (the Milky
// Way's clumps; three planes' 2D noise averaged showed a plaid of streaks along the axes).
float OLD_SkyNoise3(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    float3 u = f * f * (3.0 - 2.0 * f);
    float a = lerp(OLD_SkyHash(i), OLD_SkyHash(i + float3(1.0, 0.0, 0.0)), u.x);
    float b = lerp(OLD_SkyHash(i + float3(0.0, 1.0, 0.0)), OLD_SkyHash(i + float3(1.0, 1.0, 0.0)), u.x);
    float c = lerp(OLD_SkyHash(i + float3(0.0, 0.0, 1.0)), OLD_SkyHash(i + float3(1.0, 0.0, 1.0)), u.x);
    float e = lerp(OLD_SkyHash(i + float3(0.0, 1.0, 1.0)), OLD_SkyHash(i + float3(1.0, 1.0, 1.0)), u.x);
    return lerp(lerp(a, b, u.y), lerp(c, e, u.y), u.z);
}

float3 OLD_SkyDome(float3 d, float time)
{
    float y = d.y;
    float3 sd = normalize(_SunDir.xyz + float3(0.0, 0.00001, 0.0));
    float c = dot(d, sd);
    // The moon lights only a little of the sky round it: its glow spread over half the sky had washed L7's navy
    // night to lilac.
    float sunSide = 1.0 - _MoonMode * 0.97;

    // Overhead to the horizon: lilac-grey, through rose, to the horizon's peach (L1's sky, top to bottom).
    float up = saturate(y);
    float3 mid = lerp(_SkyHorizon.rgb, _SkyTop.rgb, 0.45);
    float3 col = y >= 0.0
        ? lerp(lerp(_SkyHorizon.rgb, mid, smoothstep(0.0, 0.06, up)), _SkyTop.rgb, smoothstep(0.05, 0.3, up))
        : lerp(_SkyHorizon.rgb, _SkyGround.rgb, saturate(-y * 5.0));
    // The horizon glows toward a low sun and the sky warms round it (L10: orange at the sun, peach away from it).
    // Close to the horizon and the sun only: spread up the sky it turned the lilac overhead yellow-grey looking
    // sunward (the look test, 29 Nov 2026: Level 3 at 700 m, the sky's b* 17 against L1's 12 and L10's 5).
    float toward = saturate(dot(normalize(float2(d.x, d.z) + 0.00001), normalize(float2(sd.x, sd.z) + 0.00001)) * 0.5 + 0.5);
    col += _DiscColor.rgb * (pow(toward, 3.0) * exp(-abs(y) * 9.0) * 0.45 + pow(saturate(c), 16.0) * 0.35 + pow(saturate(c), 90.0) * 0.9) * sunSide;
    // Haze where the sky meets the land: the fog's colour, so the land fades into it.
    col = lerp(col, _HazeColor.rgb, exp(-abs(y) * 28.0) * 0.8);

    // Altocumulus in long streaks on a plane overhead, drifting: peach and pink where the low sun lights their
    // undersides, lilac where it doesn't, thinning toward the horizon.
    if (y > 0.0)
    {
        // (Near the horizon a flat plane's projection, d.xz / y, stretches the noise into long radial smears, and a
        // clamp on it leaves columns that hang on azimuth alone: either stood up from the land as pale vertical
        // streaks. Dividing by y + 0.1 keeps the clouds changing with height all the way down, into the haze.)
        float2 cp = d.xz / (y + 0.1) * 0.85;
        cp = float2(cp.x * 0.8 + cp.y * 0.6, cp.y * 0.8 - cp.x * 0.6) * float2(0.32, 1.4) + float2(time * 0.004, time * 0.0015);
        float n = OLD_SkyNoise(cp) * 0.5 + OLD_SkyNoise(cp * 2.1 + 7.1) * 0.3 + OLD_SkyNoise(cp * 4.9 + 3.3) * 0.2;
        float cover = smoothstep(_CloudCover, _CloudCover + 0.16, n) * smoothstep(0.03, 0.15, y);
        float body = saturate((n - _CloudCover) * 3.5);
        float3 shade = lerp(_SkyTop.rgb, mid, 0.4) * 0.92;
        float3 lit = lerp(_SkyHorizon.rgb, _DiscColor.rgb, 0.55) * (1.25 - _Stars * 1.0);
        float glow = pow(toward, 2.0) * (1.0 - body * 0.5);
        // Away from the sun their undersides still catch its colour, rose against the lilac (L1's clouds ahead).
        float3 cloud = lerp(shade, lit, saturate(0.55 + glow * 0.6 - body * 0.25)) + _DiscColor.rgb * pow(saturate(c), 6.0) * 0.5 * sunSide;
        col = lerp(col, cloud, cover * (0.9 - _Stars * 0.5));
    }

    // The Milky Way, as L7 has it: a bright, clumped river of light with a dark lane of dust down it, warm white at
    // its heart and cool grey-white at its edges, in a faint glow either side; the sky away from it stays dark navy (a
    // broad, even band had washed the whole sky lilac). Its clumps are 3D noise on the view direction: noise on the
    // sky's x and z stood them up near the horizon as vertical streaks, noise on the band's longitude (an angle) left a
    // seam where it wrapped from 180 degrees to -180 (seen in the game's frame), and on the band's plane it streaked.
    if (_Stars > 0.001)
    {
        float3 mn = normalize(_MilkyNormal.xyz + float3(0.0, 0.0, 0.00001));
        float across = dot(d, mn);
        float wob = (OLD_SkyNoise3(d * 4.0 + 1.3) - 0.5) * 0.06;
        float core = exp(-pow((across + wob) / 0.075, 2.0));
        float halo = exp(-pow(across / 0.22, 2.0));
        // Two sizes of clump, about 4 and 1.5 degrees (a third, finer one showed the noise's cells as squares).
        float3 q = d * 11.0;
        float clump = OLD_SkyNoise3(q) * 0.65 + OLD_SkyNoise3(q * 2.7 + 5.7) * 0.35;
        float lane = 1.0 - 0.8 * exp(-pow((across + wob * 1.6 - 0.012) / 0.02, 2.0));
        float river = core * lane * smoothstep(0.2, 0.8, clump);
        // (As bright as L7's and L2's long exposures show it: the look test found the night frames' highlights far
        // short, and with the night's film down to 1.0 in the game (30 Nov 2026) the band was a dim haze barely above
        // the sky. Grey-white, not violet: the violet band made the night frames magenta, a* 5 against the references' 2.)
        float3 milky = halo * 0.018 * float3(0.6, 0.64, 0.75)
                     + river * 0.32 * lerp(float3(0.74, 0.74, 0.8), float3(1.0, 0.84, 0.66), smoothstep(0.55, 0.85, clump));
        // Down to the horizon, as the references' long exposures show it: the chase camera sees only the lowest 12
        // degrees of sky, and a fade over the lowest 14 hid the Milky Way from it (look test, 29 Nov 2026).
        col += milky * _Stars * smoothstep(-0.005, 0.05, y);
    }

    // The sun burns past white (the bloom spreads it); the moon is pale and mottled.
    float aa = 0.00012;
    float disc = smoothstep(_DiscCos - aa, _DiscCos + aa, c);
    float3 discCol = _DiscColor.rgb * 7.0;
    if (_MoonMode > 0.5)
    {
        float mottle = OLD_SkyNoise(d.xz * 700.0) * 0.6 + OLD_SkyNoise(d.xz * 2100.0) * 0.4;
        discCol = _DiscColor.rgb * (1.25 - 0.3 * smoothstep(0.45, 0.75, mottle));
    }
    col = lerp(col, discCol, disc);
    return col;
}

#endif
