#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Heroi.Editor
{
    /// <summary>
    /// Colisão de árvores e pedras medida na malha de cada modelo (antes toda árvore tinha um tronco de 0,45 m e toda
    /// pedra uma caixa de 1 m, então as grossas eram atravessadas), e as conferências do fim da montagem.
    /// </summary>
    public static partial class MontarFatia
    {
        /// <summary>Forma de colisão de um modelo, na escala 1 dele.</summary>
        class FormaColisao { public Vector2 centro; public float raio; public Mesh casco; }
        static readonly Dictionary<string, FormaColisao> _formas = new();

        // árvores do Tripo (uma malha só, sem casca separada): raio em metros quando a árvore tem o tamanho padrão
        static readonly Dictionary<string, float> TRONCO_TRIPO = new()
        {
            ["Palmeira"] = 0.5f, ["Cacto"] = 0.42f, ["PinheiroNeve"] = 1.3f, ["ArvoreRubra"] = 1.45f, ["ArvoreCristal"] = 0.7f,
        };

        /// <summary>Mede (uma vez por modelo) o tronco da árvore ou o casco da pedra.</summary>
        static FormaColisao FormaDe(string nome, GameObject go, bool pedra, float fator)
        {
            if (_formas.TryGetValue(nome, out var f)) return f;
            f = new FormaColisao { raio = 0.45f / Mathf.Max(0.01f, fator) };
            if (pedra) f.casco = CascoDe(go, nome);
            else if (nome.StartsWith("T:") && TRONCO_TRIPO.TryGetValue(nome.Substring(2), out var rt)) f.raio = rt / fator;
            else MedirTronco(go, ref f.centro, ref f.raio);
            _formas[nome] = f;
            return f;
        }

        /// <summary>
        /// Raio e centro do tronco na altura do corpo do herói: corta os triângulos da casca em três alturas e usa a
        /// distância do meio do anel. Só olha a casca (folhas não seguram ninguém).
        /// </summary>
        static void MedirTronco(GameObject go, ref Vector2 centro, ref float raio)
        {
            var pts = new List<Vector2>();
            var inv = go.transform.worldToLocalMatrix;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (!m || !mr) continue;
                var mat = mr.sharedMaterials; var mtx = inv * mf.transform.localToWorldMatrix;
                var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = mtx.MultiplyPoint3x4(v[i]);
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var mt = mat.Length == 0 ? null : mat[Mathf.Min(s, mat.Length - 1)];
                    string n = mt ? mt.name.ToLowerInvariant() : "";
                    if (n.Contains("leaf") || n.Contains("leaves") || n.Contains("flower") || n.Contains("petal")) continue;
                    var t = m.GetTriangles(s);
                    foreach (float h in new[] { 0.5f, 0.9f, 1.3f })
                        for (int i = 0; i < t.Length; i += 3)
                            for (int e = 0; e < 3; e++)
                            {
                                Vector3 a = v[t[i + e]], b = v[t[i + (e + 1) % 3]];
                                if ((a.y - h) * (b.y - h) >= 0f) continue;
                                var p = Vector3.Lerp(a, b, (h - a.y) / (b.y - a.y));
                                if (p.x * p.x + p.z * p.z < 2.2f * 2.2f) pts.Add(new Vector2(p.x, p.z));
                            }
                }
            }
            if (pts.Count < 6) return;
            // centro do anel, sem os galhos baixos: média dos pontos mais perto do pé da árvore
            var c = Vector2.zero; float r = 0f;
            for (int volta = 0; volta < 3; volta++)
            {
                var d = pts.Select(p => (p - c).magnitude).OrderBy(x => x).ToList();
                r = d[d.Count / 2];
                var perto = pts.Where(p => (p - c).magnitude < r * 1.6f).ToList();
                if (volta < 2 && perto.Count > 3) c = new Vector2(perto.Average(p => p.x), perto.Average(p => p.y));
            }
            centro = c; raio = Mathf.Clamp(r, 0.2f, 1.25f);
        }

        /// <summary>Casco simples da pedra: os pontos mais salientes em 48 direções (malha só de colisão, guardada em Gerado).</summary>
        static Mesh CascoDe(GameObject go, string nome)
        {
            var inv = go.transform.worldToLocalMatrix;
            var v = new List<Vector3>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh) { var mtx = inv * mf.transform.localToWorldMatrix; foreach (var p in mf.sharedMesh.vertices) v.Add(mtx.MultiplyPoint3x4(p)); }
            if (v.Count < 4) return null;
            var pts = new List<Vector3>();
            const int N = 48;
            for (int i = 0; i < N; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / N, r = Mathf.Sqrt(1f - y * y), a = i * 2.399963f;
                var dir = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var melhor = v[0]; float md = float.MinValue;
                foreach (var p in v) { float k = Vector3.Dot(p, dir); if (k > md) { md = k; melhor = p; } }
                if (!pts.Exists(q => (q - melhor).sqrMagnitude < 0.0004f)) pts.Add(melhor);
            }
            if (pts.Count < 4) return null;
            var tri = new List<int>();
            for (int i = 1; i < pts.Count - 1; i++) { tri.Add(0); tri.Add(i); tri.Add(i + 1); }
            var mesh = new Mesh { name = "Colisao_" + Limpo(nome) };
            mesh.SetVertices(pts); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            if (!AssetDatabase.IsValidFolder(GERADO + "/Colisao")) AssetDatabase.CreateFolder(GERADO, "Colisao");
            return Salvar(mesh, $"{GERADO}/Colisao/{Limpo(nome)}.asset");
        }

        /// <summary>
        /// Põe a colisão no objeto "c" (já na posição e no giro da planta; esc = escala dela). Tronco fino fica na camada das
        /// árvores: segura o herói mas não faz a câmera pular; tronco grosso e pedra seguram a câmera também.
        /// </summary>
        static void PorColisao(GameObject c, FormaColisao f, float esc)
        {
            if (f.casco)
            {
                c.transform.localScale = Vector3.one * esc;
                var mc = c.AddComponent<MeshCollider>(); mc.sharedMesh = f.casco; mc.convex = true;
                return;
            }
            float r = f.raio * esc;
            var cp = c.AddComponent<CapsuleCollider>();
            cp.radius = r; cp.height = 5f + 2f * r; cp.center = new Vector3(f.centro.x * esc, 2.5f, f.centro.y * esc);
            if (r < 0.55f) c.layer = _camadaArvore;
        }

        static readonly string[] SOLIDO = { "tree", "pine", "birch", "palm", "cherry", "tallthick", "cact", "rock", "stump", "log", "arvore", "pinheiro", "boulder", "cliff", "rocha",
                                            "fence", "wagon", "barrel", "crate", "stall", "bench", "weaponstand", "dummy", "anvil", "cauldron", "workbench", "table_large", "cart" };
        static readonly string[] MOLE = { "pebble", "grass", "flower", "bush", "fern", "plant", "mushroom", "clover", "petal", "leaf", "folha", "pedrinha", "rockpath", "wheat", "roof", "balcony" };

        /// <summary>
        /// Rede de segurança: árvore, pedra, cerca, barril, banca ou carroça posta solta no mundo que ficou sem colisão ganha
        /// a dela. Mato, flores e pedrinhas continuam atravessáveis; o que já tem colisor (casas inteiras, por exemplo) fica como está.
        /// </summary>
        static void GarantirColisores(Transform mundo)
        {
            int n = 0; var feitos = new HashSet<Transform>();
            foreach (var mr in mundo.GetComponentsInChildren<MeshRenderer>(true).ToList())
            {
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mr.enabled) continue;
                // a peça do kit: sobe até o modelo inteiro (a raiz da instância do prefab)
                var peca = PrefabUtility.GetNearestPrefabInstanceRoot(mr.gameObject);
                var raiz = peca ? peca.transform : mr.transform;
                if (!feitos.Add(raiz)) continue;
                string nome = (raiz.name + " " + mf.sharedMesh.name).ToLowerInvariant();
                if (!SOLIDO.Any(nome.Contains) || MOLE.Any(nome.Contains)) continue;
                if (raiz.GetComponentInChildren<Collider>(true) || raiz.GetComponentInParent<Collider>(true)) continue;
                if (!LimitesLocais(raiz.gameObject, out var b)) continue;
                float esc = raiz.lossyScale.x;
                if (b.size.y * esc < 0.45f && Mathf.Max(b.size.x, b.size.z) * esc < 1.2f) continue;   // pequeno demais para bloquear
                bool arvore = nome.Contains("tree") || nome.Contains("pine") || nome.Contains("birch") || nome.Contains("cherry") || nome.Contains("tallthick") || nome.Contains("arvore") || nome.Contains("pinheiro") || nome.Contains("palm") || nome.Contains("cact");
                bool pedra = nome.Contains("rock") || nome.Contains("rocha") || nome.Contains("boulder") || nome.Contains("cliff");
                if (arvore || pedra)
                {
                    var c = new GameObject("C"); c.transform.SetPositionAndRotation(raiz.position, raiz.rotation);
                    PorColisao(c, FormaDe(raiz.name.Replace("(Clone)", "").Trim(), raiz.gameObject, pedra, 1f), esc);
                    c.transform.SetParent(raiz.parent, true);
                }
                else ColisorPelosLimites(raiz.gameObject, 0.95f);
                n++;
            }
            Debug.Log($"[Heroi] Colisão garantida em {n} peças soltas.");
        }

        // ================================================================== conferências do fim

        static string Caminho(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }

        /// <summary>Procura peças visíveis sem material na cena e nos prefabs dos monstros (era o que fazia coisas sumirem ou ficarem rosa).</summary>
        static void ConferirMateriais()
        {
            int faltam = 0;
            void Ver(Renderer r, string onde)
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) return;
                var ms = r.sharedMaterials;
                if (ms.Length > 0 && !ms.Any(m => !m || !m.shader || m.shader.name == "Hidden/InternalErrorShader")) return;
                faltam++;
                if (faltam <= 25) Debug.LogWarning("[Heroi] Sem material: " + onde);
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) Ver(r, Caminho(r.transform));
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { ARTE + "/Prefabs" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); var o = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (o) foreach (var r in o.GetComponentsInChildren<Renderer>(true)) Ver(r, p + " > " + r.name);
            }
            // material sem contorno não precisa desenhar a malha outra vez só para jogar fora
            int sem = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { RAIZ }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (!m || !m.shader || m.shader.name != "Heroi/Toon") continue;
                bool contorno = m.GetFloat("_OutlineWidth") >= 0.01f; if (!contorno) sem++;
                if (m.GetShaderPassEnabled("SRPDefaultUnlit") != contorno) { m.SetShaderPassEnabled("SRPDefaultUnlit", contorno); EditorUtility.SetDirty(m); }
                // só folhagem tem recorte: o resto é opaco de verdade e a placa descarta o que está escondido antes de pintar
                bool recorte = m.GetFloat("_Cutoff") > 0.001f;
                if (m.IsKeywordEnabled("_RECORTE") != recorte) { if (recorte) m.EnableKeyword("_RECORTE"); else m.DisableKeyword("_RECORTE"); EditorUtility.SetDirty(m); }
                // as casas do Tripo são cascas com o frontão aberto: o lado de dentro também é desenhado, escuro
                if (m.name.StartsWith("Casa") && m.name.EndsWith("_Toon") && m.GetFloat("_VersoEscuro") < 1f) { m.SetFloat("_Cull", 0f); m.SetFloat("_VersoEscuro", 1f); EditorUtility.SetDirty(m); }
            }
            Debug.Log($"[Heroi] Materiais conferidos: {faltam} faltando, {sem} sem contorno.");
        }

        /// <summary>
        /// Som sem tranco: as músicas tocam direto do disco (antes a faixa inteira era descompactada na hora, 40 MB de uma vez,
        /// sempre que se entrava num reino ou numa casa) e as vozes ficam compactadas na memória.
        /// </summary>
        static void AjustarAudio()
        {
            int n = 0;
            void Pasta(string pasta, AudioClipLoadType tipo, bool fundo, bool antes, float qualidade)
            {
                if (!AssetDatabase.IsValidFolder(pasta)) return;
                foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { pasta }))
                {
                    var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as AudioImporter; if (!imp) continue;
                    var s = imp.defaultSampleSettings;
                    if (s.loadType == tipo && imp.loadInBackground == fundo && s.preloadAudioData == antes) continue;
                    s.loadType = tipo; s.preloadAudioData = antes; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = qualidade;
                    imp.defaultSampleSettings = s; imp.loadInBackground = fundo;
                    imp.SaveAndReimport(); n++;
                }
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                Pasta(RAIZ + "/Resources/Musicas", AudioClipLoadType.Streaming, true, false, 0.7f);
                Pasta(RAIZ + "/Audio/Musicas", AudioClipLoadType.Streaming, true, false, 0.7f);   // as duas de reserva (calma e luta) ocupavam 60 MB descompactadas
                Pasta(RAIZ + "/Audio/Falas", AudioClipLoadType.CompressedInMemory, true, true, 0.6f);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            if (n > 0) Debug.Log($"[Heroi] Áudio ajustado: {n} arquivos.");
        }

        /// <summary>Texturas com "Read/Write" ficam duas vezes na memória (RAM e placa de vídeo), e o jogo não lê nenhuma.</summary>
        static void TexturasSemCopia()
        {
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { RAIZ }))
                    if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is TextureImporter ti && ti.isReadable) { ti.isReadable = false; ti.SaveAndReimport(); n++; }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            if (n > 0) Debug.Log($"[Heroi] Texturas sem cópia na RAM: {n}.");
        }
    }
}
#endif
