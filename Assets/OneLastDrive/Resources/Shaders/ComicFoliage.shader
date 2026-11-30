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
    float _Cutoff;

    // Far off, mipmapping averages a card's leaves into its gaps and the alpha thins: the cut eases so a distant
    // crown stays as full as a near one. Close to the camera the cut rises, so leaves thin from their edges inward
    // and are gone by 0.6 m: driven off the road into the corn or the tall verge grass, the chase camera stood among
    // the cards and they filled the screen (owner's playtest at High, 30 Nov 2026).
    void OLD_CutLeaf(float alpha, float3 worldPos)
    {
        float d = distance(worldPos, _WorldSpaceCameraPos.xyz);
        float cut = lerp(_Cutoff, _Cutoff * 0.55, saturate(d / 120.0));
        clip(alpha - lerp(cut, 1.01, 1.0 - saturate((d - 0.6) / 1.9)));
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
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    v2f vertLeaf(appdata v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.worldPos = wp;
        o.worldNormal = UnityObjectToWorldNormal(v.normal);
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
        OLD_CutLeaf(tex.a, i.worldPos);
        float3 albedo = tex.rgb * i.color;
        float3 N = normalize(i.worldNormal);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        float3 col = OLD_Shade(albedo, N, V, L, _LightColor0.rgb, atten, 5.0);
        // Light through the leaves, looking toward the sun.
        col += albedo * _LightColor0.rgb * atten * pow(saturate(dot(V, -L)), 3.0) * 0.45;
        col = lerp(col, _OLD_FogColor.rgb, i.uvFog.z);
        return float4(col, 0.0);
    }

    float4 fragLeafAdd(v2f i) : SV_Target
    {
        UNITY_SETUP_INSTANCE_ID(i);
        float4 tex = tex2D(_BaseMap, i.uvFog.xy);
        OLD_CutLeaf(tex.a, i.worldPos);
        float3 albedo = tex.rgb * i.color;
        float3 N = normalize(i.worldNormal);
        float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        return float4(OLD_ShadeAdd(albedo, N, V, L, _LightColor0.rgb, atten, 5.0) * (1.0 - i.uvFog.z), 0.0);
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
        UNITY_VERTEX_OUTPUT_STEREO
    };

    v2fShadow vertShadow(appdataShadow v)
    {
        v2fShadow o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2fShadow, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        o.uv = v.uv0;
        o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
        return o;
    }

    float4 fragShadow(v2fShadow i) : SV_Target
    {
        OLD_CutLeaf(tex2D(_BaseMap, i.uv).a, i.worldPos);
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
