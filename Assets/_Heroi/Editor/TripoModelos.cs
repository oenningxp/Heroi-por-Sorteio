using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Heroi.Editor
{
    // Prepara os modelos gerados no Tripo (Assets/_Heroi/Arte/Tripo/<Nome>/<Nome>.fbx):
    // esqueleto Humanoid, escala de jogo, material toon com a textura e um prefab em Tripo/_Prefabs/<nome>.prefab.
    // O montador (MontarFatia.Vrm) usa o prefab do Tripo quando ele existe, no lugar do VRM.
    public static class TripoModelos
    {
        public const string PASTA = "Assets/_Heroi/Arte/Tripo";
        public const string PREFABS = PASTA + "/_Prefabs";

        // nome do personagem no jogo -> pasta do Tripo
        public static readonly (string chave, string pasta)[] MAPA =
        {
            ("dario", "Dario"), ("celestina", "Celestina"), ("lira", "Lira"), ("hilda", "Hilda"),
            ("rei", "ReiAldemar"), ("reidemonio", "ReiDemonio"),
            ("sirprotocolo", "SirProtocolo"), ("mestrebordao", "MestreBordao"), ("almirantemaresia", "AlmiranteMaresia"),
            ("ouraxes", "Ouraxes"), ("mirabel", "Mirabel"), ("gorgo", "Gorgo"), ("ignatius", "Ignatius"),
            ("madameponteira", "MadamePonteira"), ("condessavaleria", "CondessaValeria"), ("mortimer", "Mortimer"),
            ("prefeita", "Prefeita"), ("curandeira", "Curandeira"), ("escriturario", "Escriturario"),
            ("guarda", "Guarda"), ("mercador", "Mercador"), ("npc_m1", "Aldea"), ("npc_h1", "Aldeao"), ("npc_h2", "AldeaoVelho"),
            // monstros (id do bestiário -> pasta)
            ("sapo_gigante", "SapoGigante"), ("lobo_neve", "LoboNeve"), ("boneco_neve", "BonecoNeve"), ("morcego_rubro", "MorcegoRubro"), ("morto_vivo", "MortoVivo"),
        };

        public const float ALTURA_HUMANO = 1.68f;

        [MenuItem("Heroi/Preparar modelos do Tripo")]
        public static string PrepararTodos()
        {
            if (!AssetDatabase.IsValidFolder(PREFABS)) AssetDatabase.CreateFolder(PASTA, "_Prefabs");
            var log = new System.Text.StringBuilder();
            foreach (var dir in Directory.GetDirectories(PASTA))
            {
                string pasta = Path.GetFileName(dir);
                if (pasta.StartsWith("_")) continue;
                string fbx = $"{PASTA}/{pasta}/{pasta}.fbx";
                if (!File.Exists(fbx)) continue;
                log.AppendLine(Preparar(pasta, fbx));
            }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        static string Preparar(string pasta, string fbx)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var bruto = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            bool humano = bruto.GetComponentsInChildren<Transform>().Any(t => t.name == "Armature")
                          && bruto.GetComponentsInChildren<Transform>().Any(t => t.name.ToLower().Contains("hip"));
            bool mudou = false;
            if (humano && mi.animationType != ModelImporterAnimationType.Human)
            { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mudou = true; }
            if (!humano && mi.animationType != ModelImporterAnimationType.Generic)
            { mi.animationType = ModelImporterAnimationType.Generic; mudou = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mudou = true; }
            if (mudou) mi.SaveAndReimport();

            // escala: humanos com ~1,68 m; criaturas e chefes ficam no tamanho pedido pelo montador
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            go.transform.position = Vector3.zero;
            var b = Limites(go);
            float esc = humano && b.size.y > 0.01f ? ALTURA_HUMANO / b.size.y : 1f;
            if (pasta == "Gorgo") esc *= 1.9f;        // gigante
            if (pasta == "ReiDemonio") esc *= 1.25f;
            if (pasta == "Ouraxes") esc = 3.2f / Mathf.Max(0.01f, b.size.y);
            go.name = pasta;
            go.transform.localScale = Vector3.one * esc;
            var raiz = go;

            // material toon com a textura do Tripo
            var tex = AssetDatabase.FindAssets("t:Texture2D", new[] { $"{PASTA}/{pasta}" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).FirstOrDefault();
            string matPath = $"{PASTA}/{pasta}/{pasta}_Toon.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Heroi/Toon")); AssetDatabase.CreateAsset(mat, matPath); }
            if (tex != null)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                if (ti.maxTextureSize > 2048 || !ti.sRGBTexture) { ti.maxTextureSize = 2048; ti.sRGBTexture = true; ti.SaveAndReimport(); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadeColor", new Color(0.72f, 0.68f, 0.82f));
            mat.SetFloat("_OutlineWidth", 0.7f);
            mat.SetFloat("_RimForca", 0.2f);
            EditorUtility.SetDirty(mat);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();

            var anim = go.GetComponent<Animator>(); if (!anim) anim = go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            string chave = MAPA.FirstOrDefault(m => m.pasta == pasta).chave ?? pasta.ToLower();
            string prefPath = $"{PREFABS}/{chave}.prefab";
            PrefabUtility.SaveAsPrefabAsset(raiz, prefPath);
            Object.DestroyImmediate(raiz);
            return $"{pasta} -> {prefPath} humano={humano} escala={esc:0.00} tex={(tex != null)}";
        }


        // ================================================================== cenário (casas, poço, barracas, árvores)

        public const string CENARIO = PASTA + "/Cenario";
        public const string NPCS = PASTA + "/Npc";

        /// <summary>Prepara as peças de cenário: material toon e prefab com o pé no chão (centro embaixo).</summary>
        [MenuItem("Heroi/Preparar cenário e NPCs do Tripo")]
        public static string PrepararCenarioENpcs()
        {
            var log = new System.Text.StringBuilder();
            foreach (var sub in new[] { "_Prefabs", "_Prefabs/Cenario", "_Prefabs/Npc" })
            {
                string full = $"{PASTA}/{sub}";
                if (!AssetDatabase.IsValidFolder(full)) { var i = full.LastIndexOf('/'); AssetDatabase.CreateFolder(full.Substring(0, i), full.Substring(i + 1)); }
            }
            if (Directory.Exists(CENARIO))
                foreach (var dir in Directory.GetDirectories(CENARIO))
                {
                    string nome = Path.GetFileName(dir); string fbx = $"{CENARIO}/{nome}/{nome}.fbx";
                    if (File.Exists(fbx)) log.AppendLine(PrepararPeca(nome, fbx));
                }
            if (Directory.Exists(NPCS))
                foreach (var dir in Directory.GetDirectories(NPCS))
                {
                    string nome = Path.GetFileName(dir); string fbx = $"{NPCS}/{nome}/{nome}.fbx";
                    if (File.Exists(fbx)) log.AppendLine(PrepararNpc(nome, fbx));
                }
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        internal static Material ToonDaPasta(string pastaAsset, string nome, float contorno)
        {
            var tex = AssetDatabase.FindAssets("t:Texture2D", new[] { pastaAsset }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).FirstOrDefault();
            string matPath = $"{pastaAsset}/{nome}_Toon.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) { mat = new Material(Shader.Find("Heroi/Toon")); AssetDatabase.CreateAsset(mat, matPath); }
            if (tex != null)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                if (ti.maxTextureSize > 2048 || !ti.sRGBTexture || ti.isReadable) { ti.maxTextureSize = 2048; ti.sRGBTexture = true; ti.isReadable = false; ti.SaveAndReimport(); }   // sem cópia na RAM: ninguém lê os pixels no jogo
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadeColor", new Color(0.72f, 0.68f, 0.82f));
            mat.SetFloat("_OutlineWidth", contorno);
            mat.SetFloat("_RimForca", 0.15f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static string PrepararPeca(string nome, string fbx)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            bool mudou = false;
            if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; mudou = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mudou = true; }
            if (mudou) mi.SaveAndReimport();
            var mat = ToonDaPasta($"{CENARIO}/{nome}", nome, nome.StartsWith("Arvore") || nome.StartsWith("Palmeira") || nome.StartsWith("Pinheiro") || nome.StartsWith("Cacto") ? 0f : 0.6f);
            var raiz = new GameObject(nome);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            mod.transform.SetParent(raiz.transform, false);
            // a frente dos modelos do Tripo chega virada para -X na Unity: gira para a frente ficar em +Z
            mod.transform.localRotation = Quaternion.Euler(0, 90f, 0) * mod.transform.localRotation;
            foreach (var r in mod.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            var b = Limites(mod);
            mod.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            PrefabUtility.SaveAsPrefabAsset(raiz, $"{PREFABS}/Cenario/{nome}.prefab");
            Object.DestroyImmediate(raiz);
            return $"{nome}: {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}";
        }

        static string PrepararNpc(string nome, string fbx)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            bool mudou = false;
            if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mudou = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mudou = true; }
            if (mudou) mi.SaveAndReimport();
            var mat = ToonDaPasta($"{NPCS}/{nome}", nome, 0.7f);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            var b = Limites(go);
            float alvo = nome == "NpcCrianca" ? 1.22f : nome == "NpcIdosa" ? 1.55f : ALTURA_HUMANO;
            float esc = b.size.y > 0.01f ? alvo / b.size.y : 1f;
            go.transform.localScale = Vector3.one * esc;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            var anim = go.GetComponent<Animator>(); if (!anim) anim = go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            bool humano = anim.avatar && anim.avatar.isHuman;
            PrefabUtility.SaveAsPrefabAsset(go, $"{PREFABS}/Npc/{nome}.prefab");
            Object.DestroyImmediate(go);
            return $"{nome}: humano={humano} escala={esc:0.00}";
        }

        public static GameObject Cenario(string nome) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS}/Cenario/{nome}.prefab");
        public static GameObject Npc(string nome) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS}/Npc/{nome}.prefab");
        public static string[] NomesNpc() => Directory.Exists(NPCS) ? Directory.GetDirectories(NPCS).Select(Path.GetFileName).Where(n => File.Exists($"{NPCS}/{n}/{n}.fbx")).OrderBy(n => n).ToArray() : new string[0];

        // ================================================================== variações dos figurantes

        const string VARIANTES = "Assets/_Heroi/Arte/Gerado/Figurantes";

        /// <summary>
        /// "Ferramenta generativa" dos figurantes: de cada NPC base gera N variações trocando a cor da roupa (giro de matiz),
        /// do cabelo (tons escuros puxados para uma paleta de cabelo) e da pele (paleta de tons). Salva textura + material toon.
        /// </summary>
        public static List<Material> Variantes(string nome, int n)
        {
            var lista = new List<Material>();
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>($"{NPCS}/{nome}/{nome}_Toon.mat");
            if (baseMat == null) return lista;
            var tex = baseMat.GetTexture("_BaseMap") as Texture2D;
            if (tex == null) return lista;
            if (!AssetDatabase.IsValidFolder(VARIANTES)) Directory.CreateDirectory(VARIANTES);
            // lê a textura (reduzida a 1024)
            var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var ant = RenderTexture.active; RenderTexture.active = rt;
            var leitura = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
            leitura.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); leitura.Apply();
            RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
            var px = leitura.GetPixels32();
            Color[] cabelos = { new(0.12f, 0.1f, 0.1f), new(0.35f, 0.22f, 0.13f), new(0.55f, 0.33f, 0.18f), new(0.85f, 0.7f, 0.42f), new(0.62f, 0.2f, 0.14f), new(0.7f, 0.7f, 0.74f), new(0.22f, 0.26f, 0.42f), new(0.42f, 0.28f, 0.2f), new(0.9f, 0.82f, 0.62f), new(0.3f, 0.18f, 0.28f) };
            Color[] peles = { new(1f, 1f, 1f), new(0.95f, 0.88f, 0.82f), new(0.86f, 0.72f, 0.6f), new(0.7f, 0.52f, 0.4f), new(1.02f, 0.94f, 0.9f), new(0.78f, 0.62f, 0.5f), new(0.92f, 0.82f, 0.74f), new(0.62f, 0.45f, 0.34f), new(1f, 0.96f, 0.92f), new(0.84f, 0.68f, 0.56f) };
            var rng = new System.Random(nome.GetHashCode());
            for (int v = 0; v < n; v++)
            {
                string tPath = $"{VARIANTES}/{nome}_{v}.jpg", mPath = $"{VARIANTES}/{nome}_{v}.mat";
                if (!File.Exists(tPath))
                {
                    float giro = v == 0 ? 0f : (float)rng.NextDouble();
                    float sat = v == 0 ? 1f : 0.8f + (float)rng.NextDouble() * 0.5f;
                    float luz = v == 0 ? 1f : 0.85f + (float)rng.NextDouble() * 0.3f;
                    Color cab = cabelos[v % cabelos.Length], pele = peles[(v * 3 + 1) % peles.Length];
                    var outp = new Color32[px.Length];
                    for (int i = 0; i < px.Length; i++)
                    {
                        Color c = px[i];
                        Color.RGBToHSV(c, out float h, out float s, out float val);
                        bool ehPele = h > 0.0f && h < 0.11f && s > 0.12f && s < 0.62f && val > 0.5f;
                        Color o;
                        if (v == 0) o = c;
                        else if (ehPele) o = new Color(c.r * pele.r, c.g * pele.g, c.b * pele.b);
                        else if (val < 0.36f)
                        {
                            float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                            o = Color.Lerp(c, cab * (0.35f + lum * 2.2f), 0.7f);
                        }
                        else if (s > 0.16f) o = Color.HSVToRGB(Mathf.Repeat(h + giro, 1f), Mathf.Clamp01(s * sat), Mathf.Clamp01(val * luz));
                        else o = new Color(c.r * luz, c.g * luz, c.b * luz);
                        o.a = 1f;
                        outp[i] = o;
                    }
                    var t = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
                    t.SetPixels32(outp); t.Apply();
                    File.WriteAllBytes(tPath, t.EncodeToJPG(88));
                    Object.DestroyImmediate(t);
                    AssetDatabase.ImportAsset(tPath);
                }
                var mat = AssetDatabase.LoadAssetAtPath<Material>(mPath);
                if (!mat) { mat = new Material(baseMat); AssetDatabase.CreateAsset(mat, mPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                lista.Add(mat);
            }
            Object.DestroyImmediate(leitura);
            return lista;
        }

        internal static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Usado pelo montador: devolve o prefab do Tripo para o nome do personagem, se existir.
        public static GameObject Prefab(string chave)
            => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS}/{chave}.prefab");
    }
}
