Shader "Starling/Gantry" {
SubShader {Pass { Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
float _Ignite;
struct Input{float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output{float4 pos:SV_POSITION;half3 col:COLOR;float3 local:TEXCOORD0;half2 effect:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_INITIALIZE_OUTPUT(Output,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.vertex);
 float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.local=v.vertex.xyz;
 half3 n=UnityObjectToWorldNormal(v.normal);
 half3 sun=normalize(float3(-.29,.115,1));
 half3 eye=normalize(_WorldSpaceCameraPos-p);
 half3 c=v.color.rgb*(half3(.51,.58,.69)+half3(.72,.48,.28)*saturate(dot(n,sun)));
 half spec=pow(saturate(dot(n,normalize(eye+sun))),26);
 c+=half3(1,.71,.36)*.55*spec;
 c+=half3(.16,.22,.27)*pow(1-saturate(abs(dot(n,eye))),4);
 // Red anti-collision lights flash twice, white work lights remain steady.
 if(v.color.a<.1 && v.color.g<.25){
    half beat=frac(_Time.y*.64+p.x*.001);
    v.color.rgb*=.23+1.34*(1-smoothstep(.024,.052,abs(abs(beat-.19)-.083)));
 }
 o.effect=half2(saturate(n.y)*v.color.a,1-smoothstep(23,114,length(p)));
 c+=half3(1,.42,.09)*_Ignite*saturate(-p.y*.1+.45);
 c=lerp(v.color.rgb*1.4,c,v.color.a);
 o.col=GammaToLinearSpace(lerp(c,half3(.93,.76,.67),saturate(length(p)*.0018)));
 return o;
}
half4 frag(Output i):SV_Target{
 half3 c=i.col;
 if(i.effect.y>0){
    float2 st=i.local.xz;
    float2 seam=abs(frac(st/4)-.5)*4;
    float2 aa=max(fwidth(st),.005);
    half grout=max(saturate((.027-seam.x)/aa.x),saturate((.027-seam.y)/aa.y));
    half tyre=1-smoothstep(.11,.32,abs(abs(st.x)-2.18));
    float2 tower=max(0,abs(float2(abs(st.x)-13,st.y-14))-2.75);
    half ao=exp(-dot(tower,tower)*.31);
    float3 q=floor(i.local*34);
    half grain=frac(52.982*frac(dot(q,float3(.06711,.00584,.157))))-.5;
    half weight=i.effect.y;
    c*=1+weight*(.11*grain*(1-smoothstep(.01,.05,max(aa.x,aa.y)))-i.effect.x*(.39*grout+.24*tyre+.53*ao));
 }
 return half4(c,1);
}
ENDCG
} } }
