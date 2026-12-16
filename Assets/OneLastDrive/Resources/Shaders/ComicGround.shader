// One Last Drive: the land (Built-in Render Pipeline, forward). Lit as the models are (ComicLight.cginc), on ground
// painted per pixel from world position (ComicGroundPaint.cginc): fields on the survey grid
// with their rows, farm roads, margins, verges, lawns, town ground and rough country. No ink hull: the field edges
// carry their own ink. UV2 (TEXCOORD2) is the ground's mask: x highway verge, y lawn, z town, w rough country; UV3
// (TEXCOORD3) its place beside the main road, metres across and along (GroundData.Road), for a town's frontage.
// _ZOffset pulls the road-side strip in front of the world terrain where the two overlap.

Shader "OneLastDrive/ComicGround"
{
    Properties
    {
        _ZOffset ("Depth offset (the strip beside the road: -1)", Float) = 0
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "ComicLight.cginc"
    #include "ComicGroundPaint.cginc"

    #ifndef SHADOW_COORDS
        #define SHADOW_COORDS(idx1)
    #endif
    #ifndef TRANSFER_SHADOW
        #define TRANSFER_SHADOW(a)
    #endif
    #ifndef UNITY_LIGHT_ATTENUATION
        #define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) float destName = 1.0;
    #endif

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 mask : TEXCOORD2;
        float2 road : TEXCOORD3;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 mask : TEXCOORD0;
        float3 worldNormal : TEXCOORD1;
        float3 worldPos : TEXCOORD2;
        float fog : TEXCOORD3;
        SHADOW_COORDS(4)
        float2 road : TEXCOORD5;
    };

    v2f vertGround(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = UnityObjectToWorldNormal(v.normal);
        o.mask = v.mask;
        o.road = v.road;
        o.fog = OLD_FogAmountAt(wp, _WorldSpaceCameraPos.xyz);
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragGround(v2f i) : SV_Target
    {
        float3 N = normalize(i.worldNormal);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float ink, water, blades;
        float3 albedo = OLD_PaintGround(i.worldPos, i.mask, i.road, L, V, N, ink, water, blades);
        float fog = i.fog;
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_ShadeSurface(albedo, N, V, L, _LightColor0.rgb, atten, OLD_GroundWater(OLD_Material(6.0), water), 6.0);
        col += albedo * _LightColor0.rgb * atten * OLD_GrassThrough(V, L, blades);
        // The fields' edges in ink, thinning into the haze.
        col = lerp(col, _OLD_InkColor.rgb, ink * 0.5 * (1.0 - fog));
        col = lerp(col, _OLD_FogColor.rgb, fog);
        return float4(col, 0.0);
    }

    float4 fragGroundAdd(v2f i) : SV_Target
    {
        float3 N = normalize(i.worldNormal);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float ink, water, blades;
        float3 albedo = OLD_PaintGround(i.worldPos, i.mask, i.road, L, V, N, ink, water, blades);
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_ShadeAddSurface(albedo, N, V, L, _LightColor0.rgb, atten, OLD_GroundWater(OLD_Material(6.0), water));
        col *= 1.0 - i.fog;
        return float4(col, 0.0);
    }

    // Shadow caster: the camera's depth for screen-space shadows needs the ground in it, so the ground receives
    // the sun's shadows properly (the renderers themselves cast none).
    struct appdataShadow
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
    };

    struct v2fShadow
    {
        V2F_SHADOW_CASTER;
    };

    v2fShadow vertShadow(appdataShadow v)
    {
        v2fShadow o;
        UNITY_INITIALIZE_OUTPUT(v2fShadow, o);
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        return o;
    }

    float4 fragShadow(v2fShadow i) : SV_Target
    {
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            Offset [_ZOffset], [_ZOffset]
            CGPROGRAM
            #pragma target 3.5     // texture arrays: the ground photos
            #pragma vertex vertGround
            #pragma fragment fragGround
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            Offset [_ZOffset], [_ZOffset]
            CGPROGRAM
            #pragma target 3.5     // texture arrays: the ground photos
            #pragma vertex vertGround
            #pragma fragment fragGroundAdd
            #pragma multi_compile_fwdadd
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            Offset [_ZOffset], [_ZOffset]
            CGPROGRAM
            #pragma target 3.5     // texture arrays: the ground photos
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            ENDCG
        }
    }

    FallBack Off
}
