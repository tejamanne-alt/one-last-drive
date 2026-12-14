// One Last Drive: river water (Game/WaterView.cs; Core/Land.cs RiverDef), for page 2's Vermilion and page 3's
// Mississippi, and page 9's sea (docs/NINE_LEVELS.md). How it's painted is ComicWaterPaint.cginc's, which the look
// preview draws too. The film pass (ComicPostFX) inks its edges and dots its shadows with the rest of the frame.
// Writes 0 alpha: no glow.
Shader "OneLastDrive/ComicWater"
{
    Properties
    {
        _Deep ("Body colour", Color) = (0.12, 0.17, 0.13, 1)
        _Shallow ("By the banks", Color) = (0.36, 0.35, 0.26, 1)
        _Flow ("Flow, m/s", Float) = 0.6
        _Sea ("Open sea", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ComicLight.cginc"
            #include "ComicWaterPaint.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float3 uv : TEXCOORD1;   // across 0..1, along in metres, half the width in metres
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(OLD_PaintWater(i.wp, i.uv, _WorldSpaceCameraPos.xyz, _Time.y), 0.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
