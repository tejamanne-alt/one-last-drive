// One Last Drive: the living-comic-book surface shader (Built-in Render Pipeline, forward).
//
// Colour = vertex colour (sRGB, linearised here) x shared atlas (UV0). UV2.x is the part index:
//   0 base, 1 paint (_PaintColor), 2 emissive (unlit glow), 3 glass, 4 skin (_SkinColor), 5 cloth (_ClothColor).
// UV2.y = 1 marks a textured face (the Meshy models): it reads the model's own colour map, _BaseMap, through UV0
// instead of the atlas. ComicMaterials binds _BaseMap per renderer from its ModelTexture. _TextureTint multiplies
// textured faces only (a wrecked Meshy car darkens, a boss's weak point reddens as it takes damage); paint, skin
// and cloth don't reach them, since their colour is already painted in.
// Lighting is cel-banded into three steps. The middle band is a 45-degree Ben-Day halftone dot screen,
// the darkest band gets hatching on the High tier, and an inverted-hull pass draws the ink outline.
// Emissive parts write 1 into alpha: ComicPostFX uses that as its glow mask.
//
// Globals (set by ComicMaterials.SetGlobalLook / GraphicsTier):
//   _OLD_InkColor _OLD_ShadowTint _OLD_AmbientSky _OLD_AmbientGround _OLD_FogColor _OLD_FogParams
//   _OLD_NeonBoost _OLD_RimStrength _OLD_OutlineScale _OLD_HalftoneDensity _OLD_Hatch
// Fog is computed here from _OLD_FogParams (no fog keywords, so build-time fog stripping can't break it).

Shader "OneLastDrive/ComicToon"
{
    Properties
    {
        _MainTex ("Atlas (greyscale detail)", 2D) = "white" {}
        _BaseMap ("Model texture (faces with UV2.y = 1)", 2D) = "white" {}
        _PaintColor ("Paint (part 1)", Color) = (1,1,1,1)
        _SkinColor ("Skin (part 4)", Color) = (1,1,1,1)
        _ClothColor ("Cloth (part 5)", Color) = (1,1,1,1)
        _EmissionBoost ("Emission boost (part 2)", Float) = 1
        _OutlineWidth ("Outline width", Float) = 1
        _TextureTint ("Tint on textured faces", Color) = (1,1,1,1)
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"

    // CGINCLUDE is compiled into every pass, but AutoLight only defines the legacy shadow macros and
    // UNITY_LIGHT_ATTENUATION in the lit passes' variants. The shadow caster (SHADOWS_DEPTH without
    // SPOT) and the outline pass get neutral versions so the shared lit code still compiles there;
    // the ForwardBase/ForwardAdd variants keep Unity's real definitions.
    #ifndef SHADOW_COORDS
        #define SHADOW_COORDS(idx1)
    #endif
    #ifndef TRANSFER_SHADOW
        #define TRANSFER_SHADOW(a)
    #endif
    #ifndef UNITY_LIGHT_ATTENUATION
        #define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) float destName = 1.0;
    #endif

    sampler2D _MainTex;
    float4 _MainTex_ST;
    sampler2D _BaseMap;

    // The face's colour detail: the model's own texture where UV2.y = 1 (carried in colour alpha), else the atlas.
    float3 OLD_Detail(float2 uv, float textured)
    {
        return textured > 0.5 ? tex2D(_BaseMap, uv).rgb : tex2D(_MainTex, uv).rgb;
    }

    UNITY_INSTANCING_BUFFER_START(OLDProps)
        UNITY_DEFINE_INSTANCED_PROP(float4, _PaintColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _ClothColor)
        UNITY_DEFINE_INSTANCED_PROP(float, _EmissionBoost)
        UNITY_DEFINE_INSTANCED_PROP(float, _OutlineWidth)
        UNITY_DEFINE_INSTANCED_PROP(float4, _TextureTint)
    UNITY_INSTANCING_BUFFER_END(OLDProps)

    float4 _OLD_InkColor;
    float4 _OLD_ShadowTint;
    float4 _OLD_AmbientSky;
    float4 _OLD_AmbientGround;
    float4 _OLD_FogColor;
    float4 _OLD_FogParams;      // x start, y end, z max amount (0 = no fog)
    float _OLD_NeonBoost;
    float _OLD_RimStrength;
    float _OLD_OutlineScale;
    float _OLD_HalftoneDensity; // dot cell size as a fraction of screen height
    float _OLD_Hatch;           // 1 on the High tier

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 color : COLOR;
        float2 uv0 : TEXCOORD0;
        float2 uv1 : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 uvPart : TEXCOORD0;      // xy atlas uv, z part index, w fog amount
        float4 color : TEXCOORD1;       // linear vertex colour with the part tint applied
        float3 worldNormal : TEXCOORD2;
        float3 worldPos : TEXCOORD3;
        float4 screenPos : TEXCOORD4;
        SHADOW_COORDS(5)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float OLD_FogAmount(float3 worldPos)
    {
        float dist = distance(worldPos, _WorldSpaceCameraPos.xyz);
        float range = max(_OLD_FogParams.y - _OLD_FogParams.x, 0.001);
        float f = saturate((dist - _OLD_FogParams.x) / range);
        // Aerial perspective: rises quickly past the start, then eases toward the haze; never
        // quite total, so far silhouettes stay faintly there.
        return (1.0 - (1.0 - f) * (1.0 - f)) * 0.92 * _OLD_FogParams.z;
    }

    // 45-degree Ben-Day dot screen in screen pixels. coverage 0..1 -> fraction of the cell inked.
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

    // Single-direction hatching (the other diagonal to the dots), ~1.2 px lines.
    float OLD_Hatch(float2 pixel, float amount)
    {
        float spacing = max(4.0, _ScreenParams.y * _OLD_HalftoneDensity * 1.25);
        float v = frac((pixel.x - pixel.y) / spacing);
        float dd = abs(v - 0.5) * spacing;
        return (1.0 - smoothstep(0.6, 1.4, dd)) * saturate(amount);
    }

    float3 OLD_PartTint(float part)
    {
        float4 paint = UNITY_ACCESS_INSTANCED_PROP(OLDProps, _PaintColor);
        float4 skin = UNITY_ACCESS_INSTANCED_PROP(OLDProps, _SkinColor);
        float4 cloth = UNITY_ACCESS_INSTANCED_PROP(OLDProps, _ClothColor);
        float emission = UNITY_ACCESS_INSTANCED_PROP(OLDProps, _EmissionBoost);
        float3 tint = float3(1.0, 1.0, 1.0);
        if (part > 0.5 && part < 1.5) tint = paint.rgb;
        else if (part > 1.5 && part < 2.5) tint = float3(emission, emission, emission);
        else if (part > 3.5 && part < 4.5) tint = skin.rgb;
        else if (part > 4.5 && part < 5.5) tint = cloth.rgb;
        return tint;
    }

    v2f vertLit(appdata v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = UnityObjectToWorldNormal(v.normal);
        float part = floor(v.uv1.x + 0.5);
        float4 vc = v.color;
        #ifndef UNITY_COLORSPACE_GAMMA
            vc.rgb = GammaToLinearSpace(vc.rgb);
        #endif
        vc.rgb *= OLD_PartTint(part);
        if (v.uv1.y > 0.5) vc.rgb *= UNITY_ACCESS_INSTANCED_PROP(OLDProps, _TextureTint).rgb;
        vc.a = v.uv1.y;   // 1 on textured faces
        o.color = vc;
        o.uvPart = float4(TRANSFORM_TEX(v.uv0, _MainTex), part, OLD_FogAmount(wp));
        o.screenPos = ComputeScreenPos(o.pos);
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragBase(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float part = i.uvPart.z;
        float fog = i.uvPart.w;
        float3 albedo = i.color.rgb * OLD_Detail(i.uvPart.xy, i.color.a);

        // Neon, lamps, tail lights: unlit glow, marked in alpha for the post glow.
        if (part > 1.5 && part < 2.5)
        {
            float3 e = albedo * max(_OLD_NeonBoost, 1.0);
            e = lerp(e, _OLD_FogColor.rgb, fog * 0.5);
            return float4(e, 1.0);
        }

        float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;
        float3 N = normalize(i.worldNormal);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float ndl = dot(N, L);
        float lightAmt = saturate(ndl) * atten;

        float3 ambient = lerp(_OLD_AmbientGround.rgb, _OLD_AmbientSky.rgb, N.y * 0.5 + 0.5);
        float3 lightCol = _LightColor0.rgb;
        float3 litCol = albedo * (lightCol + ambient);
        float3 shadowCol = albedo * (ambient + _OLD_ShadowTint.rgb * 0.25);
        float3 midCol = lerp(shadowCol, litCol, 0.5);

        // Three cel bands; the middle one is a halftone fading into shadow.
        const float t1 = 0.14;
        const float t2 = 0.5;
        float aa = fwidth(lightAmt) + 0.002;
        float lower = smoothstep(t1 - aa, t1 + aa, lightAmt);
        float upper = smoothstep(t2 - aa, t2 + aa, lightAmt);
        float cover = 1.0 - saturate((lightAmt - t1) / (t2 - t1));
        float dots = OLD_Halftone(pixel, cover * 0.85);
        float3 col = lerp(shadowCol, lerp(midCol, shadowCol * 0.85, dots), lower);
        col = lerp(col, litCol, upper);

        // Hatching on surfaces turned well away from the light (High tier only).
        float hatch = OLD_Hatch(pixel, _OLD_Hatch * smoothstep(-0.15, -0.45, ndl) * (1.0 - fog));
        col = lerp(col, col * 0.72, hatch);

        // Glossy paint and glass: a hard comic highlight.
        float3 H = normalize(L + V);
        float ndh = saturate(dot(N, H));
        float ndv = saturate(dot(N, V));
        float glossy = (part > 0.5 && part < 1.5) ? 1.0 : ((part > 2.5 && part < 3.5) ? 1.5 : 0.0);
        float spec = smoothstep(0.955, 0.965, ndh) * atten * glossy;

        if (part > 2.5 && part < 3.5)
        {
            // Glass: dark and tinted, reflecting the sky when it faces up, with a bright rim.
            float3 R = reflect(-V, N);
            col = albedo * 0.3 * (ambient + lightCol * 0.4);
            col += _OLD_AmbientSky.rgb * smoothstep(0.15, 0.45, R.y) * 0.35;
            col += _OLD_AmbientSky.rgb * pow(1.0 - ndv, 3.0) * 0.4;
        }
        col += lightCol * spec * 0.55;

        // A thin rim so silhouettes separate from dark backgrounds at night.
        float rim = smoothstep(0.62, 0.74, 1.0 - ndv) * _OLD_RimStrength;
        col += _OLD_AmbientSky.rgb * rim;

        col = lerp(col, _OLD_FogColor.rgb, fog);
        return float4(col, 0.0);
    }

    float4 fragAdd(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float part = i.uvPart.z;
        if (part > 1.5 && part < 2.5) return float4(0, 0, 0, 0);
        float3 albedo = i.color.rgb * OLD_Detail(i.uvPart.xy, i.color.a);
        float2 pixel = (i.screenPos.xy / max(i.screenPos.w, 0.00001)) * _ScreenParams.xy;
        float3 N = normalize(i.worldNormal);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float amt = saturate(dot(N, L)) * atten;

        // Headlight pools and neon spill: two hard steps with a halftone fringe.
        float aa = fwidth(amt) + 0.002;
        float b1 = smoothstep(0.05 - aa, 0.05 + aa, amt);
        float b2 = smoothstep(0.32 - aa, 0.32 + aa, amt);
        float fringe = OLD_Halftone(pixel, saturate(amt / 0.05)) * (1.0 - b1);
        float level = fringe * 0.35 + b1 * 0.55 + b2 * 0.45;
        if (part > 2.5 && part < 3.5) level *= 0.5;
        float3 col = albedo * _LightColor0.rgb * level;
        col *= 1.0 - i.uvPart.w;
        return float4(col, 0.0);
    }

    // ---- Ink outline: inverted hull pushed out in screen space so it stays bold at distance.
    struct appdataOutline
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2fOutline
    {
        float4 pos : SV_POSITION;
        float fog : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    v2fOutline vertOutline(appdataOutline v)
    {
        v2fOutline o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2fOutline, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        float width = UNITY_ACCESS_INSTANCED_PROP(OLDProps, _OutlineWidth) * _OLD_OutlineScale;
        float4 clip = UnityObjectToClipPos(v.vertex);
        float3 worldN = UnityObjectToWorldNormal(v.normal);
        float3 viewN = mul((float3x3)UNITY_MATRIX_V, worldN);
        float2 dir = mul((float2x2)UNITY_MATRIX_P, viewN.xy);
        float len = length(dir);
        dir = len > 0.00001 ? dir / len : float2(0.0, 0.0);
        float px = width * 2.2 * (_ScreenParams.y / 1080.0);
        float farK = lerp(1.0, 0.3, saturate(clip.w / 120.0));
        clip.xy += dir * (px * farK * 2.0 / _ScreenParams.xy) * clip.w;
        o.pos = clip;
        o.fog = OLD_FogAmount(mul(unity_ObjectToWorld, v.vertex).xyz);
        return o;
    }

    float4 fragOutline(v2fOutline i) : SV_Target
    {
        return float4(lerp(_OLD_InkColor.rgb, _OLD_FogColor.rgb, i.fog), 0.0);
    }

    // ---- Shadow caster
    struct appdataShadow
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2fShadow
    {
        V2F_SHADOW_CASTER;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    v2fShadow vertShadow(appdataShadow v)
    {
        v2fShadow o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        return o;
    }

    float4 fragShadow(v2fShadow i) : SV_Target
    {
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG

    // Full look: lit passes, shadow caster and the ink hull (Medium and High tiers).
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertLit
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertLit
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #pragma multi_compile_instancing
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On
            Offset 1, 1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_instancing
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            ENDCG
        }
    }

    // Low tier (Shader.globalMaximumLOD = 200): same look without the ink hull pass.
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertLit
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertLit
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #pragma multi_compile_instancing
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            ENDCG
        }
    }

    FallBack Off
}
