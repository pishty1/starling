Shader "Starling/Spray" {
SubShader { Tags {"Queue"="Transparent-45"} Pass {
Cull Off ZWrite Off Blend One One
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
#include "LunarDepth.cginc"
float _Flow;
struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION;half2 uv:TEXCOORD0;half a:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_INITIALIZE_OUTPUT(Output,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 float3 p=v.vertex.xyz;
 float seed=frac(p.x*6.423+p.z*22);
 float age=frac(p.y/26+_Time.y*(.12+seed*.26));
 p.y=-1+(2-age)*age*24;
 p.xz+=(float2(seed,frac(p.x*21))-.5)*age*17;
 float size=.009+.022*seed;
 p.xy+=v.uv*float2(size,size*1.5);
 o.pos=LunarClip(float4(p,1));
 o.a=(1-age)*(.27+_Flow)*(.26+seed);
 o.uv=v.uv;return o;
}
half4 frag(Output i):SV_Target{
 return half4(half3(.62,.87,1)*i.a*saturate(1-dot(i.uv,i.uv)),1);
}
ENDCG
} } }
