// One Last Drive: the road (Built-in Render Pipeline, forward). Blacktop, shoulders and their lines painted per pixel
// in the road's own metres (ComicRoadPaint.cginc), lit as everything else is (ComicLight.cginc), HDR.
// Mesh: vertex colour the surface's base (sRGB); UV0 x metres across from the centre line, y metres along; UV1 x the
// kind (0 asphalt, 1 a gravel shoulder, 2 plus its width a town's shoulder, -1 a channel's concrete bed), y the
// asphalt's half width (negative: no centre line).

Shader "OneLastDrive/ComicRoad"
{
    Properties
    {
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "ComicLight.cginc"
    #include "ComicRoadPaint.cginc"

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
        float4 color : COLOR;
        float2 uv0 : TEXCOORD0;
        float2 uv1 : TEXCOORD1;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 road : TEXCOORD0;        // across, along, kind, half width
        float3 color : TEXCOORD1;
        float3 worldNormal : TEXCOORD2;
        float3 worldPos : TEXCOORD3;
        float fog : TEXCOORD4;
        SHADOW_COORDS(5)
    };

    v2f vertRoad(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = UnityObjectToWorldNormal(v.normal);
        float3 c = v.color.rgb;
        #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
        #endif
        o.color = c;
        o.road = float4(v.uv0, v.uv1);
        o.fog = OLD_FogAmountAt(wp, _WorldSpaceCameraPos.xyz);
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragRoad(v2f i) : SV_Target
    {
        float2 slope = float2(0.0, 0.0);
        float3 albedo = OLD_PaintRoad(i.color, i.road.xy, i.road.z, i.road.w, slope);
        float4 mat = OLD_RoadWet(i.road.xy, i.road.z, i.road.w, float4(OLD_Material(6.0), 0.0), albedo, slope);
        float3 N = OLD_RoadBend(normalize(i.worldNormal), i.worldPos, i.road.xy, slope);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_ShadeSurface(albedo, N, V, L, _LightColor0.rgb, atten, mat, 6.0);
        col = lerp(col, _OLD_FogColor.rgb, i.fog);
        return float4(col, 0.0);
    }

    float4 fragRoadAdd(v2f i) : SV_Target
    {
        float2 slope = float2(0.0, 0.0);
        float3 albedo = OLD_PaintRoad(i.color, i.road.xy, i.road.z, i.road.w, slope);
        float4 mat = OLD_RoadWet(i.road.xy, i.road.z, i.road.w, float4(OLD_Material(6.0), 0.0), albedo, slope);
        float3 N = OLD_RoadBend(normalize(i.worldNormal), i.worldPos, i.road.xy, slope);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        return float4(OLD_ShadeAddSurface(albedo, N, V, L, _LightColor0.rgb, atten, mat) * (1.0 - i.fog), 0.0);
    }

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
            CGPROGRAM
            #pragma target 3.5     // texture arrays: the ground photos
            #pragma vertex vertRoad
            #pragma fragment fragRoad
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.5     // texture arrays: the ground photos
            #pragma vertex vertRoad
            #pragma fragment fragRoadAdd
            #pragma multi_compile_fwdadd
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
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
