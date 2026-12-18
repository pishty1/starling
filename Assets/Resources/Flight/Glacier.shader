Shader "Starling/Glacier" {
Properties { _RimeMask("Surface relief",2D)="black"{}  _Fracture("Damascus Sulcus",2D)="gray"{}  _Survey("Cassini reflectance and terrain",2D)="gray"{}  _MainTex("Cassini",2D)="white"{} _Noise("Detail",2D)="gray"{} _Altitude("Height",Float)=1 }
SubShader { Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
#include "LunarDepth.cginc"
float _Scour,_SiteDetail;
sampler2D _RimeMask,_MainTex,_Noise,_Survey,_Fracture;
float _Altitude,_Daylight;
float3 _PolarSun;
float4 _Shadows,_Craft;
struct Input {float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2;half4 c:COLOR; float3 ray:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o;
 UNITY_SETUP_INSTANCE_ID(v);
 UNITY_INITIALIZE_OUTPUT(Output,o);
 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=LunarClip(v.vertex);
 o.p=v.vertex.xyz;o.uv=v.uv;o.n=v.normal;o.c=v.color;
 o.ray=mul(unity_ObjectToWorld,v.vertex).xyz;
 return o;
}
half4 frag(Output i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 p=i.p;
 half3 n=normalize(i.n);
 half3 light=normalize(_PolarSun);
 // Schenk equirectangular map, east-positive. Slope channels are in
 // the local geographic tangent frame, so light moves with the epoch.
 float v=min(i.uv.y*2,(i.uv.y+.5)/1.5);
 half3 survey=tex2D(_Survey,float2(i.uv.x,v)).rgb;
 float3 radial=normalize(p+float3(0,248170,0));
 float3 east=normalize(float3(radial.z,0,-radial.x)+float3(1e-7,0,0));
 float3 north=cross(east,radial);
 float2 slope=(survey.gb*255-128)/245;
 float3 actual=normalize(radial-east*slope.x-north*slope.y);
 float range=length(p);
 n=normalize(lerp(n,actual,i.c.r*lerp(.42,.91,smoothstep(3500,22000,range))));
 half side=dot(n,light);
 float2 st=p.xz+p.y*float2(.37,.8);
 float dist=length(i.ray);
 // Preserve broad colour from PIA18435. The registered raster supplies
 // fine contrast. Near the pole blend down to illustrative close-ups
 // (24 m and 4 m per pixel) without scaling the global map with the ship.
 half3 tint=tex2Dbias(_MainTex,float4(i.uv,0,2.7)).rgb;
 half3 base=(.74+(survey.r-.57)*.83)*(half3(.87,.94,1)+.40*(tint-dot(tint,half3(.3,.6,.1))));
 half grain=.5;
 if(range<44000){
    float2 plane=float2(p.x-.27*p.z,p.z+.27*p.x);
    float2 faultUV=float2(.54,.524)+plane/float2(32016,46560);
    // Stay clear of the unobserved black corners of the NAC strip.
    float2 stripUV=float2(.25,.26)+(.5-abs(frac((faultUV-float2(.25,.26))/1.10)-.5))*1.10;
    half fracture=tex2D(_Fracture,stripUV).r;
    half blocks=tex2D(_Noise,plane/2048+.41).r;
    half frost=tex2D(_Noise,st*.0039).r;
    half fine=tex2D(_Noise,st*.079).r;
    grain=tex2D(_Noise,st*.39).r;
    float blend=1-smoothstep(7600,44000,range);
    base*=1+blend*((fracture-.4)*.68+(blocks-.53)*.44+(frost-.53)*.23);
    half detailWeight=saturate(.51+.31*(blocks-.53)+.48*(frost-.53)+.61*(fine-.53)+.24*(grain-.53));
    half3 rock=lerp(half3(.18,.37,.56),half3(.91,.95,1),detailWeight);
    base=lerp(rock,base,i.c.r);
 }
 half3 c=base*(half3(.075,.12,.20)+half3(1.06,1.02,.99)*sqrt(saturate(side))*_Daylight);
 c*=lerp(.72+.28*saturate(n.y),1,i.c.r);
 c=lerp(c,half3(.02,.13,.28),i.c.g*.89);
 c+=half3(.02,.29,.36)*i.c.b*(1-i.c.g);
 c+=half3(.025,.075,.12)*smoothstep(115,1350,dist)*(1-i.c.r);
 if(_Altitude<1800 && i.c.a>.99){
    float3 d=p-_Craft.xyz;
    // Project the hull and outriggers along the solar rays onto the relief.
    float2 q=d.xz+light.xz*max(0,-d.y)/max(.025,light.y);
    q.x=abs(q.x);
    float hull=length(float2(q.x,max(0,abs(q.y)-2.1)))-1.78;
    float wing=length(float2(max(0,q.x-3.8),q.y+.65+.26*q.x))-.85;
    float pod=length(float2(q.x-3.5,max(0,abs(q.y+1.3)-1.26)))-.59;
    float pen=.16+.024*_Altitude;
    c*=1-.61*_Daylight*smoothstep(0,.1,light.y)*(1-smoothstep(-pen,pen,min(hull,min(wing,pod))))/(1+.008*_Altitude);
    float2 beam=float2(abs(d.x)-2.8-.22*_Altitude,d.z-2.12*_Altitude-7.6);
    beam/=float2(3.7+.29*_Altitude,6+.56*_Altitude);
    float r=dot(beam,beam);
    half intensity=(.62*exp2(-3*r)+.38*exp2(-.65*r))*(1-smoothstep(140,1800,_Altitude));
    c+=half3(.49,.365,.216)*intensity*(.66+.34*saturate(n.y))*(.85+.25*_Craft.w);
 }
 if(i.c.a>.99 && dist<25){
    float2 d=p.xz-float2(0,8);
    // Project each deposit shadow away from the current solar azimuth.
    float2 along=normalize(_PolarSun.xz);
    float2 across=float2(along.y,-along.x);
    float3 dx=d.x-float3(-3.63,.22,3.63);
    float3 a=dx*along.x+d.y*along.y;
    float3 b=dx*across.x+d.y*across.y;
    a+=clamp(-a,0,1.55/max(.18,_PolarSun.y));
    float3 shadows=sqrt(a*a+b*b)+(1-_Shadows.xyz)*10;
    float shadow=min(shadows.x,min(shadows.y,shadows.z));
    c*=.5+.5*smoothstep(.24,1.28,shadow);

 }
 if(_Altitude<460 && dist<85 && i.c.a>.9){
    float2 uv=(p.xz+float2(32,16))/64;
    float2 edge=min(uv,1-uv);
    half fade=smoothstep(0,.09,min(edge.x,edge.y))*(1-smoothstep(35,84,dist));
    half3 cracks=tex2D(_RimeMask,uv).rgb*fade;
    half3 eye=normalize(_Craft.xyz-p);
    half facing=saturate(dot(n,eye));
    half fresnel=pow(1-facing,3);
    half spec=pow(saturate(dot(n,normalize(light+eye))),32)*_Daylight;
    if(i.c.a>.985){
        c*=1-.63*cracks.r-.22*cracks.g;
        c=lerp(c,half3(.017,.088,.155),cracks.g*.86);
        c+=half3(.17,.31,.39)*cracks.b;
        float2 wash=float2(abs(p.x)-3.5,p.z+1.4);
        float r=length(wash)+.3*(grain-.5);
        c*=1-_Scour*.4*(1-smoothstep(.7,3.6,r));
        c+=half3(.13,.17,.2)*_Scour*(1-smoothstep(.03,.54,abs(r-3.35)));
        c+=half3(.24,.38,.55)*spec*(.64+grain);
    }else{
        // Blue light travels further through exposed edges than through snow.
        half through=(1-facing)*(.32+.68*i.c.b);
        c=lerp(c*.79,half3(.03,.39,.59),through*.46);
        c+=half3(.18,.37,.44)*(fresnel+.18*grain)+half3(.92,.93,1)*spec;
        c*=1-.74*i.c.g;
    }
 }
 if(i.c.a<.9){
    half3 ore=i.c.a<.32?half3(1,.45,.11):i.c.a<.55?half3(.14,1,.85):half3(.83,.42,1);
    c=ore*(.55+.57*side+.22*grain)+.39*pow(saturate(n.y),6)+.085;
 }
 return half4(GammaToLinearSpace(saturate(c)),1);
}
ENDCG
} } }
