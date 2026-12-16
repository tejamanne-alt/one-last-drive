// One Last Drive: the models' surface shader (Built-in Render Pipeline, forward).
//
// Colour = vertex colour (sRGB, linearised here) x shared atlas (UV0). UV2.x is the part index:
//   0 base, 1 paint (_PaintColor), 2 emissive (unlit glow), 3 glass, 4 skin (_SkinColor), 5 cloth (_ClothColor).
// UV2.y = 1 marks a textured face (the Meshy models): it reads the model's own colour map, _BaseMap, through UV0
// instead of the atlas. ComicMaterials binds _BaseMap per renderer from its ModelTexture. _TextureTint multiplies
// textured faces only (a wrecked Meshy car darkens, a boss's weak point reddens as it takes damage); paint, skin
// and cloth don't reach them, since their colour is already painted in. Textured faces also read the model's normal
// map (_NormalMap: rivets, seams, brick, tread) and its surface map (_SurfaceMap, glTF's packing: green roughness,
// blue metal; only where _SurfaceOn is 1), so rust, chrome, rubber and paint each shine as they should. A Meshy
// vehicle's surface map also marks its lamps' lenses in red (where _LensesOn is 1; meshy_import.lamp_mask): those
// texels glow with their own colour, texel by texel, as an emissive part does.
// Light falls as ComicLight.cginc says (realistic, as L1_key_art); the colour is HDR, tone-mapped and printed as a
// comic by ComicPostFX. A pass of the back faces draws a model's inside dark (Medium and High), so a gap into a shell
// (an arch over a wheel, a Meshy seam) shows a dark inside, not the sky through it. Emissive parts glow past 1 and the
// post pass blooms them. No ink outline: the owner wants no sketch markings (2 Dec 2026).
// Fog is computed here from _OLD_FogParams (no fog keywords, so build-time fog stripping can't break it).

Shader "OneLastDrive/ComicToon"
{
    Properties
    {
        _MainTex ("Atlas (greyscale detail)", 2D) = "white" {}
        _BaseMap ("Model texture (faces with UV2.y = 1)", 2D) = "white" {}
        _NormalMap ("Model normal map (tangent space, +Y up; linear)", 2D) = "bump" {}
        _SurfaceMap ("Model surface map (G roughness, B metal; linear)", 2D) = "white" {}
        _SurfaceOn ("Has a surface map", Float) = 0
        _LensesOn ("Surface map's red marks lamp lenses", Float) = 0
        _PaintColor ("Paint (part 1)", Color) = (1,1,1,1)
        _SkinColor ("Skin (part 4)", Color) = (1,1,1,1)
        _ClothColor ("Cloth (part 5)", Color) = (1,1,1,1)
        _EmissionBoost ("Emission boost (part 2)", Float) = 1
        _TextureTint ("Tint on textured faces", Color) = (1,1,1,1)
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "ComicLight.cginc"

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
    sampler2D _NormalMap;
    sampler2D _SurfaceMap;
    float _SurfaceOn;
    float _LensesOn;

    // The face's colour detail: the model's own texture where UV2.y = 1 (carried in colour alpha), else the atlas.
    float3 OLD_Detail(float2 uv, float textured)
    {
        return textured > 0.5 ? tex2D(_BaseMap, uv).rgb : tex2D(_MainTex, uv).rgb;
    }

    // A textured face's normal and material from the model's own maps; other faces keep the mesh's and their part's.
    // lens: how much of it is a lamp's lens (0 to 1). Sampled outside any branch: the normal's frame needs screen
    // derivatives, which a branch would break.
    void OLD_ModelSurface(float2 uv, float textured, float part, float3 worldPos, inout float3 N, out float4 mat,
                          out float lens)
    {
        float3 nts = tex2D(_NormalMap, uv).xyz * 2.0 - 1.0;
        float4 surface = tex2D(_SurfaceMap, uv);
        float3 bent = OLD_NormalFromMap(N, worldPos, uv, nts);
        float on = textured > 0.5 ? 1.0 : 0.0;
        N = on > 0.5 ? bent : N;
        mat = on * _SurfaceOn > 0.5 ? OLD_SurfaceMaterial(part, surface) : float4(OLD_Material(part), 0.0);
        // Above JPEG's and the texture compression's noise (a few hundredths), so nothing round a lens glows faintly.
        lens = on * _LensesOn > 0.5 ? saturate((surface.r - 0.1) * 1.25) : 0.0;
    }

    // A lamp with its own map (a Meshy vehicle's lens, red ribs and chrome bezel; a part-built bulb) glows at 1.6 times
    // its map: at 2.2 times, and 4.8 at night, the tail lights burned to flat salmon blocks (owner, 3 Dec 2026, of the
    // Kestrel: "Even the car look like having low quality texture").
    // Its colour is deepened away from grey: Meshy paints a lens as it looks by day, and the Kestrel's dull red lit as a
    // pale pink panel in the dusk storm (Unity check, 3 Dec 2026), where light through a red lens is red. About its
    // luminance, each point only as far as a saturation of 0.85, never more than twice and never past its weakest
    // channel; a point already as strong stays as painted. Pushed twice as far everywhere, the Thoroughbred's strong red
    // rose past what the glow can show, 94% of the lens over the top against 61% as painted, and its segments merged
    // into one flat bar. Taking all the grey out at the painted brightness turned the separators as red as the cells
    // (the Stallion's fine lines went) and left the Kestrel a dark red that no longer glowed (Unity checks, 3 Dec 2026).
    // A white headlamp's lens and the chrome bezel, near grey, stay as they are.
    float3 OLD_LensGlow(float3 albedo)
    {
        float l = dot(albedo, float3(0.299, 0.587, 0.114));
        float hi = max(albedo.r, max(albedo.g, albedo.b));
        float lo = min(albedo.r, min(albedo.g, albedo.b));
        float d = (hi - lo) - 0.85 * (hi - l);
        float f = d > 1e-4 ? 0.85 * l / d : 2.0;
        return (l + (albedo - l) * clamp(f, 1.0, min(2.0, l / max(l - lo, 1e-4)))) * 1.6;
    }

    UNITY_INSTANCING_BUFFER_START(OLDProps)
        UNITY_DEFINE_INSTANCED_PROP(float4, _PaintColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _ClothColor)
        UNITY_DEFINE_INSTANCED_PROP(float, _EmissionBoost)
        UNITY_DEFINE_INSTANCED_PROP(float4, _TextureTint)
    UNITY_INSTANCING_BUFFER_END(OLDProps)

    float _OLD_NeonBoost;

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
        SHADOW_COORDS(4)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float OLD_FogAmount(float3 worldPos) { return OLD_FogAmountAt(worldPos, _WorldSpaceCameraPos.xyz); }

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
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragBase(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float part = i.uvPart.z;
        float fog = i.uvPart.w;
        float3 albedo = i.color.rgb * OLD_Detail(i.uvPart.xy, i.color.a);
        // A bridge's weathering (part 7), its fineness by the pixel's size taken outside the branch.
        float foot = max(length(ddx(i.worldPos)), length(ddy(i.worldPos)));
        if (part > 6.5 && part < 7.5) albedo = OLD_Weathered(albedo, i.worldPos, normalize(i.worldNormal), foot);

        // Neon, lamps, tail lights: they shine past white, marked in alpha too; the post pass blooms them.
        if (part > 1.5 && part < 2.5)
        {
            float3 e = i.color.a > 0.5 ? OLD_LensGlow(albedo) : albedo * max(_OLD_NeonBoost, 1.0) * 2.2;
            e = lerp(e, _OLD_FogColor.rgb, fog * 0.5);
            return float4(e, 1.0);
        }

        float3 N = normalize(i.worldNormal);
        float4 mat;
        float lens;
        OLD_ModelSurface(i.uvPart.xy, i.color.a, part, i.worldPos, N, mat, lens);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_ShadeSurface(albedo, N, V, L, _LightColor0.rgb, atten, mat, part);
        col = lerp(col, _OLD_FogColor.rgb, fog);
        // A lamp's lens glows as an emissive part does, texel by texel (its outline is painted, not modelled).
        float3 e = lerp(OLD_LensGlow(albedo), _OLD_FogColor.rgb, fog * 0.5);
        return float4(lerp(col, e, lens), lens);
    }

    float4 fragAdd(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float part = i.uvPart.z;
        if (part > 1.5 && part < 2.5) return float4(0, 0, 0, 0);
        float3 albedo = i.color.rgb * OLD_Detail(i.uvPart.xy, i.color.a);
        float foot = max(length(ddx(i.worldPos)), length(ddy(i.worldPos)));
        if (part > 6.5 && part < 7.5) albedo = OLD_Weathered(albedo, i.worldPos, normalize(i.worldNormal), foot);
        float3 N = normalize(i.worldNormal);
        float4 mat;
        float lens;
        OLD_ModelSurface(i.uvPart.xy, i.color.a, part, i.worldPos, N, mat, lens);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_ShadeAdd(albedo, N, V, L, _LightColor0.rgb, atten, part);
        col *= (1.0 - i.uvPart.w) * (1.0 - lens);
        return float4(col, 0.0);
    }

    // ---- Inside: the back faces, dark, behind the front faces (Offset), as the inside of a body is in shade. With
    // only front faces drawn, a seam or an opening into a model's shell showed the sky through it (the Kestrel's front
    // arch, 2 Dec 2026). It used to be the ink outline's hull pass, pushed out round the silhouette; there is no ink.
    struct appdataInside
    {
        float4 vertex : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2fInside
    {
        float4 pos : SV_POSITION;
        float fog : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    v2fInside vertInside(appdataInside v)
    {
        v2fInside o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2fInside, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        o.fog = OLD_FogAmount(mul(unity_ObjectToWorld, v.vertex).xyz);
        return o;
    }

    float4 fragInside(v2fInside i) : SV_Target
    {
        return float4(lerp(float3(0.012, 0.011, 0.012), _OLD_FogColor.rgb, i.fog), 0.0);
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

    // Full look: lit passes, shadow caster and the inside (Medium and High tiers).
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
            Name "INSIDE"
            Cull Front
            ZWrite On
            Offset 1, 1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertInside
            #pragma fragment fragInside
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

    // Low tier (Shader.globalMaximumLOD = 200): same look without the inside pass.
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
