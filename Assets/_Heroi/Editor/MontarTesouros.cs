using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    // Plantas colhíveis e baús espalhados pelo mundo aberto (determinístico: mesma semente, mesmo lugar).
    public static partial class MontarFatia
    {
        // item -> (peça do Tripo em Tripo/Cenario, tinta, altura em metros)
        static readonly Dictionary<string, (string peca, Color tinta, float altura)> PLANTAS = new()
        {
            { "erva_cura", ("ErvaCura", Color.white, 0.75f) },
            { "flor_sol", ("FlorSol", Color.white, 0.95f) },
            { "cogumelo_lunar", ("CogumeloLunar", Color.white, 0.65f) },
            { "cacto_gota", ("CactoGota", Color.white, 0.9f) },
            { "lirio_gelo", ("LirioGelo", Color.white, 0.9f) },
            // modelos feitos no Blender (Arte/Blender), mesma estética das plantas do Tripo
            { "brasa_flor", ("B:BrasaFlor", Color.white, 0.95f) },
            { "alga_perolada", ("B:AlgaPerolada", Color.white, 0.85f) },
            { "musgo_alto", ("B:MusgoAlto", Color.white, 0.6f) },
            { "flor_crepusculo", ("B:FlorCrepusculo", Color.white, 0.95f) },
        };

        const int MAX_PLANTAS = 2600;
        static readonly Dictionary<string, GameObject> _pfPlanta = new();

        static GameObject PrefabPlanta(string item)
        {
            if (_pfPlanta.TryGetValue(item, out var pf) && pf) return pf;
            if (!PLANTAS.TryGetValue(item, out var info)) return null;
            var baseP = info.peca.StartsWith("B:") ? ModeloBlender(info.peca.Substring(2)) : TripoModelos.Cenario(info.peca);
            if (baseP == null) return null;
            var raiz = new GameObject("Planta_" + item);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(baseP);
            mod.transform.SetParent(raiz.transform, false);
            var rs = mod.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            mod.transform.localScale = Vector3.one * (info.altura / Mathf.Max(0.01f, b.size.y));
            {
                // material próprio de cada planta: tinta + um brilho leve da cor do item (destaca no meio da grama)
                var m0 = rs[0].sharedMaterial;
                var m = new Material(m0) { name = "Planta_" + item };
                m.SetColor("_BaseColor", info.tinta);
                var cor = Heroi.Mochila.Info(item)?.cor ?? Color.white;
                m.SetFloat("_Emissao", 1f); m.SetColor("_EmissaoCor", cor * 0.22f);
                m.SetFloat("_RimForca", 0.45f);
                m.enableInstancing = true;
                m = Salvar(m, MATS + "/Planta_" + item + ".mat");
                foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; }
            }
            foreach (var r in rs) { r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial.enableInstancing = true; }
            var pl = raiz.AddComponent<Heroi.Planta>(); pl.item = item;
            var lod = raiz.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.012f, rs) });
            string pasta = GERADO + "/Plantas";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(GERADO, "Plantas");
            pf = PrefabUtility.SaveAsPrefabAsset(raiz, $"{pasta}/Planta_{item}.prefab");
            Object.DestroyImmediate(raiz);
            _pfPlanta[item] = pf;
            return pf;
        }

        public const string BLENDER = "Assets/_Heroi/Arte/Blender";

        /// <summary>Prefab de um modelo feito no Blender (Arte/Blender/Nome/Nome.fbx + Nome_tex.png): material toon com a textura pintada.</summary>
        static GameObject ModeloBlender(string nome)
        {
            string fbx = $"{BLENDER}/{nome}/{nome}.fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (mi == null) return null;
            bool mudou = false;
            if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; mudou = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mudou = true; }
            if (mudou) mi.SaveAndReimport();
            var mat = TripoModelos.ToonDaPasta($"{BLENDER}/{nome}", nome, nome.StartsWith("Bau") ? 0.8f : 0.5f);
            var raiz = new GameObject(nome);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            mod.transform.SetParent(raiz.transform, false);
            foreach (var r in mod.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; }
            var b = TripoModelos.Limites(mod);
            mod.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            string pasta = BLENDER + "/_Prefabs";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(BLENDER, "_Prefabs");
            var pf = PrefabUtility.SaveAsPrefabAsset(raiz, $"{pasta}/{nome}.prefab");
            Object.DestroyImmediate(raiz);
            return pf;
        }

        /// <summary>
        /// Cenários dos capítulos feitos no Blender (Arte/Blender/Cenarios/Nome): material toon com a textura pintada e
        /// prefab em Resources/Cenarios (os capítulos carregam por nome). Mantém a origem do Blender (chão ou convés).
        /// </summary>
        [MenuItem("Heroi/Preparar cenários do Blender")]
        public static void PrepararCenarios() => PrepararPasta(BLENDER + "/Cenarios", "Assets/_Heroi/Resources", "Cenarios");

        /// <summary>Móveis e enfeites das salas (Arte/Blender/Interiores): prefabs em Gerado/Interiores, usados só pelo montador.</summary>
        [MenuItem("Heroi/Preparar interiores do Blender")]
        public static void PrepararInteriores() => PrepararPasta(BLENDER + "/Interiores", GERADO, "Interiores");

        static void PrepararPasta(string raizC, string destino, string sub)
        {
            if (!AssetDatabase.IsValidFolder(raizC)) return;
            if (!AssetDatabase.IsValidFolder(destino)) AssetDatabase.CreateFolder(Path.GetDirectoryName(destino).Replace('\\', '/'), Path.GetFileName(destino));
            if (!AssetDatabase.IsValidFolder(destino + "/" + sub)) AssetDatabase.CreateFolder(destino, sub);
            foreach (var pasta in AssetDatabase.GetSubFolders(raizC))
            {
                string nome = System.IO.Path.GetFileName(pasta);
                // a textura copiada para a pasta .fbm às vezes fica velha: reimporta tudo
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { pasta }))
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                string fbx = $"{pasta}/{nome}.fbx";
                var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
                if (mi == null) continue;
                mi.animationType = ModelImporterAnimationType.None;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
                var mat = TripoModelos.ToonDaPasta(pasta, nome, 0.6f);
                var raiz = new GameObject(nome);
                var mod = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
                mod.transform.SetParent(raiz.transform, false);
                foreach (var r in mod.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; }
                foreach (var c in raiz.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                PrefabUtility.SaveAsPrefabAsset(raiz, $"{destino}/{sub}/{nome}.prefab");
                Object.DestroyImmediate(raiz);
                Debug.Log("[Heroi] Cenário do Blender: " + nome);
            }
            AssetDatabase.SaveAssets();
        }

        static bool LivreParaTesouro(float x, float z, float margem)
        {
            if (x < Terreno.X0 + 120f || x > Terreno.X1 - 60f || z < Terreno.Z0 + 120f || z > Terreno.Z1 - 120f) return false;
            if (x > Terreno.MAR_X + 10f) return false;
            if (Terreno.NaAgua(x, z) || Terreno.DistAgua(x, z) < 1.5f) return false;
            if (Terreno.Ocupado(x, z, margem)) return false;
            float h = Altura(x, z);
            if (h > 60f) return false;
            // inclinação
            float dx = Altura(x + 1f, z) - Altura(x - 1f, z), dz = Altura(x, z + 1f) - Altura(x, z - 1f);
            if (Mathf.Sqrt(dx * dx + dz * dz) > 1.1f) return false;
            // longe das vilas dos reinos
            foreach (var r in Terreno.REGIOES) if (new Vector2(x - r.centro.x, z - r.centro.z).magnitude < r.raio + 12f) return false;
            return true;
        }

        static void Tesouros(Transform mundo, Dictionary<string, GameObject> pf)
        {
            var raiz = new GameObject("Tesouros").transform; raiz.SetParent(mundo);
            var plantas = new GameObject("Plantas").transform; plantas.SetParent(raiz);
            var rng = new System.Random(16122026);
            float R() => (float)rng.NextDouble();

            // ---------------- plantas: tufos de 1 a 3, mais perto de rios e das trilhas
            int total = 0, tentativas = 0;
            while (total < MAX_PLANTAS && tentativas < 200000)
            {
                tentativas++;
                float x = Mathf.Lerp(Terreno.X0, Terreno.X1, R()), z = Mathf.Lerp(Terreno.Z0, Terreno.Z1, R());
                if (!LivreParaTesouro(x, z, 0f)) continue;
                float da = Terreno.DistAgua(x, z), de = Terreno.DistEstrada(x, z);
                float chance = da < 18f ? 0.9f : de < 14f ? 0.7f : 0.3f;
                var reg = Terreno.RegiaoDe(x, z);
                // perto de um reino tem mais (é onde o jogador anda)
                if (reg != null && new Vector2(x - reg.centro.x, z - reg.centro.z).magnitude < 260f) chance += 0.2f;
                if (R() > chance) continue;
                var tipos = Heroi.Coleta.PlantasDe(reg != null ? reg.id : "pedraluz");
                string item = tipos[rng.Next(tipos.Length)];
                var pfp = PrefabPlanta(item); if (!pfp) continue;
                int n = 2 + rng.Next(3);
                for (int k = 0; k < n && total < MAX_PLANTAS; k++)
                {
                    float px = x + (k == 0 ? 0f : (R() - 0.5f) * 3.2f), pz = z + (k == 0 ? 0f : (R() - 0.5f) * 3.2f);
                    if (k > 0 && !LivreParaTesouro(px, pz, 0f)) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pfp, plantas);
                    go.transform.SetPositionAndRotation(NoChao(px, pz, -0.03f), Quaternion.Euler(0, R() * 360f, 0));
                    go.transform.localScale = Vector3.one * (0.85f + R() * 0.35f);
                    total++;
                }
            }

            // ---------------- baús
            var baus = new GameObject("Baus").transform; baus.SetParent(raiz);
            var pfBau = new Dictionary<Heroi.Bau.Tipo, GameObject>();
            foreach (Heroi.Bau.Tipo t in System.Enum.GetValues(typeof(Heroi.Bau.Tipo))) pfBau[t] = PrefabBau(t);
            int nb = 0;
            foreach (var r in Terreno.REGIOES)
            {
                Reino d = null; foreach (var x in REINOS) if (x.id == r.id) d = x;
                int nivel = d != null ? d.nivel : 0;
                var guardas = new List<GameObject>();
                if (d != null && d.mobs != null) foreach (var m in d.mobs) if (pf.TryGetValue(m, out var g)) guardas.Add(g);
                if (guardas.Count == 0) foreach (var m in new[] { "javali", "lobo" }) if (pf.TryGetValue(m, out var g)) guardas.Add(g);
                float alcance = r.id == "pedraluz" || r.id == "brumavale" ? 215f : 360f;
                var pedido = new (Heroi.Bau.Tipo t, int n)[] { (Heroi.Bau.Tipo.Comum, 12), (Heroi.Bau.Tipo.Precioso, 4), (Heroi.Bau.Tipo.Guardado, 1), (Heroi.Bau.Tipo.Esplendido, r.id == "crepusculo" || r.id == "picos" ? 2 : 1) };
                var usados = new List<Vector3>();
                foreach (var (tipo, qtd) in pedido)
                    for (int i = 0; i < qtd; i++)
                    {
                        // preciosos e esplêndidos: o mais alto/escondido entre vários sorteios
                        int sorteios = tipo == Heroi.Bau.Tipo.Comum ? 1 : tipo == Heroi.Bau.Tipo.Esplendido ? 14 : 6;
                        Vector3? melhor = null; float nota = float.MinValue;
                        for (int tent = 0; tent < 200 && sorteios > 0; tent++)
                        {
                            float ang = R() * Mathf.PI * 2f, dist = Mathf.Lerp(r.raio + 25f, alcance, Mathf.Sqrt(R()));
                            float x = r.centro.x + Mathf.Cos(ang) * dist, z = r.centro.z + Mathf.Sin(ang) * dist;
                            if (!LivreParaTesouro(x, z, 2f)) continue;
                            var reg = Terreno.RegiaoDe(x, z); if (reg == null || reg.id != r.id) continue;
                            bool perto = false; foreach (var u in usados) if ((new Vector2(u.x - x, u.z - z)).magnitude < 45f) { perto = true; break; }
                            if (perto) continue;
                            sorteios--;
                            float h = Altura(x, z);
                            float n = tipo == Heroi.Bau.Tipo.Comum ? 0f : h + dist * 0.05f + (Terreno.DistEstrada(x, z) > 40f ? 8f : 0f) + (Terreno.DistAgua(x, z) < 8f ? 5f : 0f);
                            if (n > nota) { nota = n; melhor = new Vector3(x, h, z); }
                        }
                        if (!melhor.HasValue) continue;
                        var p = melhor.Value; usados.Add(p);
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(pfBau[tipo], baus);
                        go.name = $"Bau {Heroi.Bau.NomeTipo(tipo)} {r.id} {i}";
                        go.transform.SetPositionAndRotation(NoChao(p.x, p.z, -0.02f), Quaternion.Euler(0, R() * 360f, 0));
                        var b = go.GetComponent<Heroi.Bau>();
                        b.id = $"{r.id}_{tipo}_{i}".ToLowerInvariant(); b.regiao = r.id; b.nivel = nivel;
                        if (tipo == Heroi.Bau.Tipo.Guardado) b.guardas = guardas.ToArray();
                        nb++;
                    }
            }
            Debug.Log($"[Heroi] Tesouros: {total} plantas e {nb} baús");
        }

        static GameObject PrefabBau(Heroi.Bau.Tipo tipo)
        {
            string nome = "Bau" + tipo;
            var pfM = ModeloBlender(nome);
            if (pfM == null) { Debug.LogWarning("[Heroi] Modelo do baú não achado: " + nome); return null; }
            float esc = tipo == Heroi.Bau.Tipo.Esplendido ? 1.2f : tipo == Heroi.Bau.Tipo.Comum ? 0.95f : 1.08f;
            var raiz = new GameObject(nome);
            var corpo = (GameObject)PrefabUtility.InstantiatePrefab(pfM);
            corpo.transform.SetParent(raiz.transform, false);
            corpo.transform.localScale = Vector3.one * esc;
            Transform tampa = null;
            foreach (var t in corpo.GetComponentsInChildren<Transform>()) if (t.name == "Tampa") tampa = t;
            // a frente (fechadura) fica em +Z: a dobradiça da tampa tem que ficar atrás (-Z)
            if (tampa)
            {
                var bnd = TripoModelos.Limites(corpo);
                Vector3 atras = tampa.position - bnd.center; atras.y = 0;
                if (atras.sqrMagnitude > 1e-4f)
                {
                    float giro = Vector3.SignedAngle(atras.normalized, Vector3.back, Vector3.up);
                    corpo.transform.localRotation = Quaternion.Euler(0, giro, 0);
                    bnd = TripoModelos.Limites(corpo);
                    corpo.transform.localPosition += new Vector3(-bnd.center.x, 0, -bnd.center.z);
                }
            }
            var col = raiz.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.42f * esc, 0); col.size = new Vector3(1.04f, 0.84f, 0.7f) * esc;
            var bau = raiz.AddComponent<Heroi.Bau>(); bau.tipo = tipo; bau.tampa = tampa;
            if (tipo == Heroi.Bau.Tipo.Esplendido)
            {
                var lg = new GameObject("Luz"); lg.transform.SetParent(raiz.transform, false); lg.transform.localPosition = new Vector3(0, 1.6f, 0);
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.45f); l.range = 7f; l.intensity = 3f; l.shadows = LightShadows.None;
                bau.luz = l;
            }
            var rs = raiz.GetComponentsInChildren<Renderer>();
            var lod = raiz.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.006f, rs) });
            string pasta = GERADO + "/Baus";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(GERADO, "Baus");
            var pf = PrefabUtility.SaveAsPrefabAsset(raiz, $"{pasta}/{nome}.prefab");
            Object.DestroyImmediate(raiz);
            return pf;
        }
    }
}
