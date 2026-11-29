// The sky dome as ComicSky.shader's mode 0 draws it.
#include "ComicSkyPaint.cginc"

struct PSIn { float4 pos : SV_Position; float3 dir : TEXCOORD0; };

float4 main(PSIn i) : SV_Target
{
    return float4(OLD_SkyDome(normalize(i.dir), 0.0), 1.0);
}
