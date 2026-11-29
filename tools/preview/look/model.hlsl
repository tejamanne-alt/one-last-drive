// Models as ComicToon.shader's fragBase draws them: vertex colour times the atlas, or the model's own colour map on
// faces marked so; parts lit by their material; lamps and neon past white.
#include "ComicLight.cginc"
#include "common.hlsl"

sampler2D _MainTex;     // the shared atlas
sampler2D _BaseMap;     // the model's own colour map
float _OLD_NeonBoost;

struct PSIn { float4 pos : SV_Position; float4 uvPart : TEXCOORD0; float4 color : TEXCOORD1; float3 wn : TEXCOORD2; float3 wp : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    float part = i.uvPart.z;
    float fog = OLD_FogAmountAt(i.wp, _CamPos.xyz);
    float3 detail = i.color.a > 0.5 ? tex2D(_BaseMap, i.uvPart.xy).rgb : tex2D(_MainTex, i.uvPart.xy).rgb;
    float3 albedo = i.color.rgb * detail;
    if (part > 1.5 && part < 2.5)
    {
        float3 e = albedo * max(_OLD_NeonBoost, 1.0) * 2.2;
        return float4(lerp(e, _OLD_FogColor.rgb, fog * 0.5), 1.0);
    }
    float3 V = normalize(_CamPos.xyz - i.wp);
    float3 col = OLD_Shade(albedo, normalize(i.wn), V, normalize(_LightDir.xyz), _LightCol.rgb, OLD_PreviewShadow(i.wp), part);
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
