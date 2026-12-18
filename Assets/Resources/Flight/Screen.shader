Shader "Starling/Screen" {
 Properties { _MainTex("Type",2D)="white"{} }
 SubShader { Tags {"Queue"="Transparent+10"} Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    o.color=half4(GammaToLinearSpace(v.color.rgb),v.color.a);
    return o;
 }
 half4 frag(Output i):SV_Target {return tex2D(_MainTex,i.uv)*i.color;}
 ENDCG
 } }
}
