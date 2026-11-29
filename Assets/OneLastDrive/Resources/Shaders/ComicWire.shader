// One Last Drive: the wires strung between telephone poles (WireView, Core's PowerLines), as in every one of the
// owner's look references (L1_key_art, L2, L10). A wire is 2.5 cm thick: a few pixels near the car, far less than one
// a hundred metres off, where a plain thin mesh would break up into dashes. So each wire is a strip opened in screen
// space to its true width, never less than a pixel, and a wire that would be thinner than a pixel fades by how much
// thinner (its coverage), as a real thin line does. Dark, catching a little of the sun, fogged with the land.
// Mesh: vertex the point on the wire, normal its direction along the wire, uv.x the side (-1 or 1).

Shader "OneLastDrive/ComicWire"
{
    Properties
    {
        _Width ("Wire thickness (m)", Float) = 0.025
    }

    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "ComicLight.cginc"

            float _Width;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 cover : TEXCOORD0; float fog : TEXCOORD1; float side : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 clip = UnityObjectToClipPos(v.vertex);
                float4 clip2 = UnityObjectToClipPos(float4(v.vertex.xyz + v.normal, 1.0));
                float2 s1 = clip.xy / clip.w * _ScreenParams.xy, s2 = clip2.xy / clip2.w * _ScreenParams.xy;
                float2 d = s2 - s1;
                d = dot(d, d) > 1e-6 ? normalize(d) : float2(1.0, 0.0);
                float2 perp = float2(-d.y, d.x);
                // Pixels a metre covers here, across the screen's height.
                float pxPerM = _ScreenParams.y * 0.5 * UNITY_MATRIX_P[1][1] / max(clip.w, 0.01);
                float px = _Width * pxPerM;
                float drawn = max(px, 1.2);
                clip.xy += perp * v.uv.x * drawn * clip.w / _ScreenParams.xy;   // half the width each side, in clip units
                o.pos = clip;
                o.cover = float2(saturate(px / 1.2), 0.0);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.fog = OLD_FogAmountAt(wp, _WorldSpaceCameraPos.xyz);
                o.side = v.uv.x;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Dark weathered wire, a little of the sun on it; soft at its edges so it never stair-steps.
                float3 col = float3(0.035, 0.03, 0.028) + _LightColor0.rgb * 0.02;
                col = lerp(col, _OLD_FogColor.rgb, i.fog);
                float edge = 1.0 - smoothstep(0.55, 1.0, abs(i.side));
                return float4(col, i.cover.x * lerp(0.55, 1.0, edge) * (1.0 - i.fog * 0.6));
            }
            ENDCG
        }
    }
    FallBack Off
}
