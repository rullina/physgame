Shader "Meadow/Diagram"
{
 Properties { _Tint("Line tint", Color) = (1,1,1,1) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZTest LEqual ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Tint;
   CBUFFER_END
   struct Input { float3 positionOS : POSITION; half4 color : COLOR; };
   struct Varyings { float4 vertex : SV_POSITION; half4 color : COLOR; };
   Varyings vert(Input v)
   {
    Varyings o;
    o.vertex = TransformObjectToHClip(v.positionOS);
    o.color = v.color * _Tint;
    return o;
   }
   half4 frag(Varyings v) : SV_Target { return v.color; }
   ENDHLSL
  }
 }
}
