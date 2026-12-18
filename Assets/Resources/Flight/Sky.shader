Shader "Starling/Sky" {
 Properties { _MainTex("Milky Way",2D)="black"{} _Binary("Binary",Float)=0 _Jump("Transit",Float)=0 }
 SubShader {Tags {"Queue"="Geometry+400"} Pass {
 Cull Front ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float3 _FlightSun,_FlightEarth;
 float _SolarRadius;
 sampler2D _MainTex;
 half _Binary,_Jump;
 struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 dir:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.dir=UnityObjectToWorldDir(v.vertex.xyz);
    return o;
 }
 half3 sun(half3 d,half r,half3 color){
    float dist=length(d)/r;
    return color*(1-smoothstep(.9,1,dist)+1.25/(1+dist*dist*.49)+.19/(1+.012*dist*dist)+.14*exp(-abs(d.y)*320-abs(d.x)*5));
 }
 half4 frag(Output i):SV_Target {
    float3 d=normalize(i.dir);
    half3 mw=tex2Dbias(_MainTex,float4(i.uv,0,2)).rgb*.65;
    half3 sky=half3(.012,.019,.057)+mw*half3(.72,.95,1.37);
    sky+=_Binary*mw.bgr*half3(.93,.13,.09);
    if(dot(_FlightSun,_FlightSun)>.5){
        float r=length(d-_FlightSun);
        // Magnify unresolved Earth to a pale point, preserving its direction.
        float e=length(d-_FlightEarth);
        sky+=half3(.48,.74,1)*(.78/(1+1300000*e*e));
        sky+=half3(1,.91,.76)*(.9*(1-smoothstep(.78*_SolarRadius,1.22*_SolarRadius,r))+.95/(1+300000*r*r)+.055/(1+950*r*r));
    }
    else sky+=sun(d-normalize(half3(.666,.235,1)),.014,lerp(half3(1,.68,.33),half3(.56,.86,1),_Binary));
    sky+=_Binary*sun(d-normalize(half3(.578,.286,1)),.023,half3(1,.36,.16));
    return half4(GammaToLinearSpace(saturate(sky+_Jump*half3(.15,.28,.42)*pow(saturate(d.z),7))),1);
 }
 ENDCG
 } }
}
