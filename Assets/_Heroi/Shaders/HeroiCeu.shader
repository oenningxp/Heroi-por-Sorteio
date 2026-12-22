// Céu degradê estilo anime: topo azul, horizonte claro e quente, sol com halo e nuvens suaves procedurais.
Shader "Heroi/Ceu"
{
    Properties
    {
        _CorTopo ("Topo", Color) = (0.30,0.56,0.86,1)
        _CorMeio ("Meio", Color) = (0.52,0.74,0.95,1)
        _CorHorizonte ("Horizonte", Color) = (0.88,0.91,0.92,1)
        _CorChao ("Abaixo do horizonte", Color) = (0.55,0.66,0.72,1)
        _CorSol ("Sol", Color) = (1,0.95,0.82,1)
        _TamSol ("Tamanho do sol", Range(0.0001,0.1)) = 0.0007
        _Halo ("Halo do sol", Range(0,2)) = 0.6
        _Nuvens ("Quantidade de nuvens", Range(0,1)) = 0.45
        _VelNuvens ("Velocidade das nuvens", Float) = 0.004
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 _CorTopo, _CorMeio, _CorHorizonte, _CorChao, _CorSol;
            half _TamSol, _Halo, _Nuvens, _VelNuvens;
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };
            V vert(A v) { V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.dir = v.positionOS.xyz; return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ruido(float2 p) {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * ruido(p); p *= 2.03; a *= 0.5; } return s; }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                half3 c;
                if (y > 0) {
                    c = lerp(_CorHorizonte.rgb, _CorMeio.rgb, smoothstep(0.0, 0.22, y));
                    c = lerp(c, _CorTopo.rgb, smoothstep(0.22, 0.85, y));
                } else {
                    c = lerp(_CorHorizonte.rgb, _CorChao.rgb, smoothstep(0.0, -0.15, y));
                }
                Light sol = GetMainLight();
                float ds = dot(d, sol.direction);
                c += _CorSol.rgb * (pow(saturate(ds), 64) * 0.7 + pow(saturate(ds), 900) * 0.8) * _Halo;
                c = lerp(c, _CorSol.rgb * 1.6, smoothstep(1 - _TamSol, 1 - _TamSol * 0.6, ds));
                if (y > 0.02) {
                    float2 uv = d.xz / (y + 0.25) * 1.6 + _Time.y * _VelNuvens * float2(1, 0.4);
                    float n = fbm(uv);
                    float m = smoothstep(1 - _Nuvens, 1 - _Nuvens + 0.18, n) * smoothstep(0.02, 0.2, y);
                    half3 nuvem = lerp(half3(0.86, 0.9, 0.98), half3(1, 1, 1), smoothstep(0.5, 0.9, n));
                    c = lerp(c, nuvem, m * 0.9);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
