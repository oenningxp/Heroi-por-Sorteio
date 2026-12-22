#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Heroi.Editor
{
    /// <summary>
    /// Materiais que o jogo carrega por nome (Resources/Mats): partículas, fogo, madeira e pedra das peças montadas pelas
    /// missões, e os enfeites que também servem fora das salas (vitral, coluna, candelabro, estandarte, armadura, lustre).
    /// </summary>
    public static partial class MontarFatia
    {
        static readonly Color LUZ_JANELA = new(2.1f, 1.25f, 0.5f);   // luz quente das janelas à noite
        const string RMATS = RAIZ + "/Resources/Mats", TEX = RMATS + "/Texturas", CENARIOS = RAIZ + "/Resources/Cenarios";

        [MenuItem("Heroi/Preparar materiais do jogo")]
        public static void MateriaisDoJogo()
        {
            if (!_shToon) _shToon = Shader.Find("Heroi/Toon");
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { TEX }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g), n = Path.GetFileNameWithoutExtension(p); bool alfa = n == "brilho" || n == "chama";
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                var wrap = alfa ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (imp.wrapMode == wrap && imp.alphaIsTransparency == alfa && imp.maxTextureSize == 512 && imp.anisoLevel == 6) continue;
                imp.wrapMode = wrap; imp.alphaIsTransparency = alfa; imp.maxTextureSize = 512; imp.mipmapEnabled = true; imp.anisoLevel = 6;
                imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.SaveAndReimport();
            }
            // partículas: bolinha macia (poeira, neve, faíscas) e línguas de fogo
            var part = AssetDatabase.LoadAssetAtPath<Material>(RMATS + "/Particula.mat");
            if (part)
            {
                part.SetTexture("_BaseMap", TexJogo("brilho")); EditorUtility.SetDirty(part);
                var fogo = new Material(part) { name = "Fogo" };
                fogo.SetTexture("_BaseMap", TexJogo("chama")); fogo.SetColor("_BaseColor", new Color(1.5f, 1.35f, 1.25f, 1f)); fogo.renderQueue = 3010;
                Salvar(fogo, RMATS + "/Fogo.mat");
            }
            foreach (var (nome, tex, metros, cor) in new[] { ("Madeira", "tabuas", 1.8f, new Color(0.62f, 0.42f, 0.25f)), ("Pedra", "blocos", 2.2f, new Color(0.7f, 0.69f, 0.72f)) })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{RMATS}/{nome}.mat"); if (!m) continue;
                NaMedida(m, tex, metros); m.SetColor("_BaseColor", cor); EditorUtility.SetDirty(m);
            }
            foreach (var n in new[] { "JanelaLarga" })
            {
                var pj = AssetDatabase.LoadAssetAtPath<GameObject>($"{CENARIOS}/{n}.prefab"); if (!pj) continue;
                foreach (var r in pj.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial) { r.sharedMaterial.SetColor("_NoiteCor", LUZ_JANELA); r.sharedMaterial.SetFloat("_OutlineWidth", 0f); EditorUtility.SetDirty(r.sharedMaterial); }
            }
            // enfeites das salas e o lustre do kit também para as missões
            if (AssetDatabase.IsValidFolder(CENARIOS))
            {
                foreach (var n in new[] { "Vitral", "Estandarte", "Candelabro", "ColunaPalacio", "Armadura" })
                    if (!AssetDatabase.LoadAssetAtPath<GameObject>($"{CENARIOS}/{n}.prefab") && AssetDatabase.LoadAssetAtPath<GameObject>($"{GERADO}/Interiores/{n}.prefab"))
                        AssetDatabase.CopyAsset($"{GERADO}/Interiores/{n}.prefab", $"{CENARIOS}/{n}.prefab");
                var lustre = new GameObject("Lustre"); Kit("Props", "Chandelier", lustre.transform, Vector3.zero, 0f, 1f, "prop");
                PrefabUtility.SaveAsPrefabAsset(lustre, CENARIOS + "/Lustre.prefab"); Object.DestroyImmediate(lustre);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Heroi] Materiais do jogo prontos.");
        }

        static Texture2D TexJogo(string nome) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEX}/{nome}.png");

        /// <summary>Textura na medida da peça (sem esticar), repetida a cada tantos metros.</summary>
        static Material NaMedida(Material m, string textura, float metros)
        {
            var t = TexJogo(textura); if (!t) return m;
            m.SetTexture("_BaseMap", t); m.SetFloat("_Caixa", 1f); m.SetFloat("_CaixaMetros", metros);
            return m;
        }

        /// <summary>Modelo do Blender (Resources/Cenarios) posto na cena.</summary>
        static GameObject Cenario(string nome, Transform pai, Vector3 pos, float yaw, float esc = 1f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CENARIOS}/{nome}.prefab");
            if (!pf) { Debug.LogWarning("[Heroi] Falta o cenário " + nome + " (rode Heroi/Preparar cenários do Blender)"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale *= esc;
            Estatico(go);
            return go;
        }

        /// <summary>Avisa se algum morador, porta ou baú ficou longe do chão (nos reinos em cima de morro isso já aconteceu).</summary>
        static void ConferirAlturas(Transform mundo)
        {
            int n = 0;
            foreach (var c in mundo.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(c is Conversavel || c is Portal || c is Estatua || c is Bau)) continue;
                var p = c.transform.position; if (Terreno.EhInterior(p)) continue;
                if (Mathf.Abs(p.y - Altura(p.x, p.z)) < 1.2f) continue;
                n++; Debug.LogWarning($"[Heroi] Longe do chão: {Caminho(c.transform)} em {p} (chão {Altura(p.x, p.z):0.0})");
            }
            Debug.Log($"[Heroi] Alturas conferidas: {n} fora do lugar.");
        }
    }
}
#endif
