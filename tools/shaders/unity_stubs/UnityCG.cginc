// Stand-ins for Unity's built-in shader includes, just enough to compile the game's shaders with glslang
// (check_unity_shaders.py). Not Unity's code: the shapes of what the shaders call, so syntax and type errors show.
#ifndef STUB_UNITYCG
#define STUB_UNITYCG
#define UNITY_UV_STARTS_AT_TOP 1
float4x4 unity_ObjectToWorld;
float4x4 unity_WorldToObject;
float4x4 unity_MatrixVP;
float4x4 UNITY_MATRIX_V;
float4x4 UNITY_MATRIX_P;
float3 _WorldSpaceCameraPos;
float4 _WorldSpaceLightPos0;
float4 _ScreenParams;
float4 _Time;
float4 _ProjectionParams;
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
float4 UnityObjectToClipPos(float4 v) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, v)); }
float4 UnityObjectToClipPos(float3 v) { return UnityObjectToClipPos(float4(v, 1.0)); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul((float3x3)unity_ObjectToWorld, n)); }
float4 ComputeScreenPos(float4 p) { return float4(p.xy * 0.5 + p.w * 0.5, p.zw); }
float3 GammaToLinearSpace(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 UnityWorldSpaceLightDir(float3 wp) { return _WorldSpaceLightPos0.xyz - wp * _WorldSpaceLightPos0.w; }
v2f_img vert_img(appdata_img v) { v2f_img o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
void DecodeDepthNormal(float4 enc, out float depth, out float3 normal) { depth = enc.z + enc.w / 255.0; normal = float3(enc.xy * 2.0 - 1.0, 1.0); }
#define TRANSFORM_TEX(tex, name) (tex.xy)
#define UNITY_INITIALIZE_OUTPUT(type, name) name = (type)0;
#define UNITY_INSTANCING_BUFFER_START(n) cbuffer n {
#define UNITY_INSTANCING_BUFFER_END(n) };
#define UNITY_DEFINE_INSTANCED_PROP(t, n) t n;
#define UNITY_ACCESS_INSTANCED_PROP(b, n) n
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_TRANSFER_INSTANCE_ID(a, b)
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos = UnityObjectToClipPos(v.vertex);
#define SHADOW_CASTER_FRAGMENT(i) return 0;
#endif
