Shader "Meadow/Alpine"
{
 SubShader
 {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct In {float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR;};
   struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;};
   V vert(In k) {
    V o; o.w=TransformObjectToWorld(k.p);o.p=TransformWorldToHClip(o.w);
    o.c=k.c; o.n=TransformObjectToWorldNormal(k.n);return o;
   }
   half4 frag(V i) : SV_Target {
    float3 ray=i.w-_WorldSpaceCameraPos;float d=length(ray);ray/=max(.001,d);
    float3 n=normalize(i.n);
    float3 haze=float3(.62,.815,1);
    if(i.c.a<.05) {
      float h=pow(saturate(ray.y*2.46+.06),.6);
      float3 sky=lerp(float3(.67,.85,1),float3(.043,.29,.98),h);
      sky+=float3(.38,.25,.1)*pow(saturate(dot(ray,normalize(float3(.65,.46,.7)))),7);
      return half4(sky,1);
    }
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float3 l=sun.direction;
    half ao=sun.shadowAttenuation;
    float3 ambient=lerp(float3(.235,.158,.143),float3(.435,.535,.839),saturate(n.y*.5+.5));
    float3 col=i.c.rgb*(ambient+float3(.945,.776,.525)*ao*saturate(dot(n,l)*1.1+.055));
    if(i.c.a<.35) col=i.c.rgb;
    if(i.c.a>.8){
      float rim=pow(1-saturate(dot(-ray,n)),3);
      col+=float3(.29,.18,.065)*rim*saturate(dot(n,l)+.2)*ao;
      col+=.045*ao*pow(saturate(dot(n,normalize(l-ray))),18);
    }
    float mist=1-exp(-max(0,d-8)*.0067);
    col=lerp(col,lerp(float3(.302,.536,.9),haze,saturate((d-70)*.006)),mist);
    return half4(col,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
