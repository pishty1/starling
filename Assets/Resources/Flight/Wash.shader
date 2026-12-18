Shader "Starling/Wash" {
SubShader { Tags {"Queue"="Transparent-44"} Pass {
Cull Off ZWrite Off Blend One One
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
#include "LunarDepth.cginc"
float4 _Craft;
float _Wash;
struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION;half2 uv:TEXCOORD0;half a:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_INITIALIZE_OUTPUT(Output,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 float3 seed=v.vertex.xyz;
 float mist=step(1,seed.z),r=frac(seed.z);
 float age=frac(seed.y+_Time.y*(.58+.65*r));
 float2 dir=float2(sin(seed.x),cos(seed.x));
 float3 p=float3(0,0,0);
 p.xz=_Craft.xz+float2(seed.y<.5?-1.9:1.9,1.5)+dir*(1+age*(14+13*r));
 p.y=.08+age*(1-age)*(2+10*frac(seed.x*7));
 float size=lerp(.017+.032*r,.52+age*2.1,mist);
 p.xy+=v.uv*size*lerp(float2(1,.7),float2(1.4,.56),mist);
 o.pos=LunarClip(float4(p,1));
 o.a=_Wash*saturate(age*6)*(1-age)*lerp(.78,.097,mist);
 o.uv=v.uv;return o;
}
half4 frag(Output i):SV_Target{
 half a=saturate(1-dot(i.uv,i.uv));
 return half4(half3(.64,.83,1)*i.a*a*a,1);
}
ENDCG
} } }
