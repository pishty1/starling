Shader "Starling/RingIce" {
 SubShader { Pass {
 Cull Back
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input {float4 vertex:POSITION; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; half3 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
   Output o;
   UNITY_SETUP_INSTANCE_ID(v);
   UNITY_INITIALIZE_OUTPUT(Output,o);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(v.vertex);
   o.color=GammaToLinearSpace(v.color.rgb);
   return o;
 }
 half4 frag(Output i):SV_Target{return half4(i.color,1);}
 ENDCG
 } }
}
