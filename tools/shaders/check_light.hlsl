// Compiles ComicLight.cginc on its own as a pixel shader (tools/shaders/check_ground.sh).
#include "../../Assets/OneLastDrive/Resources/Shaders/ComicLight.cginc"

struct PSIn
{
    float4 pos : SV_POSITION;
    float3 n : TEXCOORD0;
    float3 v : TEXCOORD1;
    float4 albedoPart : TEXCOORD2;
};

float4 main(PSIn i) : SV_Target
{
    float3 L = normalize(float3(0.4, 0.7, 0.3));
    float3 c = OLD_Shade(i.albedoPart.rgb, normalize(i.n), normalize(i.v), L, float3(1.6, 1.4, 1.2), 1.0, i.albedoPart.a);
    c += OLD_ShadeAdd(i.albedoPart.rgb, normalize(i.n), normalize(i.v), L, float3(2.0, 2.0, 1.8), 0.5, i.albedoPart.a);
    return float4(c, 1.0);
}
