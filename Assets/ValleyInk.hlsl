#ifndef MEADOW_VALLEY_INK_INCLUDED
#define MEADOW_VALLEY_INK_INCLUDED
#include "Assets/RevealField.hlsl"

float _StudyFloor; // Lowest sampled ground for this side view
float4 _StudyFocus; // XYZ target, W transition
float4 _StudyPlayer; // XYZ torso, W radius
float4 _StudyPartner; // XYZ second release, W presence
float3 ValleyInk(float3 rgb, float3 w, float3 n, float sky, float prop)
{
    float3 col = rgb;
    [branch] if (_HallAmount > 0.0 && _TrailStart.w < 1.0)
        col = MeadowReveal(rgb,w,n,sky,prop);

    [branch] if (_StudyFocus.w > 0.0)
    {
        // Desaturate the actual scene before the screen-space drafting layer.
        // The player and the observed object stay silver against graphite.
        float3 focus = w - _StudyFocus.xyz;
        float3 body = w - _StudyPlayer.xyz;
        float lit = sqrt(saturate(dot(col, float3(.2126,.7152,.0722))));
        float weight = 1.0 - smoothstep(.94,1.34,length(focus));
        weight = max(weight,1.0 - smoothstep(.78,1.2,length(body*float3(1,.7,1))));
        if (_StudyPartner.w > 0)
            weight = max(weight,1.0 - smoothstep(.44,.67,length(w - _StudyPartner.xyz)));
        float tone = lerp(.009 + .091*lit, .065 + .68*lit, weight*prop);
        if (sky > .5) tone *= .7;
        // Suppress submerged scenery in the cutaway, without hiding a low moving prop.
        float ground = smoothstep(-.015, .12, w.y - _StudyFloor);
        float subject = weight * prop;
        tone = lerp(.019, tone, max(subject, ground));
        // Cut away only geometry in front of the subjects in the side projection.
        if (sky < .5 && _StudyFocus.w > .6)
        {
            float nearDepth = min(-TransformWorldToView(_StudyFocus.xyz).z,
                                  -TransformWorldToView(_StudyPlayer.xyz).z);
            if (_StudyPartner.w > 0)
                nearDepth = min(nearDepth, -TransformWorldToView(_StudyPartner.xyz).z);
            float nearPlane = max(0.0, nearDepth-1.12)*smoothstep(.72,.98,_StudyFocus.w);
            float3 pixel = TransformWorldToView(w);
            clip(-pixel.z - nearPlane);
            // The two subjects can be several metres apart in depth. Keep the farther
            // object visible even when foreground rocks overlap its projection.
            if (_StudyFocus.w > .95)
            {
                float3 target = TransformWorldToView(_StudyFocus.xyz);
                float limit = prop < .5 ? .12 : 1.15;
                // Leave room for the full outline of a barrel in the foreground.
                float radius = prop < .5 ? .67 : 1.05;
                if (pixel.z > target.z + limit && length(pixel.xy - target.xy) < radius) clip(-1);
                if (_StudyPartner.w > 0)
                {
                    float3 other = TransformWorldToView(_StudyPartner.xyz);
                    if (pixel.z > other.z + limit && length(pixel.xy - other.xy) < .52) clip(-1);
                }
            }
        }
        // Reach graphite before the near cut exposes the underside of the hills.
        float mixToStudy = smoothstep(.02, .71, _StudyFocus.w);
        col = lerp(col,tone.xxx,mixToStudy);
    }
    return col;
}
#endif
