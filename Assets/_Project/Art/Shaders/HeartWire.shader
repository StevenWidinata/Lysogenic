// The heart's wiring (Phase 25.5): pale strands that light up as the signal to beat runs along them.
// uv.x is when the signal gets there, as a share of a beat after it starts; uv.y goes round the strand.
// _LysoWire (set by HeartWiring): x = the heart's phase, y = how bright (0 on a skipped beat).
Shader "Lysogenic/HeartWire"
{
    Properties
    {
        [MainColor] _BaseColor("Strand", Color) = (0.93, 0.72, 0.5, 1)
        _GlowColor("Signal", Color) = (1, 0.83, 0.36, 1)
        _Tail("How long it stays lit, share of a beat", Range(0.02, 0.6)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GlowColor;
                half _Tail;
            CBUFFER_END
            float4 _LysoWire;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD2; half fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half ndv = saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                half3 color = _BaseColor.rgb * lerp(0.5h, 1.0h, smoothstep(0.25h, 0.6h, ndv));
                // Seconds don't matter here, only shares of a beat: it arrives sharply and fades.
                float since = frac(_LysoWire.x - i.uv.x + 1.0);
                half lit = smoothstep(0.0, 0.03, since) * saturate(1.0 - since / _Tail) * _LysoWire.y;
                color = lerp(color, _GlowColor.rgb * 1.35h, lit);
                return half4(MixFog(color, i.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GlowColor;
                half _Tail;
            CBUFFER_END
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
