Shader "Starling/Enamel" {
 Properties { _Lamp ("Lamps",Float)=1 _Outside ("Hull",Float)=0
 _Wood ("Walnut",2D)="white"{}
 _Fabric ("Weave",2D)="white"{}
 _Leather ("Hide",2D)="white"{}
 }
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input {float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 normal:TEXCOORD1; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
 half4 _CabinSun;
 half3 _PlanetGlow, _BounceDir;
 half _Lamp, _Outside;
 sampler2D _Wood, _Fabric, _Leather;
 Output vert(Input v) {
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.color=v.color;
    return o;
 }
 half3 practical(float3 delta, half3 n, half3 eye, half polish, half3 tint) {
    half d=dot(delta,delta);
    half3 l=delta*rsqrt(d+.0001);
    half f=saturate(dot(n,l));
    half hot=pow(saturate(dot(n,normalize(l+eye))),36);
    return (f+.18+polish*hot)*tint/(1+14*d);
 }
 half4 frag(Output i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.p;
    half3 v=normalize(_WorldSpaceCameraPos-p);
    half3 n=normalize(i.normal);
    n*=dot(n,v)<0?-1:1;
    half rim=pow(1-saturate(dot(n,v)),3);
    half finish=i.color.a;
    half3 base=i.color.rgb;
    if(finish<.28) return half4(GammaToLinearSpace(saturate(base*(finish<.12?1:_Lamp))),1);
    // Broad window bounce and a tighter moving sun glint, shaded at
    // the footwell and rear bulkhead. Keep luminous instruments independent.
    half aperture=smoothstep(-.85,-.08,p.y)*smoothstep(-2.1,-.1,p.z);
    half facing=saturate(dot(n,_CabinSun.xyz));
    half spec=pow(saturate(dot(reflect(-v,n),_CabinSun.xyz)),24);
    half3 spill=aperture*(_PlanetGlow*(.42+.76*saturate(dot(n,_BounceDir)))+
        _CabinSun.w*half3(1,.85,.65)*(.09+facing+.45*spec));
    if(finish>.91 && finish<.97) {
        half3 key=normalize(half3(-.28,.68,.64));
        half3 bounce=half3(.79,.78,.86)+.30*dot(n,key);
        half3 lamp=half3(1,.63,.34)*.33*saturate(dot(n,normalize(half3(.7,.6,.12))));
        half3 portrait=base*(spill+bounce+lamp*_Lamp)+rim*half3(.10,.14,.21);
        return half4(GammaToLinearSpace(saturate(portrait)),1);
    }
    half gloss=abs(finish-.82)<.06?2.8:.33;
    half3 light=normalize(half3(.74,.54,-.42));
    if(_Outside>.5){
        half3 hull=base*(half3(.16,.21,.33)+half3(1,.91,.76)*saturate(dot(n,light)));
        return half4(GammaToLinearSpace(saturate(hull+.19*rim*half3(.48,.72,1))),1);
    }
    float2 q=p.xy+p.z*float2(.35,.72);
    float texel=max(fwidth(q.x),fwidth(q.y));
    // Project the material on the strongest axis. Preserve the palette across a seam.
    float3 an=abs(n);
    float2 st=an.y>max(an.z,an.x)?p.xz:an.z>an.x?p.xy:p.zy;
    if(abs(finish-.63)<.055) {
        half wood=tex2D(_Wood,st.yx*float2(1.32,.51)).r;
        base*=clamp(.54+1.82*wood,.61,1.46);
    } else if(abs(finish-.43)<.05) {
        half weave=tex2D(_Fabric,st*2.1).g;
        base*=clamp(.18+1.41*weave,.41,1.49);
    } else if(abs(finish-.325)<.04) {
        half hide=tex2D(_Leather,st*2.8).r;
        base*=clamp(.29+1.85*hide,.52,1.42);
        gloss=.76;
    }
    float grain=frac(52.982*frac(dot(floor(q*1080),float2(.06711,.00584))));
    base*=1+.085*(grain-.5)*(1-smoothstep(.0006,.003,texel));
    half3 cool=half3(.26,.39,.62)*saturate(dot(n,normalize(half3(-.54,.51,.78))));
    half3 warm=half3(1,.57,.224);
    half3 fill=half3(.145,.163,.237)+cool*.72+spill;
    float3 lamp=float3(clamp(p.x,-.97,.97),.39,.84);
    float3 vent=float3(clamp(abs(p.x),.42,.97)*sign(p.x),-.27,1.01);
    half3 orange=practical(lamp-p,n,v,gloss,warm*1.55)
        +practical(vent-p,n,v,gloss,warm*1.6)
        +practical(float3(.55,.42,-1.98)-p,n,v,gloss,warm*1.7);
    half3 panel=practical(float3(clamp(p.x,-.93,.93),-.21,.31)-p,n,v,gloss,half3(.32,.56,.73));
    orange+=practical(float3(clamp(p.x,-.73,.73),.54,-.36)-p,n,v,gloss,warm*1.38);
    half3 c=base*(fill+_Lamp*(orange+half3(.28,.172,.092))+panel);
    // The deck brow shades the footwell. A narrow spill follows the sill.
    if(p.y<-.505 && p.z>.29){
        c*=.69;
        c+=_Lamp*warm*exp(-11*abs(p.y+.535)-5*abs(p.z-.50))*.36;
    }
    if(p.y<-.062 && p.z<-1.9 && p.x>.38){
        float2 books=(p.xz-float2(.728,-2.17))*float2(6,8);
        c*=1-.61*exp(-dot(books,books));
    }
    c+=rim*(half3(.12,.16,.23)+_Lamp*warm*.19)+.084*orange*_Lamp+.065*panel;
    return half4(GammaToLinearSpace(saturate(c)),1);
 }
 ENDCG
 } }
}
