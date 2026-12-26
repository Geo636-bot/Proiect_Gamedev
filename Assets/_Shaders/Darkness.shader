// moving fog around the middle
Shader "Game/Darkness"
{
    Properties
    {
        _Color ("Inside", Color) = (0.02, 0.025, 0.04, 1)
        _RimColor ("Edge", Color) = (0.09, 0.10, 0.14, 1)
        _Softness ("Softness", Float) = 2.4
        _Swirl ("Swirl", Float) = 1.1
        _Speed ("Speed", Float) = 0.22
        _Slope ("Slope", Float) = 0.75
        _Radius ("Radius", Float) = 20
        [NoScaleOffset] _Edge ("Waves of the edge", 2D) = "black" {}
        _Hole ("Around the player (x, z, radius)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Edge);
            SAMPLER(sampler_Edge);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                float _Softness;
                float _Swirl;
                float _Speed;
                float _Slope;
                float _Radius;
                float4 _Hole;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x);
                return lerp(bottom, top, f.y);
            }

            // must match Darkness.Measure
            float DepthAt(float2 p)
            {
                float degrees = atan2(p.x, p.y) * 57.29578;
                float wave = SAMPLE_TEXTURE2D_LOD(_Edge, sampler_Edge, float2((degrees + 0.5) / 360.0, 0.5), 0).r;
                return length(p) - _Radius - wave;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float height = input.positionWS.y;
                float depth = DepthAt(input.positionWS.xz);
                if (_Hole.z > 0.0)
                {
                    depth = min(depth, length(input.positionWS.xz - _Hole.xy) - _Hole.z);
                }
                depth -= height * _Slope;
                clip(depth + _Swirl);

                float2 p = input.positionWS.xz * 0.3 + height * 0.45;
                float time = _Time.y * _Speed;
                float swirl = Noise(p + time) * 0.65 + Noise(p * 2.4 - time * 1.5) * 0.35;
                float cover = saturate((depth + (swirl - 0.5) * 2.0 * _Swirl) / _Softness);
                float inside = saturate(depth / (_Softness * 2.0));

                half3 color = lerp(_RimColor.rgb * (0.6 + 0.8 * swirl), _Color.rgb, inside);
                return half4(color, cover * cover * (3.0 - 2.0 * cover));
            }
            ENDHLSL
        }
    }
}
