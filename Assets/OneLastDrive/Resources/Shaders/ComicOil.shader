// One Last Drive: the oil slick a car drops (EntityViews, HazardKind.OilSlick), drawn as spilt oil is: a film lying on
// whatever it landed on, which shows through it darkened, glossy over all of it, the road hidden only in the pool at
// its heart. It was the kit model drawn opaque and near black, and from the drone and the crane the print inked the
// whole 6 m spread as one solid black mound with chunks round it, taken for a missing material (diag/channel on
// 1ce176d, 15 Dec 2026). Seen from above even real oil is nearly black: what says "oil" is the road through its thin
// edge and the sky in it.
// Mesh: the route66 kit's oil_slick_decal (its ragged pool and the flecks thrown round it), with its own maps bound per
// renderer as ComicToon's are (ModelTexture): _BaseMap the oil's colour, _SurfaceMap red how much of the road it
// hides and green its roughness (tools/blender/r66_gear.py, _slick). Lit as ComicLight lights everything, as a liquid
// mirroring what's over it, and laid over the road premultiplied, so the road keeps its own light and shadow.
// Queued after the land and its plants and before the sky, under 2500 so it still takes the sun's shadow (read off the
// road beneath: it writes no depth). No outline either way: the print's edges come from the depth it doesn't write.

Shader "OneLastDrive/ComicOil"
{
    Properties
    {
        _BaseMap ("Oil colour", 2D) = "black" {}
        _SurfaceMap ("R how much of the road it hides, G roughness (linear)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue"="AlphaTest+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "ComicLight.cginc"

            sampler2D _BaseMap;
            sampler2D _SurfaceMap;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uvFog : TEXCOORD0;       // xy the maps' uv, z fog amount
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uvFog = float3(v.uv, OLD_FogAmountAt(o.worldPos, _WorldSpaceCameraPos.xyz));
                TRANSFER_SHADOW(o);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 oil = tex2D(_BaseMap, i.uvFog.xy).rgb;
                float4 surface = tex2D(_SurfaceMap, i.uvFog.xy);
                float hide = saturate(surface.r);
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                // A liquid: as smooth as painted, water's reflectance face on, its sun glint from OLD_ShadeSurface.
                // Its mirror is added here: a pool on a street sees the open sky only high up; low down it mirrors the
                // street (the houses and trees over it, the cars, the land), what shiny things see below the horizon,
                // half lit. With all of the sky in it by Fresnel, a low eye and the chase camera saw the pale horizon
                // sky over the whole pool and its flecks: a grey-white puddle, "like spilled paint" (checker, batch85
                // at 6f62b4e, 15 Dec 2026). From above it was right, and stays so: there the sky is open and the
                // Fresnel small.
                float4 mat = float4(max(surface.g, 0.04), 0.04, 0.0, 0.0);
                // The light is linear in the colour: the oil's own, times how much it hides, and its mirror, also by
                // how much it hides, premultiplied over the road.
                float3 col = OLD_ShadeSurface(oil * hide, N, V, L, _LightColor0.rgb, atten, mat, 0.0);
                float3 R = reflect(-V, N);
                float fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), 5.0);
                float3 street = _OLD_SkyBelowC.rgb * 0.5;
                float3 seen = lerp(street, lerp(_OLD_AmbientSky.rgb, OLD_SkyIn(R), 1.0 - mat.x), smoothstep(0.15, 0.6, R.y));
                col += seen * fresnel * hide;
                // The road under it is already fogged; the oil fogs only what it adds.
                float fog = i.uvFog.z;
                col = col * (1.0 - fog) + _OLD_FogColor.rgb * hide * fog;
                return float4(col, hide);
            }
            ENDCG
        }
    }
    FallBack Off
}
