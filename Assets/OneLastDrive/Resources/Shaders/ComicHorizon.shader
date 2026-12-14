// One Last Drive: the horizon's rings (Game/LandView.cs's Horizon): each a silhouette of the far land at its true
// distance, drawn at 50 m but on the far plane, after the solid scenery and the sky, and lit as the land it stands for
// (ComicHorizonPaint.cginc).
// Mesh: vertex on the ring (object space, centred on the eye), colour the layer's silhouette colour (sRGB),
// uv0 (azimuth 0..1, metres above the land's base), uv1 (the profile's height there, its rise per metre along the ring).

Shader "OneLastDrive/ComicHorizon"
{
    Properties
    {
        _HorizonKind ("Kind (0 swells, 1 tree line, 2 buttes)", Float) = 0
        _HorizonHaze ("Haze (0..1)", Float) = 0.5
        _HorizonDist ("True distance (m)", Float) = 3000
        _HorizonCell ("A city's slot (degrees)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ComicLight.cginc"
            #include "ComicHorizonPaint.cginc"

            float _HorizonKind, _HorizonHaze, _HorizonDist;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 hz : TEXCOORD0; float3 col : TEXCOORD1; float3 dir : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // On the far plane, as the sky is: drawn after the solid scenery (SkyRig.SkyQueue), it shows only where
                // nothing nearer stands.
                #if defined(UNITY_REVERSED_Z)
                    o.pos.z = o.pos.w * 0.000001;
                #else
                    o.pos.z = o.pos.w * 0.999999;
                #endif
                o.hz = float4(v.uv0, v.uv1);
                float3 c = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = GammaToLinearSpace(c);
                #endif
                o.col = c;
                o.dir = float3(v.vertex.x, 0.0, v.vertex.z);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                return float4(OLD_HorizonColor(i.col, _OLD_FogColor.rgb, _HorizonHaze, i.hz.x, i.hz.y, i.hz.z, i.hz.w, dir,
                                               _HorizonKind, _HorizonDist), 0.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
