#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    /// <summary>
    /// O pacote grátis Magic Effects FREE (Hovl Studio) vem com materiais do pipeline antigo (Particles/Standard Unlit).
    /// Converte para o URP Particles/Unlit mantendo textura, cor e modo de mistura (aditivo / transparente).
    /// </summary>
    public static class ConverterHovl
    {
        [MenuItem("Heroi/Converter efeitos Hovl para URP")]
        public static int Converter()
        {
            var unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var lit = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Hovl Studio" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m == null || m.shader == null) continue;
                string sh = m.shader.name;
                if (sh == "Standard") { var tex0 = m.mainTexture; var c0 = m.color; m.shader = urpLit; m.SetTexture("_BaseMap", tex0); m.SetColor("_BaseColor", c0); n++; continue; }
                if (!sh.StartsWith("Particles/")) continue;
                var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                var cor = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                float modo = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 4f;
                float colorMode = m.HasProperty("_ColorMode") ? m.GetFloat("_ColorMode") : 0f;
                var emis = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                bool flip = m.HasProperty("_FlipbookMode") && m.GetFloat("_FlipbookMode") > 0.5f;
                m.shader = sh.Contains("Surface") ? lit : unlit;
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", cor);
                m.SetFloat("_ColorMode", colorMode);
                if (flip) { m.SetFloat("_FlipbookBlending", 1f); m.EnableKeyword("_FLIPBOOKBLENDING_ON"); }
                bool opaco = modo < 0.5f, recorte = modo > 0.5f && modo < 1.5f;
                m.SetFloat("_Surface", opaco || recorte ? 0f : 1f);
                if (recorte) { m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); }
                // Standard: 2 fade, 3 transparent, 4 additive, 5 subtractive, 6 modulate → URP: 0 alpha, 1 premultiply, 2 additive, 3 multiply
                float blend = modo >= 3.5f && modo < 4.5f ? 2f : modo >= 5.5f ? 3f : modo >= 2.5f && modo < 3.5f ? 1f : 0f;
                m.SetFloat("_Blend", blend);
                if (emis.maxColorComponent > 0.01f) { m.SetColor("_EmissionColor", emis); m.EnableKeyword("_EMISSION"); }
                m.SetFloat("_SoftParticlesEnabled", 1f); m.EnableKeyword("_SOFTPARTICLES_ON");
                m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f, 0f, 0f));
                Configurar(m);
                EditorUtility.SetDirty(m);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Heroi] {n} materiais da Hovl convertidos para URP.");
            return n;
        }

        // reaplica as palavras-chave/estados de mistura do URP (o mesmo que o inspector faz)
        static void Configurar(Material m)
        {
            bool transparente = m.GetFloat("_Surface") > 0.5f;
            m.SetOverrideTag("RenderType", transparente ? "Transparent" : "Opaque");
            m.renderQueue = transparente ? (int)RenderQueue.Transparent : m.IsKeywordEnabled("_ALPHATEST_ON") ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            m.SetFloat("_ZWrite", transparente ? 0f : 1f);
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHAMODULATE_ON");
            if (transparente) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            BlendMode src = BlendMode.One, dst = BlendMode.Zero;
            if (transparente)
                switch ((int)m.GetFloat("_Blend"))
                {
                    case 0: src = BlendMode.SrcAlpha; dst = BlendMode.OneMinusSrcAlpha; break;
                    case 1: src = BlendMode.One; dst = BlendMode.OneMinusSrcAlpha; m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); break;
                    case 2: src = BlendMode.SrcAlpha; dst = BlendMode.One; m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); break;
                    case 3: src = BlendMode.DstColor; dst = BlendMode.Zero; m.EnableKeyword("_ALPHAMODULATE_ON"); break;
                }
            m.SetFloat("_SrcBlend", (float)src); m.SetFloat("_DstBlend", (float)dst);
            m.SetFloat("_SrcBlendAlpha", (float)src); m.SetFloat("_DstBlendAlpha", (float)dst);
        }
    }
}
#endif
