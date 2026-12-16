// One Last Drive: leaves and twigs (Built-in Render Pipeline, forward). The "Leaves" part of the trees and shrubs
// (tools/blender/r66_trees.py): clusters of leaves rendered from 3D onto cards, cut out by their alpha, both faces
// drawn. Lit as everything else is (ComicLight.cginc) through normals bent out from the crown's middle, so a crown
// lights as one soft mass; with light coming through the leaves when the sun is behind them. No ink hull: the comic
// print inks their edges from the picture. Their shadows are cut out too, so they fall dappled.
// Colour = the model's colour map (_BaseMap, through UV0) times the vertex colour (the crown's own shade, sRGB).

Shader "OneLastDrive/ComicFoliage"
{
    Properties
    {
        _BaseMap ("Leaves (alpha cut)", 2D) = "white" {}
        _Cutoff ("Alpha cut", Float) = 0.5
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "ComicLight.cginc"
    #include "ComicLeaf.cginc"

    #ifndef SHADOW_COORDS
        #define SHADOW_COORDS(idx1)
    #endif
    #ifndef TRANSFER_SHADOW
        #define TRANSFER_SHADOW(a)
    #endif
    #ifndef UNITY_LIGHT_ATTENUATION
        #define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) float destName = 1.0;
    #endif

    sampler2D _BaseMap;
    float4 _BaseMap_TexelSize;
    float _Cutoff;

    float4 _OLD_LodFade;       // this version's range of distances (SceneryView): lo, its band, hi, its band (metres);
                               // the last band negative where it thins out at the kind's reach, no version after it
    float4 _OLD_ViewPos;       // the camera, for the range; w: one over how many times narrower its lens is
                               // (ShotCamera.SceneryLens), so a range goes by how big a plant stands on the screen

    // How far this version is in (x) and not yet out (y) at the plant's distance, from its foot, so a whole plant
    // dissolves together: across a band where one version hands over to the next, both drawn (owner, 30 Nov 2026:
    // "the assets are glitching and re-rendering... I meant the trees, bushes etc"). No band: no fade.
    float2 OLD_LodFadeAt(float3 origin)
    {
        float d = distance(origin, _OLD_ViewPos.xyz) * _OLD_ViewPos.w;
        float vin = _OLD_LodFade.y > 0.0 ? saturate((d - _OLD_LodFade.x) / _OLD_LodFade.y + 0.5) : 1.0;
        float w = abs(_OLD_LodFade.w);
        float vout = w > 0.0 ? saturate((_OLD_LodFade.z - d) / w + 0.5) : 1.0;
        return float2(vin, vout);
    }

    // Smooth noise in 3D, from 0 to 1 (the clumps a plant thins by at its reach, OLD_LodThin).
    float OLD_LeafHash(float3 p)
    {
        p = frac(p * 0.1031);
        p += dot(p, p.zyx + 31.32);
        return frac((p.x + p.y) * p.z);
    }
    float OLD_LeafNoise(float3 p)
    {
        float3 i = floor(p), f = p - i, u = f * f * (3.0 - 2.0 * f);
        float a = lerp(OLD_LeafHash(i), OLD_LeafHash(i + float3(1.0, 0.0, 0.0)), u.x);
        float b = lerp(OLD_LeafHash(i + float3(0.0, 1.0, 0.0)), OLD_LeafHash(i + float3(1.0, 1.0, 0.0)), u.x);
        float c = lerp(OLD_LeafHash(i + float3(0.0, 0.0, 1.0)), OLD_LeafHash(i + float3(1.0, 0.0, 1.0)), u.x);
        float e = lerp(OLD_LeafHash(i + float3(0.0, 1.0, 1.0)), OLD_LeafHash(i + float3(1.0, 1.0, 1.0)), u.x);
        return lerp(lerp(a, b, u.y), lerp(c, e, u.y), u.z);
    }

    // At its reach, with no version after it, a plant thins by clumps of leaves about six pixels across, going into
    // the haze as it does (returned: how far toward the fog's colour), and the pixel dissolve is left out. Half
    // dissolved by pixels, a plant stood as a lattice of single pixels: page 2's side-on camera passed the
    // cottonwoods behind the corn so slowly that two stood in the band as checkered ghosts (Unity check, 15 Dec 2026;
    // owner: "No single-pixel specks"). Thinned by clumps, one lingering there is a sparser, paler tree. The clumps'
    // size is set at the reach, so they hold still as the plant comes and goes. Hand-overs between versions keep the
    // pixel dissolve: there the next version fills exactly the pixels this one leaves.
    float OLD_LodThin(inout float2 fade, float3 worldPos)
    {
        if (_OLD_LodFade.w >= 0.0) return 0.0;
        float left = fade.y;
        fade.y = 1.0;
        float cell = 12.0 * _OLD_LodFade.z / (_OLD_ViewPos.w * abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
        clip(left - saturate((OLD_LeafNoise(worldPos / cell) - 0.2) / 0.6));
        return 1.0 - left;
    }

    // A screen-door dissolve: a pixel shows while its noise is under how far out the version is not, and over how far
    // in it is not, so at a hand-over the version coming in fills exactly the pixels the one going out leaves.
    void OLD_LodDither(float2 fade, float2 pixel)
    {
        float n = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
        clip(min(fade.x - (1.0 - n), fade.y - n));
    }

    sampler2D _OLD_TrampleMap;
    float4 _OLD_TrampleArea;   // the map's corner (world x, z), one over its size, and 1 while there is one (Trample)

    // Where the car has driven over them (Trample's map), the plants lie down: a card's every point drops to a fifth
    // of its height above the plant's foot and falls over its own length, each plant its own way, its face turned to
    // the sky (owner, 30 Nov 2026: "Upon driving into corn field or grass, they should get crushed and stamped down").
    // (At a seventh and half its length, the lane read from above as a clearing with litter, not stalks laid flat.)
    // A card falls across its face (its normal, a little of the plant's own way mixed in), so it lies face up: falling
    // one way for the whole plant, a corn row's long cards mostly slid along their own plane and lay edge-on, thin
    // strips from any angle. Returns how flat, for the normal.
    float OLD_Trample(inout float4 vertex, float3 normal)
    {
        if (_OLD_TrampleArea.w < 0.5) return 0.0;
        float3 wp = mul(unity_ObjectToWorld, vertex).xyz;
        float2 uv = (wp.xz - _OLD_TrampleArea.xy) * _OLD_TrampleArea.z;
        if (uv.x <= 0.0 || uv.y <= 0.0 || uv.x >= 1.0 || uv.y >= 1.0) return 0.0;
        float flat = tex2Dlod(_OLD_TrampleMap, float4(uv, 0.0, 0.0)).r;
        if (flat < 0.004) return 0.0;
        float3 root = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w);
        float h = max(wp.y - root.y, 0.0);
        float a = frac(sin(dot(root.xz, float2(12.9898, 78.233))) * 43758.5453) * 6.2831853;
        float2 across = UnityObjectToWorldNormal(normal).xz;
        float2 fall = (length(across) > 0.05 ? normalize(across) : 0.0) + float2(cos(a), sin(a)) * 0.4;
        fall = length(fall) > 0.01 ? normalize(fall) : float2(cos(a), sin(a));
        wp.y -= h * 0.8 * flat;
        wp.xz += fall * h * 0.9 * flat;
        vertex = mul(unity_WorldToObject, float4(wp, 1.0));
        return flat;
    }

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 color : COLOR;
        float2 uv0 : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 uvFog : TEXCOORD0;       // xy uv, z fog
        float3 color : TEXCOORD1;       // linear vertex colour
        float3 worldNormal : TEXCOORD2;
        float3 worldPos : TEXCOORD3;
        SHADOW_COORDS(4)
        float3 lodFade : TEXCOORD5;     // xy how far this version is in and not yet out, z how flat (Trample)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    v2f vertLeaf(appdata v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.lodFade.xy = OLD_LodFadeAt(float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w));
        float flat = OLD_Trample(v.vertex, v.normal);
        o.lodFade.z = flat;
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = normalize(lerp(UnityObjectToWorldNormal(v.normal), float3(0.0, 1.0, 0.0), 0.7 * flat));
        float3 c = v.color.rgb;
        #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
        #endif
        o.color = c;
        o.uvFog = float3(v.uv0, OLD_FogAmountAt(wp, _WorldSpaceCameraPos.xyz));
        TRANSFER_SHADOW(o);
        return o;
    }

    float4 fragLeaf(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float4 tex = tex2D(_BaseMap, i.uvFog.xy);
        float2 fade = i.lodFade.xy;
        float fog = 1.0 - (1.0 - i.uvFog.z) * (1.0 - OLD_LodThin(fade, i.worldPos));
        OLD_LodDither(fade, i.pos.xy);
        OLD_CutLeaf(tex.a, _Cutoff, i.worldPos, _WorldSpaceCameraPos.xyz, 1.0, i.lodFade.z);
        OLD_CutAlone(_BaseMap, _BaseMap_TexelSize, i.uvFog.xy);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 albedo = OLD_LeafAlbedo(tex.rgb * OLD_LeafShadeFromAbove(i.color, V));
        float3 N = normalize(i.worldNormal);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_Shade(albedo, N, V, L, _LightColor0.rgb, atten, 5.0);
        // Light through the leaves, looking toward the sun.
        col += albedo * _LightColor0.rgb * atten * pow(saturate(dot(V, -L)), 3.0) * 0.45;
        col = lerp(col, _OLD_FogColor.rgb, fog);
        return float4(col, 0.0);
    }

    float4 fragLeafAdd(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float4 tex = tex2D(_BaseMap, i.uvFog.xy);
        float2 fade = i.lodFade.xy;
        float fog = 1.0 - (1.0 - i.uvFog.z) * (1.0 - OLD_LodThin(fade, i.worldPos));
        OLD_LodDither(fade, i.pos.xy);
        OLD_CutLeaf(tex.a, _Cutoff, i.worldPos, _WorldSpaceCameraPos.xyz, 1.0, i.lodFade.z);
        OLD_CutAlone(_BaseMap, _BaseMap_TexelSize, i.uvFog.xy);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 albedo = tex.rgb * OLD_LeafShadeFromAbove(i.color, V);
        float3 N = normalize(i.worldNormal);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        return float4(OLD_ShadeAdd(albedo, N, V, L, _LightColor0.rgb, atten, 5.0) * (1.0 - fog), 0.0);
    }

    struct appdataShadow
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float2 uv0 : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2fShadow
    {
        V2F_SHADOW_CASTER;
        float2 uv : TEXCOORD1;
        float3 worldPos : TEXCOORD2;
        float2 lodFade : TEXCOORD3;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    v2fShadow vertShadow(appdataShadow v)
    {
        v2fShadow o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2fShadow, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.lodFade = OLD_LodFadeAt(float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w));
        OLD_Trample(v.vertex, v.normal);
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        o.uv = v.uv0;
        o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
        return o;
    }

    float4 fragShadow(v2fShadow i) : SV_Target
    {
        float2 fade = i.lodFade;
        OLD_LodThin(fade, i.worldPos);
        OLD_LodDither(fade, i.pos.xy);
        OLD_CutLeaf(tex2D(_BaseMap, i.uv).a, _Cutoff, i.worldPos, _WorldSpaceCameraPos.xyz, 0.0, 0.0);
        SHADOW_CASTER_FRAGMENT(i)
    }
    ENDCG

    SubShader
    {
        // A RenderType of its own keeps leaves out of the camera's depth-normals pass: Unity's replacement shader there
        // would cut "TransparentCutout" by _MainTex (white here), so every card would be a solid square, and the post
        // pass's ink would outline each one; and even cut by its own map, every leaf's edge would ink, and a crown or a
        // cornfield would turn to black scribble. Foliage has no ink hull either: it reads soft, as in L1.
        Tags { "RenderType"="OLD_Foliage" "Queue"="AlphaTest" }
        LOD 100
        Cull Off

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertLeaf
            #pragma fragment fragLeaf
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
            #pragma vertex vertLeaf
            #pragma fragment fragLeafAdd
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
