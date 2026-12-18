Shader "Starling/Canopy" {
 Properties { _MainTex("Rime",2D)="white"{} }
 SubShader {Tags {"Queue"="Transparent+5"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 half3 _PlanetGlow;
 half _Frost,_Shade,_CabinLamp,_Mist;
 struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 view:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.view=normalize(ObjSpaceViewDir(v.vertex));
    return o;
 }
 half4 frag(Output i):SV_Target{
    float a=i.uv.x;
    half y=i.uv.y;
    half edge=min(y,1-y);
    half grain=tex2D(_MainTex,float2(a*1.13+(y>.5?.37:0),edge*1.96)).r;
    half frost=saturate((_Frost*(.18+.82*grain)-edge*3.2-.18)*2.45);
    half fog=saturate(1-edge*5)*(.05+.24*grain)*_Mist;
    // A faint second image of the recessed ceiling diffusers. Parallax
    // follows the actual eye, independently for the two stereo views.
    half lamp=abs(frac(a/.193+i.view.x*.24+.5)-.5);
    half light=(1-smoothstep(.19,.31,lamp))*(1-smoothstep(.0,.032,abs(y-.935+i.view.y*.04)))*_CabinLamp;
    half3 tint=lerp(half3(.34,.64,.91),half3(.9,.99,1),grain);
    half alpha=fog+.63*frost+.095*light;
    half3 rgb=lerp(tint,half3(1,.61,.24),.095*light/max(.001,alpha));
    // Sliding smoked laminate with a copper lower bead and a fine index.
    half d=y-(1.022-.562*_Shade);
    if(d>0){
        half band=smoothstep(.0,.008,d);
        half tick=(1-smoothstep(.012,.015,d))*step(.87,frac(a*17));
        rgb=lerp(half3(.64,.32,.12),half3(.009,.034,.056),band)+tick*.28;
        alpha=lerp(.92,.30+.39*saturate(d*2.6),band);
    }
    // Shallow reflection confined to the lower border of the glazing.
    half glint=smoothstep(.68,.98,1-y)*(.44+.56*grain);
    half gleam=.065*glint*saturate(dot(_PlanetGlow,half3(.4,.7,.4)));
    rgb=lerp(rgb,_PlanetGlow,gleam/max(.001,alpha+gleam));
    return half4(rgb,saturate(alpha+gleam));
 }
 ENDCG
 } }
}
