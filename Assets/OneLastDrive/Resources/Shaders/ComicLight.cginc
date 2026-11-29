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
// Parts (UV2.x): 0 base, 1 paint, 2 emissive, 3 glass, 4 skin, 5 cloth; 6 the land and the road (their shaders pass it).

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

float OLD_FogAmountAt(float3 worldPos, float3 camPos)
{
    float dist = distance(worldPos, camPos);
    float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
    float f = saturate((dist - _OLD_FogParams.x) / range);
    // Aerial perspective: rises quickly past the start, then eases toward the haze; never total.
    return (1.0 - (1.0 - f) * (1.0 - f)) * 0.9 * _OLD_FogParams.z;
}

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
    // at grazing angles and read magenta-grey (L1's road is warm brown-grey, #5A4234).
    if (part > 5.5) return float3(0.9, 0.03, 0.04);
    return float3(0.72, 0.04, 0.35);                                  // the rest: painted wood, brick, dirt, rubber
}

// The light on a surface. albedo linear; N, V, L unit (L toward the light); lightCol the sun's colour times its
// strength; atten its shadow (1 lit); part as above.
float3 OLD_Shade(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float part)
{
    float3 mat = OLD_Material(part);
    float rough = mat.x, f0 = mat.y, mirror = mat.z;
    float ndl = dot(N, L);
    float ndv = saturate(dot(N, V));

    float lit = saturate(ndl * 8.0) * atten;           // in the light at all (for the reflections below)
    float diffuse = saturate(ndl) * atten;

    // The shade, lit by the sky above and the ground below, cooled toward the shadow tint.
    float3 amb = lerp(_OLD_AmbientGround.rgb, _OLD_AmbientSky.rgb, N.y * 0.5 + 0.5);
    amb = lerp(amb, amb * (_OLD_ShadowTint.rgb * 1.5 + 0.25), 0.4);

    float fresnel = f0 + (1.0 - f0) * pow(1.0 - ndv, 5.0);
    float3 col = albedo * (lightCol * diffuse + amb) * (1.0 - fresnel * mirror * 0.6);

    // The highlight (GGX), on the lit side only.
    float3 H = normalize(L + V);
    float ndh = saturate(dot(N, H));
    float a = rough * rough;
    float a2 = a * a;
    float dd = ndh * ndh * (a2 - 1.0) + 1.0;
    float D = a2 / (3.14159265 * dd * dd);
    float fh = f0 + (1.0 - f0) * pow(1.0 - saturate(dot(V, H)), 5.0);
    float spec = D * fh * 0.25 * saturate(ndl) * atten;
    col += lightCol * min(spec, 24.0);

    // The sky in shiny things (paint, glass, chrome), strongest at grazing angles.
    float3 R = reflect(-V, N);
    col += OLD_SkyIn(R) * fresnel * mirror * (1.0 - rough) * lerp(0.55, 1.0, lit);

    if (part > 2.5 && part < 3.5)
    {
        // Glass: dark, showing a little of what's inside, mostly the sky.
        col = albedo * 0.18 * (amb + lightCol * 0.25 * lit) + OLD_SkyIn(R) * max(fresnel, 0.14) + lightCol * min(spec, 24.0);
    }

    // A thin rim of sky light so silhouettes separate from dark backgrounds (strongest at night).
    col += _OLD_AmbientSky.rgb * smoothstep(0.64, 0.8, 1.0 - ndv) * _OLD_RimStrength * 0.5;
    return col;
}

// Headlights and other point lights (the additive pass).
float3 OLD_ShadeAdd(float3 albedo, float3 N, float3 V, float3 L, float3 lightCol, float atten, float part)
{
    float3 mat = OLD_Material(part);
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

#endif
