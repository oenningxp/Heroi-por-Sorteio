// Água caindo / jato (fonte): faixas que escorrem no sentido do UV.y, transparente, sem esconder o verso.
Shader "Heroi/AguaCaindo"
{
    Properties
    {
        _Cor ("Cor", Color) = (0.6, 0.88, 1, 0.22)
        _Espuma ("Cor das faixas", Color) = (1, 1, 1, 0.9)
        _Velocidade ("Velocidade (UV/s)", Float) = 1.6
        _Faixas ("Faixas por volta", Float) = 46
        _Comprimento ("Repetições na queda", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor, _Espuma;
                float _Velocidade, _Faixas, _Comprimento;
            CBUFFER_END
            half _HeroiNoite;   // 0 = dia, 1 = noite (Clima.cs)
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half neblina : TEXCOORD1; };
            V vert(A a) { V v; v.pos = TransformObjectToHClip(a.pos.xyz); v.uv = a.uv; v.neblina = ComputeFogFactor(v.pos.z); return v; }
            float h1(float x) { return frac(sin(x * 127.1) * 43758.5); }
            half4 frag(V v) : SV_Target
            {
                float t = _Time.y * _Velocidade;
                float col = floor(v.uv.x * _Faixas);
                float vel = 0.75 + 0.5 * h1(col);
                float fase = h1(col + 17.3);
                float y = frac(v.uv.y * _Comprimento - t * vel + fase);
                float faixa = smoothstep(0.45, 0.6, y) * (1 - smoothstep(0.88, 0.95, y));
                float borda = frac(v.uv.x * _Faixas);
                faixa *= step(0.35, borda) * step(borda, 0.6);
                half4 c = _Cor;
                c.rgb = lerp(c.rgb, _Espuma.rgb, faixa * _Espuma.a);
                c.a = saturate(c.a + faixa * 0.45);
                // fica mais fino e claro no fim da queda (uv.y = 1 é o pé)
                c.a *= 1 - smoothstep(0.85, 1, v.uv.y) * 0.6;
                Light sol = GetMainLight();
                c.rgb *= 0.8 + 0.3 * saturate(sol.direction.y + 0.3);
                c.rgb *= lerp(half3(1, 1, 1), half3(0.3, 0.38, 0.62), _HeroiNoite);
                c.rgb = MixFog(c.rgb, v.neblina);
                return c;
            }
            ENDHLSL
        }
    }
}
