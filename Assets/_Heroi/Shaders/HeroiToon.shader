// Herói por Sorteio — shader toon do cenário (URP, Forward/Forward+).
// Rampa de luz em 2 faixas com sombra tingida (nunca preta), rim light, cor por vértice opcional,
// névoa da URP e contorno por casco invertido (passe SRPDefaultUnlit).
Shader "Heroi/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor", Color) = (1,1,1,1)
        _ShadeColor ("Cor da sombra", Color) = (0.62,0.6,0.78,1)
        _Faixa ("Limite da sombra", Range(-1,1)) = 0.05
        _Suave ("Suavidade da borda", Range(0.001,0.3)) = 0.04
        _RimColor ("Cor do contorno de luz", Color) = (1,0.96,0.88,1)
        _RimForca ("Força do rim", Range(0,1)) = 0.18
        _UsarVertCor ("Usar cor dos vértices", Float) = 0
        _Cutoff ("Recorte alfa", Range(0,1)) = 0.0
        _OutlineColor ("Cor do contorno", Color) = (0.22,0.18,0.24,1)
        _OutlineWidth ("Largura do contorno", Range(0,4)) = 1.0
        _TingirCor ("Tingir para", Color) = (1,1,1,1)
        _Tingir ("Quanto tingir", Range(0,1)) = 0
        _NormalFofa ("Normais fofas (folhagem)", Range(0,1)) = 0
        _FofaPronta ("Normal fofa já gravada na malha", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _VersoEscuro ("Verso escuro (dentro das casas)", Range(0, 1)) = 0
        [Toggle] _Emissao ("Brilha (emissão)", Float) = 0
        _EmissaoCor ("Cor da emissão", Color) = (0,0,0,1)
        _EmissaoTex ("Emissão com a cor da textura", Range(0,1)) = 0
        _Caixa ("Textura na medida da peça (caixas e postes)", Float) = 0
        _CaixaMetros ("Metros por repetição da textura", Float) = 2
        [HDR] _NoiteCor ("Luz acesa à noite (janelas)", Color) = (0,0,0,0)
        _NoiteEscurece ("Escurece à noite (céu na janela)", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #pragma shader_feature_local_fragment _ _RECORTE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _Faixa;
            half _Suave;
            half4 _RimColor;
            half _RimForca;
            half _UsarVertCor;
            half _Cutoff;
            half4 _OutlineColor;
            half _OutlineWidth;
            half _Emissao;
            half4 _EmissaoCor;
            half _EmissaoTex;
            half _NormalFofa, _FofaPronta;
            half _Cull, _VersoEscuro;
            half4 _TingirCor;
            half _Tingir;
            half _Caixa;
            float _CaixaMetros;
            half4 _NoiteCor;
            half _NoiteEscurece;
        CBUFFER_END
        half _HeroiNoite;   // 0 = dia, 1 = noite (Clima.cs)
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        // recorte alfa só em quem tem (folhas, trigo): nos opacos o "clip" impedia a placa de descartar cedo o que está escondido
        #if defined(_RECORTE)
            #define RECORTAR(a) clip((a) - _Cutoff);
        #else
            #define RECORTAR(a)
        #endif
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings {
                float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1;
                half3 normalWS:TEXCOORD2; half4 color:TEXCOORD3; half fog:TEXCOORD4;
                float3 posPeca:TEXCOORD5; half3 norPeca:TEXCOORD6; nointerpolation half3 tamPeca:TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                float3 esf = normalize(p.positionWS - centro + float3(0, 0.001, 0));
                o.normalWS = normalize(lerp(nWS, esf, _NormalFofa * (1 - _FofaPronta)));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                // medida real da peça: a textura não estica quando a caixa é comprida
                float4x4 M = GetObjectToWorldMatrix();
                float3 tam = float3(length(M._m00_m10_m20), length(M._m01_m11_m21), length(M._m02_m12_m22));
                o.posPeca = v.positionOS.xyz * tam; o.norPeca = v.normalOS; o.tamPeca = tam;
                return o;
            }

            // projeta a textura pela face virada para fora, com o veio (U) ao longo do lado mais comprido
            float2 UvPeca(float3 p, half3 n, half3 tam)
            {
                half3 a = abs(n);
                float2 uv;
                if (a.y >= a.x && a.y >= a.z) uv = tam.x >= tam.z ? p.xz : p.zx;
                else if (a.x >= a.z) uv = tam.y > tam.z * 1.2 ? p.yz : p.zy;
                else uv = tam.y > tam.x * 1.2 ? p.yx : p.xy;
                return uv / max(0.01, _CaixaMetros);
            }

            half Faixa(half ndl) { return smoothstep(_Faixa - _Suave, _Faixa + _Suave, ndl); }

            half4 frag(Varyings i, bool frente : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 uv = _Caixa > 0.5 ? UvPeca(i.posPeca, i.norPeca, i.tamPeca) : i.uv;
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                albedo *= lerp(half3(1,1,1), i.color.rgb, _UsarVertCor);
                half lum = dot(albedo, half3(0.299, 0.587, 0.114));
                albedo = lerp(albedo, lum * _TingirCor.rgb * 1.8, _Tingir);
                albedo *= lerp(half3(1,1,1), half3(0.12, 0.16, 0.36), _HeroiNoite * _NoiteEscurece);
                RECORTAR(tex.a * _BaseColor.a)
                // casa vista por dentro (pelo frontão ou por uma fresta): madeira escura, sem sol, em vez de sumir e mostrar o outro lado
                half dentro = frente ? 0 : _VersoEscuro * (1 - saturate((tex.g - max(tex.r, tex.b)) * 14));   // folha é folha dos dois lados
                albedo = lerp(albedo, (lum * 0.22 + 0.05) * half3(1.0, 0.72, 0.5), dentro);

                half3 n = normalize(i.normalWS) * (frente ? 1 : -1);
                if (_NormalFofa > 0.5) n = normalize(i.normalWS);
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light luz = GetMainLight(sc);
                half ndl = dot(n, luz.direction);
                half luzLado = Faixa(ndl) * luz.shadowAttenuation * (1 - dentro);
                // sombra tingida + luz ambiente (o gradiente do céu dá o "rebote")
                half3 amb = SampleSH(n);
                half3 sombra = albedo * _ShadeColor.rgb;
                half3 cor = lerp(sombra, albedo, luzLado) * luz.color * 0.82;
                cor += albedo * amb * 0.32;

                #if defined(_ADDITIONAL_LIGHTS)
                uint qtd = GetAdditionalLightsCount();
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                LIGHT_LOOP_BEGIN(qtd)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));   // com a máscara vem a sombra das lâmpadas
                    half k = Faixa(dot(n, l.direction)) * l.distanceAttenuation * l.shadowAttenuation;
                    cor += albedo * l.color * k;
                LIGHT_LOOP_END
                #endif

                // rim light do lado da luz
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half rim = pow(saturate(1.0 - dot(n, v)), 4.0) * saturate(ndl * 0.5 + 0.5);
                cor += _RimColor.rgb * rim * _RimForca * (1 - dentro);
                cor += _EmissaoCor.rgb * _Emissao * lerp(half3(1,1,1), albedo, _EmissaoTex);

                cor += _NoiteCor.rgb * albedo * albedo * _HeroiNoite;   // o vidro claro acende, o caixilho escuro não
                cor = MixFog(cor, i.fog);
                return half4(cor, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Contorno"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; half fog:TEXCOORD0; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                if (_OutlineWidth < 0.01) { o.positionCS = float4(2, 2, 2, 1); o.fog = 0; return o; }   // sem contorno: a malha toda cai fora da tela
                float4 cs = TransformObjectToHClip(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = normalize(mul((float3x3)UNITY_MATRIX_VP, nWS).xy);
                // largura em pixels, quase constante com a distância (afina um pouco de longe)
                float2 px = nCS * _OutlineWidth * 2.0 / _ScreenParams.xy;
                cs.xy += px * min(cs.w, 12.0);
                o.positionCS = cs;
                o.fog = ComputeFogFactor(cs.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 pWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - pWS);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pWS, nWS, ld));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                RECORTAR(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a)
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o; }
            half frag(V i) : SV_Target { RECORTAR(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a) return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; };
            V vert(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { RECORTAR(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a) return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
