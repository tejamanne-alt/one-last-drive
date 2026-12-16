// Leaves as ComicFoliage.shader's fragLeaf draws them: cut out by their alpha and along the sightline to the car
// (ComicLeaf.cginc), lit through bent normals, light through the leaves toward the sun.
#include "ComicLight.cginc"
#include "ComicLeaf.cginc"
#include "common.hlsl"

sampler2D _BaseMap;
float4 _BaseMap_TexelSize;
float _Cutoff;

struct PSIn { float4 pos : SV_Position; float4 uvPart : TEXCOORD0; float4 color : TEXCOORD1; float3 wn : TEXCOORD2; float3 wp : TEXCOORD3; };

float4 main(PSIn i) : SV_Target
{
    float4 tex = tex2D(_BaseMap, i.uvPart.xy);
    OLD_CutLeaf(tex.a, _Cutoff, i.wp, _CamPos.xyz, 1.0, 0.0);
    OLD_CutAlone(_BaseMap, _BaseMap_TexelSize, i.uvPart.xy);
    float3 V = normalize(_CamPos.xyz - i.wp);
    float3 albedo = OLD_LeafAlbedo(tex.rgb * OLD_LeafShadeFromAbove(i.color.rgb, V));
    float fog = OLD_FogAmountAt(i.wp, _CamPos.xyz);
    float3 L = normalize(_LightDir.xyz);
    float atten = OLD_PreviewShadow(i.wp);
    float3 col = OLD_Shade(albedo, normalize(i.wn), V, L, _LightCol.rgb, atten, 5.0);
    col += albedo * _LightCol.rgb * atten * pow(saturate(dot(V, -L)), 3.0) * 0.45;
    col = lerp(col, _OLD_FogColor.rgb, fog);
    return float4(col, 1.0);
}
