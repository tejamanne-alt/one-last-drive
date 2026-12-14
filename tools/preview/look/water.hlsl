// The rivers' water and the sea as ComicWater.shader draws them (still: the ripples as at time 0).
#include "ComicLight.cginc"
#include "ComicWaterPaint.cginc"
#include "common.hlsl"

struct PSIn { float4 pos : SV_Position; float3 uv : TEXCOORD0; float3 wp : TEXCOORD1; };

float4 main(PSIn i) : SV_Target
{
    return float4(OLD_PaintWater(i.wp, i.uv, _CamPos.xyz, 0.0), 1.0);
}
