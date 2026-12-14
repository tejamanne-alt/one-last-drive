// The look preview's stand-ins for Unity's built-ins (render_look.py sets them), and the sun's shadow from its own
// shadow map, four taps, as Unity's soft shadows soften it.
float4 _CamPos;        // xyz the camera
float4 _LightDir;      // xyz toward the light
float4 _LightCol;      // rgb the light's colour times its strength (linear)
float4 _Screen;        // xy pixels
float4 _ShadowRow0, _ShadowRow1, _ShadowRow2;   // world to the shadow map: x, y 0..1, z depth 0..1
float4 _ShadowTexel;
sampler2D _ShadowMap;

float OLD_PreviewShadow(float3 wp)
{
    float4 w = float4(wp, 1.0);
    float3 p = float3(dot(_ShadowRow0, w), dot(_ShadowRow1, w), dot(_ShadowRow2, w));
    if (p.x <= 0.0 || p.x >= 1.0 || p.y <= 0.0 || p.y >= 1.0) return 1.0;
    // Only as far as the game's shadows reach (GraphicsTier: 80 m on High), faded over its last fifth. The map is a
    // long column down a low sun, and corn 200 m off shadowed itself, card on card, in hard dark blocks (14 Dec 2026).
    float reach = 1.0 - smoothstep(64.0, 80.0, distance(wp, _CamPos.xyz));
    if (reach <= 0.0) return 1.0;
    float2 o = _ShadowTexel.xy * 0.7;
    float b = p.z - 0.0015;
    float s = step(b, tex2D(_ShadowMap, p.xy + float2(-o.x, -o.y)).r) + step(b, tex2D(_ShadowMap, p.xy + float2(o.x, -o.y)).r) +
              step(b, tex2D(_ShadowMap, p.xy + float2(-o.x, o.y)).r) + step(b, tex2D(_ShadowMap, p.xy + float2(o.x, o.y)).r);
    return lerp(1.0, s * 0.25, reach);
}
