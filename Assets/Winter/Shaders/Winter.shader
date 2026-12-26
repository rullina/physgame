// The world kit's lighting (Assets/Art/World/Shaders/WorldKit.shader) with snow settling on upward
// faces and a thinner haze for a large map. tools/winter-map preview mirrors this maths.
Shader "Meadow/Winter"
{
 Properties
 {
  _Detail("Surface detail (R wood, G stone, B metal, A fibre)", 2D) = "gray" {}
  _Bump("Bump depth (m)", Range(0, 0.05)) = 0.014
  _Snow("Snow on upward faces", Range(0, 1)) = 0
  _Gloss("Ice shine", Range(0, 1)) = 0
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
   CBUFFER_START(UnityPerMaterial)
    float _Bump, _Snow, _Gloss;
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
    if(dot(n,ray)>0) n=-n; // Cull Off: light the side that is seen.
    int channel=(int)round(i.s.x);
    float4 map=SAMPLE_TEXTURE2D(_Detail,sampler_Detail,i.uv);
    float detail=channel==0?map.r:channel==1?map.g:channel==2?map.b:map.a;
    float snow=_Snow*smoothstep(.55,.75,n.y+(map.g-.5)*.35);
    float strength=lerp(i.s.y,.12,snow);
    // Bump from screen-space derivatives, so meshes need no tangents.
    float h=(detail-.5)*strength*_Bump;
    float3 px=ddx(i.w), py=ddy(i.w);
    float3 r1=cross(py,n), r2=cross(n,px);
    float det=dot(px,r1);
    float3 grad=sign(det)*(ddx(h)*r1+ddy(h)*r2);
    n=normalize(abs(det)*n-grad+n*1e-9);
    float3 albedo=lerp(i.c.rgb,float3(.78,.82,.88),snow)*lerp(1.0,detail*2.0,strength);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float3 l=sun.direction;
    half lit=sun.shadowAttenuation;
    float3 ambient=lerp(float3(.235,.158,.143),float3(.40,.50,.82),saturate(n.y*.5+.5));
    float3 col=albedo*(ambient+float3(.99,.76,.50)*lit*saturate(dot(n,l)*1.1+.055));
    float3 half_=normalize(l-ray);
    if(channel==2) col+=float3(.16,.13,.09)*lit*pow(saturate(dot(n,half_)),40);
    col+=_Gloss*(float3(.5,.42,.3)*lit*pow(saturate(dot(n,half_)),120)
                 +float3(.10,.22,.38)*pow(1-saturate(dot(-ray,n)),4));
    float mist=1-exp(-max(0,d-50)*.0012);
    col=lerp(col,float3(.40,.60,.93),mist);
    return half4(col,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
