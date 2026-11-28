// One Last Drive: the land (Built-in Render Pipeline, forward). The same cel bands, halftone, hatching and fog as
// ComicToon, on ground painted per pixel from world position (ComicGroundPaint.cginc): fields on the survey grid
// with their rows, farm roads, margins, verges, lawns, town ground and rough country. No ink hull: the field edges
// carry their own ink. UV2 (TEXCOORD2) is the ground's mask: x highway verge, y lawn, z town, w rough country.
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

    float4 _OLD_InkColor;
    float4 _OLD_ShadowTint;
    float4 _OLD_AmbientSky;
    float4 _OLD_AmbientGround;
    float4 _OLD_FogColor;
    float4 _OLD_FogParams;
    float _OLD_HalftoneDensity;
    float _OLD_Hatch;

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 mask : TEXCOORD2;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 mask : TEXCOORD0;
        float3 worldNormal : TEXCOORD1;
        float3 worldPos : TEXCOORD2;
        float4 screenPos : TEXCOORD3;
        float fog : TEXCOORD4;
        SHADOW_COORDS(5)
    };

    float OLD_FogAmount(float3 worldPos)
    {
        float dist = distance(worldPos, _WorldSpaceCameraPos.xyz);
        float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
        float f = saturate((dist - _OLD_FogParams.x) / range);
        return (1.0 - (1.0 - f) * (1.0 - f)) * 0.92 * _OLD_FogParams.z;
    }

    float OLD_Halftone(float2 pixel, float coverage)
    {
        float cell = max(3.0, _ScreenParams.y * _OLD_HalftoneDensity);
        float2 p = float2(pixel.x + pixel.y, pixel.y - pixel.x) * (0.70710678 / cell);
        float2 f = frac(p) - 0.5;
        float d = length(f);
        float r = sqrt(saturate(coverage)) * 0.6;
        float aa = 0.75 / cell;
        return (1.0 - smoothstep(r - aa, r + aa, d)) * saturate(coverage * 24.0);
    }

    float OLD_Hatch(float2 pixel, float amount)
    {
        float spacing = max(4.0, _ScreenParams.y * _OLD_HalftoneDensity * 1.25);
        float v = frac((pixel.x - pixel.y) / spacing);
        float dd = abs(v - 0.5) * spacing;
        return (1.0 - smoothstep(0.6, 1.4, dd)) * saturate(amount);
    }

    v2f vertGround(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = UnityObjectToWorldNormal(v.normal);
        o.mask = v.mask;
        o.fog = OLD_FogAmount(wp);
        o.screenPos = ComputeScreenPos(o.pos);
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragGround(v2f i) : SV_Target
    {
        float3 N = normalize(i.worldNormal);
        float ink;
        float3 albedo = OLD_PaintGround(i.worldPos, i.mask, N.y, ink);
        float fog = i.fog;

        float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float ndl = dot(N, L);
        float lightAmt = saturate(ndl) * atten;

        float3 ambient = lerp(_OLD_AmbientGround.rgb, _OLD_AmbientSky.rgb, N.y * 0.5 + 0.5);
        float3 lightCol = _LightColor0.rgb;
        float3 litCol = albedo * (lightCol + ambient);
        float3 shadowCol = albedo * (ambient + _OLD_ShadowTint.rgb * 0.25);
        float3 midCol = lerp(shadowCol, litCol, 0.5);

        const float t1 = 0.14;
        const float t2 = 0.5;
        float aa = fwidth(lightAmt) + 0.002;
        float lower = smoothstep(t1 - aa, t1 + aa, lightAmt);
        float upper = smoothstep(t2 - aa, t2 + aa, lightAmt);
        float cover = 1.0 - saturate((lightAmt - t1) / (t2 - t1));
        float dots = OLD_Halftone(pixel, cover * 0.85);
        float3 col = lerp(shadowCol, lerp(midCol, shadowCol * 0.85, dots), lower);
        col = lerp(col, litCol, upper);

        float hatch = OLD_Hatch(pixel, _OLD_Hatch * smoothstep(-0.15, -0.45, ndl) * (1.0 - fog));
        col = lerp(col, col * 0.72, hatch);

        // The fields' edges in ink, thinning into the haze.
        col = lerp(col, _OLD_InkColor.rgb, ink * 0.55 * (1.0 - fog));

        col = lerp(col, _OLD_FogColor.rgb, fog);
        return float4(col, 0.0);
    }

    float4 fragGroundAdd(v2f i) : SV_Target
    {
        float3 N = normalize(i.worldNormal);
        float ink;
        float3 albedo = OLD_PaintGround(i.worldPos, i.mask, N.y, ink);
        float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float amt = saturate(dot(N, L)) * atten;

        // Headlight pools: two hard steps with a halftone fringe.
        float aa = fwidth(amt) + 0.002;
        float b1 = smoothstep(0.05 - aa, 0.05 + aa, amt);
        float b2 = smoothstep(0.32 - aa, 0.32 + aa, amt);
        float fringe = OLD_Halftone(pixel, saturate(amt / 0.05)) * (1.0 - b1);
        float level = fringe * 0.35 + b1 * 0.55 + b2 * 0.45;
        float3 col = albedo * _LightColor0.rgb * level;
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
            #pragma target 3.0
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
            #pragma target 3.0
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
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            ENDCG
        }
    }

    FallBack Off
}
