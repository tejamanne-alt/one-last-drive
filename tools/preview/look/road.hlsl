// The road as ComicRoad.shader's fragRoad draws it.
#include "ComicLight.cginc"
#include "ComicRoadPaint.cginc"
#include "common.hlsl"

struct PSIn { float4 pos : SV_Position; float4 road : TEXCOORD0; float3 col : TEXCOORD1; float3 wn : TEXCOORD2; float3 wp : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    float2 slope = float2(0.0, 0.0);
    float3 albedo = OLD_PaintRoad(i.col, i.road.xy, i.road.z, i.road.w, slope);
    float4 mat = OLD_RoadWet(i.road.xy, i.road.z, i.road.w, float4(OLD_Material(6.0), 0.0), albedo, slope);
    float3 N = OLD_RoadBend(normalize(i.wn), i.wp, i.road.xy, slope);
    float fog = OLD_FogAmountAt(i.wp, _CamPos.xyz);
    float3 V = normalize(_CamPos.xyz - i.wp);
    float3 col = OLD_ShadeSurface(albedo, N, V, normalize(_LightDir.xyz), _LightCol.rgb, OLD_PreviewShadow(i.wp), mat, 6.0);
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
