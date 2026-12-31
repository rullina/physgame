Shader "Meadow/Alpine"
{
 Properties { [HideInInspector] _MeadowSight ("Sight target", Vector) = (0,0,0,0) }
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
   #include "Assets/ValleyInk.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _MeadowSight;
   CBUFFER_END
   struct In {float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR;};
   struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;};
   V vert(In k) {
    V o; o.w=TransformObjectToWorld(k.p);o.p=TransformWorldToHClip(o.w);
    o.c=k.c; o.n=TransformObjectToWorldNormal(k.n);return o;
   }
   half4 frag(V i) : SV_Target {
    float3 ray=i.w-_WorldSpaceCameraPos;float d=length(ray);ray/=max(.001,d);
    // Only the spruce renderer receives this property block.
    if(_MeadowSight.w > .5) {
      float visible=1;
      if(i.c.g > i.c.r) {
        float3 boom=_WorldSpaceCameraPos-_MeadowSight.xyz;
        float3 relative=i.w-_MeadowSight.xyz;
        float along=dot(relative,boom)/max(.01,dot(boom,boom));
        float width=length(relative-boom*along);
        visible=max(smoothstep(.97,1.62,width),smoothstep(.22,.84,-along*length(boom)));
        visible=min(visible,smoothstep(.35,1.05,d));
      }
      // A nearby trunk survives the study's depth cut. Project its foreground
      // fragments onto the torso plane as the lens blends to parallel rays.
      if(_StudyFocus.w > 0) {
        float3 torso=TransformWorldToView(_StudyPlayer.xyz);
        float3 spruce=TransformWorldToView(i.w);
        if(spruce.z > torso.z) {
          float torsoW=mul(UNITY_MATRIX_P,float4(torso,1)).w;
          float spruceW=mul(UNITY_MATRIX_P,float4(spruce,1)).w;
          float2 delta=spruce.xy*(torsoW/max(.001,spruceW))-torso.xy;
          delta.y=max(0,abs(delta.y)-.38);
          float cover=1-smoothstep(.52,.78,length(delta));
          visible=min(visible,1-cover*smoothstep(0,.2,_StudyFocus.w));
        }
      }
      float threshold=frac(52.982 * frac(dot(floor(i.p.xy),float2(.06711056,.00583715))));
      clip(visible-max(.001,threshold));
    }
    float3 n=normalize(i.n);
    float3 haze=float3(.62,.815,1);
    if(i.c.a<.05) {
      float h=pow(saturate(ray.y*2.46+.06),.6);
      float3 sky=lerp(float3(.67,.85,1),float3(.043,.29,.98),h);
      sky+=float3(.38,.25,.1)*pow(saturate(dot(ray,normalize(float3(.65,.46,.7)))),7);
      return half4(ValleyInk(sky,i.w,n,1,0),1);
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
    return half4(ValleyInk(col,i.w,n,0,step(.8,i.c.a)),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
