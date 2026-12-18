Shader "Starling/Lights" {
 Properties { _Power("Brightness",Float)=1 _Jump("Transit",Float)=0 }
 SubShader {Tags {"Queue"="Transparent+2"} Pass {
 Blend One One Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 half _Power,_Jump,_Transit;
 struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    v.vertex.xy*=1+max(0,v.uv.x)*_Jump*.14;
    o.pos=UnityObjectToClipPos(v.vertex);
    if(_Transit>0){
        float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
        // Stretch star quads away from the flight axis in world space.
        float2 radial=p.xy/max(1,length(p.xy));
        p.xy+=radial*max(0,v.uv.x)*_Transit*length(p.xy)*.065;
        o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    }
    o.uv=v.uv;
    o.color=v.color;
    return o;
 }
 half4 frag(Output i):SV_Target {
    half d=dot(i.uv,i.uv);
    half mask=saturate(1-d);
    half f=lerp(mask*mask/(1+18*d),mask*mask*(.28+exp2(-d*13)*2.1),i.color.a);
    return half4(GammaToLinearSpace(saturate(i.color.rgb*f*_Power)),1);
 }
 ENDCG
 } }
}
