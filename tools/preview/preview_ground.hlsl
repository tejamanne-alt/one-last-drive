// The ground's pixel shader for render_land.py: ComicGroundPaint.cginc as the game includes it, lit as
// ComicGround.shader's fragGround lights it (sun only, no shadow map), with Unity's built-ins as plain globals.
#include "ComicGroundPaint.cginc"   // found through -I (render_land.py)

float4 _CamPos;        // xyz camera
float4 _LightDir;      // xyz toward the light
float4 _LightColor;
float4 _Screen;        // xy pixels, z halftone density (fraction of screen height), w hatch
float4 _OLD_InkColor;
float4 _OLD_ShadowTint;
float4 _OLD_AmbientSky;
float4 _OLD_AmbientGround;
float4 _OLD_FogColor;
float4 _OLD_FogParams;

struct PSIn
{
    float4 pos : SV_Position;
    float4 mask : TEXCOORD0;
    float3 wn : TEXCOORD1;
    float3 wp : TEXCOORD2;
};

float FogAmount(float3 worldPos)
{
    float dist = distance(worldPos, _CamPos.xyz);
    float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
    float f = saturate((dist - _OLD_FogParams.x) / range);
    return (1.0 - (1.0 - f) * (1.0 - f)) * 0.92 * _OLD_FogParams.z;
}

float Halftone(float2 pixel, float coverage)
{
    float cell = max(3.0, _Screen.y * _Screen.z);
    float2 p = float2(pixel.x + pixel.y, pixel.y - pixel.x) * (0.70710678 / cell);
    float2 f = frac(p) - 0.5;
    float d = length(f);
    float r = sqrt(saturate(coverage)) * 0.6;
    float aa = 0.75 / cell;
    return (1.0 - smoothstep(r - aa, r + aa, d)) * saturate(coverage * 24.0);
}

float Hatch(float2 pixel, float amount)
{
    float spacing = max(4.0, _Screen.y * _Screen.z * 1.25);
    float v = frac((pixel.x - pixel.y) / spacing);
    float dd = abs(v - 0.5) * spacing;
    return (1.0 - smoothstep(0.6, 1.4, dd)) * saturate(amount);
}

float4 main(PSIn i) : SV_Target
{
    float3 N = normalize(i.wn);
    float ink;
    float3 albedo = OLD_PaintGround(i.wp, i.mask, N.y, ink);
    float fog = FogAmount(i.wp);
    float2 pixel = i.pos.xy;
    float3 L = normalize(_LightDir.xyz);
    float ndl = dot(N, L);
    float lightAmt = saturate(ndl);
    float3 ambient = lerp(_OLD_AmbientGround.rgb, _OLD_AmbientSky.rgb, N.y * 0.5 + 0.5);
    float3 lightCol = _LightColor.rgb;
    float3 litCol = albedo * (lightCol + ambient);
    float3 shadowCol = albedo * (ambient + _OLD_ShadowTint.rgb * 0.25);
    float3 midCol = lerp(shadowCol, litCol, 0.5);
    const float t1 = 0.14;
    const float t2 = 0.5;
    float aa = fwidth(lightAmt) + 0.002;
    float lower = smoothstep(t1 - aa, t1 + aa, lightAmt);
    float upper = smoothstep(t2 - aa, t2 + aa, lightAmt);
    float cover = 1.0 - saturate((lightAmt - t1) / (t2 - t1));
    float dots = Halftone(pixel, cover * 0.85);
    float3 col = lerp(shadowCol, lerp(midCol, shadowCol * 0.85, dots), lower);
    col = lerp(col, litCol, upper);
    float hatch = Hatch(pixel, _Screen.w * smoothstep(-0.15, -0.45, ndl) * (1.0 - fog));
    col = lerp(col, col * 0.72, hatch);
    col = lerp(col, _OLD_InkColor.rgb, ink * 0.55 * (1.0 - fog));
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
