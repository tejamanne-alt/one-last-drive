// Compiles ComicGroundPaint.cginc on its own as a pixel shader (tools/shaders/check_ground.sh), since the cloud has
// no Unity: a syntax or type error there would otherwise only show on the phone.
#include "../../Assets/OneLastDrive/Resources/Shaders/ComicGroundPaint.cginc"

struct PSIn
{
    float4 pos : SV_POSITION;
    float3 wp : TEXCOORD0;
    float4 mask : TEXCOORD1;
    float3 n : TEXCOORD2;
    float2 road : TEXCOORD3;
};

float4 main(PSIn i) : SV_Target
{
    float ink, water, blades;
    float3 N = normalize(i.n);
    float3 V = normalize(float3(-0.2, 0.6, 0.4)), L = normalize(float3(0.3, 0.5, 0.2));
    float3 c = OLD_PaintGround(i.wp, i.mask, i.road, L, V, N, ink, water, blades);
    float4 mat = OLD_GroundWater(float3(0.9, 0.03, 0.04), water);
    return float4(c * (1.0 - ink) * N.y * mat.x * (1.0 + OLD_GrassThrough(V, L, blades)), 1.0);
}
