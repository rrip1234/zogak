Shader "Custom/RedBlackSwap"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _ColorA ("Color A", Color) = (1, 0, 0, 1)
        _ColorB ("Color B", Color) = (0, 0, 0, 1)

        [Header(Threshold)]
        _ColorThreshold ("Color Threshold", Range(0.01, 0.5)) = 0.15
        _NoiseScale ("Noise Scale", Range(0, 50)) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _ColorA;
                half4  _ColorB;
                float  _ColorThreshold;
                float  _NoiseScale;
            CBUFFER_END

            // 글로벌 변수
            float4 _LinePointA;
            float4 _LinePointB;
            float  _SwapLeft;
            float  _SwapProgress;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half4  color       : COLOR;
            };

            float hash(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWS  = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color       = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                col *= IN.color;

                if (col.a < 0.01) discard;

                // R채널 기준으로 ColorA/ColorB 결정
                half4 result = col.r > col.b + _ColorThreshold ? _ColorA : _ColorB;
                result.a = col.a;

                // ── 직선 기준 판단 ────────────────────────────────
                float2 A = _LinePointA.xy;
                float2 B = _LinePointB.xy;
                float2 P = IN.positionWS.xy;

                float cross = (B.x - A.x) * (P.y - A.y)
                            - (B.y - A.y) * (P.x - A.x);

                bool inSwapZone = (_SwapLeft > 0.5) ? (cross > 0) : (cross < 0);

                if (inSwapZone)
                {
                    float noise = hash(IN.positionWS.xy * _NoiseScale);

                    if (noise < _SwapProgress)
                    {
                        result.rgb = col.r > col.b + _ColorThreshold ? _ColorB.rgb : _ColorA.rgb;
                    }
                }

                return result;
            }
            ENDHLSL
        }
    }
}