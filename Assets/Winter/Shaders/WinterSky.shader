// Clear winter sky: deep blue overhead, pale at the horizon, a warm glow around the sun.
Shader "Meadow/WinterSky"
{
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct V { float4 p:SV_POSITION; float3 d:TEXCOORD0; };
   V vert(float4 p:POSITION)
   {
    V o; o.p=TransformObjectToHClip(p.xyz); o.d=p.xyz; return o;
   }
   half4 frag(V i) : SV_Target
   {
    float3 ray=normalize(i.d);
    float h=pow(saturate(ray.y*2.2+.04),.6);
    float3 sky=lerp(float3(.50,.70,.95),float3(.07,.25,.72),h);
    sky+=float3(.40,.24,.09)*pow(saturate(dot(ray,GetMainLight().direction)),8);
    return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
