// Compiles ComicRoadPaint.cginc on its own as a pixel shader (tools/shaders/check_ground.sh), as check_ground.hlsl
// does the ground's: the road's paint, its ground photos and the bent normal.
#include "../../Assets/OneLastDrive/Resources/Shaders/ComicRoadPaint.cginc"

struct PSIn
{
    float4 pos : SV_POSITION;
    float4 road : TEXCOORD0;
    float3 col : TEXCOORD1;
    float3 wp : TEXCOORD2;
    float3 n : TEXCOORD3;
};

float4 main(PSIn i) : SV_Target
{
    float2 slope = float2(0.0, 0.0);
    float3 c = OLD_PaintRoad(i.col, i.road.xy, i.road.z, i.road.w, slope);
    float3 N = OLD_RoadBend(normalize(i.n), i.wp, i.road.xy, slope);
    return float4(c * N.y, 1.0);
}
