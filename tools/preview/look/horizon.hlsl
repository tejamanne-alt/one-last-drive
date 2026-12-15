// The horizon's rings as ComicHorizon.shader draws them (ComicHorizonPaint.cginc).
#include "ComicLight.cginc"
#include "ComicHorizonPaint.cginc"

float _HorizonKind, _HorizonHaze, _HorizonDist;

struct PSIn { float4 pos : SV_Position; float4 hz : TEXCOORD0; float3 col : TEXCOORD1; float3 dir : TEXCOORD2; float4 fc : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    return float4(OLD_HorizonColor(i.col, _OLD_FogColor.rgb, _HorizonHaze, i.hz.x, i.hz.y, i.hz.z, i.hz.w, i.fc, normalize(i.dir),
                                   _HorizonKind, _HorizonDist), 1.0);
}
