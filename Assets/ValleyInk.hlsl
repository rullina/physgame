#ifndef MEADOW_VALLEY_INK_INCLUDED
#define MEADOW_VALLEY_INK_INCLUDED
#include "Assets/RevealField.hlsl"

float4 _StudyFocus; // XYZ target, W transition
float4 _StudyPlayer; // XYZ torso, W radius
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
        float tone = lerp(.009 + .091*lit, .065 + .68*lit, weight*prop);
        if (sky > .5) tone *= .7;
        // Cut away only geometry in front of the subjects in the side projection.
        if (sky < .5 && _StudyFocus.w > .6)
        {
            float nearDepth = min(-TransformWorldToView(_StudyFocus.xyz).z,
                                  -TransformWorldToView(_StudyPlayer.xyz).z);
            float nearPlane = max(0.0, nearDepth-1.12)*smoothstep(.60,.98,_StudyFocus.w);
            clip(-TransformWorldToView(w).z - nearPlane);
        }
        col = lerp(col,tone.xxx,saturate(_StudyFocus.w));
    }
    return col;
}
#endif
