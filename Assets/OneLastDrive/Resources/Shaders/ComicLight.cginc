// One Last Drive: how light falls, shared by ComicToon (models), ComicGround (the land) and ComicRoad (the road).
//
// Realistic light, as the owner's L1_key_art shows the world (art/references/look); the comic is printed over the
// finished picture afterwards (ComicPrint.cginc, to L11_key_art_comic), so nothing here draws dots, hatching or ink.
// The old model cut light into three flat bands with dots through the middle one, and a print over a cartoon reads
// as a cartoon (owner, 29 Nov 2026: "cinema realistic with a comic tone"). Now:
//   - light falls off across a form as it does on a real one;
//   - the shade is lit by the sky and the ground (cooler, toward the state's shadow tint), never flat;
//   - surfaces shine as their material does: glossy paint, glass and chrome reflect the sky and carry a highlight,
//     cloth and dirt don't (GGX highlight, Schlick Fresnel).
// Colours are linear and can go past 1: the camera renders HDR and ComicPostFX tone-maps it like film.
//
// Plain HLSL with no Unity includes, so tools/shaders/check_ground.sh and tools/preview compile it on its own.
// Parts (UV2.x): 0 base, 1 paint, 2 emissive, 3 glass, 4 skin, 5 cloth; 6 the land and the road (their shaders pass it);
// 7 weathered: a bridge's steel and concrete, a greystone's limestone (OLD_Weathered); 8 brick (OLD_Brick).

#ifndef OLD_COMIC_LIGHT_INCLUDED
#define OLD_COMIC_LIGHT_INCLUDED

float4 _OLD_InkColor;
float4 _OLD_ShadowTint;
float4 _OLD_AmbientSky;
float4 _OLD_AmbientGround;
float4 _OLD_FogColor;
float4 _OLD_FogParams;      // x start, y end, z max amount (0 = no fog)
float4 _OLD_SkyTopC;        // the sky, for what shiny things reflect: overhead, at the horizon, below it
float4 _OLD_SkyHorizonC;
float4 _OLD_SkyBelowC;
float _OLD_RimStrength;
float _OLD_SunSoft;         // how far the sun is lost in cloud (LookPreset.SunSoft): its highlights at least this rough

// The haze at a distance (metres): rises quickly past the start, then eases toward the haze colour; never total.
float OLD_FogAmountAtDist(float dist)
{
    float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
    float f = saturate((dist - _OLD_FogParams.x) / range);
    return (1.0 - (1.0 - f) * (1.0 - f)) * 0.9 * _OLD_FogParams.z;
}

float OLD_FogAmountAt(float3 worldPos, float3 camPos) { return OLD_FogAmountAtDist(distance(worldPos, camPos)); }

// What a reflection sees: the sky overhead, its haze at the horizon, the land below.
float3 OLD_SkyIn(float3 R)
{
    float y = R.y;
    float3 up = lerp(_OLD_SkyHorizonC.rgb, _OLD_SkyTopC.rgb, smoothstep(0.0, 0.6, y));
    float3 down = lerp(_OLD_SkyHorizonC.rgb * 0.7, _OLD_SkyBelowC.rgb, smoothstep(0.0, 0.25, -y));
    return y >= 0.0 ? up : down;
}

// The material of a part: x roughness, y reflectance at normal incidence (F0), z how much it mirrors the sky.
float3 OLD_Material(float part)
{
    if (part > 0.5 && part < 1.5) return float3(0.26, 0.05, 1.0);     // paint: clear-coated, glossy
    if (part > 2.5 && part < 3.5) return float3(0.06, 0.06, 1.0);     // glass
    if (part > 3.5 && part < 4.5) return float3(0.55, 0.028, 0.2);    // skin
    if (part > 4.5 && part < 5.5) return float3(0.92, 0.02, 0.0);     // cloth
    // Asphalt, dirt and grass: rough, all but matte. With the base's sky mirror the road took the lilac sky's colour
    // at grazing angles and read magenta-grey (L1's road is warm brown-grey, #5A4234). The saguaro's skin too
    // (Saguaro.cs): with the base's, its shaded side went slate grey under page 8's blue sky.
    if (part > 5.5 && part < 6.5) return float3(0.9, 0.03, 0.04);
    return float3(0.72, 0.04, 0.35);   // the rest: painted wood, brick, dirt, rubber; a bridge's steel and concrete (7)
}

// Smooth value noise in 3D, 0 to 1 (a bridge's weathering, below).
float OLD_StainHash(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}
float OLD_StainNoise(float3 p)
{
    float3 i = floor(p), f = p - i, u = f * f * (3.0 - 2.0 * f);
    float a = lerp(OLD_StainHash(i), OLD_StainHash(i + float3(1.0, 0.0, 0.0)), u.x);
    float b = lerp(OLD_StainHash(i + float3(0.0, 1.0, 0.0)), OLD_StainHash(i + float3(1.0, 1.0, 0.0)), u.x);
    float c = lerp(OLD_StainHash(i + float3(0.0, 0.0, 1.0)), OLD_StainHash(i + float3(1.0, 0.0, 1.0)), u.x);
    float e = lerp(OLD_StainHash(i + float3(0.0, 1.0, 1.0)), OLD_StainHash(i + float3(1.0, 1.0, 1.0)), u.x);
    return lerp(lerp(a, b, u.y), lerp(c, e, u.y), u.z);
}

// A bridge's steel and concrete as the weather has left them (part 7; WorldView marks Core's BridgeFrame so): the
// paint chalked and patched and the concrete blotched, in places a metre or two across and finer; and down every
// upright face where the rain runs off, streaks a hand or two wide and a metre to a few long. Steel (its grey cool,
// blue over red) bleeds rust-brown; concrete and timber (warm grey) darken where the water runs, as real concrete
// does, for rust stripes on a parapet read as paint. The Chain of Rocks' truss stood in clean flat paint where
// frame 3's riveted steel is weathered (chase on the bridge, 16 Dec 2026; owner, 14 Dec 2026: "Don't miss the
// details of each asset."). A streak's place is measured across the face in its own level direction, so it hangs
// straight down however the face turns; level faces take the blotches only. foot: metres a pixel. Where a streak
// would be under three pixels the face takes their average instead, and the finer blotches go too, so nothing far
// off shimmers into specks.
float3 OLD_Weathered(float3 albedo, float3 wp, float3 N, float foot)
{
    float fine = 1.0 - smoothstep(0.1, 0.25, foot);
    float m = OLD_StainNoise(wp * 0.6) * 0.6 + lerp(0.2, OLD_StainNoise(wp * 2.2 + 17.0) * 0.4, fine);
    float3 col = albedo * (0.76 + 0.48 * m);
    float2 h = N.xz / max(length(N.xz), 1e-4);
    float s = OLD_StainNoise(float3(dot(wp.xz, float2(-h.y, h.x)) * 7.0, wp.y * 0.4, dot(wp.xz, h) * 2.0));
    float streak = lerp(0.16, smoothstep(0.58, 0.82, s), 1.0 - smoothstep(0.015, 0.04, foot));
    streak *= 1.0 - smoothstep(0.55, 0.85, abs(N.y));
    float rusty = saturate((albedo.b - albedo.r) / max(albedo.r + albedo.g + albedo.b, 1e-3) * 30.0 + 0.5);
    float3 stain = lerp(col * 0.5 + float3(0.035, 0.03, 0.025), col * 0.35 + float3(0.16, 0.07, 0.03), rusty);
    return lerp(col, stain, streak * lerp(0.7, 0.9, rusty));
}

// How much of the span x - fw/2 to x + fw/2 lies in joints, a band w wide at the end of each unit: the box filter's
// exact mean, so as the joints shrink under a pixel they fade to their share of the wall, not to the brick.
float OLD_JointShare(float x, float fw, float w)
{
    float2 e = float2(x - 0.5 * fw, x + 0.5 * fw);
    float2 run = floor(e) * w + clamp(frac(e) - (1.0 - w), 0.0, w);
    return (run.y - run.x) / max(fw, 1e-5);
}

// Brick laid course by course (part 8, kit_lib's PART_BRICK; Chicago's flats, bungalows and corner blocks): modular
// brick, 6.8 cm a course and 20.5 cm long with 9 mm joints of sooty lime mortar, each course half a brick on from the
// last, every sixth a course of headers (Chicago's common bond), each brick a shade of its own. Measured on the face
// in its own level direction, as OLD_Weathered's streaks are, so no unwrap is needed. The walls were one cell of grime
// stretched over a whole block side and read as red card from page 1's road (preview at 2,500 m, 16 Dec 2026; owner,
// 14 Dec 2026: "Don't miss the details of each asset."). foot: metres a pixel. The joints are box-filtered and the
// bricks' shades fade where a course is under three pixels, so a far wall takes the mean of brick and mortar (a real
// one greys with distance the same way) and nothing shimmers. Level faces (a sill, a coping) are left as they are.
float3 OLD_Brick(float3 albedo, float3 wp, float3 N, float foot)
{
    float2 h = N.xz / max(length(N.xz), 1e-4);
    float y = wp.y / 0.068;
    float row = floor(y);
    float header = row - 6.0 * floor(row / 6.0) < 0.5 ? 2.0 : 1.0;
    float x = dot(wp.xz, float2(-h.y, h.x)) / 0.205 * header + 0.5 * (row - 2.0 * floor(row * 0.5));
    float joint = 1.0 - (1.0 - OLD_JointShare(y, foot / 0.068, 0.13))
                      * (1.0 - OLD_JointShare(x, foot / 0.205 * header, 0.045 * header));
    float tone = lerp(1.0, 0.8 + 0.4 * OLD_StainHash(float3(floor(x), row, 7.0)), 1.0 - smoothstep(0.012, 0.025, foot));
    float3 mortar = lerp(float3(0.3, 0.28, 0.24), albedo, 0.3);
    return lerp(albedo, lerp(albedo * tone, mortar, joint), 1.0 - smoothstep(0.55, 0.85, abs(N.y)));
}

// What a part's surface carries over its colour, by world position: weathering (7: a bridge, a greystone), brick
// weathered at 0.6 (8: at full strength the rain streaks hung down every brick wall like a curtain of drips, preview,
// 16 Dec 2026). Each model shader calls it on every face, with foot taken outside any branch.
float3 OLD_PartDetail(float3 albedo, float part, float3 wp, float3 N, float foot)
{
    if (part > 7.5 && part < 8.5)
    {
        float3 laid = OLD_Brick(albedo, wp, N, foot);
        return lerp(laid, OLD_Weathered(laid, wp, N, foot), 0.6);
    }
    return part > 6.5 && part < 7.5 ? OLD_Weathered(albedo, wp, N, foot) : albedo;
}

// A model's own surface map over its part's material (the Meshy models carry one; glTF's packing: green the
// roughness, blue the metal). Returns x roughness, y F0, z how much it mirrors the sky, w metal. Glass keeps its own.
// Owner, 29 Nov 2026: "I have provided you model right? make use of them for great texture" (until then the game
// kept only the models' colour, so rust, bare steel, chrome and rubber all shone the same).
float4 OLD_SurfaceMaterial(float part, float4 surface)
{
    float3 m = OLD_Material(part);
    if (part > 2.5 && part < 3.5) return float4(m, 0.0);
    float metal = surface.b;
    return float4(clamp(surface.g, 0.06, 1.0), m.y, lerp(m.z, 1.0, metal), metal);
}

// A normal map's normal (tangent space, +Y up as glTF and Meshy write them) set onto the surface, in the frame the map
// was baked in (MikkTSpace, as Blender and Unity use): the face's own uv directions, the tangent squared to the shading
// normal N, the bitangent N x T, turned over where the face's uv is mirrored. The face's uv directions come from the
// screen derivatives of its position and uv, so meshes need no tangents.
// A Meshy model's shading normals stray 40 to 70 degrees from its faces, and its map is baked to cancel that. Until
// 14 Dec 2026 the frame was Schueler's (2013), built square to N alone: it leaned with N, the map no longer cancelled
// it, and page 9's pier rails, lit from behind, drew pale with dark lens-shaped blots (lit in Blender with the same
// map, clean).
// A face whose uv doesn't change across it (the plate closing a cut, all on one texel) has no frame: its uv's
// derivatives are only rounding, which drew the grader's blade plate as a dark striped panel (Unity check, 3 Dec
// 2026). Such a face keeps the mesh's normal. A millionth of the map a pixel is a 4096 map's texel over 240 pixels; a
// car's paint seen from the chase camera moves about a thousandth.
float3 OLD_NormalFromMap(float3 N, float3 p, float2 uv, float3 nts)
{
    float3 dp1 = ddx(p), dp2 = ddy(p);
    float2 duv1 = ddx(uv), duv2 = ddy(uv);
    float det = duv1.x * duv2.y - duv2.x * duv1.y;
    float2 moves = max(abs(duv1), abs(duv2));
    float3 T = (dp1 * duv2.y - dp2 * duv1.y) * sign(det);     // the way u grows across the face, and v's
    float3 B = (dp2 * duv1.x - dp1 * duv2.x) * sign(det);
    T -= N * dot(N, T);
    float3 n = normalize(T) * nts.x + cross(N, normalize(T)) * (dot(cross(N, T), B) < 0.0 ? -nts.y : nts.y) + N * nts.z;
    return max(moves.x, moves.y) > 1e-6 && abs(det) > 1e-16 && dot(T, T) > 1e-24 && dot(n, n) > 1e-12 ? normalize(n) : N;
}

// The light on a surface. albedo linear; N, V, L unit (L toward the light); lightCol the sun's colour times its
// strength; atten its shadow (1 lit); mat as OLD_SurfaceMaterial gives it; part as above. A metal's reflection takes
// its own colour and it has no diffuse light of its own.
float3 OLD_ShadeSurface(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float4 mat, float part)
{
    float rough = mat.x, mirror = mat.z, metal = mat.w;
    float3 f0 = lerp(float3(mat.y, mat.y, mat.y), albedo, metal);
    float3 diffAlbedo = albedo * (1.0 - metal);
    float ndl = dot(N, L);
    float ndv = saturate(dot(N, V));

    float lit = saturate(ndl * 8.0) * atten;           // in the light at all (for the reflections below)
    float diffuse = saturate(ndl) * atten;

    // The shade, lit by the sky above and the ground below, cooled toward the shadow tint.
    float3 amb = lerp(_OLD_AmbientGround.rgb, _OLD_AmbientSky.rgb, N.y * 0.5 + 0.5);
    amb = lerp(amb, amb * (_OLD_ShadowTint.rgb * 1.5 + 0.25), 0.4);

    float3 fresnel = f0 + (1.0 - f0) * pow(1.0 - ndv, 5.0);
    float3 col = diffAlbedo * (lightCol * diffuse + amb) * (1.0 - fresnel * mirror * 0.6);

    // The highlight (GGX), on the lit side only. A sun lost in cloud is a broad light, its highlight as broad: under
    // page 4's storm the sun stood as a white blot in the Kestrel's rear window (Unity tour3, 14 Dec 2026).
    float3 H = normalize(L + V);
    float ndh = saturate(dot(N, H));
    float a = max(rough, _OLD_SunSoft);
    a *= a;
    float a2 = a * a;
    float dd = ndh * ndh * (a2 - 1.0) + 1.0;
    float D = a2 / (3.14159265 * dd * dd);
    float3 fh = f0 + (1.0 - f0) * pow(1.0 - saturate(dot(V, H)), 5.0);
    float3 spec = D * fh * 0.25 * saturate(ndl) * atten;
    col += lightCol * min(spec, 24.0);

    // The sky in shiny things (paint, glass, chrome), strongest at grazing angles. A rough one sees it blurred toward
    // its average, the ambient light, rather than less of it: a brushed or weathered metal (the diner's stainless,
    // a rusty bumper) has no light of its own but this, and went dark when the reflection just faded with roughness.
    float3 R = reflect(-V, N);
    float3 env = lerp(amb, OLD_SkyIn(R), 1.0 - rough);
    col += env * fresnel * mirror * lerp(0.55, 1.0, lit);

    if (part > 2.5 && part < 3.5)
    {
        // Glass: dark, showing a little of what's inside, mostly the sky.
        col = albedo * 0.18 * (amb + lightCol * 0.25 * lit) + OLD_SkyIn(R) * max(fresnel, 0.14) + lightCol * min(spec, 24.0);
    }

    // A thin rim of sky light so silhouettes separate from dark backgrounds (strongest at night).
    col += _OLD_AmbientSky.rgb * smoothstep(0.64, 0.8, 1.0 - ndv) * _OLD_RimStrength * 0.5;
    return col;
}

// The light on a surface of one part's material throughout (everything but a textured model's own surface map).
float3 OLD_Shade(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float part)
{
    return OLD_ShadeSurface(albedo, N, V, L, lightCol, atten, float4(OLD_Material(part), 0.0), part);
}

// Headlights and other point lights (the additive pass), on a surface of a given material (as OLD_ShadeSurface's).
float3 OLD_ShadeAddSurface(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float4 mat)
{
    float ndl = dot(N, L);
    float amt = saturate(ndl) * atten;
    float3 col = albedo * lightCol * amt;
    float3 H = normalize(L + V);
    float ndh = saturate(dot(N, H));
    float a = mat.x * mat.x;
    float a2 = a * a;
    float dd = ndh * ndh * (a2 - 1.0) + 1.0;
    col += lightCol * min(a2 / (3.14159265 * dd * dd) * mat.y * 0.25 * amt, 8.0);
    return col;
}

float3 OLD_ShadeAdd(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float part)
{
    return OLD_ShadeAddSurface(albedo, N, V, L, lightCol, atten, float4(OLD_Material(part), 0.0));
}

#endif
