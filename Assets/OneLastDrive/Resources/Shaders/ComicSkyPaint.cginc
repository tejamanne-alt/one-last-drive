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
// (in cells, the cells px pixels), its big shapes' noise n there over the threshold thresh; stretch the layer's grain;
// col the sky behind, which the far clouds fade into.
float4 OLD_CloudLayer(float2 q, float px, float n, float thresh, float2 stretch, float3 d, float3 sd, float sunSide,
                      float3 col)
{
    float kind = _Clouds.x;
    bool deck = kind > 1.5 && kind < 3.5, wisps = kind > 3.5, storm = kind > 2.5 && kind < 3.5;
    float2 wind = float2(0.8, 0.6), across = float2(-0.6, 0.8);
    float h = _Clouds.w * 1000.0;
    float e = max(d.y, 0.0);
    // The detail: smaller lumps on the storm's surface, fibres in the cirrus.
    // A storm's lumps are bigger, from the second octave, so its edge is scalloped into lobes (billowed, they average
    // about 0.6, not a half).
    int lumpsFrom = storm ? 2 : 3;
    float lumps = storm ? 0.3 : 0.24;
    float mass = n;     // the big shapes alone
    n += (OLD_CloudFbm(q, px, lumpsFrom, 6, deck ? (storm ? 1.0 : 0.8) : 0.0) - (storm ? 0.6 : 0.5)) * lumps;
    float t0 = h / (e + h / 60000.0);

    // Where the light comes from across the layer: the sun's way, or under a storm, in from the horizon beyond.
    float2 sq = storm ? float2(dot(d.xz, wind), dot(d.xz, across)) : float2(dot(sd.xz, wind), dot(sd.xz, across)) * stretch;
    float2 q2 = q + sq / max(length(sq), 1e-3) * (storm ? 0.05 : 0.08);
    float n2 = OLD_CloudFbm(q2, px, 0, 4, 0.0);
    if (storm) n2 += (OLD_CloudFbm(q2, px, 2, 5, 1.0) - 0.6) * lumps;     // each lobe lit, not just the mass
    float body = smoothstep(thresh, thresh + (wisps ? 0.18 : storm ? 0.07 : 0.1), n);
    float thick = saturate((n - thresh) * 5.0);
    // Lit where the cloud thins toward the sun, shaded where it thickens.
    float lit = saturate(0.5 + (n - n2) * 8.0);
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

// Billowed noise over the way u out from a heap's middle: 1 on a lump's crown, 0 in the crease between two.
float OLD_HeapBillow(float3 u, float seed)
{
    float b1 = abs(OLD_SkyNoise3(u * 2.7 + seed * 31.0) * 2.0 - 1.0), b2 = abs(OLD_SkyNoise3(u * 5.9 + seed * 47.0) * 2.0 - 1.0);
    return saturate((b1 * 0.8 + b2 * 0.2) * 1.7);
}

// One lump of a fair-weather heap (OLD_SkyHeaps): an ellipsoid R across and H up from its middle c, its top and sides
// lumped, cut flat at the cloud base h. Along the view rn (a unit vector from the eye), with a pixel pa radians across:
// how much of the pixel it covers; where the view enters it (t along rn), the normal there (the base's straight down),
// lump, 1 on a lump's crown to 0 in the crease between two, and rim, 1 at its outline, where it is thin, to 0 a tenth
// of its size in.
float OLD_HeapLump(float3 rn, float3 c, float R, float H, float h, float seed, float pa,
                   out float t, out float3 nrm, out float lump, out float rim)
{
    t = 1e9; nrm = float3(0.0, -1.0, 0.0); lump = 1.0; rim = 0.0;
    // Squashed upright by R/H, the ellipsoid is a ball R round; t is the same along the view in both.
    float k = R / H;
    float3 r2 = float3(rn.x, rn.y * k, rn.z), c2 = float3(c.x, c.y * k, c.z);
    float a = dot(r2, r2), t0 = dot(r2, c2) / a;
    float3 p0 = r2 * t0 - c2;      // the view's closest point to the middle
    float D = length(p0);
    if (t0 <= 0.0 || D > 1.2 * R) return 0.0;
    // The outline's lumps: billowed noise over the way out from the middle, rounded crowns with sharp creases between,
    // in two sizes; the sides and top bulge with them, the base's edge less, scalloped. (Hardly at all, the base seen
    // from under it was a smooth ellipse, a plate's: page 8 looking up, 15 Dec 2026.)
    float3 u = p0 / max(D, 1e-3);
    float Rs = R * (0.86 + 0.3 * OLD_HeapBillow(u, seed) * lerp(0.45, 1.0, saturate(u.y * 1.5 + 0.7)));
    float w = max(pa * t0, 0.012 * R);      // the edge's softness: a pixel, or the heap's own fringe
    float cover = smoothstep(w, -w, D - Rs);
    if (cover <= 0.0) return 0.0;
    rim = 1.0 - saturate((Rs - D) / (0.1 * R));
    float depth = sqrt(max(Rs * Rs - D * D, 0.0) / a);      // from the closest point to where the view enters
    float tin = t0 - depth, tout = t0 + depth, tb = h / rn.y;
    // Cut flat at the base: a view passing under the lump misses it, one crossing the base inside it enters there.
    cover *= smoothstep(-w, w, rn.y * tout - h);
    // (Its side within a metre over the base is drawn as the base, so OLD_HeapShade can tell the two apart.)
    if (tin < tb + 1.0 / rn.y)
    {
        // Through the flat base, lump how light it is there: dark under the heap's thick middle, in soft blotches
        // where the cloud over it is thicker, and seen from well under it paler toward its thin edge, where it rounds
        // up into the sides. (Even all over to a crisp edge, a heap seen from under it stood on a smooth grey plate, a
        // cake on a dish: page 8 looking up at 1,500 m, 15 Dec 2026. Its measure out from the middle is over R, the
        // same every way: over the outline's lumped Rs, its shade fanned out in spokes. Blotched by the billows, their
        // creases drew dark rings. Seen low, the view through the edge runs on into the whole heap: paler there, each
        // grey base had a pale lip under it, a saucer's, from the chase camera; with its normal still turned up there,
        // from 30 m over the car too: page 8 at 3,640 m, 16 Dec 2026.)
        t = tb;
        float3 e = rn * tb - c;
        float3 b = float3(e.x, seed * 9.0, e.z) / R;
        float blot = OLD_SkyNoise3(b * 1.7) * 0.65 + OLD_SkyNoise3(b * 4.1 + 3.7) * 0.35;
        float edge = smoothstep(0.4, 0.85, length(e.xz) / R + 0.3 * (blot - 0.5)) * smoothstep(0.3, 0.6, rn.y);
        lump = lerp(0.1 + 0.6 * blot, 1.0, edge);
        nrm = normalize(float3(e.x, 0.0, e.z) / max(length(e.xz), 1e-3) * edge * 0.8 - float3(0.0, 1.0 - edge * 0.6, 0.0));
    }
    else
    {
        // The face's lumps where the view meets it (taken along the outline's way out, they fanned out from the
        // middle as spokes).
        t = tin;
        float3 e = rn * tin - c;
        nrm = normalize(float3(e.x, e.y * k * k, e.z));
        lump = OLD_HeapBillow(normalize(float3(e.x, e.y * k, e.z)), seed);
    }
    return cover;
}

// A lump's colour where the view rn meets it, at t, its normal n: lit on the sun's side, grey away from it, darker low
// down where the heap is thick over it, its creases darker than its crowns, the flat base grey; its thin rim glowing
// round the sun.
float3 OLD_HeapShade(float3 rn, float t, float3 n, float lump, float rim, float h, float top, float3 sd, float3 lit,
                     float3 under, float sunSide)
{
    // (The creases fade out low down: the bulge over the base, seen from under it, drew them as spokes.)
    float rise = saturate((rn.y * t - h) / top);
    // The lower sides go grey into the base, shaded by the heap over them, and the flat base takes no sun but where
    // it rounds up into the sides (its normal turned out, seen from well under it). (Lit nearly as the top, each heap
    // was a white cauliflower set on a grey plate: page 8 at 3,640 m from 30 m over the car, 16 Dec 2026.)
    float low = smoothstep(0.0, 0.65, rise);
    // Met on its base (at h), lump is how light the base is there. (A side met just over the base had passed for it,
    // its normal turned out, and drew pale dashes along the base's near edge.)
    if (abs(rn.y * t - h) < 0.5) { under *= lerp(0.72, 1.04, lump); low = 0.8 * (1.0 + n.y); }
    float k = saturate(dot(n, sd) * 0.55 + 0.5) * low * lerp(1.0, lerp(0.72, 1.0, lump), saturate(rise * 2.5));
    return lerp(under, lit, k) + _DiscColor.rgb * pow(saturate(dot(rn, sd)), 8.0) * rim * 1.2 * sunSide;
}

// Fair-weather heaps (frame 2's at dawn, page 8's desert cumulus at noon): at most one to a cell of the layer, each a
// flat-based dome with a tower rising off it, their tops and sides lumped, lit on the sun's side and grey underneath.
// Drawn as things, as LEARNINGS G47 has scattered things drawn: a warped noise cut at a threshold made flat cream
// smears with torn edges and holes, a heart and a fish among them, with nothing to say which way was up or where the
// sun stood (preview, page 8 at 812 and 1,500 m and page 2 at 900 m, and the Unity frame of page 8 at 1,500 m; 15 Dec
// 2026).
float3 OLD_SkyHeaps(float3 d, float3 col, float3 sd, float sunSide, float time)
{
    float h = _Clouds.w * 1000.0, e = max(d.y, 0.0);
    if (_Clouds.y <= 0.0 || e <= 0.0) return col;
    // The view bent down as the earth curves away under the layer: level, it meets the base 60 km off.
    float3 rn = normalize(float3(d.x, e + h / 60000.0, d.z));
    float pa = max(length(ddx(d)), length(ddy(d))) + 1e-6;      // a pixel's angle
    const float C = 2200.0;                                     // a cell, m: heaps 0.5 to 1.4 km across
    float2 wind = float2(0.8, 0.6), across = float2(-0.6, 0.8), drift = float2(time * 6.0, 0.0);
    // The cells the view crosses between the base and the tallest top (0.75 C over it), nearest first.
    float tB = h / rn.y, tT = (h + 0.75 * C) / rn.y;
    float2 pB = rn.xz * tB, pT = rn.xz * tT;
    float2 qB = (float2(dot(pB, wind), dot(pB, across)) + drift) / C;
    float2 dq = (float2(dot(pT, wind), dot(pT, across)) + drift) / C - qB;
    float2 cell = floor(qB), stp = float2(dq.x >= 0.0 ? 1.0 : -1.0, dq.y >= 0.0 ? 1.0 : -1.0);
    float2 inv = 1.0 / max(abs(dq), 1e-5);
    float2 next = float2(dq.x >= 0.0 ? cell.x + 1.0 - qB.x : qB.x - cell.x, dq.y >= 0.0 ? cell.y + 1.0 - qB.y : qB.y - cell.y) * inv;
    float s = 0.0, presence = saturate(_Clouds.y * 1.3);
    float3 sky = lerp(_SkyHorizon.rgb, _SkyTop.rgb, 0.55);
    // The shade: grey, lit by the sky and the ground under it (the sky's own blue, it went see-through).
    float3 lit = _DiscColor.rgb * sunSide * (1.25 - _Stars) + sky * 0.25;
    float3 under = (lerp(dot(sky, float3(0.3, 0.59, 0.11)).xxx, sky, 0.35) * 0.8 + _SkyGround.rgb * 0.2) * (1.0 - _Clouds.z);
    float4 acc = 0.0;
    [loop] for (int i = 0; i < 8; i++)
    {
        if (s <= 1.0 && acc.a < 0.98)
        {
            float4 g = float4(OLD_SkyHash(float3(cell, 3.1)), OLD_SkyHash(float3(cell, 5.7)), OLD_SkyHash(float3(cell, 8.3)), OLD_SkyHash(float3(cell, 11.9)));
            // Gathered in places and gone in others, bigger where they crowd, more small than large. (One in so many
            // cells everywhere, of a size, they were spread over the sky like a wallpaper.)
            float crowd = OLD_SkyNoise(cell * 0.19 + 5.3);
            if (g.x < presence * (0.1 + 2.6 * crowd * crowd))
            {
                float4 j = float4(OLD_SkyHash(float3(cell, 13.3)), OLD_SkyHash(float3(cell, 17.1)), OLD_SkyHash(float3(cell, 19.7)), OLD_SkyHash(float3(cell, 23.9)));
                // The dome, cut flat by the base near its widest, and a tower on it to one side; the whole heap held
                // inside its cell. (Cut well under its widest, the dome's round underside hung below the base like a
                // bowl.)
                // Some flat (humilis), some heaped up higher than they are wide, the tower with them.
                float R = C * (0.07 + 0.25 * g.y * g.y) * lerp(0.8, 1.15, crowd), H = R * (0.4 + 0.6 * g.z);
                float2 m = (cell + 0.5) * C + (j.xy - 0.5) * (C - 2.5 * R) - drift;
                m = wind * m.x + across * m.y;
                float3 c1 = float3(m.x, h + 0.2 * H, m.y);
                float turn = j.z * 6.2832, Rt = R * (0.45 + 0.25 * g.w), Ht = Rt * (0.6 + 0.65 * g.z) * (0.85 + 0.3 * j.w);
                float3 c2 = c1 + float3(cos(turn) * 0.45 * R, 0.35 * H + 0.3 * Ht, sin(turn) * 0.45 * R);
                // A shoulder on the far side from the tower, out at the dome's edge, still inside the cell. (Dome and
                // tower alone, every heap was the same cauliflower: page 8 at 3,640 m, 16 Dec 2026.)
                float turn3 = turn + 3.1416 + (g.w - 0.5) * 1.6, Rs3 = R * (0.28 + 0.15 * j.w), Hs3 = Rs3 * (0.6 + 0.5 * g.z);
                float3 c3 = c1 + float3(cos(turn3) * 0.75 * R, 0.2 * H + 0.3 * Hs3, sin(turn3) * 0.75 * R);
                float t1, t2, t3, l1, l2, l3, r1, r2, r3;
                float3 n1, n2, n3;
                float a1 = OLD_HeapLump(rn, c1, R, H, h, g.y, pa, t1, n1, l1, r1);
                float a2 = OLD_HeapLump(rn, c2, Rt, Ht, h, j.z, pa, t2, n2, l2, r2);
                float a3 = OLD_HeapLump(rn, c3, Rs3, Hs3, h, j.w, pa, t3, n3, l3, r3);
                if (a1 + a2 + a3 > 0.0)
                {
                    float top = c2.y + Ht - h;
                    // Each lump premultiplied by its cover, the nearer over the others.
                    float4 k1 = float4(OLD_HeapShade(rn, t1, n1, l1, r1, h, top, sd, lit, under, sunSide), 1.0) * a1;
                    float4 k2 = float4(OLD_HeapShade(rn, t2, n2, l2, r2, h, top, sd, lit, under, sunSide), 1.0) * a2;
                    float4 k3 = float4(OLD_HeapShade(rn, t3, n3, l3, r3, h, top, sd, lit, under, sunSide), 1.0) * a3;
                    float4 k12 = t1 <= t2 ? k1 + k2 * (1.0 - k1.a) : k2 + k1 * (1.0 - k2.a);
                    float tn = min(t1, t2);
                    float4 k = tn <= t3 ? k12 + k3 * (1.0 - k12.a) : k3 + k12 * (1.0 - k3.a);
                    // Far off they fade into the sky behind them.
                    k.rgb = lerp(k.rgb, col * k.a, (1.0 - exp(-min(tn, t3) / 28000.0)) * 0.75);
                    acc += k * (1.0 - acc.a);
                }
            }
            // On to the next cell along the view.
            if (next.x < next.y) { s = next.x; next.x += inv.x; cell.x += stp.x; }
            else { s = next.y; next.y += inv.y; cell.y += stp.y; }
        }
    }
    // Where a cell is under a dozen pixels the heaps would glitter: they give way to their share of the sky, as the
    // crowded far band.
    float keep = saturate(C / (tB * pa) / 12.0 - 0.5);
    float3 band = lerp(lerp(under, lit, 0.55), col, 0.75);
    col = lerp(col, band, presence * 0.45 * (1.0 - keep));
    float fade = smoothstep(0.0, 0.03, e) * (1.0 - _Stars * 0.6);
    return lerp(col, acc.rgb / max(acc.a, 1e-4), acc.a * keep * fade);
}

// The clouds over the sky's colour col, looking along d (d.y above 0), the sun (or moon) toward sd. Every page had the
// same streaks of altocumulus, smeared by a flat projection into airbrush strokes; the colour script gives each its own
// sky (owner, 14 Dec 2026: "Game should be an artful escape ... It should look amazing"): page 2's fair-weather heaps,
// page 3's rain deck, page 4's storm roof, the sunsets' layers lit from below, wisps over the sea.
float3 OLD_SkyClouds(float3 d, float3 col, float3 sd, float sunSide, float time)
{
    float kind = _Clouds.x;
    if (kind > 0.5 && kind < 1.5) return OLD_SkyHeaps(d, col, sd, sunSide, time);
    bool wisps = kind > 3.5, storm = kind > 2.5 && kind < 3.5;
    // The layer _Clouds.w km up over the round earth: straight up it is that far, at the horizon about 60 km, so near the
    // horizon the clouds crowd into thin far bands as real ones do (a flat plane ran off to infinity there).
    float h = _Clouds.w * 1000.0;
    float e = max(d.y, 0.0);
    float cell = kind < 0.5 ? 2600.0 : storm ? 3600.0 : kind < 2.5 ? 1500.0 : 3200.0;
    float2 wind = float2(0.8, 0.6), across = float2(-0.6, 0.8);
    // Layers lie in long rolls across the wind, cirrus in longer fibres; decks every way alike.
    float2 stretch = kind < 0.5 ? float2(0.45, 1.3) : wisps ? float2(0.3, 2.2) : float2(1.0, 1.0);
    float2 drift = float2(time * 6.0, 0.0);
    float base = lerp(0.64, 0.36, _Clouds.y);

    // A storm's lobes hang under its base (frame 4's supercell): a ray from below meets the lowest first, so
    // the planes are tried from the bottom up, each lower one needing a stronger lump, and the first that holds one is
    // the lobe seen, the next that does behind it. (On one flat plane, the chase camera, looking along the plain under
    // it, saw the lobes squashed into thin streaks; owner, 14 Dec 2026: "Don't miss the details of each asset.") Its
    // lobes are few and huge, as frame 4's are: 3.6 km cells, lit softly along their rims (at 2.4 km, lit sharply, the
    // roof was a busy weave of small pale streaks).
    float hang = storm ? 0.5 * h : 0.0;
    float hitZ = 0.0, n = 0.0, px = 1.0, thresh = base, nB = 0.0, pxB = 1.0, threshB = base;
    float2 q = 0.0, qB = 0.0;
    int found = 0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        if (found < (storm ? 2 : 1))
        {
            float below = storm ? (3 - k) / 3.0 : 0.0;     // a storm plane's depth under the base, 1 the lowest
            float z = -hang * below;
            float t = (h + z) / (e + (h + z) / 60000.0);
            float2 m = d.xz * t;
            float2 qk = (float2(dot(m, wind), dot(m, across)) + drift) / cell * stretch;
            float pxk = sqrt(length(ddx(qk)) * length(ddy(qk))) + 1e-5;
            qk += (float2(OLD_SkyNoise(qk * 0.45 + 3.7), OLD_SkyNoise(qk * 0.45 + 8.1)) - 0.5) * 1.1
                + (float2(OLD_SkyNoise(qk * 1.9 + 1.3), OLD_SkyNoise(qk * 1.9 + 5.9)) - 0.5) * 0.3;
            float nk = OLD_CloudFbm(qk, pxk, 0, 3, 0.0);
            float need = base + (1.0 - base) * 0.4 * below;
            bool take = nk > need || below == 0.0;
            if (take && found == 1) { qB = qk; pxB = pxk; nB = nk; threshB = need; found = 2; }
            else if (take)
            {
                q = qk; px = pxk; n = nk; thresh = need;
                hitZ = below;
                found = 1;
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
    float4 front = OLD_CloudLayer(q, px, n, thresh, stretch, d, sd, sunSide, col);
    if (storm && hitZ > 0.0)
    {
        // A lobe fades out where its big shape ends, into the plane above it. (Cut off where the ray turned to that
        // plane, it ended in a hard, smooth, pale line: the Unity check of 14 Dec 2026 saw lobes like flying saucers.)
        front.a *= smoothstep(thresh, thresh + 0.05, n);
        if (front.a < 0.995)
        {
            float4 back = OLD_CloudLayer(qB, pxB, nB, threshB, stretch, d, sd, sunSide, col);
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
