Shader "Starling/Atmosphere" {
Properties {_MainTex("Weather",2D)="white"{}}
SubShader { Tags {"Queue"="Geometry+450"} Pass {
 Cull Front ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float3 _FlightSun;float _SolarRadius;
 float _H,_WeatherTime;float4 _Limb;
 struct Input{float4 vertex:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    if(_H>3011)o.pos=mul(UNITY_MATRIX_VP,float4(_WorldSpaceCameraPos+UnityObjectToWorldDir(v.vertex.xyz)*6,1));o.dir=v.vertex.xyz;
    return o;
 }
 half weather(float2 p){
    float2 uv=float2(.82*p.x+.36*p.y,.5+.235*sin(p.y*3.6-p.x*1.4));
    return tex2D(_MainTex,uv).r;
 }
 half4 frag(Output i):SV_Target {
    float3 d=normalize(i.dir);
    float3 sun=normalize(mul((float3x3)unity_WorldToObject,_FlightSun));
    float r=length(sun-d);
    float h=_H;
    // Analytic tangent to a 6371 km sphere, in kilometres. The centre
    // direction is shared with the opaque globe through the handover.
    float climb=smoothstep(60,9500,h);
    float3 down=normalize(lerp(float3(0,-1,0),_Limb.xyz,climb));
    float mu=dot(d,down);
    float height=h*.001;
    float radius=6371+height;
    float tangent=sqrt(height*(12742+height))/radius;
    float limb=tangent-mu;
    float tangentHeight=mu>0 ? radius*sqrt(saturate(1-mu*mu))-6371 : height;
    float density=exp(-max(0,tangentHeight)/7.9);
    float path=density*min(38.,rsqrt(.00068+min(0.,mu)*min(0.,mu)));
    half3 scatter=1-exp(-float3(.065,.148,.36)*path);
    half3 horizon=lerp(half3(1,.69,.47),half3(.42,.72,1),smoothstep(0,14500,h));
    half3 zenith=lerp(half3(.105,.39,.72),half3(.001,.003,.012),smoothstep(3000,34000,h));
    half3 c=lerp(horizon,zenith,1-exp(-max(0,limb)*(4+.00015*h)));
    half3 blue=scatter*half3(.55,.81,1)+half3(.012,.027,.068)*density;
    c=lerp(c,blue,smoothstep(4000,19500,h));
    float distanceKm=height*(12742+height)/max(.001,radius*(mu+sqrt(max(0.,mu*mu-tangent*tangent))));
    float2 ground=(d+mu*down).xz*distanceKm*1000;
    float range=length(ground);
    float2 st=ground*.0000032;
    half patches=weather(st)+.55*weather(st*3.1+.21);
    if(limb<0){
        float shore=ground.y-295-62*sin(ground.x*.003)+180*patches;
        float islands=abs(shore-3200+1300*sin(ground.x*.0006))-180-800*patches;
        float sea=min(shore,islands);
        half3 water=lerp(half3(.05,.29,.44),half3(.21,.62,.66),saturate(patches+.6*exp(-abs(sea)*.003)));
        float streak=weather(float2(st.x*53,st.y*1270+_Time.y*.023));
        half swell=sin(ground.y*.51+patches*15-_Time.y*1.7)*sin(ground.x*.29+_Time.y*.7);
        water+=half3(.14,.19,.22)*swell*(1-smoothstep(350,1100,range));
        water+=half3(.43,.64,.62)*(1-smoothstep(.4,4,abs(sea-4-2*swell)));
        water+=half3(.95,.57,.29)*exp(-abs(d.x-sun.x)*17)*(.3+1.6*streak);
        half3 land=lerp(half3(.11,.235,.19),half3(.5,.52,.31),saturate(patches*1.6));
        land=lerp(land,half3(.64,.59,.5),1-smoothstep(3,6,abs(ground.x)));
        half3 terrain=lerp(land,water,smoothstep(-1,1,sea))+.28*exp(-abs(sea)*.095);
        c=lerp(terrain,horizon,1-exp(-range/(7800+h*8)));
    }
    float layer=3400-h;
    float2 uv=(d+mu*down).xz*abs(layer)/max(.012,abs(mu))*.0000028+float2(.28+_WeatherTime*.00002,.12);
    float2 curl=float2(uv.y*.66-uv.x*.74,uv.y*.74+uv.x*.66);
    half cloud=weather(uv)*.92+weather(curl*4.3+.44)*.51+weather(uv*19.7)*.21;
    half bank=saturate((cloud-.19)*2.3)*smoothstep(0,.12,abs(limb))*step(0,layer*limb);
    half3 cotton=lerp(half3(.48,.52,.63),half3(1,.93,.82),saturate(.22+cloud));
    float cirrus=10800-h;
    float2 high=(d+mu*down).xz*abs(cirrus)*.0000034/max(.03,abs(mu))+float2(.41,-.07+_WeatherTime*.00038);
    half veil=weather(high*float2(.43,1.7));
    c=lerp(c,half3(.94,.84,.79),.48*veil*smoothstep(.01,.15,abs(limb))*step(0,cirrus*limb)*(1-smoothstep(23000,65000,h)));
    c=lerp(c,cotton,bank*(1-smoothstep(15000,64000,h)));
    float haze=1-smoothstep(7000,42000,h);
    float disc=.9*(1-smoothstep(.78*_SolarRadius,1.22*_SolarRadius,r))+.95/(1+300000*r*r)+.055/(1+950*r*r);
    c+=smoothstep(-.001,.002,limb)*lerp(half3(1,.91,.76),half3(1,.69,.28),haze)
       *(disc+haze*(.83*exp(-r*7)+.44*exp(-r*24)));
    c=lerp(c,half3(.89,.92,.99),.89*exp(-abs(layer)/390));
    half fade=1-smoothstep(85000,160000,h);
    fade*=lerp(1,1-smoothstep(22000,75000,h),1-smoothstep(-.09,.004,limb));
    fade*=1-smoothstep(29000,72000,h)*smoothstep(.005,.1,limb);
    return half4(GammaToLinearSpace(saturate(c)),fade);
 }
 ENDCG
} } }
