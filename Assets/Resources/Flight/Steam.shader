Shader "Starling/Steam" {
 Properties {_MainTex("Mist",2D)="white"{}}
 SubShader { Tags {"Queue"="Transparent-100"} Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Seconds;
 struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION;float4 coord:TEXCOORD0;half2 fog:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 seed=v.vertex.xyz;
    float age=frac(seed.x+(_Seconds+3)*(.19+seed.y*.16));
    float side=seed.z<.5?-1:1;
    float3 p=float3(side*(2+age*(9+seed.y*16)),6+age*(6+19*seed.x),6+14*seed.z+age*12);
    if(seed.x<.36){
        p.x=side*(2+32*age);
        p.y=6+age*age*7;
        p.z=9+21*seed.y+16*age;
    }
    p.xy+=v.uv*(1+age*7);
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.coord=float4(v.uv,seed.xy+v.uv*.09+float2(0,-age*.085));
    o.fog=half2((1-age)*smoothstep(-1.9,-.4,_Seconds-age*2)*(1-smoothstep(1,4,_Seconds)),age);
    return o;
 }
 half4 frag(Output i):SV_Target {
    half mask=saturate(1-dot(i.coord.xy,i.coord.xy));
    half a=mask*mask*i.fog.x*(.41+tex2D(_MainTex,i.coord.zw).r);
    half3 c=lerp(half3(1,.49,.18),half3(.84,.87,.95),saturate(i.fog.y*1.6));
    return half4(GammaToLinearSpace(c),a);
 }
 ENDCG
} } }
