// Models as ComicToon.shader's fragBase draws them: vertex colour times the atlas, or the model's own colour map on
// faces marked so; parts lit by their material; lamps and neon past white.
#include "ComicLight.cginc"
#include "common.hlsl"

sampler2D _MainTex;     // the shared atlas
sampler2D _BaseMap;     // the model's own colour map
sampler2D _NormalMap;   // its normal map (flat where it has none)
sampler2D _SurfaceMap;  // its surface map: G roughness, B metal
float _SurfaceOn;
float _OLD_NeonBoost;

struct PSIn { float4 pos : SV_Position; float4 uvPart : TEXCOORD0; float4 color : TEXCOORD1; float3 wn : TEXCOORD2; float3 wp : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    float part = i.uvPart.z;
    float fog = OLD_FogAmountAt(i.wp, _CamPos.xyz);
    float3 detail = i.color.a > 0.5 ? tex2D(_BaseMap, i.uvPart.xy).rgb : tex2D(_MainTex, i.uvPart.xy).rgb;
    float3 albedo = i.color.rgb * detail;
    float foot = max(length(ddx(i.wp)), length(ddy(i.wp)));
    if (part > 6.5 && part < 7.5) albedo = OLD_Weathered(albedo, i.wp, normalize(i.wn), foot);
    if (part > 1.5 && part < 2.5)
    {
        float3 e = albedo * max(_OLD_NeonBoost, 1.0) * 2.2;
        return float4(lerp(e, _OLD_FogColor.rgb, fog * 0.5), 1.0);
    }
    // As ComicToon's OLD_ModelSurface: textured faces take the model's normal and surface maps.
    float3 N = normalize(i.wn);
    float3 nts = tex2D(_NormalMap, i.uvPart.xy).xyz * 2.0 - 1.0;
    float4 surface = tex2D(_SurfaceMap, i.uvPart.xy);
    float3 bent = OLD_NormalFromMap(N, i.wp, i.uvPart.xy, nts);
    float on = i.color.a > 0.5 ? 1.0 : 0.0;
    N = on > 0.5 ? bent : N;
    float4 mat = on * _SurfaceOn > 0.5 ? OLD_SurfaceMaterial(part, surface) : float4(OLD_Material(part), 0.0);
    float3 V = normalize(_CamPos.xyz - i.wp);
    float3 col = OLD_ShadeSurface(albedo, N, V, normalize(_LightDir.xyz), _LightCol.rgb, OLD_PreviewShadow(i.wp), mat, part);
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
