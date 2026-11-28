// Minimal stand-ins for UnityCG.cginc / Lighting.cginc / AutoLight.cginc, for syntax and type checks only.
#define fixed half
#define fixed2 half2
#define fixed3 half3
#define fixed4 half4
#define unityShadowCoord float
#define unityShadowCoord2 float2
#define unityShadowCoord3 float3
#define unityShadowCoord4 float4
#define UNITY_UV_STARTS_AT_TOP 1

float4 _Time;
float3 _WorldSpaceCameraPos;
float4 _ScreenParams;
float4 _WorldSpaceLightPos0;
float4 _LightColor0;
float4x4 unity_ObjectToWorld;
float4x4 unity_WorldToObject;
float4x4 unity_MatrixV;
float4x4 unity_MatrixVP;
float4x4 glstate_matrix_projection;
float4x4 unity_WorldToShadow[4];
float4x4 unity_WorldToLight;
float4 _ProjectionParams;
#define UNITY_MATRIX_V unity_MatrixV
#define UNITY_MATRIX_P glstate_matrix_projection
#define UNITY_MATRIX_VP unity_MatrixVP
sampler2D _ShadowMapTexture;
sampler2D _LightTexture0;

#ifdef INSTANCING_ON
static uint unity_InstanceID;
#define UNITY_VERTEX_INPUT_INSTANCE_ID uint instanceID : SV_InstanceID;
#define UNITY_SETUP_INSTANCE_ID(input) unity_InstanceID = input.instanceID;
#define UNITY_TRANSFER_INSTANCE_ID(input, output) output.instanceID = input.instanceID;
#define UNITY_INSTANCING_BUFFER_START(buf) cbuffer UnityInstancing_##buf { struct {
#define UNITY_DEFINE_INSTANCED_PROP(type, var) type var;
#define UNITY_INSTANCING_BUFFER_END(arr) } arr##Array[2]; };
#define UNITY_ACCESS_INSTANCED_PROP(arr, var) arr##Array[unity_InstanceID].var
#else
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_SETUP_INSTANCE_ID(input)
#define UNITY_TRANSFER_INSTANCE_ID(input, output)
#define UNITY_INSTANCING_BUFFER_START(buf)
#define UNITY_DEFINE_INSTANCED_PROP(type, var) type var;
#define UNITY_INSTANCING_BUFFER_END(arr)
#define UNITY_ACCESS_INSTANCED_PROP(arr, var) var
#endif
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define UNITY_INITIALIZE_OUTPUT(type, name) name = (type)0;
#define TRANSFORM_TEX(tex, name) (tex.xy * name##_ST.xy + name##_ST.zw)

float4 UnityObjectToClipPos(float4 pos) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(pos.xyz, 1.0))); }
float4 UnityObjectToClipPos(float3 pos) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(pos, 1.0))); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul(n, (float3x3)unity_WorldToObject)); }
float4 ComputeScreenPos(float4 pos) { float4 o = pos * 0.5f; o.xy = float2(o.x, o.y * _ProjectionParams.x) + o.w; o.zw = pos.zw; return o; }
half3 GammaToLinearSpace(half3 sRGB) { return sRGB * (sRGB * (sRGB * 0.305306011h + 0.682171111h) + 0.012522878h); }
float3 UnityWorldSpaceLightDir(float3 worldPos) { return _WorldSpaceLightPos0.xyz - worldPos * _WorldSpaceLightPos0.w; }
float DecodeFloatRG(float2 enc) { return dot(enc, float2(1.0, 1.0 / 255.0)); }
float3 DecodeViewNormalStereo(float4 enc4) { float kScale = 1.7777; float3 nn = enc4.xyz * float3(2 * kScale, 2 * kScale, 0) + float3(-kScale, -kScale, 1); float g = 2.0 / dot(nn.xyz, nn.xyz); float3 n; n.xy = g * nn.xy; n.z = g - 1; return n; }
inline void DecodeDepthNormal(float4 enc, out float depth, out float3 normal) { depth = DecodeFloatRG(enc.zw); normal = DecodeViewNormalStereo(enc); }

// Shadows / light attenuation, following Unity's AutoLight.cginc rules: the legacy shadow macros are
// defined for SHADOWS_SCREEN, for SHADOWS_DEPTH only together with SPOT, and for SHADOWS_CUBE; they
// are defined empty when no shadow keyword is on; SHADOWS_DEPTH without SPOT (shadow casters) leaves
// them undefined. UNITY_LIGHT_ATTENUATION exists only for a light-type keyword.
#if defined(SHADOWS_SCREEN)
#define SHADOW_COORDS(idx1) unityShadowCoord4 _ShadowCoord : TEXCOORD##idx1;
#if defined(UNITY_NO_SCREENSPACE_SHADOWS)
#define TRANSFER_SHADOW(a) a._ShadowCoord = mul(unity_ObjectToWorld, v.vertex);
#else
#define TRANSFER_SHADOW(a) a._ShadowCoord = ComputeScreenPos(a.pos);
#endif
#define SHADOW_ATTENUATION(a) tex2Dproj(_ShadowMapTexture, a._ShadowCoord).r
#endif
#if defined(SHADOWS_DEPTH) && defined(SPOT)
#define SHADOW_COORDS(idx1) unityShadowCoord4 _ShadowCoord : TEXCOORD##idx1;
#define TRANSFER_SHADOW(a) a._ShadowCoord = mul(unity_ObjectToWorld, v.vertex);
#define SHADOW_ATTENUATION(a) tex2Dproj(_ShadowMapTexture, a._ShadowCoord).r
#endif
#if defined(SHADOWS_CUBE)
#define SHADOW_COORDS(idx1) unityShadowCoord3 _ShadowCoord : TEXCOORD##idx1;
#define TRANSFER_SHADOW(a) a._ShadowCoord = mul(unity_ObjectToWorld, v.vertex).xyz;
#define SHADOW_ATTENUATION(a) 1.0
#endif
#if !defined(SHADOWS_SCREEN) && !defined(SHADOWS_DEPTH) && !defined(SHADOWS_CUBE)
#define SHADOW_COORDS(idx1)
#define TRANSFER_SHADOW(a)
#define SHADOW_ATTENUATION(a) 1.0
#endif
#if defined(POINT)
#define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) unityShadowCoord3 lightCoord = mul(unity_WorldToLight, unityShadowCoord4(worldPos, 1)).xyz; fixed shadow = SHADOW_ATTENUATION(input); fixed destName = tex2D(_LightTexture0, dot(lightCoord, lightCoord).rr).r * shadow;
#endif
#if defined(SPOT)
#define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) unityShadowCoord4 lightCoord = mul(unity_WorldToLight, unityShadowCoord4(worldPos, 1)); fixed shadow = SHADOW_ATTENUATION(input); fixed destName = (lightCoord.z > 0) * tex2D(_LightTexture0, lightCoord.xy / lightCoord.w + 0.5).w * shadow;
#endif
#if defined(DIRECTIONAL)
#define UNITY_LIGHT_ATTENUATION(destName, input, worldPos) fixed destName = SHADOW_ATTENUATION(input);
#endif

// Shadow caster (depth-only variant).
#define V2F_SHADOW_CASTER float4 pos : SV_POSITION
#define TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.pos = UnityObjectToClipPos(v.vertex.xyz + v.normal * 0.01);
#define SHADOW_CASTER_FRAGMENT(i) return 0;

struct appdata_img { float4 vertex : POSITION; half2 texcoord : TEXCOORD0; };
struct v2f_img { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; };
v2f_img vert_img(appdata_img v) { v2f_img o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
