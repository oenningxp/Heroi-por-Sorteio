// Água estilizada própria do Herói por Sorteio (URP): cor rasa/funda pela profundidade da cena,
// espuma na borda, ondinhas procedurais, brilho do sol e reflexo do céu nas bordas (fresnel).
Shader "Heroi/Agua"
{
    Properties
    {
        _Rasa ("Cor rasa", Color) = (0.45, 0.85, 0.95, 0.55)
        _Funda ("Cor funda", Color) = (0.12, 0.45, 0.7, 0.92)
        _Profundidade ("Profundidade (m)", Range(0.05, 10)) = 0.5
        _Espuma ("Cor da espuma", Color) = (1, 1, 1, 1)
        _EspumaLargura ("Largura da espuma (m)", Range(0.01, 2)) = 0.15
        _Ondas ("Escala das ondinhas", Float) = 2.5
        _Velocidade ("Velocidade", Range(0, 3)) = 0.6
        _Ceu ("Cor do céu refletido", Color) = (0.85, 0.93, 1, 1)
        _Brilho ("Brilho do sol", Range(0, 3)) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Rasa, _Funda, _Espuma, _Ceu;
                float _Profundidade, _EspumaLargura, _Ondas, _Velocidade, _Brilho;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 normal : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 mundo : TEXCOORD0; float4 tela : TEXCOORD1; };

            V vert(A a)
            {
                V v;
                v.mundo = TransformObjectToWorld(a.pos.xyz);
                v.pos = TransformWorldToHClip(v.mundo);
                v.tela = ComputeScreenPos(v.pos);
                return v;
            }

            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = dot(sin(i * float2(12.9898, 78.233)), 1) ;
                float h00 = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5);
                float h10 = frac(sin(dot(i + float2(1, 0), float2(127.1, 311.7))) * 43758.5);
                float h01 = frac(sin(dot(i + float2(0, 1), float2(127.1, 311.7))) * 43758.5);
                float h11 = frac(sin(dot(i + float2(1, 1), float2(127.1, 311.7))) * 43758.5);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(h00, h10, u.x), lerp(h01, h11, u.x), u.y);
            }

            half4 frag(V v) : SV_Target
            {
                float t = _Time.y * _Velocidade;
                float2 p = v.mundo.xz * _Ondas;
                // normal das ondinhas a partir de duas camadas de ruído andando em direções diferentes
                float e = 0.05;
                float h  = ruido(p + t) + ruido(p * 1.7 - t * 0.8);
                float hx = ruido(p + float2(e, 0) + t) + ruido((p + float2(e, 0)) * 1.7 - t * 0.8);
                float hz = ruido(p + float2(0, e) + t) + ruido((p + float2(0, e)) * 1.7 - t * 0.8);
                float3 n = normalize(float3((h - hx) * 2.5, 1, (h - hz) * 2.5));

                // profundidade da água até o fundo
                float2 uv = v.tela.xy / v.tela.w;
                float fundo = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float aqui = LinearEyeDepth(v.pos.z, _ZBufferParams);
                float prof = max(0, fundo - aqui);
                float k = saturate(prof / _Profundidade);
                half4 cor = lerp(_Rasa, _Funda, k);

                // reflexo do céu nas bordas e brilho do sol em degraus (toon)
                float3 olho = normalize(GetWorldSpaceViewDir(v.mundo));
                float fres = pow(1 - saturate(dot(n, olho)), 4);
                cor.rgb = lerp(cor.rgb, _Ceu.rgb, fres * 0.6);
                Light sol = GetMainLight();
                float spec = pow(saturate(dot(n, normalize(sol.direction + olho))), 120);
                cor.rgb += step(0.5, spec) * _Brilho * sol.color;

                // espuma: faixa perto da borda, recortada por ruído
                float esp = 1 - saturate(prof / _EspumaLargura);
                esp = step(0.45, esp * (0.6 + 0.6 * ruido(p * 3 + t * 1.5)));
                cor = lerp(cor, _Espuma, esp * _Espuma.a);
                cor.rgb *= 0.75 + 0.35 * saturate(sol.direction.y + 0.3);
                return cor;
            }
            ENDHLSL
        }
    }
}
