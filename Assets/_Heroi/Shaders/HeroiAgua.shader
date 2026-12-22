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
        _Linhas ("Riscos de correnteza", Range(0, 1)) = 0.55
        _Mundo ("Plano do mundo (rios, lago e mar)", Float) = 0
        _Aneis ("Anéis (fonte)", Float) = 0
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Rasa, _Funda, _Espuma, _Ceu;
                float _Profundidade, _EspumaLargura, _Ondas, _Velocidade, _Brilho, _Linhas, _Mundo, _Aneis;
            CBUFFER_END

            half _HeroiNoite;   // 0 = dia, 1 = noite (Clima.cs)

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

            // sorteio por ponto da grade só com contas simples (o seno custa 4x mais e a água usa isto dezenas de vezes por pixel)
            float sorteio(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float h00 = sorteio(i), h10 = sorteio(i + float2(1, 0)), h01 = sorteio(i + float2(0, 1)), h11 = sorteio(i + float2(1, 1));
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(h00, h10, u.x), lerp(h01, h11, u.x), u.y);
            }

            // direção e velocidade da água (m/s) no plano do mundo: os dois rios correm ao longo do leito
            // (mesmas curvas do Terreno.cs), o mar manda ondas para a praia e o lago só deriva devagar
            float2 Fluxo(float2 w, out float rio, out float mar)
            {
                rio = 0; mar = 0;
                if (_Mundo < 0.5) return float2(0.10, 0.06);
                float fr = 1 - smoothstep(380, 440, abs(w.x));
                float z1 = 300 + 14 * sin(w.x / 55), z2 = 545 + 10 * sin(w.x / 45 + 1);
                float2 t1 = normalize(float2(1, 14.0 / 55 * cos(w.x / 55)));
                float2 t2 = normalize(float2(1, 10.0 / 45 * cos(w.x / 45 + 1)));
                float r1 = (1 - smoothstep(10, 17, abs(w.y - z1))) * fr;
                float r2 = (1 - smoothstep(9, 16, abs(w.y - z2))) * fr;
                rio = saturate(r1 + r2);
                mar = smoothstep(1170, 1260, w.x);
                float2 f = t1 * r1 * 1.8 + t2 * r2 * 1.5;
                f += float2(-0.7, 0.05) * mar;
                f += float2(0.12, 0.07) * (1 - rio) * (1 - mar);
                return f;
            }

            // padrão da água num ponto já deslocado pela correnteza: altura das ondinhas e riscos esticados no sentido do fluxo
            void Padrao(float2 q, float2 dir, float2 per, float ondas, out float h, out float risco)
            {
                float2 p = q * ondas;
                h = ruido(p) + ruido(p * 1.7 + 3.1);
                float2 r = float2(dot(q, dir) * 0.35, dot(q, per) * 2.4) * ondas;
                risco = ruido(r) * 0.65 + ruido(r * 2.3 + 7.7) * 0.35;
            }

            half4 frag(V v) : SV_Target
            {
                // câmera do minimapa (de cima, sem perspectiva): lá não há profundidade para medir, e o rio saía todo branco de espuma
                if (unity_OrthoParams.w > 0.5) return half4(lerp(_Rasa.rgb, _Funda.rgb, 0.45) * lerp(half3(1, 1, 1), half3(0.45, 0.52, 0.8), _HeroiNoite), 1);
                float t = _Time.y * _Velocidade;
                float2 w = v.mundo.xz;
                float rio, mar;
                float2 f = Fluxo(w, rio, mar);
                float vel = length(f);
                float2 dir = vel > 0.001 ? f / vel : float2(1, 0);
                float2 per = float2(-dir.y, dir.x);

                // correnteza em duas fases (sem esticar o desenho com o tempo)
                const float ciclo = 3.0;
                float f0 = frac(t / ciclo), f1 = frac(t / ciclo + 0.5);
                float peso = abs(f0 - 0.5) * 2;
                float2 o0 = f * f0 * ciclo, o1 = f * f1 * ciclo;
                float h0, h1, k0, k1, hx0, hx1, hz0, hz1, d0, d1;
                float e = 0.06;
                Padrao(w - o0, dir, per, _Ondas, h0, k0);
                Padrao(w - o1, dir, per, _Ondas, h1, k1);
                Padrao(w - o0 + float2(e, 0), dir, per, _Ondas, hx0, d0);
                Padrao(w - o1 + float2(e, 0), dir, per, _Ondas, hx1, d1);
                Padrao(w - o0 + float2(0, e), dir, per, _Ondas, hz0, d0);
                Padrao(w - o1 + float2(0, e), dir, per, _Ondas, hz1, d1);
                float h = lerp(h0, h1, peso), hx = lerp(hx0, hx1, peso), hz = lerp(hz0, hz1, peso);
                float risco = lerp(k0, k1, peso);
                // ondinhas que se mexem no lugar (água parada também brilha)
                float vivo = ruido(w * _Ondas * 1.3 + float2(t * 0.7, -t * 0.5));
                h += vivo * 0.6;
                float3 n = normalize(float3((h - hx) * 1.2, 1, (h - hz) * 1.2));

                // profundidade da água até o fundo
                float2 uv = v.tela.xy / v.tela.w;
                float fundo = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float aqui = LinearEyeDepth(v.pos.z, _ZBufferParams);
                float prof = max(0, fundo - aqui);
                float kp = saturate(prof / _Profundidade);
                half4 cor = lerp(_Rasa, _Funda, kp);

                // faixas toon de luz e sombra das ondinhas
                cor.rgb *= 0.95 + 0.1 * step(0.55, h * 0.5);

                // reflexo do céu nas bordas e brilho do sol em degraus (toon)
                float3 olho = normalize(GetWorldSpaceViewDir(v.mundo));
                float fres = pow(1 - saturate(dot(n, olho)), 4);
                cor.rgb = lerp(cor.rgb, _Ceu.rgb, fres * 0.35);
                Light sol = GetMainLight();
                float spec = pow(saturate(dot(n, normalize(sol.direction + olho))), 120);
                cor.rgb += step(0.5, spec) * _Brilho * sol.color;

                // riscos brancos de correnteza (mais fortes no rio, ondas no mar)
                float forca = _Linhas * saturate(0.35 + rio * 0.9 + mar * 0.15);
                float linha = step(0.80 - 0.06 * rio, risco) * forca;
                cor.rgb = lerp(cor.rgb, _Espuma.rgb, linha * 0.6);
                // mar: faixas de onda chegando na praia
                if (mar > 0.01)
                {
                    // faixas finas, quebradas por ruído e mais fortes só perto da praia (antes ficavam listras duras no mar todo)
                    float fase = frac(w.x * 0.045 + t * 0.22 + ruido(w * 0.04) * 1.1);
                    float onda = smoothstep(0.955, 0.975, fase) * (1 - smoothstep(0.985, 1.0, fase));
                    onda *= step(0.45, ruido(w * 0.18 + float2(t * 0.3, 0)));
                    float praia = 1 - smoothstep(1260, 1420, w.x);
                    cor.rgb = lerp(cor.rgb, _Espuma.rgb, onda * mar * lerp(0.08, 0.3, praia));
                }
                // fonte: anéis saindo do centro
                if (_Aneis > 0.5)
                {
                    float3 c = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                    float r = distance(w, c.xz);
                    float anel = step(0.88, frac(r * 1.8 - t * 1.6 + ruido(w * 3) * 0.15));
                    cor.rgb = lerp(cor.rgb, _Espuma.rgb, anel * 0.6 * (1 - smoothstep(0.4, 2.3, r)));
                }

                // espuma: faixa perto da borda, recortada por ruído
                float esp = 1 - saturate(prof / _EspumaLargura);
                esp = step(0.45, esp * (0.6 + 0.6 * ruido(w * _Ondas * 3 + t * 1.5)));
                cor = lerp(cor, _Espuma, esp * _Espuma.a);
                cor.rgb *= 0.75 + 0.35 * saturate(sol.direction.y + 0.3);
                cor.rgb *= lerp(half3(1, 1, 1), half3(0.22, 0.3, 0.55), _HeroiNoite);   // à noite a água escurece junto com o resto (antes ela brilhava sozinha)
                cor.rgb = MixFog(cor.rgb, ComputeFogFactorZ0ToFar(max(aqui - _ProjectionParams.y, 0)));   // e some na neblina como o chão
                return cor;
            }
            ENDHLSL
        }
    }
}
