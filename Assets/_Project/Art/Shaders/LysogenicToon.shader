// The Lysogenic look (Phase 19.2): polished toon with real-feeling surfaces.
// - Banded light: a soft line between the lit colour and a tinted shadow colour, never pure black.
// - Backlit glow: warm light seems to shine through tissue from behind, strongest at the edges and in patches.
// - Wet highlight: a crisp gloss spot from the key light plus one that follows the camera, so wet things always read wet.
// - Cool fluid rim: the zone's fluid colour on the far edges of things, so moving characters separate from the walls.
// - Plum outline: an inverted-hull pass ("SRPDefaultUnlit"), constant on screen up close and thinner far away.
// - Wobble (optional keyword): soft things breathe in and out along their surface.
// Tissue materials (_ZoneTissue on) take their colours from the zone, set by ZoneLook as shader globals.
// Property names match URP Lit (_BaseColor, _BaseMap, _Smoothness, _Surface and the blend settings) so the game's
// scripts and the scene builder work with it unchanged.
Shader "Lysogenic/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base map", 2D) = "white" {}
        [MainColor] _BaseColor("Base colour", Color) = (1, 1, 1, 1)
        _ShadeColor("Shadow tint (multiplies the base)", Color) = (0.62, 0.48, 0.66, 1)
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
        _Smoothness("Smoothness (highlight size)", Range(0, 1)) = 0.5
        [Toggle] _ZoneTissue("Take colours from the zone's tissue", Float) = 0

        [Header(Light bands)]
        _RampOffset("Light and shadow line", Range(0, 1)) = 0.42
        _RampSoftness("Line softness", Range(0.01, 0.5)) = 0.14
        _WetStrength("Wet highlight", Range(0, 2)) = 0.7

        [Header(Glow)]
        _Backlight("Backlit glow", Range(0, 3)) = 0.6
        _RimPower("Glow edge width (higher is thinner)", Range(0.5, 8)) = 2.5
        _FluidRim("Cool fluid rim", Range(0, 2)) = 0.35
        _GlowPatches("Glow patches through tissue", Range(0, 2)) = 0
        _Fibres("Muscle stripes (the heart's walls)", Range(0, 1)) = 0
        _PatchScale("Patch size (higher is smaller)", Range(0.02, 2)) = 0.22

        [Header(Outline)]
        _OutlineColor("Outline colour", Color) = (0.141, 0.071, 0.180, 1)
        _OutlineWidth("Outline width (pixels at 1080p)", Range(0, 8)) = 2.5

        [Header(Wobble)]
        [Toggle(_WOBBLE)] _Wobble("Wobble", Float) = 0
        _WobbleAmp("Wobble depth", Range(0, 0.2)) = 0.025
        _WobbleFreq("Wobble ripples", Range(0.1, 12)) = 3
        _WobbleSpeed("Wobble speed", Range(0, 8)) = 1.6

        [HideInInspector] _Reach("Arms stretch along xyz by w (set by AgentLook)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Bulge("Side facing xyz swells by w (set by AgentLook)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Bristle("What stands proud grows by this share (set by AgentLook)", Float) = 0
        [HideInInspector] _Surface("__surface", Float) = 0
        [HideInInspector] _Blend("__blend", Float) = 0
        [HideInInspector] _SrcBlend("__src", Float) = 1
        [HideInInspector] _DstBlend("__dst", Float) = 0
        [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1
        [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0
        [HideInInspector] _ZWrite("__zw", Float) = 1
        [HideInInspector] _Cull("__cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma shader_feature_local _WOBBLE
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "LysogenicToon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionOS = LysoWobble(v.positionOS.xyz, v.normalOS);
                VertexPositionInputs pos = GetVertexPositionInputs(positionOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            // How much a light reaches this point, as a soft toon band (half-lambert so the shadow side isn't flat).
            half Band(half ndl)
            {
                return smoothstep(_RampOffset - _RampSoftness, _RampOffset + _RampSoftness, ndl * 0.5h + 0.5h);
            }

            half4 frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                bool tissue = _ZoneTissue > 0.5h;
                half3 lit = (tissue ? _LysoTissueLit.rgb : 1.0h) * _BaseColor.rgb * tex.rgb;
                half3 shade = tissue ? _LysoTissueShadow.rgb * _BaseColor.rgb * tex.rgb : lit * _ShadeColor.rgb;
                half alpha = _BaseColor.a * tex.a;

                float3 n = normalize(i.normalWS);
                n = frontFace ? n : -n;
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half ndv = saturate(dot(n, v));

                // Key light: banded diffuse plus a crisp wet spot.
                Light key = GetMainLight();
                half band = Band(dot(n, key.direction));
                half3 color = lerp(shade, lit, band) * key.color;
                half gloss = exp2(_Smoothness * 9.0h + 2.0h);
                half3 h = normalize(key.direction + v);
                half spec = pow(saturate(dot(n, h)), gloss) * band;
                half3 wet = smoothstep(0.45h, 0.55h, spec) * key.color;

                // A second wet spot from just above the camera, so gloss shows from every angle.
                float3 camUp = UNITY_MATRIX_V[1].xyz;
                half3 h2 = normalize(v + v + camUp * 1.4);
                half spec2 = pow(saturate(dot(n, h2)), gloss * 1.5h);
                wet += smoothstep(0.5h, 0.62h, spec2) * 0.6h;
                color += wet * _WetStrength * _Smoothness;

                // Point and spot lights, banded the same way.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                {
                    Light dl = GetAdditionalLight(li, i.positionWS);
                    color += lit * dl.color * Band(dot(n, dl.direction));
                }
                #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS);
                    color += lit * light.color * (light.distanceAttenuation * Band(dot(n, light.direction)));
                LIGHT_LOOP_END
                #endif

                // Soft ambient from the zone's trilight, so the shadow side still carries the fluid's colour.
                color += lit * SampleSH(n) * 0.2h;

                // Light through tissue: warm at the thin edges, where light from behind would pass to the eye, and in
                // slow patches across walls. Breath and heartbeat drive _LysoGlowPulse.
                half edge = pow(1.0h - ndv, _RimPower);
                half through = pow(saturate(dot(v, -(key.direction + n * 0.4))), 3.0h);
                half patches = 0.0h;
                if (_GlowPatches > 0.0h)
                {
                    float3 p = i.positionWS * _PatchScale;
                    // Muscle: the fine noise is drawn out into long bands that wander up and down, lighting the
                    // bands and darkening the grooves between them. The same two samples as everywhere else, so it costs no more.
                    float3 fine = p * 2.7;
                    if (_Fibres > 0.0h)
                    {
                        float3 w = i.positionWS;
                        fine = float3(w.x * 0.16, w.y * 1.5 + sin(w.x * 0.23 + w.z * 0.17) * 1.6, w.z * 0.16);
                    }
                    half detail = LysoNoise(fine);
                    color *= 1.0h + _Fibres * (smoothstep(0.32h, 0.62h, detail) * 0.75h - 0.25h);
                    half nse = LysoNoise(p + float3(0.0, _Time.y * 0.05, 0.0)) * 0.65h + detail * 0.35h;
                    patches = smoothstep(0.46h, 0.8h, nse) * _GlowPatches;
                }
                half pulse = _LysoGlowPulse > 0.0h ? _LysoGlowPulse : 1.0h;
                half glow;
                if (tissue)
                {
                    // Inside a tube nearly every wall is seen edge-on, so tissue glows in patches and straight
                    // through towards the light, never along its edges.
                    glow = (_Backlight * through + patches) * pulse;
                    // Light through flesh comes out deeper and more saturated than the surface, like a hand over a
                    // torch: the wall turns towards the zone's glow-through colour rather than getting whiter.
                    half3 transmitted = _LysoGlowThrough.rgb * 1.2h;
                    color = lerp(color, transmitted, saturate(glow) * 0.85h);
                }
                else
                {
                    // Characters get it as a soft warm rim on their own colour.
                    glow = _Backlight * (edge * 0.8h + through * 0.4h) * pulse;
                    color += _LysoBacklight.rgb * lit * glow * 0.6h;
                }

                // Cool fluid on the far rim, so characters stand off the warm walls.
                color += _LysoFluid.rgb * _FluidRim * pow(1.0h - ndv, 4.0h);

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                #if defined(_SURFACE_TYPE_TRANSPARENT)
                return half4(color, alpha);
                #else
                return half4(color, 1.0h);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _WOBBLE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "LysogenicToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogFactor : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionOS = LysoWobble(v.positionOS.xyz, v.normalOS);
                float4 cs = TransformObjectToHClip(positionOS);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(nCS);
                if (len > 1e-5 && _OutlineWidth > 0)
                {
                    // Pixel width scaled to the screen height (authored at 1080p), thinner with distance past 4 m.
                    float px = _OutlineWidth * (_ScreenParams.y / 1080.0) * clamp(4.0 / cs.w, 0.35, 1.0);
                    float2 offset = (nCS / len) * px * 2.0 / _ScreenParams.xy;
                    cs.xy += offset * cs.w;
                }
                o.positionCS = cs;
                o.fogFactor = ComputeFogFactor(cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 color = MixFog(_OutlineColor.rgb, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _WOBBLE
            #pragma multi_compile_instancing

            #include "LysogenicToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(LysoWobble(v.positionOS.xyz, v.normalOS));
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                return i.positionCS.z;
            }
            ENDHLSL
        }

        // Forward+ (the desktop renderer) fills the depth texture from this prepass, which depth of field reads.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _WOBBLE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #include "LysogenicToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(LysoWobble(v.positionOS.xyz, v.normalOS));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
                #else
                return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
