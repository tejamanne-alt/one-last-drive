// ComicPostFX.shader's composite at rest (no boost, hurt, flash or fade): the speed's motion blur, the bloom, the film,
// and the print with the scene's edges.
sampler2D _MainTex;     // the HDR frame
sampler2D _GlowTex;     // the bloom
sampler2D _DepthNormal; // view normal xyz, depth as a share of the far plane
float4 _MainTex_TexelSize;
float4 _Screen;
float _Motion;
float _InkAmt;
#define OLD_PRINT_LUMA(uv) sqrt(OLD_Luma(OLD_ToneMap(tex2D(_MainTex, uv).rgb * _FilmA.x)))
#define OLD_DEPTH_NORMAL(uv, d, n) { float4 dn_ = tex2D(_DepthNormal, uv); d = dn_.w; n = dn_.xyz; }
#include "ComicPrint.cginc"

struct PSIn { float4 pos : SV_Position; float2 uv : TEXCOORD0; };

float4 main(PSIn i) : SV_Target
{
    float2 uv = i.uv;
    float2 pixel = uv * _Screen.xy;
    float aspect = _Screen.x / _Screen.y;
    float3 col = tex2D(_MainTex, uv).rgb;
    float blur = saturate(_Motion) * 0.016;
    if (blur > 0.0005)
    {
        float2 dir = (uv - 0.5) * blur;
        float3 acc = col;
        for (int t = 1; t <= 5; t++) acc += tex2D(_MainTex, uv - dir * (t / 5.0)).rgb;
        col = acc / 6.0;
    }
    col = OLD_Film(col, tex2D(_GlowTex, uv).rgb, uv, pixel, aspect, 0.0);
    float edge = OLD_SceneEdges(uv, _MainTex_TexelSize.xy, max(1.0, _Screen.y / 1080.0)) * _InkAmt;
    if (_ComicA.x > 0.001)
    {
        float3 pc = OLD_Comic(sqrt(col), uv, pixel, _MainTex_TexelSize.xy, _Screen.y, aspect, edge);
        col = pc * pc;
    }
    else
    {
        col = lerp(col, _InkTone.rgb * _InkTone.rgb, edge);
    }
    return float4(col, 1.0);
}
