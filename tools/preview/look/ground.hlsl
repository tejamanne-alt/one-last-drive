// The land as ComicGround.shader's fragGround draws it.
#include "ComicLight.cginc"
#include "ComicGroundPaint.cginc"
#include "common.hlsl"

struct PSIn { float4 pos : SV_Position; float4 mask : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; float2 road : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    float3 N = normalize(i.wn);
    float ink, water;
    float3 V = normalize(_CamPos.xyz - i.wp);
    float3 albedo = OLD_PaintGround(i.wp, i.mask, i.road, normalize(_LightDir.xyz), V, N, ink, water);
    float fog = OLD_FogAmountAt(i.wp, _CamPos.xyz);
    float3 col = OLD_ShadeSurface(albedo, N, V, normalize(_LightDir.xyz), _LightCol.rgb, OLD_PreviewShadow(i.wp), OLD_GroundWater(OLD_Material(6.0), water), 6.0);
    col = lerp(col, _OLD_InkColor.rgb, ink * 0.5 * (1.0 - fog));
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
