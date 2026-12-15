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
float4 _MilkyCore;     // the galaxy's centre, in Sagittarius (NightSky.MilkyCore), turned as the stars are
// The page's clouds (Palette's LookPreset.Clouds): x their kind (0 layered alto- and stratocumulus, 1 fair-weather
// heaps, 2 a low rain deck, 3 a storm's roof, 4 high wisps of cirrus), y how much of the sky they cover, z how dark
// their undersides are, w the layer's height in km.
float4 _Clouds;
// A burning city's smoke (Palette's LookPreset.Smoke): x, y the bearings its columns rise between (degrees from north
// toward east, as LandDef's skyline), z how many, w how dark.
float4 _OLD_Smoke;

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

// Fractal noise over the sky in 3D (the Milky Way's star clouds and dust). Each octave is turned, so no two octaves'
// cells line up (lined up, the finer ones showed as squares), and faded out as its cells get under about two pixels
// (px: the first octave's cells a pixel); each octave weighs gain times the last. ridge 1 folds each octave into thin crests where it crosses a half, the
// branching threads dust lanes make.
float OLD_SkyFbm3(float3 p, float px, int octaves, float ridge, float gain)
{
    const float3x3 turn = float3x3(0.0, 0.8, 0.6, -0.8, 0.36, -0.48, -0.6, -0.48, 0.64);
    float sum = 0.0, amp = 0.5, norm = 0.0, f = 1.0;
    [unroll] for (int k = 0; k < 5; k++)
    {
        if (k < octaves)
        {
            float keep = saturate(0.5 / (f * px) - 0.5);
            float v = OLD_SkyNoise3(p);
            v = lerp(v, 1.0 - abs(v * 2.0 - 1.0), ridge);
            sum += amp * lerp(0.5, v, keep);
            norm += amp;
        }
        p = mul(turn, p) * 2.07 + 3.1;
        amp *= gain;
        f *= 2.07;
    }
    return sum / max(norm, 1e-3);
}

// The Milky Way's own stars, as a long exposure resolves the band into them: at most one star in each 3D cell of the
// sky (cell, in radians), there by chance as the band is crowded (crowd 0 to 1), most of them faint. Without them the
// band was a starless grey glow rising from the horizon and read as smoke (page 6, preview, 15 Dec 2026): the star
// quads fade out over the lowest 10 degrees, which is most of the sky the chase camera sees. A star sits three tenths of
// a cell inside its cell's faces and its dot fades out before it reaches them, so a pixel only ever needs its own cell.
// The dots are two pixels across at half their peak at the least (pxd, a pixel's angle: sigma 1.2 px), and a cell too
// small to hold one that size fades its stars out: no one-pixel specks. (At sigma 0.75 px, clipped a fifth of a cell
// out, the faint ones drew a single pixel: Unity check of page 6 at 1,500 m, 15 Dec 2026.)
float OLD_SkyBandStars(float3 d, float pxd, float crowd, float cell, float seed)
{
    float3 c = floor(d / cell);
    float pick = OLD_SkyHash(c + seed);
    if (pick > crowd) return 0.0;
    float3 h = float3(OLD_SkyHash(c + seed + 17.1), OLD_SkyHash(c + seed + 41.7), OLD_SkyHash(c + seed + 73.3));
    float3 s = normalize((c + 0.35 + 0.3 * h) * cell);
    float3 at = s / cell - c;
    if (min(at.x, min(at.y, at.z)) < 0.3 || max(at.x, max(at.y, at.z)) > 0.7) return 0.0;
    float b = pow(frac(pick * 7.13 + h.x * 3.7), 3.0);
    float sigma = pxd * (1.2 + 0.5 * b);
    float a = length(d - s);
    return (0.2 + b) * exp(-a * a / (sigma * sigma)) * smoothstep(0.3 * cell, 0.2 * cell, a) * saturate(cell / (6.0 * pxd) - 1.0);
}

// Fractal noise over the cloud layer, each finer octave faded out as its cells get under about two pixels (px: the
// layer's cells a pixel), so the clouds crowding to the horizon go soft instead of glittering. Billowed (billow 1), each
// octave folded into rounded lumps with creases between, as a storm's or a heap's surface is.
float OLD_CloudFbm(float2 p, float px, int first, int octaves, float billow)
{
    float sum = 0.0, amp = 0.5, norm = 0.0, f = 1.0;
    [unroll] for (int k = 0; k < 6; k++)
    {
        if (k >= first && k < octaves)
        {
            float keep = saturate(0.5 / (f * px) - 0.5);
            float v = OLD_SkyNoise(p * f + float2(k * 17.3, k * 9.1));
            v = lerp(v, 1.1 - abs(v * 2.0 - 1.0), billow);       // (billows re-centred on a half, as the plain noise is)
            sum += amp * lerp(0.5, v, keep);
            norm += amp;
        }
        amp *= 0.5;
        f *= 2.03;
    }
    return sum / max(norm, 1e-3);
}

// One layer of the clouds (for OLD_SkyClouds): its colour and how much it covers, where the ray along d met it at q
// (in cells, the cells px pixels), its big shapes' noise n there over the threshold thresh; hitZ how high up a heap
// the ray met it; stretch the layer's grain; col the sky behind, which the far clouds fade into.
float4 OLD_CloudLayer(float2 q, float px, float n, float thresh, float hitZ, float2 stretch, float3 d, float3 sd,
                      float sunSide, float3 col)
{
    float kind = _Clouds.x;
    bool heaps = kind > 0.5 && kind < 1.5, deck = kind > 1.5 && kind < 3.5, wisps = kind > 3.5, storm = kind > 2.5 && kind < 3.5;
    float2 wind = float2(0.8, 0.6), across = float2(-0.6, 0.8);
    float h = _Clouds.w * 1000.0;
    float e = max(d.y, 0.0);
    // The detail: smaller lumps on the heaps' and storm's surfaces, fibres in the cirrus.
    // A storm's lumps are bigger, from the second octave, so its edge is scalloped into lobes (billowed, they average
    // about 0.6, not a half).
    int lumpsFrom = storm ? 2 : 3;
    float lumps = storm || heaps ? 0.3 : 0.24;
    float mass = n;     // the big shapes alone
    n += (OLD_CloudFbm(q, px, lumpsFrom, 6, heaps || deck ? (storm ? 1.0 : 0.8) : 0.0) - (storm ? 0.6 : 0.5)) * lumps;
    float t0 = h / (e + h / 60000.0);

    // Where the light comes from across the layer: the sun's way, or under a storm, in from the horizon beyond.
    float2 sq = storm ? float2(dot(d.xz, wind), dot(d.xz, across)) : float2(dot(sd.xz, wind), dot(sd.xz, across)) * stretch;
    float2 q2 = q + sq / max(length(sq), 1e-3) * (storm ? 0.05 : 0.08);
    float n2 = OLD_CloudFbm(q2, px, 0, 4, 0.0);
    if (storm) n2 += (OLD_CloudFbm(q2, px, 2, 5, 1.0) - 0.6) * lumps;     // each lobe lit, not just the mass
    float body = smoothstep(thresh, thresh + (heaps ? 0.06 : wisps ? 0.18 : storm ? 0.07 : 0.1), n);
    float thick = saturate((n - thresh) * 5.0);
    // Lit where the cloud thins toward the sun, shaded where it thickens: the sunward side of each heap bright, the far
    // side and the thick middle in shadow; a heap's sides brighter the higher up them.
    float lit = saturate(0.5 + (n - n2) * 8.0);
    if (heaps) lit = saturate(lerp(lit * 0.45, 0.35 + lit * 0.75, hitZ));
    if (deck) lit = saturate(0.4 + (n - n2) * 4.0 - (n - 0.5) * 1.2);
    // Frame 4's supercell: its base hangs in great lobes, each catching the light that comes in under the storm along
    // its far edge, low in the view, and dark in its thick core. (Shaded as the rain deck is, it read as a mottled grey
    // blanket.)
    if (storm) lit = saturate((n - n2) * 6.5 + 0.3) * (1.0 - 0.7 * smoothstep(thresh + 0.04, thresh + 0.22, mass));

    // A storm's or a rain deck's underside lifts toward the horizon, where the light comes in under it (frames 3 and 4).
    if (deck) body *= 1.0 - smoothstep(0.1, 0.0, e) * (kind > 2.5 ? 0.75 : 0.45);

    float3 skyLight = lerp(_SkyHorizon.rgb, _SkyTop.rgb, 0.55);
    float3 sunLight = _DiscColor.rgb * sunSide * (1.25 - _Stars);
    float3 under = skyLight * (1.0 - _Clouds.z) * lerp(1.0, 0.7, thick);
    // (A deck is lit by the sky's grey alone, its lumps only less dark: lit by the sun its thin spots went white.)
    float3 cloud = lerp(under, storm ? _SkyHorizon.rgb * 1.15 : deck ? skyLight * 1.1 : sunLight + skyLight * 0.25, lit);
    // Their thin edges glow round the sun.
    cloud += _DiscColor.rgb * pow(saturate(dot(d, sd)), 10.0) * (1.0 - thick) * 1.5 * sunSide;
    // Far off they fade into the sky behind them.
    cloud = lerp(cloud, col, (1.0 - exp(-t0 / 28000.0)) * 0.75);
    return float4(cloud, body * (wisps ? 0.65 : 0.97) * smoothstep(0.0, 0.03, e) * (1.0 - _Stars * 0.6));
}

// The clouds over the sky's colour col, looking along d (d.y above 0), the sun (or moon) toward sd. Every page had the
// same streaks of altocumulus, smeared by a flat projection into airbrush strokes; the colour script gives each its own
// sky (owner, 14 Dec 2026: "Game should be an artful escape ... It should look amazing"): page 2's fair-weather heaps,
// page 3's rain deck, page 4's storm roof, the sunsets' layers lit from below, wisps over the sea.
float3 OLD_SkyClouds(float3 d, float3 col, float3 sd, float sunSide, float time)
{
    float kind = _Clouds.x;
    bool heaps = kind > 0.5 && kind < 1.5, wisps = kind > 3.5, storm = kind > 2.5 && kind < 3.5;
    // The layer _Clouds.w km up over the round earth: straight up it is that far, at the horizon about 60 km, so near the
    // horizon the clouds crowd into thin far bands as real ones do (a flat plane ran off to infinity there).
    float h = _Clouds.w * 1000.0;
    float e = max(d.y, 0.0);
    float cell = kind < 0.5 ? 2600.0 : heaps ? 1900.0 : storm ? 3600.0 : kind < 2.5 ? 1500.0 : 3200.0;
    float2 wind = float2(0.8, 0.6), across = float2(-0.6, 0.8);
    // Layers lie in long rolls across the wind, cirrus in longer fibres; heaps and decks every way alike.
    float2 stretch = kind < 0.5 ? float2(0.45, 1.3) : wisps ? float2(0.3, 2.2) : float2(1.0, 1.0);
    float2 drift = float2(time * 6.0, 0.0);
    float base = lerp(0.64, 0.36, _Clouds.y);

    // A heap is a mound on the layer: from below its flat base, and toward the horizon its sides and lit tops above it,
    // found by stepping up through the layer (a mound's height is how far its noise stands over the threshold).
    // A storm's lobes hang under its base instead (frame 4's supercell): a ray from below meets the lowest first, so
    // the planes are tried from the bottom up, each lower one needing a stronger lump, and the first that holds one is
    // the lobe seen, the next that does behind it. (On one flat plane, the chase camera, looking along the plain under
    // it, saw the lobes squashed into thin streaks; owner, 14 Dec 2026: "Don't miss the details of each asset.") Its
    // lobes are few and huge, as frame 4's are: 3.6 km cells, lit softly along their rims (at 2.4 km, lit sharply, the
    // roof was a busy weave of small pale streaks).
    float rise = heaps ? 0.8 * h : 0.0, hang = storm ? 0.5 * h : 0.0;
    float hitZ = 0.0, n = 0.0, px = 1.0, thresh = base, nB = 0.0, pxB = 1.0, threshB = base;
    float2 q = 0.0, qB = 0.0;
    int found = 0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        if (found < (storm ? 2 : 1))
        {
            float below = storm ? (3 - k) / 3.0 : 0.0;     // a storm plane's depth under the base, 1 the lowest
            float z = heaps ? rise * k / 4.0 : -hang * below;
            float t = (h + z) / (e + (h + z) / 60000.0);
            float2 m = d.xz * t;
            float2 qk = (float2(dot(m, wind), dot(m, across)) + drift) / cell * stretch;
            float pxk = sqrt(length(ddx(qk)) * length(ddy(qk))) + 1e-5;
            qk += (float2(OLD_SkyNoise(qk * 0.45 + 3.7), OLD_SkyNoise(qk * 0.45 + 8.1)) - 0.5) * 1.1
                + (float2(OLD_SkyNoise(qk * 1.9 + 1.3), OLD_SkyNoise(qk * 1.9 + 5.9)) - 0.5) * 0.3;
            float nk = OLD_CloudFbm(qk, pxk, 0, 3, 0.0);
            float need = base + (1.0 - base) * (heaps ? 0.75 * k / 4.0 : 0.4 * below);
            bool take = heaps ? k == 0 || nk > need : nk > need || below == 0.0;
            if (take && found == 1) { qB = qk; pxB = pxk; nB = nk; threshB = need; found = 2; }
            else if (take)
            {
                q = qk; px = pxk; n = nk; thresh = need;
                hitZ = heaps ? (k == 0 ? 0.0 : k / 4.0 + 0.25) : below;
                found = !heaps || hitZ >= 0.5 ? 1 : 0;
            }
        }
    }

    // Behind a storm, where it thins and low under it, the light comes through teal-grey (frame 4).
    if (storm) col = lerp(col, _SkyHorizon.rgb * 1.3, 0.75 * (1.0 - smoothstep(0.0, 0.5, e)));
    // Rain falls from it to the plain in shafts (frame 4): broad dark curtains hanging from the base, in front of its
    // far lobes, the light from beyond showing between them, each streaked faintly as it falls and leaning with the
    // wind. (Without them the band under the base was one pale even glow; review of 14 Dec 2026.) Streaks about 0.2
    // degrees apart, some 8 pixels on a phone.
    float rain = 0.0;
    float3 rainCol = 0.0;
    if (storm)
    {
        float2 ring = d.xz / max(length(d.xz), 1e-4);
        float ed = degrees(asin(e));
        float shafts = smoothstep(0.32, 0.62, OLD_SkyNoise(ring * 6.0 + ed * 0.03 + 11.0) * 0.8 + OLD_SkyNoise(ring * 19.0 + 4.0) * 0.2);
        float top = 6.0 + 5.0 * OLD_SkyNoise(ring * 3.0 + 2.0);     // (to 17 degrees, the chase camera saw the whole
        rain = shafts * (1.0 - smoothstep(top * 0.4, top, ed)) * smoothstep(0.0, 0.8, ed) * 0.8;   // sky scratched)
        float streak = OLD_SkyNoise(ring * 300.0 + float2(ed * 0.35, ed * 0.05)) * 0.6 + OLD_SkyNoise(ring * 90.0 + ed * 0.1) * 0.4;
        rainCol = _SkyHorizon.rgb * lerp(0.59, lerp(0.52, 0.66, streak), 1.0 - smoothstep(0.0, top, ed) * 0.7);
    }
    float4 front = OLD_CloudLayer(q, px, n, thresh, hitZ, stretch, d, sd, sunSide, col);
    if (storm && hitZ > 0.0)
    {
        // A lobe fades out where its big shape ends, into the plane above it. (Cut off where the ray turned to that
        // plane, it ended in a hard, smooth, pale line: the Unity check of 14 Dec 2026 saw lobes like flying saucers.)
        front.a *= smoothstep(thresh, thresh + 0.05, n);
        if (front.a < 0.995)
        {
            float4 back = OLD_CloudLayer(qB, pxB, nB, threshB, 0.0, stretch, d, sd, sunSide, col);
            col = lerp(col, back.rgb, back.a);
        }
    }
    return lerp(lerp(col, front.rgb, front.a), rainCol, rain);
}

// Frame 1's burning city: columns of smoke rising from behind the skyline, leaning with the wind, billowing out as
// they rise; their feet lit orange by the fires, their edge toward the sun lit by it. Sizes in degrees of the view.
float3 OLD_SkySmoke(float3 d, float3 col, float3 sd, float time)
{
    float az = degrees(atan2(d.x, d.z));
    float e = degrees(asin(saturate(d.y)));
    float sunAz = degrees(atan2(sd.x, sd.z));
    float3 smoke = lerp(col, float3(0.14, 0.11, 0.11), _OLD_Smoke.w);
    for (int i = 0; i < 6; i++)
    {
        if (i >= (int)_OLD_Smoke.z) break;
        float c = lerp(_OLD_Smoke.x, _OLD_Smoke.y, (i + 0.2 + 0.6 * OLD_SkyHash(float3(i, 3.1, 7.7))) / _OLD_Smoke.z);
        float top = 8.0 + 8.0 * OLD_SkyHash(float3(i, 1.7, 2.3));
        float rise = saturate(e / top);
        float da = az - (c + e * 0.15 + e * e * 0.03);      // round the column's axis, bending downwind
        da -= 360.0 * round(da / 360.0);
        float width = 1.0 + e * 0.16 + rise * rise * 2.2;
        float billow = OLD_SkyNoise(float2(az * 0.6 + i * 17.0, e * 0.6 - time * 0.15)) * 0.6
                     + OLD_SkyNoise(float2(az * 1.5 + i * 5.0, e * 1.5 - time * 0.3)) * 0.4;
        float x = da / width + (billow - 0.5) * 0.8;
        float body = (1.0 - smoothstep(0.35, 1.0, abs(x))) * (1.0 - smoothstep(0.6, 1.0, rise)) * (0.65 + 0.35 * billow);
        float sun = sunAz - c;
        sun -= 360.0 * round(sun / 360.0);
        float3 lit = smoke * (0.75 + 0.5 * billow)
                   + _DiscColor.rgb * saturate(x * sign(sun)) * 0.18 * billow
                   + float3(1.0, 0.42, 0.12) * exp(-e / 1.5) * 0.6;
        col = lerp(col, lit, body * 0.95);
    }
    return col;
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

    // The page's own clouds (OLD_SkyClouds).
    if (y > 0.0) col = OLD_SkyClouds(d, col, sd, sunSide, time);
    if (_OLD_Smoke.z > 0.5 && y > -0.01 && y < 0.45) col = OLD_SkySmoke(d, col, sd, time);

    // The Milky Way, as frame 5 and L7 have it: a river of star clouds, grainy down to a fraction of a degree, threaded
    // with dark lanes of dust and split by the Great Rift, swelling and warming to the galaxy's core in Sagittarius, in a
    // faint glow either side; the sky away from it stays dark navy. The owner's Unity tour (14 Dec 2026) showed it as a
    // few soft blobs: two sizes of clump and one lane, all wider than a degree. Everything is 3D noise on the view
    // direction, so nothing streaks toward the horizon or seams where an angle wraps.
    if (_Stars > 0.001)
    {
        float3 mn = normalize(_MilkyNormal.xyz + float3(0.0, 0.0, 0.00001));
        float3 mc = normalize(_MilkyCore.xyz + float3(0.0, 0.00001, 0.0));
        // The band's edges wander a few degrees either way.
        float across = dot(d, mn) + (OLD_SkyNoise3(d * 2.6 + 1.3) - 0.5) * 0.07;
        if (abs(across) < 0.32)
        {
            float pxd = max(length(ddx(d)), length(ddy(d))) + 1e-6;
            float bulge = exp((dot(d, mc) - 1.0) / 0.03);          // within about 14 degrees of the core
            float width = 0.07 + 0.035 * bulge;
            float band = exp(-pow(across / width, 2.0));
            float halo = exp(-pow(across / (width * 2.8), 2.0));
            // Star clouds: cells from 6 degrees down to under half a degree, the fine ones weighed nearly as much as the
            // coarse, so the band is grainy as a long exposure's is, not smooth as smoke.
            // (Cut at 0.34 they left holes where the band fell to a fifth: the review of 14 Dec 2026 saw grey smoke full
            // of round dark puffs.) Under them, the grain of the stars too faint to see one by one, cells of 0.1 degree
            // (4 pixels on a phone), faded out where they'd be under two pixels.
            float stars = smoothstep(0.3, 0.74, OLD_SkyFbm3(d * 9.0, pxd * 9.0, 5, 0.0, 0.78));
            float grain = OLD_SkyFbm3(d * 520.0 + 7.7, pxd * 520.0, 2, 0.0, 0.6);
            // Dust: patches of thin threads, and the Great Rift, a ragged dark lane wandering just off the band's middle
            // from Cygnus to the core, broken in places.
            float patches = smoothstep(0.45, 0.75, OLD_SkyNoise3(d * 6.0 + 4.7));
            float threads = pow(OLD_SkyFbm3(d * 8.0 + 2.1, pxd * 8.0, 3, 1.0, 0.6), 4.0) * patches;
            float riftAt = across - 0.018 + (OLD_SkyNoise3(d * 5.0 + 9.1) - 0.5) * 0.04;
            // (Two degrees across, against the band's eight, and broken only here and there: a third as wide, and on in
            // one stretch of 17 degrees out of three, it didn't read; page 6, preview, 15 Dec 2026.)
            float rift = exp(-pow(riftAt / (0.02 + 0.012 * bulge), 2.0)) * smoothstep(0.2, 0.42, OLD_SkyNoise3(d * 2.2 + 2.2));
            rift *= 0.45 + 0.55 * smoothstep(0.3, 0.6, OLD_SkyFbm3(d * 20.0 + 6.6, pxd * 20.0, 2, 0.0, 0.7));
            float dust = saturate(max(rift * 0.8, threads * 0.9 * band));
            // (As bright as L7's and L2's long exposures: the night's film is down to 1.0 in the game, 30 Nov 2026.
            // Grey-white, warming to the core: a violet band made the night frames magenta, a* 5 against the
            // references' 2. The dust is brown where it dims the light.)
            float lit = band * (0.3 + 1.0 * stars) * (0.6 + 0.8 * grain) * (1.0 + 0.9 * bulge) * (1.0 - dust);
            // Blue-white along the arms, gold in the core's star clouds.
            float3 tone = lerp(float3(0.64, 0.73, 0.96), float3(1.0, 0.82, 0.58), saturate(bulge * 1.4 + stars * band * 0.3));
            float3 milky = halo * 0.016 * float3(0.6, 0.64, 0.75) * (1.0 - dust * 0.6)
                         + lit * 0.2 * lerp(float3(0.66, 0.48, 0.36), tone, 1.0 - dust);
            // Its stars, crowded where the star clouds are bright and thinned by the dust, in three sizes of cell.
            float crowd = band * (0.12 + 0.88 * stars) * (1.0 - dust) * (1.0 + 0.6 * bulge);
            float dots = OLD_SkyBandStars(d, pxd, crowd, 0.009, 3.1) + OLD_SkyBandStars(d, pxd, crowd, 0.0063, 8.4)
                       + OLD_SkyBandStars(d, pxd, crowd, 0.0045, 5.7);
            milky += dots * 0.7 * lerp(float3(0.8, 0.86, 1.0), tone, 0.5);
            // Down to the horizon, as the references' long exposures show it: the chase camera sees only the lowest 12
            // degrees of sky, and a fade over the lowest 14 hid the Milky Way from it (look test, 29 Nov 2026).
            col += milky * _Stars * smoothstep(-0.005, 0.05, y);
        }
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
