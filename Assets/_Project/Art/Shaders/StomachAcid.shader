// The surface of the stomach's acid (Phase 26.1), seen from above and below: slow ripples in two bands of green with a
// bright, broken rim to each ripple, and small bubbles coming up. Flat, see-through, no lighting.
Shader "Lysogenic/StomachAcid"
{
    Properties
    {
        [MainColor] _BaseColor("Acid", Color) = (0.62, 0.8, 0.16, 0.72)
        _DeepColor("Between the ripples", Color) = (0.36, 0.55, 0.1, 0.8)
        _LineColor("Ripple edge", Color) = (0.94, 1, 0.62, 0.9)
        _Scale("Ripples per metre", Range(0.05, 1)) = 0.22
        _Speed("Speed", Range(0, 2)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _LineColor;
                half _Scale;
                half _Speed;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.at = ws.xz;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float2 hash(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 p = i.at * _Scale;
                p += 0.35 * float2(sin(p.y * 1.7 + t), cos(p.x * 1.9 - t * 0.8));
                float h = sin(p.x * 2.1 + t) + sin(p.y * 2.7 - t * 1.3) + sin((p.x + p.y) * 1.6 + t * 0.7);
                float wide = fwidth(h) + 0.02;
                half4 c = lerp(_DeepColor, _BaseColor, smoothstep(-wide, wide, h));
                c = lerp(c, _LineColor, 1.0 - smoothstep(0.05, 0.05 + wide * 1.5, abs(h)));

                // Bubbles: one to a cell, each growing and popping in its own time.
                float2 cell = floor(i.at * 0.5), inCell = frac(i.at * 0.5) - 0.5;
                float2 r = hash(cell);
                float age = frac(_Time.y * (0.12 + 0.15 * r.x) + r.y);
                float d = length(inCell - (r - 0.5) * 0.6), size = 0.16 * age;
                float ring = 1.0 - smoothstep(0.015, 0.03 + fwidth(d), abs(d - size));
                c = lerp(c, _LineColor, ring * step(r.x, 0.6) * (1.0 - smoothstep(0.85, 1.0, age)));
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
