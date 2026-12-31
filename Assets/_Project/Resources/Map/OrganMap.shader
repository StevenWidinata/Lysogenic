// The 3D map of an organ (Phase 38). The organ's walls face inwards, so seen from outside the near walls fall away and you
// look into it like a cut-open model. "Seen" places are drawn in the organ's own colours, the rest as blank paper, each with
// an ink line round it (the same walls pushed out a few pixels, behind). What you haven't found never covers what you have:
// it's kept in the far half of the depth range.
Shader "Lysogenic/OrganMap"
{
    Properties
    {
        _Flat("Flat colour (alpha: how much of it)", Color) = (0, 0, 0, 0)
        _Bright("Where you are now", Range(0, 1)) = 0
        _Push("Pushed out for the line, pixels", Range(0, 8)) = 0
        _Behind("Behind everything you've found", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Flat;
                half _Bright;
                float _Push;
                float _Behind;
            CBUFFER_END
            half4 _LysoTissueLit;
            half4 _LysoTissueShadow;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                float4 c = TransformWorldToHClip(o.positionWS);
                float back = 0.0;
                if (_Push > 0.0)
                {
                    // The walls' normals face in, so out is the other way.
                    float2 away = mul((float3x3)UNITY_MATRIX_VP, -o.normalWS).xy * _ScreenParams.xy;
                    c.xy += away / max(length(away), 1e-4) * _Push * 2.0 / _ScreenParams.xy * c.w;
                    back = 0.004;
                }
                #if UNITY_REVERSED_Z
                c.z = c.z * 0.5 + (1.0 - _Behind) * 0.5 * c.w - back * c.w;
                #else
                c.z = c.z * 0.5 + (_Behind - 0.5) * c.w + back * 2.0 * c.w;
                #endif
                o.positionCS = c;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Flat.a > 0.99h) return half4(_Flat.rgb, 1.0h);
                half3 n = normalize(i.normalWS);
                half ndv = abs(dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)));
                // Light from the upper left of the page, whichever way the map is turned: two soft bands.
                half3 nv = mul((float3x3)UNITY_MATRIX_V, n);
                half l = dot(nv, normalize(half3(-0.45h, 0.75h, 0.5h))) * 0.5h + 0.5h;
                half band = smoothstep(0.3h, 0.42h, l) * 0.6h + smoothstep(0.62h, 0.72h, l) * 0.4h;
                half3 color = lerp(_LysoTissueShadow.rgb, _LysoTissueLit.rgb, band);
                color = lerp(color, half3(1.0h, 0.72h, 0.2h), _Bright * 0.4h);
                color = lerp(color, _Flat.rgb * lerp(0.82h, 1.0h, band), _Flat.a);
                color *= lerp(0.55h, 1.0h, smoothstep(0.02h, 0.3h, ndv));
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
