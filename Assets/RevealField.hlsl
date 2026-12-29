#ifndef MEADOW_REVEAL_FIELD_INCLUDED
#define MEADOW_REVEAL_FIELD_INCLUDED

// Fragment stage, after URP Core.hlsl and outside UnityPerMaterial.
// Set globals in world metres. Use the ball centre, not its ground-level pivot.
float4 _TrailStart; // xyz kick origin, w = -1 idle, 0 contact, 1 original scene
float4 _TrailBall;  // xyz current centre, w = radius (0 disables ball tint)
float _HallAmount;  // 0 bypass, 1 full effect

// Pass lit, fogged linear RGB, a unit world normal and 0/1 sky and prop flags.
// Call only for the monochrome opening and its transition.
float3 MeadowReveal(float3 rgb, float3 world, float3 normal, float isSky, float isProp)
{
    float amount = saturate(_HallAmount);
    float t = saturate(_TrailStart.w);
    float lightness = saturate(dot(rgb, float3(0.2126, 0.7152, 0.0722)));
    float3 view = _WorldSpaceCameraPos - world;
    float depth = max(length(view), 0.001);
    view /= depth;

    // Reveal the sky from the horizon up, independent of skybox size.
    if (isSky > 0.5)
    {
        float sky = 0.012 + 0.094 * lightness * lightness;
        float lift = 0.14 * saturate(-view.y * 1.6);
        float blue = smoothstep(0.67, 0.86, t - lift);
        return lerp(rgb, sky.xxx, amount * (1.0 - blue));
    }

    // One-metre grid. Integrate thin lines over the pixel footprint at grazing angles.
    float2 pixel = max(fwidth(world.xz), 0.0001);
    float2 cell = abs(frac(world.xz + 0.5) - 0.5);
    float2 ink = min(0.014 / pixel, saturate(0.5 + (0.007 - cell) / pixel));
    float floorMask = (1.0 - isProp) * smoothstep(0.83, 0.98, normal.y);
    floorMask *= 1.0 - smoothstep(6.0, 17.0, depth);
    floorMask *= 1.0 - smoothstep(0.55, 1.4, abs(world.y - _TrailStart.y));
    float graphite = 0.010 + 0.094 * lightness + 0.13 * max(ink.x, ink.y) * floorMask;
    float rim = 1.0 - saturate(abs(dot(view, normal)));
    float nearby = 1.0 - smoothstep(7.0, 22.0, depth);
    float chalk = 0.060 + 0.39 * lightness + 0.058 * saturate(normal.y) + 0.15 * rim * rim;
    float grey = lerp(graphite, chalk, isProp * nearby);
    // Reserve a clean, dark backdrop for the suspended diagrams.
    grey = lerp(grey, .021 + .028 * lightness, (1 - isProp) * smoothstep(6.0, 18.0, depth));
    float3 field = grey.xxx;
    [branch] if (_TrailStart.w >= 0.0)
    {
        // A narrow strip follows the ground even when the ball is airborne.
        float3 p = world - _TrailStart.xyz;
        float2 travel = _TrailBall.xz - _TrailStart.xz;
        float along = saturate(dot(p.xz, travel) / max(dot(travel, travel), 0.000001));
        float side = length(p.xz - travel * along);
        float bend = sin(dot(p.xz, float2(0.52, -0.39))) + 0.6 * sin(dot(p.xz, float2(0.34, 0.61)));
        float fringe = 0.095 * sin(dot(p.xz, float2(3.7, 2.3)) + bend);
        float width = 0.64 + 0.26 * smoothstep(0.0, 0.30, t) + 0.14 * bend + fringe;
        float trail = 1.0 - smoothstep(width - 0.12, width + 0.12, side);
        trail *= 1.0 - smoothstep(0.9, 2.4, abs(p.y));

        // Delay the broad front. Its 3D distance lets colour climb the trees.
        float u = saturate((t - 0.23) / 0.77);
        float radius = 9.0 * u * (1.0 + 2.0 * u) / max(1.0 - u, 0.05);
        float feather = 0.18 + 0.055 * radius;
        float front = radius + min(0.13 * radius, 0.95) * bend + fringe;
        float wave = 1.0 - smoothstep(front - feather, front + feather, length(p));
        float reveal = max(trail, wave);
        field = lerp(field, rgb, reveal);
        field += float3(0.085, 0.060, 0.012) * (4.0 * reveal * (1.0 - reveal));

        // Limit gold to the tracked prop. Restore its painted panels before bypass.
        float3 offset = world - _TrailBall.xyz;
        float limit = 1.035 * _TrailBall.w;
        if (isProp > 0.5 && limit > 0.0 && dot(offset, offset) <= limit * limit)
        {
            float sun = saturate(0.41 + 0.46 * normal.y + 0.47 * lightness);
            float3 gold = lerp(float3(0.30, 0.095, 0.004), float3(1.0, 0.78, 0.036), sun);
            gold += float3(0.02, 0.12, 0.33) * smoothstep(0.69, 1.0, lightness);
            field = lerp(gold, field, smoothstep(0.78, 1.0, t));
        }
    }
    return lerp(rgb, field, amount);
}

#endif
