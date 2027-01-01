// Opaque painted panels. World units for flat surfaces, angular divisions for towers.
// The reference rasterizer calls these same functions on MainLevel's mesh buffers.
#ifndef SHARP_SHOOTER_ARENA_SURFACE
#define SHARP_SHOOTER_ARENA_SURFACE
struct ArenaSurface
{
    float3 paint;
    float3 normal;
    float gloss;
    float cavity;
    float steel;
    float trim;
};

float ArenaNoise(float3 p)
{
    float3 q = frac(p * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

ArenaSurface ArenaPrepare(float3 p, float3 local, float3 n, float3 albedo,
                          float tileSize, float seam, float gloss, float steel, float tower)
{
    ArenaSurface s;
    s.paint = albedo;
    s.normal = n;
    s.gloss = gloss;
    s.cavity = 1.0;
    s.steel = steel;
    s.trim = 0.0;
    // The existing stairs have a 30 cm rise. Keep a thin illuminated nosing
    // on each front face so the top steps remain readable from below.
    if (tower > 1.5 && abs(n.y) < 0.25)
    {
        float level = p.y / max(tileSize,0.1);
        float band = frac(level + 0.006);
        float w = max(0.001, fwidth(level));
        s.trim = smoothstep(0.912 - w*0.5, 0.912 + w*0.5, band);
        s.paint *= 0.56 + 0.60*band;
        return s;
    }
    if (seam <= 0.0) return s;

    // Pixel-filtered inset, with a bevel that responds to the scene lights.
    float3 an = abs(n);
    float3 u = an.x > an.z ? float3(0,0,1) : float3(1,0,0);
    float3 v = float3(0,1,0);
    if (an.y > max(an.x, an.z))
    {
        u = float3(1,0,0);
        v = float3(0,0,1);
    }
    float2 uv = float2(dot(p,u), dot(p,v)) / max(0.1,tileSize);
    if (tower > 0.5 && an.y < 0.5)
    {
        u = normalize(float3(-local.z,0,local.x));
        uv.x = atan2(local.z, local.x) * (16.0 / 6.2831853);
    }
    float2 signedCell = frac(uv + 0.5) - 0.5;
    float2 edge = abs(signedCell);
    float2 footprint = clamp(fwidth(uv),float2(0.0001,0.0001),float2(0.5,0.5));
    float2 width = float2(seam,seam);
    float2 coverage = saturate((width-edge)/footprint + 0.5)
                    - saturate((-width-edge)/footprint + 0.5);
    float inset = max(coverage.x,coverage.y);
    float2 slope = max(float2(0,0),1.0-abs(edge-width*1.52)/(width*0.96+footprint*0.45));
    slope *= sign(signedCell) * saturate(width*2.5/footprint);
    s.normal = normalize(n - (u*slope.x+v*slope.y)*0.32);
    float variation = ArenaNoise(float3(floor(uv),1.0))-0.5;
    s.cavity = 1.0 - inset*0.73;
    // Fine matte finish. Fade at distance to avoid a moving noise pattern.
    float fine = (ArenaNoise(floor(p*90.0))-0.5) * (1.0-smoothstep(0.005,0.03,max(footprint.x,footprint.y)));
    s.paint *= (1.0 + variation*0.036 + fine*0.044);
    s.gloss *= (1.0-inset*0.63);
    return s;
}

float3 ArenaAmbient(ArenaSurface s, float3 viewDir)
{
    float3 n = s.normal;
    float horizon = 1.0 - saturate(dot(n,viewDir));
    float3 room = float3(0.035,0.058,0.093) + float3(0.043,0.064,0.078)*n.y;
    float3 fill = max(room, float3(0.006,0.012,0.03));
    // Softbox reflection on upward-facing metal and at grazing angles.
    float edge = horizon*horizon*(0.04+1.60*s.steel*s.steel);
    float3 softbox = float3(0.58,0.78,1.0) * s.steel * (0.12+0.88*s.steel);
    float3 reflected = reflect(-viewDir,n);
    float catchLight = pow(saturate(reflected.y),6.0);
    float strip = pow(saturate(dot(reflected,normalize(float3(1.0,0.7,-0.18)))),24.0);
    float3 broad = (catchLight * 1.6 + strip*1.3) * softbox;
    float3 rim = float3(0.29,0.54,0.86)*edge * (1.0 - abs(n.y));
    float side = pow(saturate(1.0 - dot(n, viewDir)), 1.5);
    float rail = smoothstep(0.28,0.54,s.steel);
    float edgeKey = pow(saturate(dot(n, normalize(float3(0.12,0.76,-0.64)))),4.0);
    rim += float3(0.22,0.44,0.71) * (0.75+side) * edgeKey * (0.28+rail*0.7);
    float3 silver = softbox * (0.12+pow(saturate(n.y),3.0)*0.43);
    float3 base = s.paint * fill + rim + broad + silver;
    return base + s.trim*float3(0.40,0.68,1.04);
}

float3 ArenaDirect(ArenaSurface s, float3 viewDir, float3 lightDir, float3 radiance)
{
    float facing = saturate(dot(s.normal,lightDir));
    float3 h = normalize(lightDir+viewDir+float3(0,0.00001,0));
    float nDotH = saturate(dot(s.normal,h));
    float f = 1.0-saturate(dot(h,viewDir));
    float fresnel = 0.044 + 0.13*s.steel + 0.46*f*f*f*f;
    float power = 9.0 + s.gloss*s.gloss*98.0;
    float spec = pow(nDotH,power) * (1.4 + 6.8*s.gloss) * fresnel;
    float saturation = max(radiance.r,max(radiance.g,radiance.b)) - min(radiance.r,min(radiance.g,radiance.b));
    // Keep saturated moving lights local. Their cores and bloom stay untouched.
    float chromatic = smoothstep(0.54,0.94, saturation / max(0.001,max(radiance.r,max(radiance.g,radiance.b))));
    radiance *= lerp(1.0,0.48,chromatic);
    float3 diffuse = s.paint * (1.0 - 0.24*s.steel);
    float3 sheen = float3(0.77,0.91,1.0) * spec;
    return (diffuse + sheen) * radiance * facing;
}
#endif
