#if UNITY_EDITOR
using System.Collections.Generic;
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

        /// <summary>Sombra de lâmpada na resolução média: as 6 faces cabem no atlas (na alta a Unity reclamava e reduzia tudo).</summary>
        static void SombraMedia(Light l)
        {
            var ad = l.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(); if (!ad) ad = l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            var so = new SerializedObject(ad); var p = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (p != null) { p.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        /// <summary>
        /// Onde pode nascer grama aparada dentro das vilas: fora do calçamento, das casas e dos objetos.
        /// Roda com os colisores já no lugar e antes de juntar as malhas.
        /// </summary>
        [MenuItem("Heroi/Refazer gramados das vilas")]
        static void RefazerGramados()
        {
            var g = Object.FindFirstObjectByType<Grama>(); if (!g) return;
            GramadosDasVilas(g); EditorUtility.SetDirty(g);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(g.gameObject.scene);
        }

        static void GramadosDasVilas(Grama g)
        {
            const float P = Grama.PASSO_GRAMADO; const int CAM = 31;
            Physics.SyncTransforms();
            var tmp = new List<GameObject>();
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                if (mr.sharedMaterial && mr.sharedMaterial.name == "Calcamento")
                {
                    var c = new GameObject("tmp") { layer = CAM }; c.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation); c.transform.localScale = mr.transform.lossyScale;
                    c.AddComponent<MeshCollider>().sharedMesh = mr.GetComponent<MeshFilter>().sharedMesh; tmp.Add(c);
                }
            Physics.SyncTransforms();
            g.gramados.Clear(); var bate = new Collider[24]; int livres = 0;
            foreach (var r in Terreno.REGIOES)
            {
                bool cidade = r.id == "pedraluz"; float raio = cidade ? Terreno.RAIO_MURALHA + 1f : r.raio * 0.6f; var c = r.centro;
                int lado = Mathf.CeilToInt(raio * 2f / P); var m = new Grama.Gramado { x0 = c.x - raio, z0 = c.z - raio, lado = lado, livre = new byte[lado * lado] }; int n = 0;
                for (int iz = 0; iz < lado; iz++)
                    for (int ix = 0; ix < lado; ix++)
                    {
                        float x = m.x0 + (ix + 0.5f) * P, z = m.z0 + (iz + 0.5f) * P;
                        if ((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z) > raio * raio || Terreno.BiomaSemGrama(x, z)) continue;
                        float h = Altura(x, z); if (h < -0.4f || h > 40f || Terreno.NaAgua(x, z)) continue;
                        if (Physics.Raycast(new Vector3(x, h + 3f, z), Vector3.down, 6f, 1 << CAM)) continue;
                        int k = Physics.OverlapBoxNonAlloc(new Vector3(x, h + 0.4f, z), new Vector3(0.3f, 0.7f, 0.3f), bate, Quaternion.identity, ~(1 << CAM), QueryTriggerInteraction.Ignore);
                        bool ocupado = false; for (int i = 0; i < k && !ocupado; i++) ocupado = !bate[i].name.StartsWith("Chao");
                        if (ocupado) continue;
                        m.livre[iz * lado + ix] = 1; n++;
                    }
                if (n > 0) { g.gramados.Add(m); livres += n; }
            }
            foreach (var t in tmp) Object.DestroyImmediate(t);
            Debug.Log($"[Heroi] Gramados: {g.gramados.Count} vilas, {livres * P * P:0} m² de grama aparada.");
        }
    }
}
#endif
