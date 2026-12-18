Shader "Starling/Plume" {
Properties { _Height("Height",Float)=1 }
SubShader { Tags {"Queue"="Transparent-50"} Pass {
Cull Off ZWrite Off Blend One One
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
#include "LunarDepth.cginc"
float _Flow,_Sunward,_SiteDetail;
struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_INITIALIZE_OUTPUT(Output,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 float pulse=.5+.5*sin(_Time.y*(.32+.51*v.color.z)+6.28*v.color.x);
 v.vertex.y-=v.uv.y*v.uv.y*(1-pulse)*min(10,abs(v.vertex.y)*.19);
 o.pos=LunarClip(v.vertex);
 o.uv=v.uv;o.c=v.color;o.c.y*=.65+.59*pulse;return o;
}
float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float noise(float2 p){
 float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
}
half4 frag(Output i):SV_Target{
 float2 q=float2(i.uv.x*5+i.c.x*24,i.uv.y*14-_Time.y*(.86+i.c.z));
 float v=noise(q*.43)*.52+noise(q)*.33+(_SiteDetail>.7?noise(q*3.1):.5)*.15;
 half f=saturate(1-abs(i.uv.x+.32*(v-.5)));
 half alpha=f*f*(1-smoothstep(.02,1,i.uv.y))*v*v*i.c.y*(.72+.75*_Flow);
 half core=pow(f,6)*(1-smoothstep(0,.46,i.uv.y))*(.24+.76*v)*i.c.y;
 return half4((half3(.31,.67,1)*alpha+half3(.55,.79,.94)*core*(.13+.5*_Flow))*(.13+.87*_Sunward),1);
}
ENDCG
} } }
