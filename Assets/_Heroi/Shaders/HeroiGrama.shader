// Grama instanciada (RenderMeshInstanced): lâminas com degradê da raiz à ponta, vento em ondas e sombra recebida.
Shader "Heroi/Grama"
{
    Properties
    {
        _CorRaiz ("Raiz", Color) = (0.20,0.38,0.20,1)
        _CorPonta ("Ponta", Color) = (0.56,0.74,0.36,1)
        _CorSeca ("Variação seca", Color) = (0.86,0.82,0.45,1)
        _ShadeColor ("Sombra", Color) = (0.55,0.62,0.78,1)
        _Vento ("Força do vento", Range(0,1)) = 0.35
        _VelVento ("Velocidade do vento", Float) = 1.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _CorRaiz, _CorPonta, _CorSeca, _ShadeColor;
            half _Vento, _VelVento;
        CBUFFER_END
        float3 Vento(float3 pWS, float altura)
        {
            float t = _Time.y * _VelVento;
            float onda = sin(pWS.x * 0.35 + t * 1.7) * 0.6 + sin(pWS.z * 0.28 + t * 1.1) * 0.4 + sin((pWS.x + pWS.z) * 1.7 + t * 4.0) * 0.15;
            float k = altura * altura * _Vento;
            return float3(onda * k * 0.55, -abs(onda) * k * 0.12, onda * k * 0.25);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float3 pWS:TEXCOORD0; half altura:TEXCOORD1; half var:TEXCOORD2; half fog:TEXCOORD3; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 pWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 raiz = TransformObjectToWorld(float3(0, 0, 0));
                o.altura = v.uv.y;
                pWS += Vento(raiz, v.uv.y);
                o.pWS = pWS;
                o.positionCS = TransformWorldToHClip(pWS);
                o.var = frac(sin(dot(raiz.xz, float2(12.9898, 78.233))) * 43758.5453);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 ponta = lerp(_CorPonta.rgb, _CorSeca.rgb, smoothstep(0.75, 1.0, i.var) * 0.7);
                half3 cor = lerp(_CorRaiz.rgb, ponta, smoothstep(0.0, 1.0, i.altura));
                Light l = GetMainLight(TransformWorldToShadowCoord(i.pWS));
                half luz = lerp(0.0, 1.0, l.shadowAttenuation);
                half3 c = lerp(cor * _ShadeColor.rgb, cor, luz) * l.color * 0.8;
                c += cor * SampleSH(half3(0, 1, 0)) * 0.3;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
