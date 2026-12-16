// One Last Drive: how a leaf card is cut out (ComicFoliage.shader; the look preview's look/foliage.hlsl cuts the same).
#ifndef OLD_COMIC_LEAF
#define OLD_COMIC_LEAF

float4 _OLD_ViewFocus;   // the car the chase camera looks at (xyz), and 1 while it does (ChaseCamera)
float _OLD_LeafGrey;      // how much of a plant's own colour the sun or moon loses (LookPreset.LeafGrey): none, or a half by night

// A plant's colour as the sun or moon shows it. Under the moon the eye sees little colour, and the land is drawn at half
// its colour, its lightness kept (Palette.Land, Moonlit); the grass and leaves on it at their full colour stood out
// from it: page 6's verges an orange-gold under the stars beside grey-beige fields (preview at 1,200 m, 15 Dec 2026).
// The headlights' pass keeps the full colour: a lamp's light shows it. Taken toward grey as Moonlit takes the land's
// colours, in gamma (near enough a square root): in linear the half went greyer and paler than the land's half.
float3 OLD_LeafAlbedo(float3 albedo)
{
    float3 g = sqrt(max(albedo, 0.0));
    float l = dot(g, float3(0.3, 0.55, 0.15));
    g = lerp(g, float3(l, l, l), _OLD_LeafGrey);
    return g * g;
}

// A plant's shade toward its foot and its crown's heart (the vertex colour, r66_trees: 0.7 of its light at a grass
// clump's foot in sRGB, under half in linear) as seen from above. Looked down on, a real clump's foot and a crown's
// heart are hidden under the blades and leaves over them; a card hides nothing, and from the drone each short tuft
// showed its whole shaded foot: dark bodies with pale backs, a flock of sheep on page 4's verge (preview, 16 Dec 2026;
// owner, 14 Dec 2026: "Don't miss the details of each asset"). So from 37 degrees up to 72 the shade eases halfway to
// the plant's full light, its tint kept. (All the way, the tufts went paler than the grass round them, pale plumes.)
// c: the linear vertex colour; V: the unit vector to the camera.
float3 OLD_LeafShadeFromAbove(float3 c, float3 V)
{
    float top = max(max(c.r, c.g), max(c.b, 1e-3));
    return lerp(c, c / top, 0.5 * smoothstep(0.6, 0.95, V.y));
}

// Far off, mipmapping averages a card's leaves into its gaps and the alpha thins: the cut eases so a distant
// crown stays as full as a near one. Where the camera looks (view > 0) the cut rises to all cut in two places,
// so leaves thin from their edges inward and are gone: close to the camera (by 0.6 m), and along the line from
// the camera to the car, out to 1.6 m either side and up to the car's tail, so it is never lost behind the
// cards it drives through. Driven off the road into the corn or the tall verge grass, the camera stood among
// the cards and they filled the screen; past the camera's own metre or two, the corn between it and the car still
// did (owner's playtests at High, 30 Nov 2026). The shadows keep every leaf.
// The sightline's edge wanders a third of a metre either way, in slow waves through the leaf's place about a metre
// long: a straight one stood beside the car as a vertical cut through the tall grass (30 Nov 2026), and a hash of the
// leaf's place, a third of a metre a cell, cut the verge in front of the side-on car into dark square-edged shards
// (Unity tour, page 2, 14 Dec 2026). Smooth, the leaves across it thin from their own edges inward.
// Only a camera within 10 to 16 m of the car cuts: the chase camera, 5 to 8 m behind, is the one that ends up among
// the cards. The side-on camera stands 21 m off across short grass and nothing there hides the car; the cut only
// cleared a hole in the verge in front of it, edged with dark stalks thinned to their cores (preview, 14 Dec 2026).
// Plants the car has laid flat (Trample) are left out: they lie below the line, and it had cleared the crushed lane behind the car to bare ground (30 Nov 2026).
void OLD_CutLeaf(float alpha, float cutoff, float3 worldPos, float3 cam, float view, float flat)
{
    float d = distance(worldPos, cam);
    float cut = lerp(cutoff, cutoff * 0.55, saturate(d / 120.0));
    float near = 1.0 - saturate((d - 0.6) / 1.9);
    float3 ab = _OLD_ViewFocus.xyz - cam;
    float t = saturate(dot(worldPos - cam, ab) / max(dot(ab, ab), 0.0001));
    float rag = sin(dot(worldPos, float3(4.1, 2.3, 3.7))) * sin(dot(worldPos, float3(-2.9, 3.3, 5.3)) + 1.7);
    float sight = _OLD_ViewFocus.w * (1.0 - smoothstep(10.0, 16.0, length(ab)))
                * (1.0 - smoothstep(0.8, 1.7, distance(worldPos, cam + ab * t) + rag * 0.35))
                * (1.0 - smoothstep(0.75, 0.95, t)) * (1.0 - flat);
    clip(alpha - lerp(cut, 1.01, saturate(max(near, sight) * view)));
}

// A card's lone strands once its texels are under a pixel. Far off, a grass stalk a texel or two wide thins under the
// cut while the seed head on its tip, several texels wide, holds, and the grass stood under rows of loose dots
// (preview, page 8's panel, 15 Dec 2026; owner: "No single-pixel specks"). So from where a texel is drawn at a third
// of a pixel, what stands alone on the card is cut: how much of the card round it is leaf, over a patch a few
// pixels across (the alpha 2.5 mips coarser than the one drawn), must be more than a third. A crown, a tuft's body
// and the blades fanning from it are crowded, and stay.
void OLD_CutAlone(sampler2D map, float4 texelSize, float2 uv)
{
    float2 tx = ddx(uv * texelSize.zw), ty = ddy(uv * texelSize.zw);
    float lod = 0.5 * log2(max(max(dot(tx, tx), dot(ty, ty)), 1e-8));
    float crowd = tex2Dlod(map, float4(uv, 0.0, max(lod, 0.0) + 2.5)).a;
    clip(crowd - 0.35 * saturate(lod - 2.0));
}

#endif
