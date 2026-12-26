Shader "Ember/AshSweep"
{
 Properties { [HideInInspector] _BaseColor ("Interior", Color) = (0.09,0.58,0.68,0.025) }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
 Pass {
 Tags { "LightMode"="SRPDefaultUnlit" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 ZTest LEqual
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V { float4 pos:SV_POSITION; float2 xz:TEXCOORD0; };
 V vert(float3 p:POSITION) {
   V o; o.pos=TransformObjectToHClip(p); o.xz=p.xz; return o;
 }
 half4 frag(V i):SV_Target {
   float r=length(i.xz);
   float edge=smoothstep(.948,1.,r);
   float echo=1.-smoothstep(.002,.009,abs(r-.902));
   float a=.025+.07*smoothstep(.68,.98,r)+.45*edge+.16*echo;
   return half4(lerp(half3(.09,.58,.68),half3(.8,.98,1.),edge),a);
 }
 ENDHLSL
 }
 }
}
