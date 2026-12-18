Shader "Starling/Ice" {
 Properties { _BodySun("Direction to Sun",Vector)=(0,0,0,0)
 _MainTex("Ice",2D)="white"{} }
 SubShader {Tags {"Queue"="Transparent-10"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float3 _FlightSun,_BodySun;
 float _RingVisibility;
 float3 sunlight(){if(dot(_BodySun,_BodySun)>.5)return _BodySun;return dot(_FlightSun,_FlightSun)>.5 ? _FlightSun : normalize(float3(.83,.48,-.48));}
 sampler2D _MainTex;
 struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 p:TEXCOORD1; half3 l:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.p=v.vertex.xyz;
    o.l=normalize(mul((float3x3)unity_WorldToObject,sunlight()));
    return o;
 }
 half4 frag(Output i):SV_Target {
    half4 ice=tex2D(_MainTex,i.uv);
    half inSun=smoothstep(.94,1.035,length(i.p+max(0,-dot(i.p,i.l))*i.l));
    return half4(GammaToLinearSpace(saturate(ice.rgb*half3(1.7,1.52,1.32)*(.175+.825*inSun))),saturate(ice.a*1.14)*_RingVisibility);
 }
 ENDCG
 } }
}
