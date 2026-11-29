// Compiles ComicPrint.cginc on its own as a pixel shader (tools/shaders/check_ground.sh): the film, then the print
// reading its lightness from a texture as ComicPostFX.shader does.
sampler2D _MainTex;
#define OLD_PRINT_LUMA(uv) sqrt(OLD_Luma(OLD_ToneMap(tex2D(_MainTex, uv).rgb)))
#include "../../Assets/OneLastDrive/Resources/Shaders/ComicPrint.cginc"

struct PSIn
{
    float4 pos : SV_POSITION;
    float4 hdr : TEXCOORD0;
    float2 uv : TEXCOORD1;
};

float4 main(PSIn i) : SV_Target
{
    float3 c = OLD_Film(i.hdr.rgb, i.hdr.rgb * 0.1, i.uv, i.pos.xy, 2.17, 1.0);
    float3 p = OLD_Comic(sqrt(c), i.uv, i.pos.xy, float2(1.0 / 2868.0, 1.0 / 1320.0), 1320.0, 2.17, 0.0);
    return float4(p * p, 1.0);
}
