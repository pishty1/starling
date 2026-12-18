Shader "Starling/World" {
 Properties { _BodySun("Direction to Sun",Vector)=(0,0,0,0)

    _MainTex("Map",2D)="white"{} _Night("Cities",2D)="black"{} _Clouds("Vapour",2D)="black"{}
    _Rings("Ice",2D)="black"{} _Tint("Tint",Vector)=(1,1,1,1) _Air("Air",Vector)=(.2,.5,1,1)
    _Planet("Body",Float)=0 _Spin("Spin",Float)=0
 }
 SubShader { Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float3 _FlightSun,_BodySun;
 float3 sunlight(){if(dot(_BodySun,_BodySun)>.5)return _BodySun;return dot(_FlightSun,_FlightSun)>.5 ? _FlightSun : normalize(float3(.83,.48,-.48));}
 struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; float3 p:TEXCOORD2; half3 local:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
 sampler2D _MainTex,_Night,_Clouds,_Rings;
 half4 _Tint,_Air;
 float _Planet,_Spin,_NearOrbit;
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.n=UnityObjectToWorldNormal(v.vertex.xyz);
    o.local=v.vertex.xyz;
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
 }
 half4 frag(Output i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.n);
    half3 eye=normalize(_WorldSpaceCameraPos-i.p);
    half3 light=sunlight();
    half sun=dot(light,n);
    half day=smoothstep(-.14,.45,sun);
    half limb=1-saturate(dot(n,eye));
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 lights=0;
    if(_Planet==1){
        half cloud=tex2D(_Clouds,i.uv+float2(_Spin,0)).r;
        // Break up broad weather fronts with two advected cloud scales.
        // Sample the same cloud atlas so the close view needs no extra maps.
        if(_NearOrbit>0){
            float2 uv=i.uv+float2(_Spin,0);
            half front=tex2D(_Clouds,float2(uv.x*11+.18,.5+.24*sin(uv.y*38))).r;
            half curl=tex2D(_Clouds,float2(uv.x*37+.32,.5+.27*sin(uv.y*112))).r;
            half high=saturate(.79*cloud+.27*front+.18*curl);
            cloud=lerp(cloud,high,_NearOrbit);
        }
        half sea=saturate((albedo.b-albedo.r)*5);
        half spec=pow(saturate(dot(n,normalize(eye+light))),46);
        albedo=lerp(albedo*half3(.87,1.15,1.45)+sea*spec*.63,half3(1,1,.98),saturate(cloud*(1.56-.44*_NearOrbit)));
        lights=tex2D(_Night,i.uv).rgb*half3(1.66,1.33,1.14)*(1-day)*(1-cloud*.7);
    }
    half lit=sqrt(saturate(sun*.88+.12));
    if(_Planet==2){
        float3 l=normalize(mul((float3x3)unity_WorldToObject,light));
        float t=-i.local.y/(abs(l.y)<.0001?.0001:l.y);
        half r=length(i.local.xz+t*l.xz);
        half shadow=tex2D(_Rings,float2((r-1.13)/1.19,.5)).a;
        if(t>0 && r<2.32 && r>1.13) lit*=1-shadow*.59;
    }
    half3 c=albedo*(half3(.038,.053,.10)+lit*half3(1.14,1.07,1.02))+lights;
    if(_Planet==1){
        half haze=pow(limb,3);
        c+=half3(.045,.24,.48)*pow(limb,6)*day;
        c=lerp(c,c*half3(.61,.79,1.04)+half3(.02,.055,.13)*haze,_NearOrbit);
    }
    c+=_Air.rgb*(.56*limb*limb+.93*pow(limb,7))*(.13+.95*day)*(1-.63*_NearOrbit);
    c+=_Air.rgb*(1-day)*.035;
    return half4(GammaToLinearSpace(saturate(c)),1);
 }
 ENDCG
 } }
}
