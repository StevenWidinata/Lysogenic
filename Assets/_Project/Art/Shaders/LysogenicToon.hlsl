// Lysogenic toon look, shared by every pass of Lysogenic/Toon.
// Zone colours come in as globals set by ZoneLook (World namespace), so one material looks right in every zone.
#ifndef LYSOGENIC_TOON_INCLUDED
#define LYSOGENIC_TOON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

// Same layout in every pass, so the SRP batcher can batch them.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _ShadeColor;
    half4 _EmissionColor;
    half4 _OutlineColor;
    half _Smoothness;
    half _ZoneTissue;
    half _RampOffset;
    half _RampSoftness;
    half _WetStrength;
    half _Backlight;
    half _RimPower;
    half _FluidRim;
    half _GlowPatches;
    half _Fibres;
    half _PatchScale;
    half _OutlineWidth;
    half _WobbleAmp;
    half _WobbleFreq;
    half _WobbleSpeed;
    half _Surface;
    float4 _Reach;
    float4 _Bulge;
    float _Bristle;
CBUFFER_END

// Set by ZoneLook. Defaults (lungs) are pushed before the first frame, so they are never black.
half4 _LysoTissueLit;
half4 _LysoTissueShadow;
half4 _LysoBacklight;
half4 _LysoGlowThrough;
half4 _LysoFluid;
half _LysoGlowPulse;

// The immune cells' bodies (20.4) are one mesh each; AgentLook moves parts of it through these two, in the model's own
// space (the round of the body is about 0.5 across the radius, arm tips about 0.75). Off (w = 0) for everything else.
// _Reach: the arms, and only them, stretch along xyz by w. _Bulge: the side facing xyz swells out by w.
// _Bristle: whatever stands proud of the round body grows by this share of its height, its foot staying put (the T
// cell's receptors; below 0 they lie flatter).
float3 LysoStretch(float3 p)
{
    float r = length(p);
    float arm = smoothstep(0.5, 0.78, r);
    float facing = dot(p / max(r, 1e-4), _Bulge.xyz);
    p += p / max(r, 1e-4) * (max(0.0, r - 0.44) * _Bristle);
    return p + _Reach.xyz * (_Reach.w * arm) + p / max(r, 1e-4) * (_Bulge.w * exp(-7.0 * (1.0 - facing)));
}

// Soft-body wobble: two slow waves across the object push its surface in and out along the normal.
float3 LysoWobble(float3 positionOS, float3 normalOS)
{
    positionOS = LysoStretch(positionOS);
#if defined(_WOBBLE)
    float3 origin = TransformObjectToWorld(float3(0, 0, 0));
    float phase = dot(origin, float3(0.37, 0.71, 0.53));
    float t = _Time.y * _WobbleSpeed;
    float w = sin(dot(positionOS, float3(1.7, 2.3, 1.1)) * _WobbleFreq + t + phase) * 0.6
            + sin(dot(positionOS, float3(-2.1, 1.3, 2.7)) * _WobbleFreq * 1.3 - t * 1.4 + phase) * 0.4;
    return positionOS + normalOS * (w * _WobbleAmp);
#else
    return positionOS;
#endif
}

// Cheap value noise for the glow that shows through tissue in patches, like light behind a hand.
float LysoHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float LysoNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(LysoHash(i + float3(0, 0, 0)), LysoHash(i + float3(1, 0, 0)), f.x),
                     lerp(LysoHash(i + float3(0, 1, 0)), LysoHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(LysoHash(i + float3(0, 0, 1)), LysoHash(i + float3(1, 0, 1)), f.x),
                     lerp(LysoHash(i + float3(0, 1, 1)), LysoHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

#endif
