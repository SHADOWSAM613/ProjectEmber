Shader "Ember/RoadInk" {
 Properties {
  _Slate32("Slate",2D)="gray"{}
  _Mask32("Opera",2D)="white"{}
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="SRPDefaultUnlit" }
 Cull Off ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Slate32); SAMPLER(sampler_Slate32);
 TEXTURE2D(_Mask32); SAMPLER(sampler_Mask32);
 struct I { float3 pos:POSITION; float4 tint:COLOR; };
 struct O {float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
 O vert(I a){
  O o;o.p=TransformObjectToHClip(a.pos);o.c=a.tint;
  o.uv=a.tint.a<0.25?a.tint.rg:a.pos.xz/9.0;
  #if !defined(UNITY_COLORSPACE_GAMMA)
   o.c.rgb=pow(o.c.rgb,2.2);
  #endif
  return o;
 }
 half4 frag(O a):SV_Target{
  if(a.c.a<0.25){
   half4 head=SAMPLE_TEXTURE2D(_Mask32,sampler_Mask32,a.uv);
   clip(head.a-0.46h);
   return half4(head.rgb,1);
  }
  if(a.c.a<0.75){
   half3 stone=SAMPLE_TEXTURE2D(_Slate32,sampler_Slate32,a.uv).rgb;
   half l=dot(stone,half3(.23,.63,.14));
   #if defined(UNITY_COLORSPACE_GAMMA)
    half scale=clamp(l*3.9h,.48h,1.65h);
   #else
    half scale=clamp(l*17.8h,.22h,2.3h);
   #endif
   return half4(a.c.rgb*scale*.84h+stone*.16h,1);
  }
  return half4(a.c.rgb,1);
 }
 ENDHLSL
 }
 }
}
