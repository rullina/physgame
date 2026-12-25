// Flat color drawn over the scene, for the vector arrows and path dots.
// It sits in Resources so that player builds keep it.
Shader "Meadow/Arrow"
{
 Properties { _Color ("Color", Color) = (1,1,1,1) }
 SubShader
 {
  Tags {"Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   ZTest Always ZWrite Off Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Color;
   CBUFFER_END
   float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
   half4 frag() : SV_Target { return _Color; }
   ENDHLSL
  }
 }
}
