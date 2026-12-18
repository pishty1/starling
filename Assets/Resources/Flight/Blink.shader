Shader "Starling/Blink" {
 Properties { _Cover("Cover",Float)=0 }
 SubShader { Tags {"Queue"="Overlay"} Pass {
 ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO};
 half _Cover;
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    return o;
 }
 half4 frag(Output i):SV_Target {return half4(.006,.01,.028,_Cover);}
 ENDCG
 } }
}
