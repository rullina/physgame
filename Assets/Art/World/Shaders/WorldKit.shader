// The meadow's lighting (Assets/Alpine.shader) plus surface detail, so kit models sit beside the
// existing scenery. Vertex colour is linear albedo; alpha follows Alpine's modes (.55 matte).
// UV0 maps the detail image; UV1.x picks its channel and UV1.y sets the strength.
// ArtSource/World/preview/render.py mirrors this maths: change both together.
Shader "Meadow/WorldKit"
{
 Properties
 {
  _Detail("Surface detail (R wood, G stone, B metal, A fibre)", 2D) = "gray" {}
  _Bump("Bump depth (m)", Range(0, 0.05)) = 0.014
 }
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
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
   #include "Assets/ValleyInk.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Bump;
   CBUFFER_END
   struct In
   {
    float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; float2 s:TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct V
   {
    float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;
    float2 uv:TEXCOORD2; float2 s:TEXCOORD3;
   };
   V vert(In k)
   {
    UNITY_SETUP_INSTANCE_ID(k);
    V o; o.w=TransformObjectToWorld(k.p); o.p=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(k.n); o.c=k.c; o.uv=k.uv; o.s=k.s; return o;
   }
   half4 frag(V i) : SV_Target
   {
    float3 ray=i.w-_WorldSpaceCameraPos; float d=length(ray); ray/=max(.001,d);
    float3 n=normalize(i.n);
    int channel=(int)round(i.s.x);
    float4 map=SAMPLE_TEXTURE2D(_Detail,sampler_Detail,i.uv);
    float detail=channel==0?map.r:channel==1?map.g:channel==2?map.b:map.a;
    // Bump from screen-space derivatives, so meshes need no tangents.
    float h=(detail-.5)*i.s.y*_Bump;
    float3 px=ddx(i.w), py=ddy(i.w);
    float3 r1=cross(py,n), r2=cross(n,px);
    float det=dot(px,r1);
    float3 grad=sign(det)*(ddx(h)*r1+ddy(h)*r2);
    n=normalize(abs(det)*n-grad+n*1e-9);
    float3 albedo=i.c.rgb*lerp(1.0,detail*2.0,i.s.y);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float3 l=sun.direction;
    half lit=sun.shadowAttenuation;
    float3 ambient=lerp(float3(.235,.158,.143),float3(.435,.535,.839),saturate(n.y*.5+.5));
    float3 col=albedo*(ambient+float3(.945,.776,.525)*lit*saturate(dot(n,l)*1.1+.055));
    float3 half_=normalize(l-ray);
    if(channel==2) col+=float3(.16,.13,.09)*lit*pow(saturate(dot(n,half_)),40);
    float3 haze=float3(.62,.815,1);
    float mist=1-exp(-max(0,d-8)*.0067);
    col=lerp(col,lerp(float3(.302,.536,.9),haze,saturate((d-70)*.006)),mist);
    return half4(ValleyInk(col,i.w,n,0,1),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
