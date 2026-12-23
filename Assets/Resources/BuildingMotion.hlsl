// Coordinates are in the local space of each KayKit model. Apply the same
// displacement to the surface and its outline. Previews have zero motion.
float AnimateBuilding(inout float3 p, float4 life)
{
    float time = _Time.y + life.z;
    if (life.x == 1) // Grove: each crown bends more than its trunk.
    {
        float wind = sin(time * 1.65 + p.z * 2.7 + p.x) + .35 * sin(time * 3.1 + p.x * 4);
        p.x += .048 * wind * life.y * max(0, p.y - .15);
    }
    if (life.x == 2) // Market: ripple the edge of the awning and lift the crates.
    {
        float cloth = smoothstep(.4, .47, p.y) * smoothstep(-.04, .035, p.z);
        p.y += .03 * cloth * life.y * sin(time * 3.3 + p.x * 5);
        if (p.y < .34 && (abs(p.x) > .52 || p.z > .1)) p.y += life.w * .045;
    }
    if (life.x == 3) // Field: the growing front sweeps from left to right.
    {
        float grown = smoothstep(0, .6, life.y - .2 * (p.x + 1));
        float tip = max(0, p.y - .25);
        p.x += .4 * tip * grown * sin(time * 2.5 + p.z * 5 + p.x * 2);
        p.y = p.y * lerp(.58, 1, grown) + tip * grown * .42;
        return 1 - grown;
    }
    return 0;
}
