// SpriteBatch: draw a full square with Color.White. Only UVs are needed.
float3 uColor = float3(1.0, 0.12, 0.24);
float3 uSecondaryColor = float3(0.42, 0.12, 0.84);
float uLength = 1.0; // 0..1, radial extent of both arms, without rescaling the turns
float uTime = 0.0;   // seconds

float4 PixelShaderFunction(float2 uv : TEXCOORD0, float4 vertexColor : COLOR0) : COLOR0
{
    float2 p = uv * 2.0 - 1.0;
    float r = length(p);

    // A shifted logarithmic spiral has a finite angle at the origin.
    // Opposite directions on the same rotating axis trace the two arms.
    const float twist = 17.4;
    float angle = twist * log(1.0 + 2.5 * r) - 0.16;
    float2 axis = -float2(cos(angle), sin(angle));
    float along = dot(p, axis);
    float side = dot(p, float2(-axis.y, axis.x));
    float3 tint = along >= 0.0 ? uColor : uSecondaryColor;

    // Normalize the implicit curve by its gradient on the centerline.
    // This makes width and animated displacement act along the normal.
    float slope = twist * along / (0.4 + r);
    float invGradient = rsqrt(1.0 + slope * slope);
    float dist = side * invGradient;
    float armRadius = max(0.0, r + dist * slope * invGradient);
    float halfWidth = 0.10 * armRadius;
    float azimuth = atan2(p.y, p.x + 0.000001);
    float wave = sin(3.0 * azimuth + 10.0 * r - uTime * 2.6)
               + 0.45 * sin(5.0 * azimuth + 16.0 * r + uTime * 1.8);
    dist = abs(dist - halfWidth * 0.22 * wave);

    float aa = max(fwidth(dist) * 0.5, 0.0001);
    float core = 1.0 - smoothstep(halfWidth * 0.76 - aa, halfWidth + aa, dist);
    float glow = 1.0 - smoothstep(0.0, halfWidth * 1.85 + aa, dist);
    float coverage = core + (1.0 - core) * glow * 0.32;

    float progress = saturate(armRadius / max(0.96 * uLength, 0.0001));
    float fade = (1.0 - 0.55 * progress * progress) * (1.0 - smoothstep(0.7, 1.0, progress));
    // Fade the wider outer glow before it reaches the square boundary.
    fade *= 1.0 - smoothstep(0.92, 0.99, r);
    float alpha = coverage * fade * smoothstep(0.0, 0.025, r);
    return float4(tint * alpha, alpha) * vertexColor;
}

technique Technique1
{
    pass DreamTwistPass
    {
        PixelShader = compile ps_3_0 PixelShaderFunction();
    }
}
