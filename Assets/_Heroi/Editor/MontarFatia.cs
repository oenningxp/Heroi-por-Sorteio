#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Unity.AI.Navigation;

namespace Heroi.Editor
{
    /// <summary>
    /// Monta a fatia vertical (praça de Pedraluz + campo) do zero: Heroi ▸ Montar fatia vertical.
    /// Pode ser rodado de novo a qualquer momento: refaz a cena e os assets gerados.
    /// </summary>
    public static partial class MontarFatia
    {
        const string RAIZ = "Assets/_Heroi";
        const string ARTE = RAIZ + "/Arte";
        const string GERADO = ARTE + "/Gerado";
        const string MATS = ARTE + "/Materiais";
        const string CENA = RAIZ + "/Cenas/Fatia.unity";
        static readonly Dictionary<Material, Material> _toon = new();
        static readonly Dictionary<string, Material> _toonChave = new();
        static Shader _shToon;
        static System.Random _rng;
        static int _camadaPersonagem;

        [MenuItem("Heroi/Montar fatia vertical")]
        public static void Montar()
        {
            _ctrlInimigoHumano = null; _toon.Clear(); _toonChave.Clear(); _contJavali = 0; _parados.Clear(); _portasPedraluz.Clear(); _basesPovo = null; _pedraEstatua = null;
            _rng = new System.Random(42);
            Pastas();
            _shToon = Shader.Find("Heroi/Toon"); _casaBase = null; MateriaisDoJogo();
            _camadaPersonagem = GarantirCamada("Personagem", 8);
            _camadaArvore = GarantirCamada("Arvore", 9);
            _camadaMiudo = GarantirCamada("Miudo", 10);
            ConfigurarURP();

            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sol = Luz();
            Ambiente();
            var chao = ChaoMundo();
            var mundo = new GameObject("Mundo");
            SalasCompartilhadas(mundo.transform);
            Praca(mundo.transform);
            var portas = Cidade(mundo.transform);
            Aguas(mundo.transform);
            var arred = Arredores(mundo.transform);
            NaturezaMundo(mundo.transform);
            Campo(mundo.transform);
            Limites(mundo.transform);
            Estatuas(mundo.transform);

            var cam = CriarCamera();
            var dario = CriarDario(cam);
            Moradores();
            var gente = MoradoresMundo(mundo.transform);
            var inter = Interiores(mundo.transform, portas, out var entraCartorio, out var entraPalacio);
            var bestiario = Bestiario();
            var pf = new Dictionary<string, GameObject>();
            for (int i = 0; i < TIPOS.Length && i < bestiario.Length; i++) pf[TIPOS[i].id] = bestiario[i];
            Ninhos(mundo.transform, pf);
            Reinos(mundo.transform, pf);
            Tesouros(mundo.transform, pf);
            GarantirColisores(mundo.transform);
            AnotarCalcamento(mundo.transform);
            AjustarAudio(); TexturasSemCopia();
            CriarNavMesh(mundo, chao);
            var grupo = CriarGrupo(dario);
            EspelhoNaPraca(mundo.transform);
            HistoriaCena(pf, bestiario, gente, inter, entraCartorio, entraPalacio, arred, sol);
            var grama = GramaInstanciada(chao); GramadosDasVilas(grama);
            var graf = new GameObject("Graficos").AddComponent<Graficos>();
            graf.grama = grama; graf.camadaArvore = _camadaArvore; graf.camadaMiudo = _camadaMiudo;
            graf.ssao = AcharSsao();
            var retratos = Retratos(sol);
            Interface(retratos, dario);
            Sons();
            CriarEfeitos();
            CriarIconesSkills();

            // junta as malhas (desempenho): o mundo, menos o que liga/desliga ou se mexe
            var pastaC = GERADO + "/Combinado";
            if (AssetDatabase.IsValidFolder(pastaC)) AssetDatabase.DeleteAsset(pastaC);
            foreach (Transform filho in mundo.transform)
                if (filho.name != "Moradores" && filho.name != "Estatuas" && filho.name != "Limites" && filho.name != "Floresta" && filho.name != "Salas" && filho.name != "Interiores" && filho.name != "Tesouros")
                    Combinar(filho, 50f, "Colina", "Barreira", "Fogueira", "Agua", "Estatua", "Placa", "Povo", "Lojista", "Estalajadeiro", "Fila");
            // salas (casas, loja, pousada): cada uma vira poucas malhas; gente e portas ficam de fora
            foreach (var t in mundo.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith("Fixo ")).ToList()) Combinar(t, 700f, "Chama");
            ConferirMateriais(); ConferirAlturas(mundo.transform);
            EditorSceneManager.SaveScene(cena, CENA);
            var lista = EditorBuildSettings.scenes.Where(s => s.path != CENA).ToList();
            lista.Add(new EditorBuildSettingsScene(CENA, true));   // depois da cena de abertura
            EditorBuildSettings.scenes = lista.ToArray();
            SemCopiaNaRam();
            Debug.Log("[Heroi] Fatia vertical montada em " + CENA);
        }

        // ================================================================== básico

        static void Pastas()
        {
            foreach (var p in new[] { GERADO, MATS, MATS + "/Toon", ARTE + "/Retratos", ARTE + "/Prefabs", ARTE + "/Prefabs/Inimigos", ARTE + "/Animadores", RAIZ + "/Cenas", RAIZ + "/Dados" })
                if (!AssetDatabase.IsValidFolder(p)) Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
        }

        static int GarantirCamada(string nome, int indice)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var camadas = tm.FindProperty("layers");
            for (int i = 0; i < camadas.arraySize; i++)
                if (camadas.GetArrayElementAtIndex(i).stringValue == nome) return i;
            camadas.GetArrayElementAtIndex(indice).stringValue = nome;
            tm.ApplyModifiedProperties();
            return indice;
        }

        static void ConfigurarURP()
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.shadowDistance = 55f;
            urp.shadowCascadeCount = 2;
            urp.supportsHDR = true;
            urp.msaaSampleCount = 1;            // SMAA na câmera
            urp.renderScale = 1f;
            urp.supportsCameraDepthTexture = true;    // água (espuma na borda) e partículas suaves
            urp.supportsCameraOpaqueTexture = false;  // nenhum shader do jogo usa: era uma cópia da tela inteira por quadro à toa
            var so = new SerializedObject(urp);
            var soft = so.FindProperty("m_SoftShadowsSupported"); if (soft != null) soft.boolValue = true;
            var sres = so.FindProperty("m_MainLightShadowmapResolution"); if (sres != null) sres.intValue = 2048;
            var add = so.FindProperty("m_AdditionalLightsRenderingMode"); if (add != null) add.intValue = 1;
            so.ApplyModifiedProperties();
            // Forward+ no renderer
            var dados = so.FindProperty("m_RendererDataList");
            if (dados != null && dados.arraySize > 0 && dados.GetArrayElementAtIndex(0).objectReferenceValue is UniversalRendererData rd)
            {
                var sr = new SerializedObject(rd);
                var modo = sr.FindProperty("m_RenderingMode"); if (modo != null) modo.intValue = 2; // Forward+
                sr.ApplyModifiedProperties();
                // oclusão nos cantos: só no nível Bonito (Graficos liga). Em meia resolução, pela profundidade e depois dos opacos:
                // assim não precisa desenhar a cena inteira outra vez só para saber as normais
                foreach (var f in rd.rendererFeatures)
                {
                    if (f == null || !f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) continue;
                    f.SetActive(false);
                    var sf = new SerializedObject(f); var st = sf.FindProperty("m_Settings"); if (st == null) continue;
                    void Por(string nome, System.Action<SerializedProperty> a) { var q = st.FindPropertyRelative(nome); if (q != null) a(q); else Debug.LogWarning("[Heroi] SSAO sem " + nome); }
                    Por("Downsample", q => q.boolValue = true); Por("AfterOpaque", q => q.boolValue = true); Por("Source", q => q.intValue = 0);
                    Por("BlurQuality", q => q.intValue = 1); Por("Samples", q => q.intValue = 1); Por("Intensity", q => q.floatValue = 0.9f); Por("Radius", q => q.floatValue = 0.35f); Por("Falloff", q => q.floatValue = 60f);
                    sf.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f);
                }
            }
            EditorUtility.SetDirty(urp);
        }

        // ================================================================== luz, céu e pós

        static Light Luz()
        {
            var go = new GameObject("Sol");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.95f, 0.86f);
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            go.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            RenderSettings.sun = l;
            return l;
        }

        static void Ambiente()
        {
            var ceu = new Material(Shader.Find("Heroi/Ceu")) { name = "Ceu" };
            ceu = Salvar(ceu, MATS + "/Ceu.mat");
            RenderSettings.skybox = ceu;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.70f, 0.72f, 0.70f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.38f, 0.33f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.94f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 290f;

            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            var ton = perfil.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.None);   // o Neutro apagava o céu e a grama
            var bloom = perfil.Add<Bloom>(true); bloom.intensity.Override(0.35f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.65f);
            var cor = perfil.Add<ColorAdjustments>(true); cor.saturation.Override(15f); cor.contrast.Override(9f); cor.postExposure.Override(0.1f);
            var vin = perfil.Add<Vignette>(true); vin.intensity.Override(0.17f); vin.smoothness.Override(0.5f);
            var wb = perfil.Add<WhiteBalance>(true); wb.temperature.Override(4f);
            var lgg = perfil.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(0.98f, 1.0f, 1.04f, 0.0f));
            perfil = Salvar(perfil, MATS + "/PosProcesso.asset");
            // cada efeito precisa virar subitem do arquivo: sem isso o perfil volta vazio quando o Editor reabre, e a build saía sem cor nenhuma
            foreach (var c in perfil.components) { c.name = c.GetType().Name; c.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector; AssetDatabase.AddObjectToAsset(c, perfil); }
            EditorUtility.SetDirty(perfil); AssetDatabase.SaveAssets();
            var vol = new GameObject("Pos-processamento").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = perfil;
        }

        // ================================================================== chão com relevo

        static readonly Vector3 CAMPO = Terreno.CAMPO;

        /// <summary>Altura do terreno (a forma do mundo mora em Terreno.cs, usada também em tempo de jogo).</summary>
        public static float Altura(float x, float z) => Terreno.Altura(x, z);

        static MeshCollider Chao()
        {
            float x0 = Terreno.X0, x1 = Terreno.X1, z0 = Terreno.Z0, z1 = Terreno.Z1, passo = 2.5f;
            int nx = Mathf.RoundToInt((x1 - x0) / passo) + 1, nz = Mathf.RoundToInt((z1 - z0) / passo) + 1;
            var v = new Vector3[nx * nz]; var c = new Color[nx * nz]; var uv = new Vector2[nx * nz];
            Color grama = new(0.47f, 0.70f, 0.33f), gramaEsc = new(0.33f, 0.56f, 0.27f), gramaClara = new(0.62f, 0.78f, 0.36f);
            Color terra = new(0.72f, 0.60f, 0.44f), trigo = new(0.84f, 0.74f, 0.42f), pedraMorro = new(0.58f, 0.6f, 0.56f);
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = x0 + ix * passo, z = z0 + iz * passo;
                    float h = Altura(x, z);
                    int i = iz * nx + ix;
                    v[i] = new Vector3(x, h, z);
                    uv[i] = new Vector2(x, z) * 0.25f;
                    var col = Terreno.Cor(x, z, h);
                    c[i] = col;
                }
            var t = new List<int>();
            for (int iz = 0; iz < nz - 1; iz++)
                for (int ix = 0; ix < nx - 1; ix++)
                {
                    int a = iz * nx + ix, b = a + 1, d = a + nx, e = d + 1;
                    t.AddRange(new[] { a, d, b, b, d, e });
                }
            var m = new Mesh { name = "Chao", indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.colors = c; m.uv = uv; m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            m = Salvar(m, GERADO + "/Chao.asset");

            var go = new GameObject("Chao");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mat = NovoToon("Chao", Color.white, null);
            mat.SetFloat("_UsarVertCor", 1f);
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetColor("_ShadeColor", new Color(0.66f, 0.70f, 0.86f));
            mat.SetFloat("_RimForca", 0f);
            mat.SetFloat("_Faixa", -0.05f);
            mat.mainTexture = TexturaRuido();
            mat.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return mc;
        }

        static Texture2D TexturaRuido()
        {
            string p = GERADO + "/Ruido_Chao.png";
            var tex = new Texture2D(256, 256, TextureFormat.RGBA32, true);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float n = 0f, a = 0.5f, f = 1f / 32f;
                    for (int o = 0; o < 3; o++) { n += a * Mathf.PerlinNoise(x * f * 8f % 256, y * f * 8f % 256); a *= 0.5f; f *= 2f; }
                    float k = Mathf.Lerp(0.88f, 1.06f, n / 0.875f);
                    tex.SetPixel(x, y, new Color(k, k, k, 1));
                }
            File.WriteAllBytes(p, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(p);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        // ================================================================== kits (glTF) com material toon

        static GameObject Kit(string kit, string nome, Transform pai, Vector3 pos, float yaw, float escala = 1f, string categoria = "pedra")
        {
            string baseP = kit == "Monstros" ? $"{ARTE}/Monstros/{nome}.glb" : $"{ARTE}/Kits/{kit}/{nome}.gltf";
            var pref = AssetDatabase.LoadAssetAtPath<GameObject>(baseP);
            if (pref == null) pref = AssetDatabase.LoadAssetAtPath<GameObject>(baseP.Replace(".gltf", ".glb"));
            if (pref == null) { Debug.LogWarning("[Heroi] Falta peça: " + baseP); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pref, pai);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * escala;
            Toonizar(go, categoria);
            return go;
        }

        static Material _casaBase;
        /// <summary>Alvenaria de blocos: embasamento das casas e degraus do palácio.</summary>
        static Material MaterialBase()
        {
            if (!_casaBase) _casaBase = Salvar(NaMedida(NovoToon("Base", new Color(0.76f, 0.72f, 0.68f), null), "blocos", 2.8f), MATS + "/Casa_Base.mat");
            return _casaBase;
        }

        static void Toonizar(GameObject go, string categoria)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i]) mats[i] = ToonDe(mats[i], categoria);
                r.sharedMaterials = mats;
                if (categoria == "folha") r.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        static Material ToonDe(Material src, string categoria)
        {
            if (src.shader == _shToon) return src;
            bool trigal = categoria.StartsWith("trigo");   // o mesmo modelo em três tons: não vale o que já foi feito para o primeiro
            if (_toon.TryGetValue(src, out var m) && !trigal) return m;
            Texture tex = src.HasProperty("baseColorTexture") ? src.GetTexture("baseColorTexture") : src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
            Color cor = src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor") : src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            string n = src.name.ToLowerInvariant();
            if (n.Contains("windowglass")) cor = new Color(0.68f, 0.84f, 0.94f);
            bool vertice = n.Contains("vertex");
            string chave = $"{(tex ? AssetDatabase.GetAssetPath(tex) + "#" + tex.name : "-")}_{ColorUtility.ToHtmlStringRGBA(cor)}_{categoria}_{n.Contains("leaf") || n.Contains("leaves")}_{vertice}";
            if (_toonChave.TryGetValue(chave, out var igual)) { _toon[src] = igual; return igual; }
            bool folha = categoria == "folha" || categoria.StartsWith("trigo") || n.Contains("leaf") || n.Contains("leaves") || n.Contains("foliage") || n.Contains("grass") || n.Contains("flower") || n.Contains("petal") || n.Contains("vine");
            m = NovoToon(src.name + "_" + categoria, cor, tex);
            if (n.Contains("windowglass")) m.SetColor("_NoiteCor", LUZ_JANELA);
            if (vertice) m.SetFloat("_UsarVertCor", 1f);   // frutas, livros, poções e moedas: a cor vem pintada na malha
            if (folha)
            {
                m.SetFloat("_Cutoff", 0.45f);
                m.SetFloat("_Cull", 0f);
                m.SetShaderPassEnabled("SRPDefaultUnlit", false);   // folhagem sem contorno: metade das chamadas de desenho
                m.SetFloat("_NormalFofa", 0.85f);
                m.SetFloat("_OutlineWidth", 0f);
                m.SetColor("_ShadeColor", new Color(0.62f, 0.72f, 0.80f));
                m.SetFloat("_Faixa", -0.15f);
                m.SetFloat("_Suave", 0.12f);
                if (n.Contains("cherry")) { m.SetColor("_TingirCor", new Color(1f, 0.62f, 0.74f)); m.SetFloat("_Tingir", 0.75f); }
                if (categoria.StartsWith("trigo"))
                {
                    m.SetColor("_TingirCor", categoria == "trigo2" ? new Color(0.98f, 0.68f, 0.28f) : categoria == "trigo3" ? new Color(1f, 0.92f, 0.56f) : new Color(1f, 0.82f, 0.42f)); m.SetFloat("_Tingir", 0.85f);
                    m.SetColor("_ShadeColor", new Color(0.66f, 0.5f, 0.42f));
                }
            }
            else if (categoria == "piso")
            {
                m.SetColor("_BaseColor", cor * new Color(0.74f, 0.68f, 0.62f));
                m.SetFloat("_OutlineWidth", 0f);
                m.SetFloat("_RimForca", 0f);
            }
            else if (categoria == "monstro") { m.SetFloat("_OutlineWidth", 1.3f); m.SetFloat("_RimForca", 0.3f); }
            else if (categoria == "prop") m.SetFloat("_OutlineWidth", 0.7f);
            else m.SetFloat("_OutlineWidth", 0.9f);
            string caminho = $"{MATS}/Toon/{Limpo(src.name)}_{categoria}_{Mathf.Abs(AssetDatabase.GetAssetPath(src).GetHashCode()) % 10000}.mat";
            m = Salvar(m, caminho);
            _toon[src] = m; _toonChave[chave] = m;
            return m;
        }

        static Material NovoToon(string nome, Color cor, Texture tex)
        {
            var m = new Material(_shToon) { name = nome, enableInstancing = true };
            m.SetColor("_BaseColor", cor);
            if (tex) m.SetTexture("_BaseMap", tex);
            // sombra lilás-azulada, nunca preta
            m.SetColor("_ShadeColor", new Color(0.64f, 0.62f, 0.80f));
            m.SetColor("_OutlineColor", new Color(0.24f, 0.2f, 0.26f));
            return m;
        }

        static string Limpo(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());

        /// <summary>
        /// Grava o asset e devolve o objeto que vale daqui para a frente (use sempre o devolvido).
        /// Um material que já existe é atualizado no lugar. Antes era apagado e criado de novo, e tudo que já usava o
        /// antigo na mesma montagem ficava sem material: foi assim que as tábuas das pontes sumiram e as vigas ficaram rosa.
        /// </summary>
        static T Salvar<T>(T o, string caminho) where T : Object
        {
            var velho = AssetDatabase.LoadMainAssetAtPath(caminho);
            if (velho == o) return o;
            if (velho is Material antigo && o is Material novo)
            {
                EditorUtility.CopySerialized(novo, antigo);
                antigo.name = Path.GetFileNameWithoutExtension(caminho);
                EditorUtility.SetDirty(antigo);
                return antigo as T;
            }
            if (velho != null) AssetDatabase.DeleteAsset(caminho);
            AssetDatabase.CreateAsset(o, caminho);
            return o;
        }

        static void Caixa(GameObject go, Vector3 tamanho, Vector3 centro)
        {
            var bc = go.AddComponent<BoxCollider>(); bc.size = tamanho; bc.center = centro;
        }

        /// <summary>Caixa de colisão na forma da peça, alinhada com ela mesmo girada (encolhe só nos lados, não na altura).</summary>
        static void ColisorPelosLimites(GameObject go, float encolher = 0.9f)
        {
            if (!LimitesLocais(go, out var b)) return;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = new Vector3(b.size.x * encolher, b.size.y, b.size.z * encolher);
        }

        /// <summary>Limites das malhas no espaço da própria peça (sem o inchaço da caixa do mundo quando ela está girada).</summary>
        static bool LimitesLocais(GameObject go, out Bounds b)
        {
            b = new Bounds(); bool tem = false;
            var inv = go.transform.worldToLocalMatrix;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = inv * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            }
            // peças com ossos (baú que abre): usa os limites que ela ocupa no mundo
            foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for (int i = 0; i < 8; i++)
                {
                    var w = sk.bounds; var p = inv.MultiplyPoint3x4(w.center + Vector3.Scale(w.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            return tem;
        }

        static void Estatico(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        /// <summary>smoothstep dos shaders (o Mathf.SmoothStep da Unity é outra coisa).</summary>
        static float Suave(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // conversão Godot -> Unity (o glTF chega espelhado em X na Unity)
        static Vector3 G(Vector3 g) => new(-g.x, g.y, g.z);
        static float GY(float rad) => -rad * Mathf.Rad2Deg;

        // ================================================================== praça

        static void Praca(Transform mundo)
        {
            var praca = new GameObject("Praca").transform; praca.SetParent(mundo);
            // calçamento de paralelepípedos: malha gerada (disco + começo da estrada) com textura pintada em código
            Calcamento(praca);
            // fonte
            var fonte = new GameObject("Fonte"); fonte.transform.SetParent(praca);
            var pedra = NovoToon("Fonte_Pedra", new Color(0.86f, 0.84f, 0.8f), null); pedra = Salvar(pedra, MATS + "/Fonte_Pedra.mat");
            Material agua;
            var shAgua = Shader.Find("Heroi/Agua");   // água estilizada própria (Shaders/HeroiAgua.shader)
            if (shAgua)
            {
                agua = new Material(shAgua) { name = "Fonte_Agua" };
                agua.SetFloat("_Profundidade", 0.45f);
                agua.SetFloat("_EspumaLargura", 0.12f);
                agua.SetFloat("_Aneis", 1f); agua.SetFloat("_Ondas", 3.5f); agua.SetFloat("_Linhas", 0.3f);
            }
            else
            {
                agua = NovoToon("Fonte_Agua", new Color(0.45f, 0.78f, 0.96f), null);
                agua.SetFloat("_Emissao", 1f); agua.SetColor("_EmissaoCor", new Color(0.08f, 0.16f, 0.22f)); agua.SetFloat("_OutlineWidth", 0f); agua.SetFloat("_RimForca", 0.5f);
            }
            agua = Salvar(agua, MATS + "/Fonte_Agua.mat");
            // pedra esculpida (Blender) e a água nas duas bacias
            var esculpida = Cenario("FontePraca", fonte.transform, Vector3.zero, 0f);
            if (!esculpida)
            {
                Primitiva(PrimitiveType.Cylinder, fonte.transform, new Vector3(0, 0.12f, 0), new Vector3(5f, 0.12f, 5f), pedra);
                Primitiva(PrimitiveType.Cylinder, fonte.transform, new Vector3(0, 1.3f, 0), new Vector3(0.7f, 1f, 0.7f), pedra);
                Primitiva(PrimitiveType.Cylinder, fonte.transform, new Vector3(0, 2.25f, 0), new Vector3(2.2f, 0.12f, 2.2f), pedra);
            }
            Primitiva(PrimitiveType.Cylinder, fonte.transform, new Vector3(0, 0.56f, 0), new Vector3(4.42f, 0.02f, 4.42f), agua);
            Primitiva(PrimitiveType.Cylinder, fonte.transform, new Vector3(0, 2.33f, 0), new Vector3(1.94f, 0.03f, 1.94f), agua);
            // água que se mexe: jato, guarda-chuva, cortina e respingos (FonteAgua monta em tempo de jogo)
            var fa = fonte.AddComponent<FonteAgua>();
            var shQueda = Shader.Find("Heroi/AguaCaindo");
            if (shQueda) { fa.agua = new Material(shQueda) { name = "Fonte_Queda" }; fa.agua = Salvar(fa.agua, MATS + "/Fonte_Queda.mat"); }
            var shPart = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shPart)
            {
                var rp = new Material(shPart) { name = "Fonte_Respingo" };
                rp.SetFloat("_Surface", 1f); rp.SetFloat("_Blend", 0f);
                rp.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); rp.SetOverrideTag("RenderType", "Transparent");
                rp.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); rp.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                rp.SetInt("_ZWrite", 0); rp.renderQueue = 3100; rp.SetColor("_BaseColor", Color.white);
                rp = Salvar(rp, MATS + "/Fonte_Respingo.mat"); fa.respingo = rp;
            }
            var col = fonte.AddComponent<CapsuleCollider>(); col.radius = 2.66f; col.height = 6f; col.center = new Vector3(0, 1f, 0);
            Estatico(fonte);

            // bancos, barracas da feira e barris (mesmas posições do pedraluz.gd)
            foreach (var b in new[] { new Vector3(9.5f, 0, 0.5f), new Vector3(-6.5f, 0, 7.5f), new Vector3(-3.9f, 0, -9.4f), new Vector3(3.4f, 0, -9.6f) })
            {
                var u = G(b); float yaw = Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg;
                var bench = Kit("Props", "Bench", praca, u, yaw, 1f, "prop");
                if (bench) { ColisorPelosLimites(bench); Estatico(bench); }
            }
            var barracas = new (Vector3 p, string tipo, string a, string b)[]
            {
                (new Vector3(11.5f, 0, 3.5f), "Stall_Empty", "FarmCrate_Apple", "FarmCrate_Carrot"),
                (new Vector3(12f, 0, -4.5f), "Stall_Cart_Empty", "Barrel_Apples", "FarmCrate_Apple"),
                (new Vector3(-11f, 0, 5.5f), "Stall_Empty", "FarmCrate_Carrot", "Pot_1_Lid"),
            };
            foreach (var e in barracas)
            {
                var u = G(e.p); float yaw = Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg;
                var st = Kit("Props", e.tipo, praca, u, yaw, 1f, "prop");
                if (st) { ColisorPelosLimites(st, 0.85f); Estatico(st); }
                var q = Quaternion.Euler(0, yaw, 0);
                var c1 = Kit("Props", e.a, praca, u + q * new Vector3(0.5f, 0, 0.9f), yaw, 1f, "prop");
                var c2 = Kit("Props", e.b, praca, u + q * new Vector3(-0.5f, 0, 0.9f), yaw + 12f, 1f, "prop");
                if (c1) Estatico(c1); if (c2) Estatico(c2);
            }
            foreach (var (p, nome) in new[] { (new Vector3(5.4f, 0, 12.2f), "Barrel"), (new Vector3(6.2f, 0, 12.9f), "Barrel"), (new Vector3(11f, 0, 6.5f), "Crate_Wooden"), (new Vector3(11.2f, 0, 7.6f), "Crate_Wooden"), (new Vector3(-9.5f, 0, -6f), "Barrel"), (new Vector3(-10.4f, 0, -7f), "Crate_Wooden") })
            {
                var g = Kit("Props", nome, praca, G(p), (float)_rng.NextDouble() * 360f, 1f, "prop");
                if (g) { ColisorPelosLimites(g); Estatico(g); }
            }
            // lampiões
            foreach (var a in new[] { 30f, 150f, 210f, 330f })
            {
                var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad)) * 13.5f;
                var t = Kit("Props", "Torch_Metal", praca, p, a, 1.4f, "prop");
                if (t) { Estatico(t); var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0, 1.6f, 0); l.type = LightType.Point; l.range = 7f; l.intensity = 1.2f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None; }
            }
            foreach (float x in new[] { -4.8f, 4.8f }) { var ms = Cenario("MastroEstandarte", praca, new Vector3(x, 0, -16.4f), 0f); if (ms) Caixa(ms, new Vector3(0.9f, 4f, 0.9f), new Vector3(0, 2f, 0)); }
        }

        /// <summary>Anota os quadradinhos cobertos por calçamento (para o som dos passos).</summary>
        static void AnotarCalcamento(Transform mundo)
        {
            var celulas = new HashSet<long>();
            foreach (var mr in mundo.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.sharedMaterial || mr.sharedMaterial.name != "Calcamento") continue;
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles;
                for (int i = 0; i < v.Length; i++) v[i] = mf.transform.TransformPoint(v[i]);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude) / (Heroi.Pisos.LADO * 0.6f)));
                    for (int u = 0; u <= n; u++)
                        for (int w = 0; w <= n - u; w++)
                        {
                            var p = a + (b - a) * (u / (float)n) + (c - a) * (w / (float)n);
                            celulas.Add(Heroi.Pisos.Celula(p.x, p.z));
                        }
                }
            }
            new GameObject("Pisos").AddComponent<Heroi.Pisos>().calcados = celulas.ToList();
            Debug.Log($"[Heroi] Calçamento anotado: {celulas.Count} quadradinhos.");
        }

        static void Calcamento(Transform pai)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                foreach (var p in new[] { a, b, c, d }) { v.Add(new Vector3(p.x, Altura(p.x, p.z) + 0.035f, p.z)); uv.Add(new Vector2(p.x, p.z) * 0.3f); }
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            // disco em anéis
            int seg = 72; float[] raios = { 0f, 4f, 8f, 12f, 16.2f };
            for (int r = 0; r < raios.Length - 1; r++)
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    Vector3 P(float rr, float aa) => new(Mathf.Cos(aa) * rr, 0, Mathf.Sin(aa) * rr);
                    Quad(P(raios[r], a0), P(raios[r], a1), P(raios[r + 1], a1), P(raios[r + 1], a0));
                }
            // estrada calçada até o portão
            for (float z = 14f; z < 14f; z += 2f)
                Quad(new Vector3(-3.4f, 0, z), new Vector3(-3.4f, 0, z + 2f), new Vector3(3.4f, 0, z + 2f), new Vector3(3.4f, 0, z));
            var m = new Mesh { name = "Calcamento" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            m = Salvar(m, GERADO + "/Calcamento.asset");
            var go = new GameObject("Calcamento");
            go.transform.SetParent(pai);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mat = NovoToon("Calcamento", Color.white, TexturaPedras());
            mat.SetFloat("_OutlineWidth", 0f); mat.SetFloat("_RimForca", 0f); mat.SetFloat("_Faixa", -0.1f);
            mat.SetColor("_ShadeColor", new Color(0.66f, 0.68f, 0.84f));
            mat = Salvar(mat, MATS + "/Calcamento.mat");
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            Estatico(go);
        }

        /// <summary>Paralelepípedos (Voronoi que repete sem emenda): pedras bege/cinza quentes, rejunte escuro, borda arredondada.</summary>
        static Texture2D TexturaPedras()
        {
            const int N = 512, G = 8;
            var rng = new System.Random(7);
            var pts = new Vector2[G, G]; var cores = new Color[G, G];
            Color[] paleta = { new(0.80f, 0.75f, 0.67f), new(0.74f, 0.70f, 0.64f), new(0.84f, 0.79f, 0.70f), new(0.70f, 0.66f, 0.62f), new(0.78f, 0.71f, 0.60f) };
            for (int i = 0; i < G; i++) for (int j = 0; j < G; j++)
            {
                pts[i, j] = new Vector2(i + 0.2f + (float)rng.NextDouble() * 0.6f, j + 0.2f + (float)rng.NextDouble() * 0.6f);
                cores[i, j] = paleta[rng.Next(paleta.Length)] * (0.95f + (float)rng.NextDouble() * 0.08f);
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[N * N];
            Color rejunte = new(0.46f, 0.42f, 0.40f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Vector2 p = new((x + 0.5f) / N * G, (y + 0.5f) / N * G);
                    float d1 = 9, d2 = 9; Color c = Color.white;
                    int cx = (int)p.x, cy = (int)p.y;
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                    {
                        int ix = cx + dx, iy = cy + dy;
                        int wx = ((ix % G) + G) % G, wy = ((iy % G) + G) % G;
                        Vector2 q = pts[wx, wy] + new Vector2(ix - wx, iy - wy);
                        float d = (q - p).magnitude;
                        if (d < d1) { d2 = d1; d1 = d; c = cores[wx, wy]; } else if (d < d2) d2 = d;
                    }
                    float borda = d2 - d1;
                    float k = Suave(0.04f, 0.12f, borda);       // rejunte -> pedra
                    float bojo = Mathf.Lerp(0.88f, 1.04f, Suave(0.05f, 0.35f, borda)); // pedra levemente abaulada
                    float ruido = 0.96f + 0.06f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    px[y * N + x] = Color.Lerp(rejunte, c * bojo * ruido, k);
                }
            tex.SetPixels(px); tex.Apply();
            string caminho = GERADO + "/Paralelepipedos.png";
            File.WriteAllBytes(caminho, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(caminho);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        static GameObject Primitiva(PrimitiveType t, Transform pai, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos; go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        // ================================================================== casas (porte do construtor.gd: casa_vila)

        static void Casas(Transform mundo)
        {
            var casas = new GameObject("Casas").transform; casas.SetParent(mundo);
            var tamanhos = new[] { (6, 6, 2), (4, 6, 2), (6, 8, 2), (4, 4, 3), (6, 6, 2), (4, 6, 2), (6, 6, 2), (8, 8, 2) };
            int i = 0;
            foreach (int graus in new[] { 15, 45, 125, 150, 215, 240, 300, 325, 270 })
            {
                float a = graus * Mathf.Deg2Rad;
                var centroG = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (graus == 270 ? 25f : 22f);
                var tam = graus == 270 ? (8, 10, 3) : tamanhos[i % tamanhos.Length];
                CasaVila(casas, centroG, Mathf.PI / 2f - a, tam.Item1, tam.Item2, tam.Item3, 100 + i, graus == 270);
                i++;
            }
            // torres do portão da estrada (sul, +Z na Unity)
            foreach (float x in new[] { -6.5f, 6.5f })
                CasaVila(casas, new Vector3(x, 0, 34f), 0f, 4, 4, 3, 200 + (int)x, false, torre: true, porta: false);
        }

        static void CasaVila(Transform pai, Vector3 centroG, float rotG, int larg, int prof, int andares, int semente, bool grande, bool torre = false, bool porta = true)
        {
            var rng = new System.Random(semente); var rngFlor = new System.Random(semente ^ 977);
            var corpo = new GameObject(torre ? "Torre" : grande ? "Cartorio" : "Casa");
            corpo.transform.SetParent(pai);
            var u = G(centroG);
            u.y = Altura(u.x, u.z) - 0.05f;
            corpo.transform.position = u;
            corpo.transform.rotation = Quaternion.Euler(0, GY(rotG), 0);
            var casa = corpo.transform;
            const float ALT = 3.12f;
            float hx = larg / 2f, hz = prof / 2f;
            bool tijolo = grande || torre || rng.NextDouble() < 0.6;
            var lados = new (Vector3 origem, Vector3 dir, float yaw, int n, bool frente)[]
            {
                (new Vector3(-hx, 0, -hz), Vector3.right, Mathf.PI, larg >> 1, true),
                (new Vector3(-hx, 0, hz), Vector3.right, 0f, larg >> 1, false),
                (new Vector3(-hx, 0, -hz), Vector3.forward, -Mathf.PI / 2f, prof >> 1, false),
                (new Vector3(hx, 0, -hz), Vector3.forward, Mathf.PI / 2f, prof >> 1, false),
            };
            // base de pedra para esconder o desnível do terreno
            var baseM = MaterialBase();
            Primitiva(PrimitiveType.Cube, casa, new Vector3(0, -0.6f, 0), new Vector3(larg + 0.3f, 1.25f, prof + 0.3f), baseM);

            for (int andar = 0; andar < andares; andar++)
            {
                float y = andar * ALT;
                string mat = andar == 0 && tijolo ? "UnevenBrick" : "Plaster";
                foreach (var l in lados)
                    for (int i = 0; i < l.n; i++)
                    {
                        string nome = $"Wall_{mat}_Straight";
                        bool ehPorta = false;
                        if (porta && andar == 0 && l.frente && i == (l.n >> 1)) { nome = $"Wall_{mat}_Door_Round"; ehPorta = true; }
                        else if ((i + andar) % 2 == 1 || (andar > 0 && rng.NextDouble() < 0.5))
                            nome = rng.NextDouble() < 0.5 ? $"Wall_{mat}_Window_Wide_Round" : $"Wall_{mat}_Window_Thin_Round";
                        var posG = l.origem + l.dir * (1f + 2f * i) + new Vector3(0, y, 0);
                        var peca = Kit("Vila", nome, casa, G(posG), GY(l.yaw)) ?? Kit("Vila", "Wall_Plaster_Straight", casa, G(posG), GY(l.yaw));
                        if (nome.Contains("Window_Thin")) { Kit("Vila", "Window_Thin_Round1", casa, G(posG), GY(l.yaw)); Kit("Vila", "WindowShutters_Thin_Round_Open", casa, G(posG), GY(l.yaw)); }
                        else if (nome.Contains("Window_Wide"))
                        {
                            Kit("Vila", rng.NextDouble() < 0.7 ? "WindowShutters_Wide_Round_Open" : "WindowShutters_Wide_Round_Closed", casa, G(posG), GY(l.yaw));
                            // vidraça com cortina no vão (acende à noite) e, de vez em quando, uma floreira
                            JanelaDeVidro("JanelaLarga", casa, G(posG), GY(l.yaw));
                            if (andar > 0 && rngFlor.NextDouble() < 0.4) JanelaDeVidro("Floreira", casa, G(posG), GY(l.yaw));
                        }
                        if (ehPorta)
                        {
                            var b = Quaternion.Euler(0, GY(l.yaw), 0);
                            Kit("Vila", "Door_1_Round", casa, G(posG + Quaternion.AngleAxis(l.yaw * Mathf.Rad2Deg, Vector3.up) * new Vector3(-0.55f, 0, 0)), GY(l.yaw));
                            Kit("Vila", "DoorFrame_Round_WoodDark", casa, G(posG), GY(l.yaw));
                            var lamp = Kit("Props", "Lantern_Wall", casa, G(posG) + b * new Vector3(0.95f, 2.2f, 0.12f), GY(l.yaw), 1f, "prop");
                            if (lamp) { var lz = new GameObject("Luz").AddComponent<Light>(); lz.transform.SetParent(lamp.transform, false); lz.transform.localPosition = new Vector3(0, 0, 0.3f); lz.type = LightType.Point; lz.range = 5f; lz.intensity = 0.8f; lz.color = new Color(1f, 0.75f, 0.45f); lz.shadows = LightShadows.None; }
                        }
                    }
                foreach (float cx in new[] { -hx, hx })
                    foreach (float cz in new[] { -hz, hz })
                        Kit("Vila", "Corner_Exterior_Wood", casa, G(new Vector3(cx, y, cz)), 0f);
            }
            float topo = andares * ALT;
            Kit("Vila", torre ? "Roof_Tower_RoundTiles" : $"Roof_RoundTiles_{larg}x{prof}", casa, G(new Vector3(0, topo, 0)), 0f);
            if (!torre)
                foreach (float lado in new[] { -1f, 1f })
                    Kit("Vila", $"Roof_Front_Brick{larg}", casa, G(new Vector3(0, topo, lado * hz)), lado > 0 ? 0f : 180f);
            if (!torre && rng.NextDouble() < 0.7) Kit("Vila", "Prop_Chimney", casa, G(new Vector3(hx * 0.5f, topo + 1f, hz * 0.3f)), 0f);
            if (rng.NextDouble() < 0.5 && !torre) Kit("Vila", "Prop_Vine" + new[] { 1, 2, 4, 5 }[rng.Next(4)], casa, G(new Vector3(-hx + 0.2f, 0, -hz - 0.05f)), 180f, 1f, "folha");
            // miolo: quem olha pela janela ou por uma fresta do telhado vê um cômodo escuro e quente, não o vazio
            var miolo = Primitiva(PrimitiveType.Cube, casa, new Vector3(0, topo * 0.5f + 0.05f, 0), new Vector3(larg - 0.55f, topo + (torre ? 0.4f : 1.4f), prof - 0.55f), MaterialMiolo());
            miolo.name = "Miolo";
            miolo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (var col in miolo.GetComponents<Collider>()) Object.DestroyImmediate(col);
            float altCol = topo + (torre ? 6f : 3f);
            Caixa(corpo, new Vector3(larg + 0.2f, altCol, prof + 0.2f), new Vector3(0, altCol / 2f, 0));
            Estatico(corpo);
        }

        static void JanelaDeVidro(string nome, Transform casa, Vector3 local, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CENARIOS}/{nome}.prefab"); if (!pf) return;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, casa);
            g.transform.localPosition = local; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        static Material _miolo;
        /// <summary>Material do miolo das casas: marrom escuro que brilha de leve (parece um cômodo com lareira acesa).</summary>
        static Material MaterialMiolo()
        {
            if (_miolo) return _miolo;
            string p = MATS + "/Casa_Dentro.mat";
            var m = NovoToon("Casa_Dentro", new Color(0.15f, 0.105f, 0.085f), null);
            m.SetFloat("_OutlineWidth", 0f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_Emissao", 1f); m.SetColor("_EmissaoCor", new Color(0.075f, 0.045f, 0.03f));
            m.SetFloat("_RimForca", 0f);
            m = Salvar(m, p);
            _miolo = m;
            return m;
        }

        static Material _frontao;
        static Material MaterialFrontao()
        {
            if (_frontao) return _frontao;
            var m = NaMedida(NovoToon("Casa_Frontao", new Color(0.46f, 0.34f, 0.29f), null), "tabuas", 2.2f);
            m.SetFloat("_OutlineWidth", 0f); m.SetFloat("_RimForca", 0f); m.SetFloat("_Cull", 0f);
            return _frontao = Salvar(m, MATS + "/Casa_Frontao.mat");
        }

        // ================================================================== natureza

        static void Natureza(Transform mundo)
        {
            var nat = new GameObject("Natureza").transform; nat.SetParent(mundo);
            string[] arvores = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "CommonTree_4", "CherryBlossom_1", "Pine_1", "Pine_3", "Pine_4", "Pine_1" };
            string[] arbustos = { "Bush_Common", "Bush_Common_Flowers", "Bush_Large", "Bush_Large_Flowers" };
            string[] flores = { "Flower_1_Group", "Flower_2_Group", "Flower_3_Group", "Flower_4_Group", "Flower_7_Group", "Clover_1", "Clover_2", "Fern_1", "Plant_1", "Plant_2" };
            string[] pedras = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Rock_Big_1", "Rock_Big_2" };
            int n = 0;
            for (int tentativa = 0; tentativa < 2200 && n < 240; tentativa++)
            {
                float x = (float)(_rng.NextDouble() * 280 - 140), z = (float)(_rng.NextDouble() * 300 - 110);
                if (Livre(x, z, 9f)) continue;
                float h = Altura(x, z);
                if (h > 28f) continue;
                bool longe = new Vector2(x, z - 40).magnitude > 75f;
                string nome = arvores[_rng.Next(arvores.Length)];
                if (!longe && nome.StartsWith("Pine")) nome = "CommonTree_" + (1 + _rng.Next(5));
                var t = Kit("Natureza", nome, nat, new Vector3(x, h - 0.15f, z), (float)_rng.NextDouble() * 360f, 0.9f + (float)_rng.NextDouble() * 0.7f, "arvore");
                if (t) { var c = t.AddComponent<CapsuleCollider>(); c.radius = 0.45f; c.height = 5f; c.center = new Vector3(0, 2.5f, 0); Estatico(t); n++; }
            }
            for (int k = 0; k < 520; k++)
            {
                float x = (float)(_rng.NextDouble() * 220 - 110), z = (float)(_rng.NextDouble() * 230 - 70);
                if (Livre(x, z, 3f)) continue;
                float h = Altura(x, z);
                if (h > 18f) continue;
                double r = _rng.NextDouble();
                string nome = r < 0.55 ? flores[_rng.Next(flores.Length)] : r < 0.85 ? arbustos[_rng.Next(arbustos.Length)] : pedras[_rng.Next(pedras.Length)];
                bool pedra = nome.StartsWith("Rock");
                var g = Kit("Natureza", nome, nat, new Vector3(x, h - (pedra ? 0.25f : 0.05f), z), (float)_rng.NextDouble() * 360f, pedra ? 0.8f + (float)_rng.NextDouble() : 0.8f + (float)_rng.NextDouble() * 0.6f, pedra ? "pedra" : "folha");
                if (g) { if (pedra) ColisorPelosLimites(g, 0.8f); Estatico(g); }
            }
        }

        /// <summary>True se o ponto cai na praça, na estrada, nas casas ou na plantação (não pôr árvore lá).</summary>
        static bool Livre(float x, float z, float margem)
        {
            float dP = new Vector2(x, z).magnitude;
            if (dP < 30f + margem * 0.5f) return true;
            if (Mathf.Abs(x) < 6f + margem && z > 10f && z < CAMPO.z + 30f) return true;
            if (new Vector2(x - CAMPO.x, z - CAMPO.z).magnitude < 30f + margem * 0.3f) return true;
            return false;
        }

        static void Campo(Transform mundo)
        {
            var campo = new GameObject("Campo").transform; campo.SetParent(mundo);
            // plantação de trigo com cerca
            Vector3 c = CAMPO;
            for (int k = 0; k < 340; k++)
            {
                float x = c.x + (float)(_rng.NextDouble() * 24 - 12), z = c.z + (float)(_rng.NextDouble() * 26 - 13);
                var w = Kit("Natureza", "Grass_Wheat", campo, new Vector3(x, Altura(x, z) - 0.05f, z), (float)_rng.NextDouble() * 360f, 1.1f + (float)_rng.NextDouble() * 0.5f, k % 3 == 0 ? "trigo2" : k % 3 == 1 ? "trigo3" : "trigo");
                if (w) { Estatico(w); foreach (var r in w.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }   // meio milhão de vértices: sem redesenhar para a sombra
            }
            for (float z = c.z - 14f; z <= c.z + 14f; z += 2f)
                foreach (float x in new[] { c.x - 13.5f, c.x + 13.5f })
                { var f = Kit("Vila", "Prop_WoodenFence_Single", campo, new Vector3(x, Altura(x, z), z), 90f, 1f, "prop"); if (f) { ColisorPelosLimites(f, 1f); Estatico(f); } }
            for (float x = c.x - 12.5f; x <= c.x + 12.5f; x += 2f)
                foreach (float z in new[] { c.z - 14.5f, c.z + 14.5f })
                {
                    if (Mathf.Abs(x - c.x) < 3f && z < c.z) continue; // entrada
                    var f = Kit("Vila", "Prop_WoodenFence_Single", campo, new Vector3(x, Altura(x, z), z), 0f, 1f, "prop"); if (f) { ColisorPelosLimites(f, 1f); Estatico(f); }
                }
            // carroça e espantalho na beira
            var carroca = Kit("Vila", "Prop_Wagon", campo, new Vector3(CAMPO.x - 18f, Altura(CAMPO.x - 18f, CAMPO.z - 18f), CAMPO.z - 18f), 70f, 1f, "prop");
            if (carroca) { ColisorPelosLimites(carroca, 0.8f); Estatico(carroca); }
            var boneco = Kit("Props", "Dummy", campo, new Vector3(c.x - 2f, Altura(c.x - 2f, c.z + 2f), c.z + 2f), 200f, 1.2f, "prop");
            if (boneco) Estatico(boneco);
            // pedras do caminho até o campo
            for (float z = 26f; z < 26f; z += 2.4f)
            {
                var p = Kit("Natureza", "RockPath_Round_Small_" + (1 + _rng.Next(3)), campo, new Vector3((float)(_rng.NextDouble() * 3 - 1.5), Altura(0, z) - 0.03f, z), (float)_rng.NextDouble() * 360f, 1.4f, "pedra");
                if (p) Estatico(p);
            }
        }

        static void Limites(Transform mundo)
        {
            var lim = new GameObject("Limites").transform; lim.SetParent(mundo);
            void Parede(Vector3 p, Vector3 s) { var g = new GameObject("Parede"); g.transform.SetParent(lim); g.transform.position = p; g.AddComponent<BoxCollider>().size = s; }
            float cx = (Terreno.X0 + Terreno.X1) / 2f, cz = (Terreno.Z0 + Terreno.Z1) / 2f, lx = Terreno.X1 - Terreno.X0, lz = Terreno.Z1 - Terreno.Z0;
            Parede(new Vector3(Terreno.X0 + 12f, 40, cz), new Vector3(4, 160, lz));
            Parede(new Vector3(Terreno.MAR_X + 60f, 40, cz), new Vector3(4, 160, lz));   // a leste, o mar
            Parede(new Vector3(cx, 40, Terreno.Z0 + 12f), new Vector3(lx, 160, 4));
            Parede(new Vector3(cx, 40, Terreno.Z1 - 12f), new Vector3(lx, 160, 4));
        }

        // ================================================================== câmera e personagens

        static CameraHeroi CriarCamera()
        {
            var go = new GameObject("Camera Principal") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 520f; cam.fieldOfView = 58f;
            var corte = new float[32]; corte[_camadaArvore] = 185f; corte[_camadaMiudo] = 55f;
            cam.layerCullDistances = corte; cam.layerCullSpherical = true;
            var urp = go.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality = AntialiasingQuality.Medium;
            go.AddComponent<AudioListener>();
            var ch = go.AddComponent<CameraHeroi>();
            ch.colisao = 1 << 0;
            return ch;
        }

        static readonly Dictionary<string, AnimationClip> _clipes = new();

        static AnimationClip Clipe(string nome)
        {
            if (_clipes.Count == 0)
                foreach (var f in new[] { "UAL1_humanoide", "UAL2_humanoide" })
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{ARTE}/Animacoes/{f}.fbx"))
                        if (o is AnimationClip c && !c.name.StartsWith("__preview__")) _clipes[c.name] = c;
            _clipes.TryGetValue(nome, out var r);
            if (r == null) Debug.LogWarning("[Heroi] Falta clipe " + nome);
            return r;
        }

        /// <summary>
        /// Andar, correr e rolar do herói e das companheiras vêm do Mixamo quando os arquivos estão na pasta
        /// Arte/Mixamo (não vão para o GitHub: a licença não deixa redistribuir). Sem eles, valem os da UAL.
        /// </summary>
        static AnimationClip ClipeHeroi(string nome)
        {
            var (arq, ciclo) = nome == "Walk_Loop" ? ("X Bot@Standard Walk", true)
                             : nome == "Jog_Fwd_Loop" || nome == "Sprint_Loop" ? ("X Bot@Running", true)
                             : nome == "Roll" ? ("X Bot@Quick Roll To Run", false) : (null, false);
            if (arq == null) return Clipe(nome);
            string caminho = $"{ARTE}/Mixamo/{arq}.fbx";
            if (AssetImporter.GetAtPath(caminho) is not ModelImporter imp) return Clipe(nome);
            var atuais = imp.clipAnimations;
            if (imp.animationType != ModelImporterAnimationType.Human || atuais.Length == 0 || atuais[0].name != arq)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                var clipes = imp.defaultClipAnimations;
                foreach (var c in clipes)
                {
                    c.name = arq; c.loopTime = ciclo; c.loopPose = ciclo;
                    c.lockRootRotation = true; c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = false;   // quem move o personagem é o código
                }
                imp.clipAnimations = clipes;
                imp.SaveAndReimport();
            }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(caminho))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
            return Clipe(nome);
        }

        /// <summary>A mesma corrida serve ao trote e à disparada: a da disparada toca mais rápida.</summary>
        static void AcelerarCorrida(UnityEditor.Animations.BlendTree arvore)
        {
            var filhos = arvore.children;
            if (filhos.Length == 4 && filhos[2].motion == filhos[3].motion) { filhos[3].timeScale = 1.3f; arvore.children = filhos; }
        }

        static AnimatorController ControladorHeroi()
        {
            string p = ARTE + "/Animadores/Heroi.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            ac.AddParameter("Vel", AnimatorControllerParameterType.Float);
            ac.AddParameter("NoChao", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomocao", out var arvore, 0);
            arvore.blendParameter = "Vel";
            arvore.useAutomaticThresholds = false;
            arvore.AddChild(Clipe("Idle_Loop"), 0f);
            arvore.AddChild(ClipeHeroi("Walk_Loop"), 1.8f);
            arvore.AddChild(ClipeHeroi("Jog_Fwd_Loop"), 5f);
            arvore.AddChild(ClipeHeroi("Sprint_Loop"), 8.5f);
            AcelerarCorrida(arvore);
            sm.defaultState = loco;
            foreach (var n in new[] { "Sword_Light_A", "Sword_Light_A_Rec", "Sword_Light_B", "Sword_Light_B_Rec", "Sword_Light_C", "Sword_Light_C_Rec",
                                      "Sword_Heavy_A", "Sword_Heavy_A_Rec", "Sword_Dash", "Roll", "Hit_Chest", "Hit_Knockback", "Death01",
                                      // habilidades do grupo jogável (Tab): magias, travesseirada, arremesso
                                      "Spell_Simple_Shoot", "Spell_Double_Idle_Loop", "Spell_Double_Shoot_Loop", "Melee_Hook", "OverhandThrow", "Bow_Shoot", "Sword_GroundPound",
                                      // rios, lago e mar
                                      "Swim_Idle_Loop", "Swim_Fwd_Loop" })
            {
                var c = n == "Roll" ? ClipeHeroi(n) : Clipe(n == "OverhandThrow" && Clipe(n) == null ? "Spell_Simple_Shoot" : n);
                if (c == null) continue;
                var s = sm.AddState(n); s.motion = c;
            }
            var pulo = sm.AddState("Jump_Start"); pulo.motion = Clipe("Jump_Start");
            var ar = sm.AddState("Jump_Loop"); ar.motion = Clipe("Jump_Loop");
            var pouso = sm.AddState("Jump_Land"); pouso.motion = Clipe("Jump_Land");
            var t1 = pulo.AddTransition(ar); t1.hasExitTime = true; t1.exitTime = 0.9f; t1.duration = 0.1f;
            var t2 = ar.AddTransition(pouso); t2.hasExitTime = false; t2.duration = 0.05f; t2.AddCondition(AnimatorConditionMode.If, 0, "NoChao");
            var t2b = pulo.AddTransition(pouso); t2b.hasExitTime = false; t2b.duration = 0.05f; t2b.AddCondition(AnimatorConditionMode.If, 0, "NoChao");
            var t3 = pouso.AddTransition(loco); t3.hasExitTime = true; t3.exitTime = 0.5f; t3.duration = 0.15f;
            // golpes: voltar para a locomoção é feito pelo código (Dario.IrLivre)
            return ac;
        }

        static readonly Dictionary<string, AnimatorController> _parados = new();
        static AnimatorController ControladorParado(string clipe)
        {
            if (_parados.TryGetValue(clipe, out var feito) && feito) return feito;
            string p = $"{ARTE}/Animadores/Parado_{clipe}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            var sm = ac.layers[0].stateMachine;
            var s = sm.AddState("Parado"); s.motion = Clipe(clipe); sm.defaultState = s;
            _parados[clipe] = ac;
            return ac;
        }

        static AnimatorController _ctrlInimigoHumano;
        static AnimatorController ControladorInimigoHumano()
        {
            if (_ctrlInimigoHumano) return _ctrlInimigoHumano;
            string p = ARTE + "/Animadores/InimigoHumano.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            var sm = ac.layers[0].stateMachine;
            foreach (var n in new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sword_Light_A", "Hit_Chest", "Death01" })
            { var st = sm.AddState(n); st.motion = Clipe(n); if (n == "Idle_Loop") sm.defaultState = st; }
            _ctrlInimigoHumano = ac;
            return ac;
        }

        static GameObject Vrm(string nome, Transform pai)
        {
            // modelo do Tripo (malha Smart + textura + rig) tem prioridade sobre o VRM antigo
            var pref = TripoModelos.Prefab(nome) ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{ARTE}/Personagens/{nome}.vrm")
                       ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{ARTE}/Personagens/{(nome == "prefeita" || nome == "curandeira" ? "npc_m1" : nome == "guarda" ? "npc_h1" : "npc_h2")}.vrm");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pref, pai);
            go.name = "Modelo";
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
            return go;
        }

        static Heroi.Dario CriarDario(CameraHeroi cam)
        {
            var raiz = new GameObject("Dario");
            raiz.layer = _camadaPersonagem;
            raiz.transform.position = Terreno.INICIO + Vector3.up * 0.1f;
            var cc = raiz.AddComponent<CharacterController>();
            cc.height = 1.65f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.84f, 0); cc.stepOffset = 0.45f; cc.slopeLimit = 48f; cc.skinWidth = 0.04f;
            var modelo = Vrm("dario", raiz.transform);
            var anim = modelo.GetComponent<Animator>(); if (!anim) anim = modelo.AddComponent<Animator>();
            anim.runtimeAnimatorController = ControladorHeroi();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // espada na mão direita
            Transform mao = anim.avatar && anim.avatar.isHuman ? BuscarOsso(modelo.transform, anim, HumanBodyBones.RightHand) : null;
            Transform espada = null;
            if (mao)
            {
                var suporte = new GameObject("Espada").transform;
                suporte.SetParent(mao, false);
                NaPalma(suporte, mao, modelo.transform);
                // o modelo do Tripo é ampliado (1,53x): sem isto a espada cresce junto com ele
                suporte.localScale = Vector3.one / mao.lossyScale.x;
                // 75 cm no total (antes 1,02 m num herói de 1,68); sobe 4 cm para o meio do punho cair na palma
                var e = Kit("Props", "Sword_Bronze", suporte, new Vector3(0f, 0.04f, 0f), 0f, 0.66f, "prop");
                if (e) { e.transform.localRotation = Quaternion.identity; foreach (var t in e.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem; }
                espada = suporte;
                // rastro na ponta
                var ponta = new GameObject("Rastro");
                ponta.transform.SetParent(suporte, false);
                ponta.transform.localPosition = new Vector3(0, 0.6f, 0);
                var tr = ponta.AddComponent<TrailRenderer>();
                tr.time = 0.16f; tr.minVertexDistance = 0.03f;
                tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.38f), new Keyframe(1, 0f));
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.98f, 0.9f), 0), new GradientColorKey(new Color(1f, 0.82f, 0.45f), 1) },
                          new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0f, 1) });
                tr.colorGradient = g;
                var mt = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                mt.SetFloat("_Surface", 1f); mt.SetFloat("_Blend", 2f);
                mt.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mt.EnableKeyword("_BLENDMODE_ADD");
                mt.renderQueue = 3000;
                mt = Salvar(mt, MATS + "/Rastro.mat");
                tr.sharedMaterial = mt;
                tr.shadowCastingMode = ShadowCastingMode.Off;
                ponta.AddComponent<Rastro>();
            }
            var ap = modelo.AddComponent<Aparencia>();
            ap.cinzas = TexturasCinza(modelo);
            var d = raiz.AddComponent<Heroi.Dario>();
            d.anim = anim; d.cam = cam; d.modelo = modelo.transform; d.espada = espada;
            cam.alvo = raiz.transform;
            cam.transform.position = raiz.transform.position + new Vector3(0, 2.2f, 4.5f);
            return d;
        }

        /// <summary>
        /// Põe o cabo dentro do punho fechado (antes ficava preso no osso do pulso): o meio da palma, com a lâmina saindo
        /// do lado do indicador e o fio virado para onde apontam os nós dos dedos. Medido nos ossos da pose de montagem.
        /// </summary>
        static void NaPalma(Transform suporte, Transform mao, Transform modelo)
        {
            Transform Dedo(string fim) => modelo.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.EndsWith(fim));
            var medio = Dedo("RightHandMiddle1"); var indicador = Dedo("RightHandIndex1"); var minimo = Dedo("RightHandPinky1"); var polegar = Dedo("RightHandThumb2");
            if (!medio || !indicador || !minimo)
            {
                // rig sem dedos: 7 cm adiante do pulso, na direção do antebraço
                var ante = (mao.position - mao.parent.position).normalized;
                suporte.position = mao.position + ante * 0.07f; suporte.localRotation = Quaternion.Euler(0f, 0f, -90f);
                return;
            }
            var dedos = (medio.position - mao.position).normalized;
            var lamina = Vector3.ProjectOnPlane(indicador.position - minimo.position, dedos).normalized;
            var palma = Vector3.Cross(dedos, lamina).normalized;
            if (polegar && Vector3.Dot(polegar.position - mao.position, palma) < 0f) palma = -palma;
            suporte.position = Vector3.Lerp(mao.position, medio.position, 0.72f) + palma * 0.022f;
            suporte.rotation = Quaternion.LookRotation(palma, lamina);
        }

        static Transform BuscarOsso(Transform raiz, Animator anim, HumanBodyBones osso)
        {
            // GetBoneTransform só funciona em Play; no editor procuramos pelo nome mapeado no avatar
            var hd = anim.avatar.humanDescription;
            string nomeHumano = HumanTrait.BoneName[(int)osso];
            foreach (var hb in hd.human)
                if (hb.humanName == nomeHumano)
                    return raiz.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == hb.boneName);
            return null;
        }

        static List<GameObject> Moradores()
        {
            var lista = new List<GameObject>();
            var celestina = new GameObject("FalasCelestina");
            var conv = celestina.AddComponent<Conversavel>();
            conv.enabled = false;
            conv.nome = "Celestina";
            conv.falas = new List<Fala>
            {
                new("Celestina", "Ah, o herói do sorteio! Já se machucou? Não? Calma, o dia mal começou."),
                new("Celestina", "Curar é de graça, herói. A consulta é que custa 30 moedas. E a taxa de levantar do chão, mais 10."),
            };
            conv.respostas = new[] { "Pagar 30 moedas", "\"Põe na conta do reino.\"", "\"Eu me curo sozinho, valeu.\"" };
            conv.depoisResposta0 = new List<Fala> { new("Celestina", "Pronto, novinho em folha! Volte sempre. De preferência com mais moedas.") };
            conv.depoisResposta1 = new List<Fala> { new("Celestina", "O reino ainda me deve desde a Guerra dos Sapos. Anotei, viu? Com juros.") };
            conv.depoisResposta2 = new List<Fala> { new("Celestina", "Claro, claro. Te vejo daqui a cinco minutos, deitado no chão.") };
            lista.Add(celestina);

            return lista;
        }

        static GameObject Morador(string vrm, Vector3 pos, float yaw, string clipe, bool olharCentro = false)
        {
            var raiz = new GameObject(char.ToUpper(vrm[0]) + vrm.Substring(1));
            raiz.transform.position = new Vector3(pos.x, Altura(pos.x, pos.z), pos.z);
            if (olharCentro) yaw = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg + 180f;
            raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var m = Vrm(vrm, raiz.transform);
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ControladorParado(clipe);
            a.applyRootMotion = false;
            var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.7f; cap.radius = 0.3f; cap.center = new Vector3(0, 0.85f, 0);
            return raiz;
        }

        // ================================================================== javali

        static int _contJavali;

        // tipo, nome, IA, vida, dano, xp, modelo, tinta (alfa 0 = cor original), tamanho, velocidade, voa, cor do projétil
        struct TipoInimigo { public string id, nome, modelo; public Heroi.Inimigo.IA ia; public float vida, dano, tam, vel; public int xp; public Color tinta, projetil; public bool voa; }
        static TipoInimigo T(string id, string nome, Heroi.Inimigo.IA ia, float vida, float dano, int xp, string modelo, Color tinta, float tam = 1f, float vel = 1f, bool voa = false, Color? proj = null)
            => new TipoInimigo { id = id, nome = nome, ia = ia, vida = vida, dano = dano, xp = xp, modelo = modelo, tinta = tinta, tam = tam, vel = vel, voa = voa, projetil = proj ?? new Color(1f, 0.6f, 0.2f) };
        static readonly Color SEM = new(1, 1, 1, 0);
        const Heroi.Inimigo.IA INV = Heroi.Inimigo.IA.Investida, CORPO = Heroi.Inimigo.IA.Corpo, TIRO = Heroi.Inimigo.IA.Atirador;
        // porte da tabela TIPOS do inimigo.gd (mesmos números); modelos do Cute Animated Monsters recoloridos
        static readonly TipoInimigo[] TIPOS =
        {
            T("javali", "Javali Teimoso", INV, 30, 12, 12, "Pig", new Color(0.62f, 0.44f, 0.34f)),
            T("lobo", "Lobo Faminto", CORPO, 18, 6, 8, "Deer", new Color(0.55f, 0.58f, 0.68f)),
            T("sapo", "Sapo Rabugento", CORPO, 26, 8, 10, "Alien", new Color(0.5f, 0.78f, 0.38f), 1f, 0.8f),
            T("sapo_gigante", "Sapão do Brejo", INV, 70, 14, 30, "Alien", new Color(0.38f, 0.62f, 0.3f), 1.7f),
            T("burocrata", "Burocrata Menor", TIRO, 24, 8, 12, "Alien_Tall", new Color(0.45f, 0.42f, 0.55f), 1f, 1f, false, new Color(0.97f, 0.95f, 0.88f)),
            T("soldado", "Soldado do Rei Rival", CORPO, 40, 10, 15, "Cyclops", new Color(0.75f, 0.35f, 0.45f), 1f, 0.85f),
            T("golem", "Golem de Pedra", INV, 60, 16, 22, "Cyclops", new Color(0.62f, 0.6f, 0.58f), 1.4f),
            T("morcego", "Morcego", CORPO, 16, 6, 9, "Bat", SEM, 1f, 1.2f, true),
            T("caranguejo", "Caranguejo Bravo", CORPO, 36, 9, 13, "Crab", SEM, 1f, 0.75f),
            T("pirata", "Pirata de Água Doce", TIRO, 32, 9, 14, "Penguin", new Color(0.45f, 0.55f, 0.85f), 1f, 1f, false, new Color(0.2f, 0.2f, 0.22f)),
            T("escorpiao", "Escorpião das Dunas", INV, 44, 13, 16, "Crab", new Color(0.92f, 0.75f, 0.45f)),
            T("mumia", "Múmia Sonolenta", CORPO, 50, 11, 17, "Cactus", new Color(0.95f, 0.9f, 0.78f), 1f, 0.6f),
            T("copia", "Cópia Mágica", CORPO, 14, 7, 6, "Alien_Tall", new Color(0.75f, 0.55f, 1f), 1f, 1.1f),
            T("espirito", "Espírito Travesso", TIRO, 28, 9, 14, "Ghost", SEM, 1f, 1f, true, new Color(0.6f, 1f, 0.8f)),
            T("salamandra", "Salamandra", CORPO, 42, 12, 18, "GreenDemon", new Color(1f, 0.55f, 0.25f)),
            T("diabrete", "Diabrete", TIRO, 34, 12, 18, "Demon", SEM, 1f, 1f, true, new Color(1f, 0.55f, 0.15f)),
            T("lobo_neve", "Lobo da Neve", CORPO, 52, 13, 20, "Yeti", SEM, 1f, 1.05f),
            T("boneco_neve", "Boneco de Neve", TIRO, 46, 12, 20, "Panda", new Color(0.95f, 0.97f, 1f), 1f, 1f, false, new Color(0.95f, 0.98f, 1f)),
            T("servo", "Servo das Trevas", CORPO, 50, 14, 22, "Alien_Tall", new Color(0.45f, 0.2f, 0.25f), 1f, 0.95f),
            T("morcego_rubro", "Morcego Rubro", CORPO, 34, 13, 20, "Bat", new Color(1f, 0.35f, 0.4f), 1f, 1.3f, true),
            T("morto_vivo", "Morto-Vivo", CORPO, 60, 15, 24, "Skull", SEM, 1f, 0.65f),
            T("sombra", "Sombra", CORPO, 70, 18, 30, "Alien_Tall", new Color(0.4f, 0.25f, 0.6f), 1.1f),
        };


        static GameObject[] Bestiario()
        {
            var lista = new List<GameObject>();
            foreach (var t in TIPOS) lista.Add(PrefabInimigo(t));
            return lista.ToArray();
        }

        static GameObject PrefabInimigo(TipoInimigo tp)
        {
            var raiz = new GameObject(tp.nome);
            raiz.layer = _camadaPersonagem;
            var cc = raiz.AddComponent<CharacterController>();
            float alt = 0.9f * tp.tam;
            cc.height = Mathf.Max(0.85f, alt); cc.radius = 0.42f * Mathf.Max(1f, tp.tam * 0.8f); cc.center = new Vector3(0, cc.height / 2f + 0.02f, 0); cc.stepOffset = 0.3f;
            var corpo = new GameObject("Corpo").transform; corpo.SetParent(raiz.transform, false);
            // monstro do Tripo (quando existe) no lugar do modelo do pacote
            var pfTripo = TripoModelos.Prefab(tp.id);
            if (pfTripo != null)
            {
                var mt = (GameObject)PrefabUtility.InstantiatePrefab(pfTripo, corpo);
                mt.name = "Modelo";
                mt.transform.localPosition = Vector3.zero; mt.transform.localRotation = Quaternion.identity;
                var bt = new Bounds(mt.transform.position, Vector3.zero); bool temT = false;
                foreach (var r in mt.GetComponentsInChildren<Renderer>()) { if (!temT) { bt = r.bounds; temT = true; } else bt.Encapsulate(r.bounds); }
                var at = mt.GetComponent<Animator>();
                bool humanoide = at && at.avatar && at.avatar.isHuman;
                float alvoT = (humanoide ? 1.55f : tp.voa ? 0.8f : tp.id == "javali" || tp.id.StartsWith("lobo") ? 0.95f : 1.05f) * tp.tam;
                if (bt.size.y > 0.01f) mt.transform.localScale = mt.transform.localScale * (alvoT / bt.size.y);
                foreach (var t in mt.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
                var jt = raiz.AddComponent<Heroi.Inimigo>();
                jt.tipo = tp.id; jt.nomeExibido = tp.nome; jt.ia = tp.ia; jt.corpo = corpo; jt.voador = tp.voa;
                jt.vidaMax = tp.vida; jt.dano = tp.dano; jt.xp = tp.xp; jt.velMult = tp.vel; jt.corProjetil = tp.projetil;
                jt.alturaMira = (tp.voa ? 1.5f : humanoide ? 1.1f : 0.6f) * Mathf.Max(1f, tp.tam * 0.9f);
                if (humanoide)
                {
                    at.runtimeAnimatorController = ControladorInimigoHumano(); at.applyRootMotion = false; at.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                    jt.animador = at;
                    jt.animParado = "Idle_Loop"; jt.animAndar = "Walk_Loop"; jt.animCorrer = "Jog_Fwd_Loop"; jt.animAtaque = "Sword_Light_A"; jt.animDano = "Hit_Chest"; jt.animMorrer = "Death01";
                    cc.height = 1.6f * tp.tam; cc.center = new Vector3(0, cc.height / 2f + 0.02f, 0);
                }
                else { if (at) Object.DestroyImmediate(at); var sal = raiz.AddComponent<Saltitar>(); sal.corpo = mt.transform; sal.voa = tp.voa; sal.altura = alvoT; }
                var prefT = PrefabUtility.SaveAsPrefabAsset(raiz, $"{ARTE}/Prefabs/Inimigos/{tp.id}.prefab");
                Object.DestroyImmediate(raiz);
                return prefT;
            }
            var mon = Kit("Monstros", tp.modelo, corpo, Vector3.zero, 0f, 1f, "monstro");
            if (mon)
            {
                // tamanho: todos os monstros do pacote vêm em escalas diferentes; normaliza pela altura
                var b0 = new Bounds(mon.transform.position, Vector3.zero); bool tem = false;
                foreach (var r in mon.GetComponentsInChildren<Renderer>()) { if (!tem) { b0 = r.bounds; tem = true; } else b0.Encapsulate(r.bounds); }
                float alvoAlt = (tp.voa ? 0.75f : tp.id == "javali" ? 0.75f : 1.0f) * tp.tam;
                if (b0.size.y > 0.01f) mon.transform.localScale = Vector3.one * (alvoAlt / b0.size.y);
                if (tp.tinta.a > 0f)
                    foreach (var r in mon.GetComponentsInChildren<Renderer>())
                    {
                        var ms = r.sharedMaterials;
                        for (int i = 0; i < ms.Length; i++)
                        {
                            int k = _contJavali++;
                            var m = new Material(ms[i]) { name = tp.id + "_" + k };
                            m.SetColor("_BaseColor", Color.Lerp(tp.tinta, Color.white, 0.35f));
                            m.SetColor("_ShadeColor", Color.Lerp(tp.tinta, new Color(0.55f, 0.5f, 0.75f), 0.55f));
                            m = Salvar(m, $"{MATS}/Toon/Inimigo_{tp.id}_{k}.mat");
                            ms[i] = m;
                        }
                        r.sharedMaterials = ms;
                    }
                if (tp.id == "javali")
                {
                    var osso = NovoToon("Presa", new Color(0.98f, 0.95f, 0.86f), null); osso.SetFloat("_OutlineWidth", 1f);
                    osso = Salvar(osso, MATS + "/Toon/Presa.mat");
                    var b = new Bounds(mon.transform.position, Vector3.zero);
                    foreach (var r in mon.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    foreach (float lado in new[] { -1f, 1f })
                    {
                        var presa = Primitiva(PrimitiveType.Capsule, corpo, new Vector3(lado * b.extents.x * 0.35f, b.size.y * 0.35f, b.max.z - 0.05f), new Vector3(0.06f, 0.14f, 0.06f), osso);
                        presa.transform.localRotation = Quaternion.Euler(-35f, 0, lado * -25f);
                    }
                }
                foreach (var t in mon.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
            }
            var j = raiz.AddComponent<Heroi.Inimigo>();
            j.tipo = tp.id; j.nomeExibido = tp.nome; j.ia = tp.ia;
            j.corpo = corpo; j.voador = tp.voa;
            j.vidaMax = tp.vida; j.dano = tp.dano; j.xp = tp.xp; j.velMult = tp.vel;
            j.corProjetil = tp.projetil;
            j.alturaMira = (tp.voa ? 1.5f : 0.55f) * Mathf.Max(1f, tp.tam * 0.9f);
            j.animacao = mon ? mon.GetComponentInChildren<Animation>() : null;
            if (j.animacao)
            {
                foreach (AnimationState st in j.animacao)
                {
                    string n = st.name.ToLowerInvariant();
                    if (n.Contains("walk") || n.Contains("fly")) { if (j.animAndar == "") j.animAndar = st.name; }
                    else if (n.Contains("run") || n.Contains("gallop")) j.animCorrer = st.name;
                    else if (n.Contains("hit") || n.Contains("damage")) j.animDano = st.name;
                    else if (n.Contains("death") || n.Contains("die")) j.animMorrer = st.name;
                    else if (n.Contains("attack") || n.Contains("punch") || n.Contains("bite") || n.Contains("headbutt")) { if (j.animAtaque == "") j.animAtaque = st.name; }
                    else if (n.Contains("idle") && j.animParado == "") j.animParado = st.name;
                }
                if (j.animAndar == "") j.animAndar = j.animParado;
                j.animacao.playAutomatically = true;
            }
            var pref = PrefabUtility.SaveAsPrefabAsset(raiz, $"{ARTE}/Prefabs/Inimigos/{tp.id}.prefab");
            Object.DestroyImmediate(raiz);
            return pref;
        }

        // ================================================================== chefe

        static GameObject PrefabSirProtocolo()
        {
            string p = ARTE + "/Animadores/Chefe.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            ac.AddParameter("Vel", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomocao", out var arv, 0);
            arv.blendParameter = "Vel"; arv.useAutomaticThresholds = false;
            arv.AddChild(Clipe("Idle_Loop"), 0f); arv.AddChild(Clipe("Walk_Loop"), 1.8f); arv.AddChild(Clipe("Jog_Fwd_Loop"), 5f);
            sm.defaultState = loco;
            foreach (var n in new[] { "Sword_Heavy_A", "OverhandThrow", "Spell_Simple_Shoot", "Idle_Talking_Loop", "Hit_Chest", "Death01" })
            {
                var c = Clipe(n == "OverhandThrow" && Clipe(n) == null ? "Spell_Simple_Shoot" : n);
                var st = sm.AddState(n); st.motion = c;
                if (n != "Idle_Talking_Loop" && n != "Death01") { var t = st.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.15f; }
            }

            var raiz = new GameObject("Sir Protocolo");
            raiz.layer = _camadaPersonagem;
            var cc = raiz.AddComponent<CharacterController>();
            cc.height = 2.1f; cc.radius = 0.5f; cc.center = new Vector3(0, 1.07f, 0);
            bool tripo = TripoModelos.Prefab("sirprotocolo") != null;
            var m = Vrm("sirprotocolo", raiz.transform);
            m.transform.localScale *= 1.3f;
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ac; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // cartola de burocrata e uma pilha de formulários na mão
            var preto = NovoToon("Cartola", new Color(0.16f, 0.14f, 0.2f), null); preto = Salvar(preto, MATS + "/Toon/Cartola.mat");
            var papel = NovoToon("Formulario", new Color(0.97f, 0.95f, 0.88f), null); papel = Salvar(papel, MATS + "/Toon/Formulario.mat");
            var cabeca = tripo ? null : a.GetBoneTransform(HumanBodyBones.Head);   // o modelo do Tripo já tem o visual dele
            if (cabeca)
            {
                var aba = Primitiva(PrimitiveType.Cylinder, cabeca, new Vector3(0, 0.17f, 0), new Vector3(0.34f, 0.012f, 0.34f), preto);
                var copa = Primitiva(PrimitiveType.Cylinder, cabeca, new Vector3(0, 0.31f, 0), new Vector3(0.22f, 0.14f, 0.22f), preto);
                foreach (var g in new[] { aba, copa }) { var col = g.GetComponent<Collider>(); if (col) Object.DestroyImmediate(col); }
            }
            var mao = tripo ? null : a.GetBoneTransform(HumanBodyBones.LeftHand);
            if (mao)
            {
                var pilha = Primitiva(PrimitiveType.Cube, mao, new Vector3(0, -0.05f, 0.05f), new Vector3(0.16f, 0.09f, 0.22f), papel);
                var col = pilha.GetComponent<Collider>(); if (col) Object.DestroyImmediate(col);
            }
            foreach (var t in raiz.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
            var sp = raiz.AddComponent<Heroi.SirProtocolo>();
            sp.anim = a; sp.modelo = m.transform; sp.alturaMira = 1.9f;
            var pref = PrefabUtility.SaveAsPrefabAsset(raiz, ARTE + "/Prefabs/SirProtocolo.prefab");
            Object.DestroyImmediate(raiz);
            return pref;
        }

        static void HistoriaCena(Dictionary<string, GameObject> pf, GameObject[] bestiario, Gente gente, Interior inter, Portal entraCartorio, Portal entraPalacio, Arred arred, Light sol)
        {
            var go = new GameObject("Jogo");
            go.AddComponent<Jogo>();
            go.AddComponent<Progresso>();
            var clima = go.AddComponent<Clima>(); clima.sol = sol;
            var h = go.AddComponent<Historia>();
            h.arauto = gente.arauto; h.guarda = gente.guarda; h.prefeita = gente.prefeita; h.curandeira = gente.curandeira; h.cozinheiro = gente.cozinheiro; h.escriturario = gente.escriturario;
            h.escriva = inter.escriva; h.rei = inter.rei; h.multidao = inter.multidao.ToArray();
            h.portaCartorio = entraCartorio; h.portaPalacio = entraPalacio; h.saidaCartorio = inter.saidaCartorio; h.saidaPalacio = inter.saidaPalacio;
            h.salaTrono = new Vector3(Terreno.INTERIOR_X, 0, 600); h.salaCartorio = new Vector3(Terreno.INTERIOR_X, 0, 400);
            h.colina = arred.colina; h.barreiraPonte = arred.barreira; h.fogueira = arred.fogueira;
            h.prefabPorco = PrefabPorco();
            h.javali = pf["javali"]; h.lobo = pf["lobo"]; h.sapo = pf["sapo"]; h.sapoGigante = pf["sapo_gigante"]; h.burocrata = pf["burocrata"];
            h.sirProtocolo = PrefabSirProtocolo();
            h.bestiario = bestiario;
            var caps = go.AddComponent<Capitulos>();
            caps.inimigos = bestiario;
            caps.generais = GeneraisPrefabs();
        }

        static ScriptableRendererFeature AcharSsao()
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return null;
            var so = new SerializedObject(urp);
            var l = so.FindProperty("m_RendererDataList");
            if (l == null || l.arraySize == 0) return null;
            var rd = l.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
            if (rd == null) return null;
            foreach (var f in rd.rendererFeatures) if (f && f.name.Contains("Ambient")) return f;
            return null;
        }

        static Grama GramaInstanciada(MeshCollider chao)
        {
            var mat = new Material(Shader.Find("Heroi/Grama")) { name = "Grama", enableInstancing = true };
            mat = Salvar(mat, MATS + "/Grama.mat");
            var go = new GameObject("Grama");
            go.transform.position = new Vector3(0, 0, 40);
            var g = go.AddComponent<Grama>();
            g.material = mat; g.chao = chao; g.area = new Vector2(230, 250); g.densidade = 11f; g.distancia = 60f;
            g.zonasSemGrama = new List<Vector4>
            {
                new(0, 0, 0, 17f),                 // praça (círculo)
                new(0, 3.6f, 50f, 38f),            // estrada (retângulo)
                new(CAMPO.x + 14f, 12f, CAMPO.z + 4f, 13f), // plantação
            };
            return g;
        }

        // ================================================================== fase 2: grupo, navmesh, espelho, aparência

        /// <summary>
        /// Móvel, banco, barril, caixote e baú são obstáculo, não chão: sem isto o grupo subia na cama e na mesa
        /// (o passo do NavMesh é alto). Ponte, píer, palanque, escada e degraus continuam caminho.
        /// </summary>
        static int MarcarObstaculos(Transform mundo)
        {
            string[] caminho = { "Ponte", "Pier", "Palanque", "Stair", "Degrau", "Chao", "Colisao", "Arena", "Casa_Base", "Colina", "Limite", "Cube" };
            int n = 0;
            foreach (var c in mundo.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || c.gameObject.layer == _camadaArvore || c.GetComponentInParent<Unity.AI.Navigation.NavMeshModifier>()) continue;
                if (c.bounds.size.y > 3.2f || Mathf.Max(c.bounds.size.x, c.bounds.size.z) > 5.5f) continue;
                bool pisa = false;
                for (var t = c.transform; t && t != mundo && !pisa; t = t.parent) foreach (var k in caminho) if (t.name.StartsWith(k)) { pisa = true; break; }
                if (pisa) continue;
                var m = c.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>(); m.overrideArea = true; m.area = 1;   // 1 = não anda
                n++;
            }
            return n;
        }

        static void CriarNavMesh(GameObject mundo, MeshCollider chao)
        {
            Debug.Log($"[Heroi] {MarcarObstaculos(mundo.transform)} móveis e objetos marcados como obstáculo.");
            var go = new GameObject("NavMesh");
            var nav = go.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            nav.layerMask = ~(1 << _camadaPersonagem);
            // o reino é grande: voxel e bloco maiores para assar rápido
            nav.overrideVoxelSize = true; nav.voxelSize = 0.3f;
            nav.overrideTileSize = true; nav.tileSize = 256;
            nav.BuildNavMesh();
        }

        static AnimatorController ControladorCompanheira()
        {
            string p = ARTE + "/Animadores/Companheira.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            ac.AddParameter("Vel", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomocao", out var arv, 0);
            arv.blendParameter = "Vel"; arv.useAutomaticThresholds = false;
            arv.AddChild(Clipe("Idle_Loop"), 0f); arv.AddChild(ClipeHeroi("Walk_Loop"), 1.8f); arv.AddChild(ClipeHeroi("Jog_Fwd_Loop"), 5f); arv.AddChild(ClipeHeroi("Sprint_Loop"), 8.5f);
            AcelerarCorrida(arv);
            sm.defaultState = loco;
            foreach (var n in new[] { "Melee_Hook", "Spell_Double_Idle_Loop", "Spell_Simple_Shoot", "Spell_Double_Shoot_Loop", "Sword_Regular_A", "IdleToLay", "LayToIdle", "Swim_Idle_Loop", "Swim_Fwd_Loop" })
            {
                var st = sm.AddState(n); st.motion = Clipe(n);
                if (n == "LayToIdle" || n == "Spell_Simple_Shoot" || n == "Melee_Hook" || n == "Sword_Regular_A")
                { var t = st.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.15f; }
            }
            return ac;
        }

        static Heroi.Companheira CriarCompanheira(string vrm, string nome, Heroi.Companheira.Papel papel, Vector3 lado, Vector3 pos, AnimatorController ac)
        {
            var raiz = new GameObject(nome);
            raiz.layer = _camadaPersonagem;
            raiz.transform.position = new Vector3(pos.x, Altura(pos.x, pos.z) + 0.05f, pos.z);
            var ag = raiz.AddComponent<UnityEngine.AI.NavMeshAgent>();
            ag.radius = 0.3f; ag.height = 1.6f; ag.baseOffset = 0f;
            ag.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            ag.enabled = false;   // a companheira liga quando o NavMesh já existe
            var m = Vrm(vrm, raiz.transform);
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ac; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var corpoFisico = raiz.AddComponent<CapsuleCollider>();   // os javalis esbarram nela (em vez de atravessar)
            corpoFisico.radius = 0.32f; corpoFisico.height = 1.6f; corpoFisico.center = new Vector3(0, 0.8f, 0);
            var rb = raiz.AddComponent<Rigidbody>(); rb.isKinematic = true;
            var c = raiz.AddComponent<Heroi.Companheira>();
            c.papel = papel; c.nome = nome; c.anim = a; c.modelo = m.transform; c.lado = lado;
            if (papel == Heroi.Companheira.Papel.Tanque)
            {
                c.vidaMax = 160f; c.vida = 160f;
                // escudo/travesseiro da Hilda: entra quando houver um modelo próprio
            }
            return c;
        }

        static Grupo CriarGrupo(Heroi.Dario dario)
        {
            var ac = ControladorCompanheira();
            var p = dario.transform.position;
            var go = new GameObject("Grupo");
            var g = go.AddComponent<Grupo>();
            g.celestina = CriarCompanheira("celestina", "Celestina", Heroi.Companheira.Papel.Curandeira, new Vector3(-2.3f, 0, -0.2f), p + new Vector3(-1.5f, 0, 1.2f), ac);
            g.lira = CriarCompanheira("lira", "Lira", Heroi.Companheira.Papel.Maga, new Vector3(2.3f, 0, -0.4f), p + new Vector3(1.5f, 0, 1.2f), ac);
            g.hilda = CriarCompanheira("hilda", "Hilda", Heroi.Companheira.Papel.Tanque, new Vector3(-3.4f, 0, -1.8f), p + new Vector3(0, 0, 2.5f), ac);
            // conversa com a Celestina (chegue bem perto dela e aperte E)
            var falas = GameObject.Find("FalasCelestina");
            if (falas)
            {
                var velho = falas.GetComponent<Conversavel>();
                var conv = g.celestina.gameObject.AddComponent<Conversavel>();
                conv.nome = "Celestina"; conv.raio = 1.4f; conv.girar = false;
                conv.falas = velho.falas; conv.respostas = velho.respostas;
                conv.depoisResposta0 = velho.depoisResposta0; conv.depoisResposta1 = velho.depoisResposta1; conv.depoisResposta2 = velho.depoisResposta2;
                Object.DestroyImmediate(falas);
            }
            // a bolsa que ela perde
            var bolsa = new GameObject("BolsaCelestina");
            var vis = new GameObject("Visual"); vis.transform.SetParent(bolsa.transform, false);
            Kit("Props", "Pouch_Large", vis.transform, Vector3.zero, 0f, 1.4f, "prop");
            bolsa.AddComponent<Coletavel>();
            var luz = new GameObject("Brilho").AddComponent<Light>(); luz.transform.SetParent(bolsa.transform, false);
            luz.transform.localPosition = Vector3.up * 0.6f; luz.type = LightType.Point; luz.range = 3f; luz.intensity = 1.2f; luz.color = new Color(1f, 0.85f, 0.45f);
            g.prefabBolsa = PrefabUtility.SaveAsPrefabAsset(bolsa, ARTE + "/Prefabs/Bolsa.prefab");
            Object.DestroyImmediate(bolsa);
            return g;
        }

        static void EspelhoNaPraca(Transform mundo)
        {
            var go = new GameObject("Espelho");
            go.transform.SetParent(mundo);
            var pos = G(new Vector3(-9.8f, 0, -2.2f));
            go.transform.position = new Vector3(pos.x, Altura(pos.x, pos.z), pos.z);
            go.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg, 0);
            var madeira = NovoToon("Espelho_Moldura", new Color(0.55f, 0.38f, 0.24f), null); madeira = Salvar(madeira, MATS + "/Espelho_Moldura.mat");
            var vidro = NovoToon("Espelho_Vidro", new Color(0.75f, 0.88f, 0.98f), null);
            vidro.SetFloat("_Emissao", 1f); vidro.SetColor("_EmissaoCor", new Color(0.25f, 0.32f, 0.4f)); vidro.SetFloat("_RimForca", 0.8f); vidro.SetFloat("_OutlineWidth", 0f);
            vidro = Salvar(vidro, MATS + "/Espelho_Vidro.mat");
            if (!Cenario("EspelhoMagico", go.transform, go.transform.position, go.transform.eulerAngles.y))
            {
                Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, 1.25f, 0), new Vector3(1.3f, 2.3f, 0.12f), madeira);
                Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, 1.25f, 0.07f), new Vector3(1.05f, 2.0f, 0.02f), vidro);
            }
            Caixa(go, new Vector3(1.3f, 2.5f, 0.5f), new Vector3(0, 1.25f, 0));
            go.AddComponent<Espelho>();
            Estatico(go);
        }

        /// <summary>Versões em tons de cinza das texturas do cabelo, olhos e roupas (para pintar de qualquer cor).</summary>
        static List<Aparencia.TexturaCinza> TexturasCinza(GameObject modelo)
        {
            var lista = new List<Aparencia.TexturaCinza>();
            var vistos = new HashSet<string>();
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string nome = m.name.Replace(" (Instance)", "");
                    bool quer = nome.Contains("_HAIR") || nome.Contains("FaceBrow") || nome.Contains("EyeIris") || nome.Contains("Tops") || nome.Contains("Bottoms");
                    if (!quer || !vistos.Add(nome) || m.mainTexture == null) continue;
                    var tex = m.mainTexture;
                    var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(tex, rt);
                    var ant = RenderTexture.active; RenderTexture.active = rt;
                    var t2 = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                    t2.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); t2.Apply();
                    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
                    var px = t2.GetPixels();
                    double soma = 0; int n = 0;
                    foreach (var c in px) if (c.a > 0.5f) { soma += c.r * 0.299 + c.g * 0.587 + c.b * 0.114; n++; }
                    float media = n > 0 ? (float)(soma / n) : 0.5f;
                    float k = 0.8f / Mathf.Max(0.05f, media);   // a média vira 80% de brilho
                    for (int i = 0; i < px.Length; i++)
                    {
                        float l = Mathf.Clamp01((px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f) * k);
                        px[i] = new Color(l, l, l, px[i].a);
                    }
                    t2.SetPixels(px); t2.Apply();
                    string caminho = $"{ARTE}/Retratos/Cinza_{Limpo(nome)}.png";
                    File.WriteAllBytes(caminho, t2.EncodeToPNG());
                    Object.DestroyImmediate(t2);
                    AssetDatabase.ImportAsset(caminho);
                    lista.Add(new Aparencia.TexturaCinza { material = nome, textura = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho) });
                }
            return lista;
        }

        // ================================================================== retratos (render dos VRM)

        static Dictionary<string, Texture2D> Retratos(Light sol)
        {
            var res = new Dictionary<string, Texture2D>();
            var fogAntes = RenderSettings.fog; RenderSettings.fog = false;
            var camGo = new GameObject("CamRetrato");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f;
            var ud = camGo.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = false;
            var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            foreach (var nome in new[] { "dario", "celestina", "lira", "hilda" })
            {
                var raiz = new GameObject("Retrato_" + nome);
                raiz.transform.position = new Vector3(500, -300, 500);
                var m = Vrm(nome, raiz.transform);
                var a = m.GetComponent<Animator>();
                var cabeca = a && a.avatar && a.avatar.isHuman ? BuscarOsso(m.transform, a, HumanBodyBones.Head) : null;
                Vector3 alvo = cabeca ? cabeca.position + Vector3.up * 0.06f : raiz.transform.position + Vector3.up * 1.45f;
                Vector3 frente = m.transform.forward;
                cam.transform.position = alvo + (frente * 0.95f + m.transform.right * -0.25f + Vector3.up * 0.04f);
                cam.transform.LookAt(alvo - Vector3.up * 0.04f);
                var luz = new GameObject("LuzRetrato").AddComponent<Light>();
                luz.type = LightType.Point; luz.range = 4f; luz.intensity = 0.45f; luz.color = new Color(1f, 0.95f, 0.9f);
                luz.transform.position = alvo + frente * 0.8f + Vector3.up * 0.5f;
                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
                else cam.Render();
                var antes = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
                RenderTexture.active = antes;
                string p = $"{ARTE}/Retratos/{nome}.png";
                File.WriteAllBytes(p, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(luz.gameObject);
                Object.DestroyImmediate(raiz);
                AssetDatabase.ImportAsset(p);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
                res[nome] = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            cam.targetTexture = null; rt.Release();
            Object.DestroyImmediate(camGo);
            RenderSettings.fog = fogAntes;
            return res;
        }

        // ================================================================== interface

        static void Interface(Dictionary<string, Texture2D> retratos, Heroi.Dario dario)
        {
            string tssP = RAIZ + "/Dados/Tema.tss";
            File.WriteAllText(tssP, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(tssP);
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tssP);
            ps = Salvar(ps, RAIZ + "/Dados/PainelHud.asset");

            var rt = new RenderTexture(256, 256, 16) { name = "Minimapa" };
            rt = Salvar(rt, GERADO + "/Minimapa.renderTexture");
            var camMapa = new GameObject("Camera Minimapa").AddComponent<Camera>();
            camMapa.orthographic = true; camMapa.orthographicSize = 42f;
            camMapa.transform.position = new Vector3(0, 80, 9); camMapa.transform.rotation = Quaternion.Euler(90, 180, 0);   // norte (-Z, o palácio) para cima
            camMapa.targetTexture = rt; camMapa.nearClipPlane = 1f; camMapa.farClipPlane = 200f;
            var corteMapa = new float[32]; corteMapa[_camadaMiudo] = 1f; corteMapa[_camadaArvore] = 120f; camMapa.layerCullDistances = corteMapa;
            camMapa.cullingMask = ~(1 << _camadaPersonagem);
            var ud = camMapa.gameObject.AddComponent<UniversalAdditionalCameraData>();
            ud.renderPostProcessing = false; ud.renderShadows = false;

            var go = new GameObject("HUD");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            var hud = go.AddComponent<Hud>();
            hud.nunito = AssetDatabase.LoadAssetAtPath<Font>(ARTE + "/Fontes/ZenMaruGothic-Medium.ttf");
            hud.cinzel = AssetDatabase.LoadAssetAtPath<Font>(ARTE + "/Fontes/Philosopher-Bold.ttf");
            hud.mapaMundo = MontarMapa.Gerar();
            retratos.TryGetValue("dario", out hud.retratoDario);
            retratos.TryGetValue("celestina", out hud.retratoCelestina);
            retratos.TryGetValue("lira", out hud.retratoLira);
            retratos.TryGetValue("hilda", out hud.retratoHilda);
            hud.texturaMapa = rt; hud.cameraMapa = camMapa;
            var dlg = go.AddComponent<Dialogo>(); dlg.hud = hud;
        }

        /// <summary>Desenhos das skills: os do pacote Swordsman Skills e os feitos para o jogo (Arte/Icones).</summary>
        static void CriarIconesSkills()
        {
            var lib = new GameObject("Ícones das Skills").AddComponent<IconesSkills>();
            string pacote = "Assets/Swordsman Skills Free Icons Art/PNG";
            foreach (var n in new[] { 1, 2, 3, 7, 8, 13, 14, 16, 25, 33, 38, 47 })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{pacote}/{n}.png");
                if (t) lib.texturas.Add(t); else Debug.LogWarning("[Heroi] Falta o ícone " + n);
            }
            foreach (var nome in new[] { "cel1", "cel2", "cel3", "cel4", "lir1", "lir2", "lir3", "lir4" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ARTE}/Icones/{nome}.png");
                if (t) lib.texturas.Add(t); else Debug.LogWarning("[Heroi] Falta o ícone " + nome);
            }
        }

        static void CriarEfeitos()
        {
            Heroi.Editor.ConverterHovl.Converter();
            var go = new GameObject("Biblioteca de Efeitos");
            var b = go.AddComponent<BibliotecaEfeitos>();
            const string P = "Assets/Hovl Studio/Magic effects pack/Prefabs/";
            foreach (var (nome, arq) in new[] {
                ("acerto", "Sparks/Sparks explode white"), ("acerto_critico", "Hits and explosions/Star hit"),
                ("poeira", "Smoke effects/Dust puff"), ("cura", "Character auras/Healing"),
                ("circulo_magico", "Magic circles/Magic circle"), ("explosao", "Hits and explosions/Explosion"),
                ("meteoros", "AoE effects/Meteors AOE"), ("impacto_chao", "AoE effects/Ground AOE explosion"),
                ("circulo_cura", "Magic circles/Healing circle"), ("circulo_gelo", "Magic circles/Freeze circle"), ("circulo_fogo", "Magic circles/Magic circle 2"),
                ("corte_area", "AoE effects/AoE slash orange"), ("aoe_chao", "AoE effects/Smoke AOE explosion"), ("gelo_area", "AoE effects/Snow AOE"),
                ("explosao_fogo", "Hits and explosions/Explosion"),
                ("acerto_estrela", "Hits and explosions/Star hit"), ("acerto_sagrado", "Hits and explosions/Holy hit"),
                ("acerto_neve", "Hits and explosions/Snow hit"), ("acerto_pedra", "Hits and explosions/Stones hit") })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(P + arq + ".prefab");
                if (pf) b.itens.Add(new BibliotecaEfeitos.Item { nome = nome, prefab = pf });
                else Debug.LogWarning("[Heroi] Falta efeito " + arq);
            }
        }

        static void Sons()
        {
            var go = new GameObject("Audio");
            var som = go.AddComponent<Som>();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { RAIZ + "/Audio/Sons" }))
                som.clipes.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
            var voz = go.AddComponent<Voz>();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { RAIZ + "/Audio/Falas" }))
                voz.falas.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
            var mus = go.AddComponent<Musica>();
            mus.calma = AssetDatabase.LoadAssetAtPath<AudioClip>(RAIZ + "/Audio/Musicas/in_tranquil_spring.ogg");
            mus.luta = AssetDatabase.LoadAssetAtPath<AudioClip>(RAIZ + "/Audio/Musicas/a_fight_in_the_fields.ogg");
        }
    }
}
#endif
