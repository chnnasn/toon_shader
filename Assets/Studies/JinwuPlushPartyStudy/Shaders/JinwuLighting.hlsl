#ifndef JINWU_PLUSH_PARTY_INCLUDED
#define JINWU_PLUSH_PARTY_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

void JinwuShell_float(float3 PositionOS, float3 NormalOS, float Layer, float Length, out float3 Position)
{
    Position = PositionOS + normalize(NormalOS) * (Layer * Length);
}

void JinwuLight_float(float3 PositionWS, float3 NormalWS, float3 ViewWS, float2 UV,
    float4 PackedNormal, float NormalStrength, float4 PropertyMask, UnityTexture2D Detail,
    float Mode, float4 HeadForward, out float2 RampUV, out float3 Normal, out float3 LightDir,
    out float3 Radiance, out float Lit)
{
    Normal = normalize(NormalWS);
    // The PC textures store tangent-space X in alpha and Y in green (DXT5nm).
    float2 xy = (PackedNormal.ag * 2.0 - 1.0) * NormalStrength;
    float3 dp1 = ddx(PositionWS), dp2 = ddy(PositionWS);
    float2 duv1 = ddx(UV), duv2 = ddy(UV);
    float3 p1 = cross(dp2, Normal), p2 = cross(Normal, dp1);
    float3 t = p1 * duv1.x + p2 * duv2.x, b = p1 * duv1.y + p2 * duv2.y;
    float invScale = rsqrt(max(1e-12, max(dot(t,t), dot(b,b))));
    Normal = normalize(Normal * sqrt(saturate(1.0 - dot(xy,xy))) + (t * xy.x + b * xy.y) * invScale);
    if (dot(Normal, ViewWS) < 0) Normal = -Normal;
    LightDir = normalize(float3(-0.4, 0.65, 0.6));
    Radiance = 1.0;
    #ifndef SHADERGRAPH_PREVIEW
        Light key = GetMainLight();
        LightDir = key.direction;
        Radiance = key.color;
    #endif
    Lit = saturate(dot(Normal, LightDir) * 0.5 + 0.5);
    if (Mode == 1)
    {
        float2 forward = normalize(HeadForward.xz + float2(0, 1e-5));
        float2 light = normalize(LightDir.xz + float2(0, 1e-5));
        float side = dot(float2(forward.y, -forward.x), light);
        float2 sdfUV = float2(side < 0 ? 1 - UV.x : UV.x, UV.y);
        float sdf = SAMPLE_TEXTURE2D(Detail.tex, Detail.samplerstate, sdfUV).r;
        float border = 0.5 - 0.5 * dot(forward, light);
        Lit = lerp(0.34, 0.93, smoothstep(border - 0.035, border + 0.035, sdf));
    }
    // The multi-row atlases encode a material group in the alpha of the property map.
    float row = (floor(saturate(PropertyMask.a) * 4.999) * 4.0 + 1.5) / 20.0;
    RampUV = float2(lerp(0.02, 0.98, Lit), (Mode == 2 || Mode == 3) ? 0.5 : row);
}

void JinwuFinish_float(float4 Base, float3 Ramp, float4 RMO, float3 Normal, float3 ViewWS,
    float3 LightDir, float3 Radiance, float Lit, float2 UV, float Mode, UnityTexture2D Detail,
    UnityTexture2D Accent, UnityTexture2D RimMask, UnityTextureCube Reflection,
    float ReflectionWeight, float Specular, float RampWeight, float4 StockingCenter,
    float4 StockingEdge, float Shell, out float3 Color)
{
    float3 V = normalize(ViewWS), H = normalize(V + LightDir);
    float edge = pow(1.0 - saturate(dot(Normal, V)), 2.7);
    float band = smoothstep(0.43, 0.55, Lit);
    float3 diffuse = lerp(float3(0.70, 0.66, 0.73), 1.0, band);
    diffuse *= lerp(1.0, max(Ramp, 0.22), RampWeight);
    Color = Base.rgb * diffuse * lerp(float3(1,1,1), Radiance, 0.52);
    float highlight = pow(saturate(dot(Normal, H)), lerp(16.0, 75.0, 1.0 - RMO.r));
    Color += highlight * Specular * (0.20 + 0.80 * RMO.g);
    float rimMask = SAMPLE_TEXTURE2D(RimMask.tex, RimMask.samplerstate, UV).r;
    Color += Base.rgb * edge * (0.055 + 0.075 * rimMask);
    if (Mode == 2)
    {
        float stripe = SAMPLE_TEXTURE2D(Detail.tex, Detail.samplerstate, UV).r;
        float accent = SAMPLE_TEXTURE2D(Accent.tex, Accent.samplerstate, UV).r;
        float3 strand = cross(Normal, cross(float3(0, 1, 0), Normal));
        float along = dot(strand * rsqrt(max(dot(strand, strand), 1e-5)), H);
        float sheen = pow(saturate(1.0 - along * along), 9.0);
        Color += Base.rgb * (stripe * band * (0.09 + 0.25 * sheen) + 0.07 * accent);
    }
    if (Mode == 3) Color *= lerp(0.92, 1.12, Shell) + 0.13 * edge;
    if (Mode == 4) Color *= lerp(StockingCenter.rgb, StockingEdge.rgb, edge);
    if (Mode == 5)
    {
        float2 eyeUV = saturate(0.5 + 0.5 * mul((float3x3)UNITY_MATRIX_V, Normal).xy);
        float3 matcap = SAMPLE_TEXTURE2D(Accent.tex, Accent.samplerstate, eyeUV).rgb;
        Color = Base.rgb * lerp(0.88, 1.08, Lit) + matcap * 0.14;
    }
    if (Mode == 6) Color = float3(1.0, 0.97, 0.90);
    if (ReflectionWeight > 0)
    {
        float3 reflected = SAMPLE_TEXTURECUBE_LOD(Reflection.tex, Reflection.samplerstate, reflect(-V, Normal), 3).rgb;
        Color += reflected * ReflectionWeight * (0.06 + 0.40 * edge);
    }
}

void JinwuCoverage_float(float BaseAlpha, float2 UV, float Mode, float Shell, float FurGrowth,
    UnityTexture2D Pattern, float4 PatternST, out float Alpha)
{
    Alpha = BaseAlpha;
    if (Mode == 3)
    {
        float2 furUV = UV * PatternST.xy + PatternST.zw;
        float density = SAMPLE_TEXTURE2D(Pattern.tex, Pattern.samplerstate, furUV).g;
        Alpha = Shell <= 0.0 ? 1.0 : saturate((density - lerp(0.12, 0.91, Shell) + 0.10 * FurGrowth) * 8.0 + 0.5);
    }
    if (Mode == 6)
    {
        float4 spark = SAMPLE_TEXTURE2D(Pattern.tex, Pattern.samplerstate, UV * PatternST.xy + PatternST.zw);
        // Green and blue isolate the catchlights. Alpha is the broad band mask.
        Alpha = saturate(max(spark.g, spark.b) * 0.92);
    }
}
#endif
