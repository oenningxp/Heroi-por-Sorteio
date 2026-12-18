#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    /// <summary>
    /// O reino inteiro: chão em pedaços, os 8 reinos novos (vilas com casas do Tripo, praça, barracas, estátua de viagem,
    /// moradores com missões, gente andando, ninhos de monstros e marcos de cada bioma), casas entráveis
    /// (salas compartilhadas) e os figurantes com variações de cor.
    /// </summary>
    public static partial class MontarFatia
    {
        // a frente (porta) das casas do Tripo: +Z do modelo
        const float FRENTE_TRIPO = 1f;

        // ================================================================== chão em pedaços

        static MeshCollider ChaoMundo()
        {
            const float PASSO = 4f, PEDACO = 200f;
            var raiz = new GameObject("Chao");
            var mat = NovoToon("Chao", Color.white, null);
            mat.SetFloat("_UsarVertCor", 1f);
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetColor("_ShadeColor", new Color(0.66f, 0.70f, 0.86f));
            mat.SetFloat("_RimForca", 0f);
            mat.SetFloat("_Faixa", -0.05f);
            mat.mainTexture = TexturaRuido();
            Salvar(mat, MATS + "/Chao.mat");
            string pasta = GERADO + "/Chao";
            if (AssetDatabase.IsValidFolder(pasta)) AssetDatabase.DeleteAsset(pasta);
            AssetDatabase.CreateFolder(GERADO, "Chao");
            MeshCollider meio = null;
            int n = Mathf.RoundToInt(PEDACO / PASSO) + 1;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (float px = Terreno.X0; px < Terreno.X1 + 400f; px += PEDACO)
                    for (float pz = Terreno.Z0; pz < Terreno.Z1; pz += PEDACO)
                    {
                        // mar aberto a leste: só água (sem chão) depois da borda
                        if (px > Terreno.X1) continue;
                        var v = new Vector3[n * n]; var c = new Color[n * n]; var uv = new Vector2[n * n];
                        for (int iz = 0; iz < n; iz++)
                            for (int ix = 0; ix < n; ix++)
                            {
                                float x = px + ix * PASSO, z = pz + iz * PASSO;
                                float h = Terreno.Altura(x, z);
                                int i = iz * n + ix;
                                v[i] = new Vector3(x - px, h, z - pz);
                                uv[i] = new Vector2(x, z) * 0.25f;
                                c[i] = Terreno.Cor(x, z, h);
                            }
                        var t = new int[(n - 1) * (n - 1) * 6]; int k = 0;
                        for (int iz = 0; iz < n - 1; iz++)
                            for (int ix = 0; ix < n - 1; ix++)
                            {
                                int a = iz * n + ix, b = a + 1, d = a + n, e = d + 1;
                                t[k++] = a; t[k++] = d; t[k++] = b; t[k++] = b; t[k++] = d; t[k++] = e;
                            }
                        var m = new Mesh { name = $"Chao_{px}_{pz}", indexFormat = IndexFormat.UInt32 };
                        m.vertices = v; m.colors = c; m.uv = uv; m.triangles = t;
                        m.RecalculateNormals(); m.RecalculateBounds();
                        AssetDatabase.CreateAsset(m, $"{pasta}/Chao_{(int)px}_{(int)pz}.asset");
                        var go = new GameObject(m.name); go.transform.SetParent(raiz.transform);
                        go.transform.position = new Vector3(px, 0, pz);
                        go.AddComponent<MeshFilter>().sharedMesh = m;
                        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                        var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
                        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                        if (px <= 0 && px + PEDACO > 0 && pz <= 0 && pz + PEDACO > 0) meio = mc;
                    }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return meio;
        }

        // ================================================================== peças do Tripo

        /// <summary>Peça de cenário do Tripo (casa, poço, barraca...) com a largura (ou altura) pedida. Colisor na caixa local.</summary>
        static GameObject Peca(string nome, Transform pai, Vector3 pos, float yaw, float largura, float altura = 0f, bool colisor = true)
        {
            var pf = TripoModelos.Cenario(nome);
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
            go.transform.position = pos; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float esc = altura > 0f ? altura / Mathf.Max(0.01f, b.size.y) : largura / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
            if (colisor)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(b.size.x * 0.86f, b.size.y, b.size.z * 0.86f);
            }
            go.transform.localScale = Vector3.one * esc;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Estatico(go);
            return go;
        }

        /// <summary>Metade da profundidade (em metros, já na escala) da peça: para achar a porta.</summary>
        static float MeiaProfundidade(GameObject go)
        {
            var bc = go.GetComponent<BoxCollider>();
            return bc ? bc.size.z * 0.5f / 0.86f * go.transform.localScale.z : 4f;
        }

        // ================================================================== figurantes

        static List<Povo.Base> _basesPovo;
        static List<Fala> _falasCasa;

        static AnimatorController ControladorFigurante()
        {
            string p = ARTE + "/Animadores/Figurante.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            ac.AddParameter("Vel", AnimatorControllerParameterType.Float);
            ac.AddParameter("Conversa", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomocao", out var arvore, 0);
            arvore.blendParameter = "Vel"; arvore.useAutomaticThresholds = false;
            arvore.AddChild(Clipe("Idle_Loop"), 0f);
            arvore.AddChild(Clipe("Walk_Loop"), 1.6f);
            sm.defaultState = loco;
            var conv = sm.AddState("Conversa"); conv.motion = Clipe("Idle_Talking_Loop");
            var t1 = loco.AddTransition(conv); t1.hasExitTime = false; t1.duration = 0.3f; t1.AddCondition(AnimatorConditionMode.If, 0, "Conversa");
            var t2 = conv.AddTransition(loco); t2.hasExitTime = false; t2.duration = 0.3f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Conversa");
            return ac;
        }

        /// <summary>Prefabs dos figurantes (um por NPC base do Tripo) e as 10 variações de cor de cada um.</summary>
        static List<Povo.Base> BasesPovo()
        {
            if (_basesPovo != null) return _basesPovo;
            _basesPovo = new List<Povo.Base>();
            var ac = ControladorFigurante();
            string pasta = ARTE + "/Prefabs/Figurantes";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(ARTE + "/Prefabs", "Figurantes");
            foreach (var nome in TripoModelos.NomesNpc())
            {
                var pf = TripoModelos.Npc(nome);
                if (pf == null) continue;
                var raiz = new GameObject("Figurante " + nome);
                raiz.layer = _camadaPersonagem;
                var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform);
                m.name = "Modelo";
                foreach (var t in m.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
                var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
                a.runtimeAnimatorController = ac; a.applyRootMotion = false;
                var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.6f; cap.radius = 0.28f; cap.center = new Vector3(0, 0.8f, 0);
                var f = raiz.AddComponent<Figurante>(); f.anim = a; f.corpo = m.GetComponentsInChildren<Renderer>();
                var conv = raiz.AddComponent<Conversavel>(); conv.nome = "Morador"; conv.raio = 2.2f; conv.anim = a;
                var salvo = PrefabUtility.SaveAsPrefabAsset(raiz, $"{pasta}/{nome}.prefab");
                Object.DestroyImmediate(raiz);
                var b = new Povo.Base { prefab = salvo, variantes = TripoModelos.Variantes(nome, 10) };
                _basesPovo.Add(b);
            }
            Debug.Log($"[Heroi] Figurantes: {_basesPovo.Count} bases, {_basesPovo.Sum(b => b.variantes.Count)} variações.");
            return _basesPovo;
        }

        static Povo PovoEm(Transform pai, string regiao, Vector3 centro, float raioRua, float raioPraca, int qtd, List<Fala> falas, List<Vector3> pontos)
        {
            var bases = BasesPovo();
            if (bases.Count == 0) return null;
            var go = new GameObject("Povo " + regiao); go.transform.SetParent(pai);
            go.transform.position = NoChao(centro.x, centro.z);
            var p = go.AddComponent<Povo>();
            p.bases = bases; p.regiao = regiao; p.raioRua = raioRua; p.raioPraca = raioPraca; p.quantidade = qtd;
            p.falas = falas; p.pontosParados = pontos ?? new List<Vector3>();
            return p;
        }

        /// <summary>Morador com nome (missão, loja, pousada): modelo base do Tripo com uma cor escolhida.</summary>
        static Conversavel MoradorBase(string baseNome, int variante, Vector3 pos, float yaw, string nome, Transform pai, string clipe = "Idle_Loop")
        {
            var raiz = new GameObject(nome); raiz.transform.SetParent(pai);
            raiz.transform.position = Terreno.EhInterior(pos) ? pos : NoChao(pos.x, pos.z, pos.y);
            raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var pf = TripoModelos.Npc(baseNome);
            GameObject m = pf ? (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform) : Vrm("npc_h1", raiz.transform);
            m.name = "Modelo";
            foreach (var t in m.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
            if (pf)
            {
                var vs = TripoModelos.Variantes(baseNome, 10);
                if (vs.Count > 0) foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = vs[variante % vs.Count];
            }
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ControladorParado(clipe); a.applyRootMotion = false;
            var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.7f; cap.radius = 0.3f; cap.center = new Vector3(0, 0.85f, 0);
            var conv = raiz.AddComponent<Conversavel>(); conv.nome = nome; conv.raio = 2.6f; conv.anim = a;
            return conv;
        }

        // ================================================================== casas por dentro (salas compartilhadas)

        class SalaInfo { public Vector3 entrada; public float yaw; }
        static readonly Dictionary<string, SalaInfo> _salas = new();
        static readonly List<(Vector3 porta, float yaw, string tipo)> _portasPedraluz = new();

        static void SalasCompartilhadas(Transform mundo)
        {
            var raiz = new GameObject("Salas").transform; raiz.SetParent(mundo);
            _salas.Clear();
            _falasCasa = new List<Fala>
            {
                new("Morador", "Visita! Tira o sapato. Não, pode deixar, o chão já é de terra mesmo."),
                new("Moradora", "Se veio cobrar o imposto do Rei, ele já levou até a panela."),
                new("Morador", "Você é o herói do sorteio? Meu primo também concorreu. Ele torceu pra perder."),
                new("Moradora", "Fica pra janta? Hoje é sopa de nabo. Ontem também. Amanhã também."),
                new("Morador", "Psiu... ouvi dizer que o Rei dorme de dia e some de noite. Esquisito, né?"),
                new("Moradora", "A Celestina passou aqui ontem e cobrou 10 moedas pra benzer a cabra."),
                new("Morador", "Pode olhar à vontade. Só não abre o baú. Nem eu sei o que tem lá."),
                new("Moradora", "Herói, se achar uma meia azul por aí, é minha. Some uma por semana."),
            };
            // casa: quarto e cozinha
            {
                var c = new Vector3(Terreno.INTERIOR_X, 0, 0);
                Sala(raiz, c, 12f, 10f, 4.2f, new Color(0.86f, 0.76f, 0.6f), new Color(0.56f, 0.4f, 0.28f));
                foreach (var (n, p, y) in new[] { ("Bed_Twin1", new Vector3(-4.3f, 0, -3.2f), 90f), ("Table_Large", new Vector3(1.5f, 0, -1f), 0f), ("Chair_1", new Vector3(0.3f, 0, -1f), 90f), ("Chair_1", new Vector3(2.7f, 0, -1f), -90f),
                    ("Cabinet", new Vector3(5.3f, 0, -3.8f), -90f), ("Shelf_Simple", new Vector3(-1.5f, 1.6f, -4.8f), 0f), ("Chest_Wood", new Vector3(-5.2f, 0, 1.5f), 90f), ("Barrel", new Vector3(5.2f, 0, 2.8f), 0f),
                    ("Pot_1_Lid", new Vector3(1.6f, 0.95f, -1.1f), 0f), ("Mug", new Vector3(1.1f, 0.95f, -0.8f), 0f), ("CandleStick", new Vector3(2.2f, 0.95f, -0.9f), 0f), ("Nightstand_Shelf", new Vector3(-5.2f, 0, -1.1f), 90f) })
                { var g = Kit("Props", n, raiz, c + p, y, 1f, "prop"); if (g && p.y < 0.1f) ColisorPelosLimites(g); }
                Lareira(raiz, c + new Vector3(4.3f, 0, -4.6f));
                var sala = raiz.gameObject.AddComponent<SalaCompartilhada>(); sala.tipo = "casa"; sala.lugarMorador = c + new Vector3(-1f, 0, 0.8f); sala.yawMorador = 180f; sala.falas = _falasCasa;
                var saida = Porta(raiz, "saida_casa", c + new Vector3(0, 0, 4.4f), Vector3.zero, 0f, "Sair"); saida.voltaDinamica = true;
                _salas["casa"] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, 3.3f), yaw = 180f };
            }
            // loja
            {
                var c = new Vector3(Terreno.INTERIOR_X, 0, 100);
                Sala(raiz, c, 12f, 10f, 4.5f, new Color(0.8f, 0.86f, 0.74f), new Color(0.5f, 0.36f, 0.26f));
                var mesa = NovoToon("Balcao", new Color(0.5f, 0.33f, 0.22f), null);
                var balcao = Primitiva(PrimitiveType.Cube, raiz, c + new Vector3(0, 0.5f, -1.8f), new Vector3(7f, 1f, 1f), mesa); balcao.AddComponent<BoxCollider>();
                foreach (var (n, p, y) in new[] { ("Shelf_Small_Bottles", new Vector3(-3.5f, 0, -4.7f), 0f), ("Shelf_Arch", new Vector3(0f, 0, -4.7f), 0f), ("Shelf_Small_Bottles", new Vector3(3.5f, 0, -4.7f), 0f),
                    ("Potion_1", new Vector3(-1.5f, 1f, -1.8f), 0f), ("Potion_2", new Vector3(-1f, 1f, -1.7f), 0f), ("Potion_4", new Vector3(1.3f, 1f, -1.9f), 0f), ("Coin_Pile", new Vector3(2.4f, 1f, -1.8f), 0f),
                    ("Barrel_Apples", new Vector3(-5f, 0, 2.5f), 0f), ("Crate_Wooden", new Vector3(5f, 0, 2.5f), 20f), ("Crate_Wooden", new Vector3(5.1f, 0, 3.6f), -10f), ("Bag", new Vector3(4.2f, 0, 3.2f), 0f) })
                { var g = Kit("Props", n, raiz, c + p, y, 1f, "prop"); if (g && p.y < 0.1f) ColisorPelosLimites(g); }
                var lojista = MoradorBase("NpcFeirante", 3, c + new Vector3(0, 0, -3f), 0f, "Lojista", raiz);
                lojista.gameObject.AddComponent<Loja>();
                var saida = Porta(raiz, "saida_loja", c + new Vector3(0, 0, 4.4f), Vector3.zero, 0f, "Sair"); saida.voltaDinamica = true;
                _salas["loja"] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, 3.3f), yaw = 180f };
            }
            // pousada / taverna
            {
                var c = new Vector3(Terreno.INTERIOR_X, 0, 200);
                Sala(raiz, c, 16f, 12f, 4.8f, new Color(0.78f, 0.6f, 0.44f), new Color(0.46f, 0.32f, 0.22f));
                var mesa = NovoToon("Balcao", new Color(0.5f, 0.33f, 0.22f), null);
                var bar = Primitiva(PrimitiveType.Cube, raiz, c + new Vector3(-4f, 0.55f, -3.5f), new Vector3(6f, 1.1f, 1f), mesa); bar.AddComponent<BoxCollider>();
                foreach (var (x, z) in new[] { (2f, -2f), (5f, 1f), (1f, 2.5f) })
                {
                    var g = Kit("Props", "Table_Large", raiz, c + new Vector3(x, 0, z), 0f, 1f, "prop"); if (g) ColisorPelosLimites(g);
                    Kit("Props", "Stool", raiz, c + new Vector3(x - 1.1f, 0, z), 0f, 1f, "prop"); Kit("Props", "Stool", raiz, c + new Vector3(x + 1.1f, 0, z), 0f, 1f, "prop");
                    Kit("Props", "Mug", raiz, c + new Vector3(x, 0.95f, z), 0f, 1f, "prop");
                }
                foreach (var (n, p, y) in new[] { ("Barrel", new Vector3(-7f, 0, -5f), 0f), ("Barrel", new Vector3(-6f, 0, -5.2f), 0f), ("Shelf_Small_Bottles", new Vector3(-4f, 0, -5.7f), 0f), ("Bed_Twin2", new Vector3(6.5f, 0, -4.2f), 0f), ("Bed_Twin2", new Vector3(4.3f, 0, -4.2f), 0f) })
                { var g = Kit("Props", n, raiz, c + p, y, 1f, "prop"); if (g) ColisorPelosLimites(g); }
                Lareira(raiz, c + new Vector3(7.5f, 0, 2f));
                var dono = MoradorBase("NpcLavrador", 5, c + new Vector3(-4f, 0, -4.4f), 0f, "Estalajadeiro", raiz);
                dono.gameObject.AddComponent<Pousada>();
                var sala = raiz.gameObject.AddComponent<SalaCompartilhada>(); sala.tipo = "pousada"; sala.lugarMorador = c + new Vector3(5f, 0, 2.2f); sala.yawMorador = -90f;
                sala.falas = new List<Fala> { new("Viajante", "Dizem que o Rei Demônio odeia segunda-feira. Faz sentido."), new("Bardo", "Estou compondo a balada do herói sorteado. Rima com... azarado?"), new("Mercenária", "Trabalho por moedas. A Celestina trabalha por moedas e por juros.") };
                var saida = Porta(raiz, "saida_pousada", c + new Vector3(0, 0, 5.4f), Vector3.zero, 0f, "Sair"); saida.voltaDinamica = true;
                _salas["pousada"] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, 4.2f), yaw = 180f };
            }
        }

        static void Lareira(Transform pai, Vector3 p)
        {
            var pedra = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Casa_Base.mat") ?? NovoToon("Lareira", new Color(0.6f, 0.58f, 0.55f), null);
            var l = Primitiva(PrimitiveType.Cube, pai, p + new Vector3(0, 0.9f, 0), new Vector3(2f, 1.8f, 0.8f), pedra); l.AddComponent<BoxCollider>();
            var chama = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Chama.mat");
            if (chama) Primitiva(PrimitiveType.Sphere, pai, p + new Vector3(0, 0.45f, 0.35f), new Vector3(0.6f, 0.5f, 0.3f), chama);
            var luz = new GameObject("Fogo").AddComponent<Light>(); luz.transform.SetParent(pai); luz.transform.position = p + new Vector3(0, 0.7f, 0.9f);
            luz.type = LightType.Point; luz.range = 6f; luz.intensity = 2.2f; luz.color = new Color(1f, 0.6f, 0.3f); luz.shadows = LightShadows.None;
        }

        /// <summary>Porta de casa do mundo: leva para a sala compartilhada do tipo e guarda onde voltar.</summary>
        static void PortaDeCasa(Transform pai, Vector3 porta, float yawPorta, string tipo)
        {
            if (!_salas.TryGetValue(tipo, out var s)) return;
            var fora = porta; fora.y = Altura(porta.x, porta.z) + 0.15f;
            var p = Porta(pai, "casa_" + tipo, fora, s.entrada, s.yaw, tipo == "loja" ? "Entrar na loja" : tipo == "pousada" ? "Entrar na pousada" : "Entrar");
            p.marcaRetorno = true; p.tipoInterior = tipo;
            p.retorno = fora + Quaternion.Euler(0, yawPorta, 0) * Vector3.forward * 1.2f; p.yawRetorno = yawPorta;
            p.raio = 2.2f;
        }

        // ================================================================== os reinos

        class Missao
        {
            public string id, quem, baseNpc, titulo, texto, alvo, item; public Secundaria.Tipo tipo; public int qtd, moedas, xp;
            public string[] pedido; public string entrega; public float ang, dist;
        }

        class Reino
        {
            public string id;
            public string[] casas;          // peças do Tripo (cenário) para as casas
            public string[] mobs;           // ids do bestiário
            public int nivel;
            public string[] arvores;        // nomes do kit Natureza ou "T:Peca" do Tripo
            public Missao[] missoes;
            public string[] falas;          // o que o povo diz
        }

        static Missao M(string id, string quem, string baseNpc, Secundaria.Tipo tipo, string alvo, int qtd, string titulo, string texto, string entrega, float ang, float dist, params string[] pedido)
            => new Missao { id = id, quem = quem, baseNpc = baseNpc, tipo = tipo, alvo = alvo, item = alvo, qtd = qtd, titulo = titulo, texto = texto, entrega = entrega, ang = ang, dist = dist, pedido = pedido };

        static readonly Dictionary<string, (string quem, string texto)> REACOES = new()
        {
            ["paes"] = ("Dario", "Pão com perna. Eu já vi de tudo nesse emprego."),
            ["gato"] = ("Hilda", "Um gato que dorme na taverna. Respeito."),
            ["lanternas"] = ("Celestina", "Lanterna perdida é lanterna sem dono. Só comentando."),
            ["espiritos"] = ("Dario", "Roubar meia do varal. Até os fantasmas daqui são burocratas."),
            ["moinho"] = ("Hilda", "Meditar sentado perto de um moinho? Eles estão é cochilando. Conheço o estilo."),
            ["catavento"] = ("Dario", "Cinco cata-ventos, uma moeda da sorte. Pela primeira vez, o pagamento combina comigo."),
            ["copias"] = ("Celestina", "Se forem iguais ao mago, cada cópia deve uma consulta. Vou cobrar todas."),
            ["morcegos_celeiro"] = ("Lira", "(faz mímica de morcego dançando, depois tapa os ouvidos)"),
            ["caranguejos"] = ("Dario", "Pedágio em beliscões. Já paguei imposto pior."),
            ["garrafas"] = ("Celestina", "Se alguma tiver um mapa do tesouro, a gente racha. Setenta, trinta. Pra mim."),
            ["piratas"] = ("Hilda", "Pirata com medo de sal. Igual eu com medo de acordar cedo."),
            ["conchas"] = ("Lira", "(encosta uma concha imaginária no ouvido e sorri)"),
            ["cantaros"] = ("Celestina", "Água no deserto. Eu cobraria o triplo. Ela cobra nada. Amadora."),
            ["mumias"] = ("Hilda", "Pôr alguém pra dormir? Finalmente uma missão na minha especialidade."),
            ["escorpioes"] = ("Dario", "Desconto pequeno. Do tamanho da minha vontade."),
            ["oasis"] = ("Lira", "(abana as mãos como quem diz: miragem, miragem!)"),
            ["cogumelos"] = ("Lira", "(aponta para os cogumelos e faz cara de quem ouve eles falando)"),
            ["lobos"] = ("Dario", "Lobos no bosque. Que surpresa. Próxima missão: peixes no rio."),
            ["balao"] = ("Celestina", "Um balão preso na árvore. O dono do balão paga quanto?"),
            ["ninhos"] = ("Hilda", "Ninho é só uma cama de galho. Os passarinhos entendem de descanso."),
            ["golems_trilha"] = ("Dario", "Golems de novo. Eles não têm casa, não?"),
            ["cristais"] = ("Celestina", "Cristais que brilham. Diz que é pra pesquisa. É pra mim. Pesquisa minha."),
            ["lobos_neve"] = ("Hilda", "Lobo de neve é só um cobertor que morde."),
            ["cume"] = ("Dario", "Subir o pico mais alto. Tem elevador? Não? Imaginei."),
            ["bonecos"] = ("Lira", "(faz um boneco de neve imaginário e coloca um chapéu nele)"),
            ["lenha"] = ("Hilda", "Lenha, fogo, cobertor, soneca. A ordem natural das coisas."),
            ["lobos_gelo"] = ("Celestina", "Pele de lobo do gelo vale ouro. Brincadeira. Ou não."),
            ["pesca"] = ("Dario", "Pescar no gelo. Finalmente uma missão sentado."),
            ["salamandras"] = ("Hilda", "Elas são quentinhas? Dá pra levar uma pra dormir?"),
            ["carvao"] = ("Celestina", "Carvão sujo, preço limpo. Vamos negociar depois."),
            ["diabretes"] = ("Dario", "Diabretes pregando peça. Eu sou o herói por sorteio. A peça já foi pregada em mim."),
            ["morcegos_brasa"] = ("Lira", "(faz mímica de morcego pegando fogo e corre em círculos)"),
            ["sombras"] = ("Hilda", "Sombras não dormem? Que vida triste."),
            ["vagalumes"] = ("Lira", "(junta as mãos como quem segura uma luzinha, encantada)"),
            ["mortos"] = ("Celestina", "Os mortos-vivos têm sindicato agora. Vão querer hora extra."),
            ["relogio"] = ("Dario", "Um relógio parado no fim da tarde. Pelo menos aqui nunca é segunda de manhã."),
        };

        const Secundaria.Tipo CACA = Secundaria.Tipo.Caca, COLETA = Secundaria.Tipo.Coleta, VISITA = Secundaria.Tipo.Visita;

        static readonly Reino[] REINOS =
        {
            new Reino { id = "pedraluz", casas = new[] { "CasaPedraluz", "CasaComercio" }, mobs = new string[0], nivel = 0,
                missoes = new[] {
                    M("paes", "Padeira Rosquinha", "NpcFeirante", COLETA, "pão fugitivo", 5, "Os pães fugiram", "Recolha 5 pães fugitivos nos Campos de Trigo.", "Voltaram todos! Um tentou se esconder num ninho de passarinho. Toma, pelo trabalho.", 0, 0,
                        "Herói! Assei tanto pão que eles criaram perna e fugiram pros Campos de Trigo.", "Traz de volta? Eles são lentos. Massa, né.") ,
                    M("gato", "Dona Filó", "NpcIdosa", VISITA, "Bigode, o gato", 1, "O gato Bigode", "Procure o gato Bigode perto da Taverna do Javali Bêbado.", "Ah, meu Bigode! Estava na taverna de novo, né? Puxou o avô.", 0, 0,
                        "Meu gato Bigode sumiu de novo. Toda noite ele vai pros lados da taverna.", "Dá uma olhadinha lá pra velha, herói?") } ,
                falas = new[] { "Dizem que o herói do sorteio nem queria ser herói. Igual a todo mundo.", "Comprei um bilhete da loteria do herói. Ainda bem que não ganhei!", "O palácio tá sempre fechado de noite. O Rei deve dormir cedo.", "Fila no cartório? Minha avó entrou nela em 1990.", "Cuidado com o porco da praça. Ele tem advogado.", "Olha o herói! Dá um autógrafo? Não? Tá bom." } },
            new Reino { id = "brumavale", casas = new[] { "CasaPedraluz", "CasaComercio" }, mobs = new[] { "sapo", "espirito", "burocrata" }, nivel = 1,
                missoes = new[] {
                    M("lanternas", "Pescador Neblino", "NpcMarinheiro", COLETA, "lanterna perdida", 4, "Lanternas na névoa", "Ache 4 lanternas perdidas no pântano (oeste de Brumavale).", "Agora dá pra ver o próprio pé de novo. Obrigado, herói!", 200, 70,
                        "Perdi minhas lanternas no pântano. Sem elas, pesco de olho fechado.", "Elas brilham, dá pra achar. Se a névoa deixar.") ,
                    M("espiritos", "Monge Orvalho", "NpcMonge", CACA, "espirito", 3, "Espíritos do brejo", "Afaste 3 espíritos travessos a leste de Brumavale.", "Paz no brejo. Ou quase. O sapo continua reclamando.", 20, 90,
                        "Espíritos travessos andam roubando as meias do varal.", "Afaste três deles, por favor. Com carinho. Ou com a espada.") } ,
                falas = new[] { "Névoa de novo? Aqui o sol só aparece com protocolo.", "A ponte reabriu? Preciso preencher um formulário pra comemorar?", "Meu sapo de estimação tem mais documentos que eu.", "Se sentir cheiro de brejo, é só a sopa.", "O Sir Protocolo ainda manda carta reclamando de você." } },
            new Reino { id = "ferrovento", casas = new[] { "CasaVento", "CasaPedraluz" }, mobs = new[] { "golem", "copia", "lobo", "morcego" }, nivel = 2,
                arvores = new[] { "Birch_1", "Birch_2", "Birch_3", "Birch_4", "Birch_5", "CommonTree_2", "CommonTree_4" },
                missoes = new[] {
                    M("moinho", "Moleira Brisa", "NpcLavrador", CACA, "golem", 3, "Golems no moinho", "Tire 3 golems de pedra que sentaram perto do moinho.", "As pás voltaram a girar! O pão da semana que vem agradece.", 30, 110,
                        "Uns golems de pedra sentaram em volta do moinho e não saem mais.", "Eles dizem que estão 'meditando'. Eu digo que estão atrapalhando.") ,
                    M("catavento", "Menino Zéfiro", "NpcCrianca", COLETA, "cata-vento", 5, "Cata-ventos voadores", "Ache 5 cata-ventos que o vento levou.", "Todos os cinco! Você é o herói mais rápido do vento.", 150, 120,
                        "O vento levou meus cata-ventos! Todos os cinco!", "Eles caíram pelos morros. Me ajuda? Eu te dou minha moeda da sorte.") ,
                    M("copias", "Professor Rajada", "NpcMonge", CACA, "copia", 4, "Cópias fugitivas", "Derrote 4 cópias mágicas soltas pelos campos.", "Ótimo. Agora só sobrou a original. E ela não sabe usar magia.", 260, 130,
                        "Um mago daqui fez cópias de si mesmo e elas fugiram.", "Nenhuma sabe magia, mas todas sabem dar cajadada. Cuidado.") ,
                    M("morcegos_celeiro", "Fazendeira Ventania", "NpcLavrador", CACA, "morcego", 4, "Morcegos no celeiro", "Espante 4 morcegos que tomaram o celeiro.", "O feno é das vacas de novo! Os morcegos foram pendurados em outro lugar.", 200, 120,
                        "Morcegos fizeram festa no meu celeiro. Dormem de dia e dançam de noite.", "Espanta quatro? As vacas não aguentam mais a música.") } ,
                falas = new[] { "Aqui venta tanto que o chapéu tem passaporte.", "O Mestre Bordão ensina magia sem magia. É mais barato.", "Segura o cabelo, herói! Lá vem rajada!", "Nosso moinho moeu até uma carta do Rei por engano.", "Ferrovento: o vento é de graça, o resto é caro." } },
            new Reino { id = "mares", casas = new[] { "CasaMares", "CasaComercio" }, mobs = new[] { "caranguejo", "pirata" }, nivel = 2,
                arvores = new[] { "T:Palmeira", "T:Palmeira", "CommonTree_1", "Bush_Large" },
                missoes = new[] {
                    M("caranguejos", "Capitão Sal", "NpcMarinheiro", CACA, "caranguejo", 4, "Caranguejos no cais", "Espante 4 caranguejos bravos da praia.", "O cais é nosso de novo! Ou dos peixes. Mas não dos caranguejos.", 300, 90,
                        "Os caranguejos tomaram a praia e cobram pedágio em beliscões.", "Quatro deles já bastam pra assustar o resto.") ,
                    M("garrafas", "Marola do Farol", "NpcNobre", COLETA, "garrafa com mensagem", 4, "Mensagens na areia", "Junte 4 garrafas com mensagem na beira do mar.", "Uma diz 'socorro', outra 'me esqueci do que ia escrever'. Obrigada!", 60, 110,
                        "O mar trouxe garrafas com mensagens. Eu coleciono!", "Estão espalhadas pela areia. Me traz quatro?") ,
                    M("piratas", "Guarda Maré", "NpcSoldado", CACA, "pirata", 3, "Piratas de água doce", "Derrote 3 piratas de água doce a oeste do porto.", "Eles juraram vingança. Em água doce. Vamos ficar bem.", 200, 150,
                        "Piratas de água doce estão assaltando os barcos do rio.", "Nunca viram o mar. Têm medo de sal. Mas batem forte.") ,
                    M("conchas", "Marisco", "NpcCrianca", COLETA, "concha cantante", 5, "Conchas cantantes", "Junte 5 conchas cantantes na praia.", "Escuta! Cada uma canta uma música diferente. Uma só sabe o hino.", 120, 120,
                        "As conchas cantantes aparecem quando a maré baixa!", "Pega cinco pra mim? Vou montar um coral.") } ,
                falas = new[] { "Peixe fresco! Fresco de ontem, mas fresco.", "A Almirante Maresia nunca saiu do porto. Ela enjoa.", "Cheiro de maresia é o perfume oficial do reino.", "Se um caranguejo te cumprimentar, não aperta a mão dele.", "O farol pisca em código. Diz: 'traz um lanche'." } },
            new Reino { id = "solcaldo", casas = new[] { "CasaDeserto" }, mobs = new[] { "escorpiao", "mumia" }, nivel = 3,
                arvores = new[] { "T:Cacto", "T:Palmeira", "DeadTree_1", "DeadTree_3" },
                missoes = new[] {
                    M("cantaros", "Aguadeira Duna", "NpcFeirante", COLETA, "cântaro d'água", 4, "Água para Solcaldo", "Recolha 4 cântaros d'água perto do oásis.", "Água! Hoje o banho é de balde inteiro. Toma, herói.", 340, 120,
                        "Uma tempestade de areia espalhou nossos cântaros d'água.", "Sem eles, a vila bebe areia. Me ajuda?") ,
                    M("mumias", "Vovó Areia", "NpcIdosa", CACA, "mumia", 3, "Hora de dormir", "Ponha 3 múmias sonolentas para dormir de novo.", "Silêncio de novo. Elas ressonam, mas pelo menos não andam.", 120, 140,
                        "As múmias acordaram com o barulho da feira e agora andam por aí bocejando.", "Ponha três delas pra dormir. Uma cantiga não resolveu.") ,
                    M("escorpioes", "Mercador Miragem", "NpcMonge", CACA, "escorpiao", 4, "Escorpiões na estrada", "Derrote 4 escorpiões das dunas na estrada.", "A estrada está livre. Agora o perigo é só o preço das minhas especiarias.", 220, 130,
                        "Os escorpiões fecharam a estrada da caravana.", "Quatro deles e a caravana passa. Te dou desconto. Pequeno.") ,
                    M("oasis", "Sultão Mormaço", "NpcNobre", VISITA, "oásis escondido", 1, "O oásis escondido", "Encontre o oásis escondido nas dunas ao norte de Solcaldo.", "Existe mesmo! Meu avô dizia que era miragem. Meu avô dizia muita coisa.", 30, 170,
                        "Dizem que existe um oásis escondido nas dunas. Ninguém volta pra contar.", "Porque ninguém acha o caminho de volta. Leva um mapa, herói.") } ,
                falas = new[] { "Faz tanto calor que o ovo frita antes de sair da galinha.", "O Gorgo jura que é feito de areia. Eu acho que é preguiça.", "Água aqui vale mais que ouro. Ouro não mata a sede.", "Não olha muito pro horizonte. Tem miragem de sorveteria.", "Areia no sapato é sorte. Aqui todo mundo é sortudo." } },
            new Reino { id = "bosque", casas = new[] { "CasaBosque" }, mobs = new[] { "lobo", "javali", "espirito", "morcego" }, nivel = 3,
                arvores = new[] { "GiantPine_1", "GiantPine_2", "GiantPine_3", "TallThick_1", "TallThick_2", "Pine_1", "Pine_3" },
                missoes = new[] {
                    M("cogumelos", "Colhedora Musgo", "NpcLavrador", COLETA, "cogumelo dourado", 6, "Cogumelos dourados", "Colha 6 cogumelos dourados no bosque.", "Seis! Vou fazer uma sopa que cura até preguiça.", 300, 110,
                        "Os cogumelos dourados só brotam uma vez por ano. Hoje é o dia!", "Colhe seis pra mim? Os lobos não me deixam ir.") ,
                    M("lobos", "Guarda Carvalho", "NpcSoldado", CACA, "lobo", 4, "Lobos famintos", "Afugente 4 lobos famintos da trilha.", "Trilha limpa. Os lobos foram reclamar com o Ignatius.", 30, 140,
                        "Lobos famintos estão rondando a trilha das carroças.", "Quatro deles e o bando aprende. Vai lá, herói.") ,
                    M("balao", "Broto", "NpcCrianca", VISITA, "balão da Broto", 1, "O balão preso", "Ache o balão da Broto preso numa árvore no fundo do bosque.", "Meu balão! Ele estava fugindo pra virar nuvem.", 200, 160,
                        "Meu balão subiu e enroscou numa árvore lá no fundo do bosque!", "Você é alto. Mais ou menos. Me ajuda?") ,
                    M("ninhos", "Vó Pinha", "NpcIdosa", COLETA, "ninho caído", 4, "Ninhos caídos", "Recolha 4 ninhos que o vento derrubou das árvores.", "Os passarinhos agradecem. E eu também, que não subo mais em árvore.", 90, 130,
                        "O vento derrubou os ninhos dos passarinhos.", "Recolhe quatro? Eu ponho de volta com a escada. Ou você põe.") } ,
                falas = new[] { "Aqui as árvores são tão altas que o sol pede licença.", "O Ignatius queimou o próprio livro de feitiços. De novo.", "Se ouvir um uivo, é lobo. Se ouvir dois, é o Ignatius treinando.", "Cogumelo vermelho não se come. Aprendi do jeito difícil.", "No bosque, todo caminho leva pra outra árvore." } },
            new Reino { id = "picos", casas = new[] { "CasaVento", "CasaNeve" }, mobs = new[] { "golem", "lobo_neve", "soldado" }, nivel = 5,
                arvores = new[] { "Pine_1", "Pine_2", "Pine_4", "Pine_5", "GiantPine_4", "T:PinheiroNeve" },
                missoes = new[] {
                    M("golems_trilha", "Guia Penhasco", "NpcSoldado", CACA, "golem", 3, "Pedra no caminho", "Derrote 3 golems que bloqueiam a trilha da montanha.", "Trilha aberta! Agora só falta coragem pra subir.", 60, 120,
                        "Três golems resolveram virar ponte na trilha. Ninguém passa.", "Tira eles dali? Com jeito. Ou sem jeito mesmo.") ,
                    M("cristais", "Monge Eco", "NpcMonge", COLETA, "cristal do eco", 5, "Cristais do eco", "Junte 5 cristais do eco nas encostas.", "Ouça... eco... eco... Perfeito. Obrigado... obrigado...", 240, 130,
                        "Os cristais do eco guardam as vozes da montanha.", "Traga cinco. Eles gritam seu nome quando você chega perto.") ,
                    M("lobos_neve", "Pastora Nuvem", "NpcLavrador", CACA, "lobo_neve", 3, "Lobos nas pedras", "Afaste 3 lobos da neve do pasto alto.", "As ovelhas desceram! Bem, só as que não fugiram de medo.", 150, 140,
                        "Lobos da neve desceram até o pasto alto.", "Minhas ovelhas estão escondidas em cima das outras ovelhas.") ,
                    M("cume", "Alpinista Zênite", "NpcSoldado", VISITA, "bandeira do cume", 1, "Bandeira no cume", "Finque a bandeira no pico mais alto perto da vila.", "Você subiu! Agora todo mundo vai ver a bandeira. Ela é de cabeça pra baixo, mas tudo bem.", 330, 170,
                        "Ninguém nunca fincou bandeira no cume. Eu tentei, mas tenho medo de altura.", "Leva essa? Lá de cima dá pra ver até o Crepúsculo.") } ,
                falas = new[] { "Aqui em cima o ar é tão puro que dá tontura.", "O Mortimer escreveu um livro de mil páginas sobre pedras.", "Não grita na montanha. A avalanche escuta.", "Subir é fácil. Descer é que é rápido demais.", "Vendo agasalho! Herói tem desconto de 0%." } },
            new Reino { id = "gelo", casas = new[] { "CasaNeve" }, mobs = new[] { "lobo_neve", "boneco_neve" }, nivel = 6,
                arvores = new[] { "T:PinheiroNeve", "T:PinheiroNeve", "Pine_1", "DeadTree_2", "DeadTree_4" },
                missoes = new[] {
                    M("bonecos", "Floco", "NpcCrianca", CACA, "boneco_neve", 3, "Bonecos rebeldes", "Derrote 3 bonecos de neve que ganharam vida.", "Meu cachecol! Ele estava no boneco do meio, né? Sempre é o do meio.", 90, 110,
                        "Os bonecos de neve que eu fiz ganharam vida e roubaram meu cachecol!", "Três deles. Bate devagar, eles têm cenoura no nariz.") ,
                    M("lenha", "Vovó Geada", "NpcIdosa", COLETA, "lenha seca", 6, "Lenha pro inverno", "Junte 6 feixes de lenha seca pela floresta gelada.", "Agora sim! Lareira acesa e meia de lã. Que felicidade.", 210, 120,
                        "A lenha acabou e o inverno não. Me ajuda, querido?", "Seis feixes de lenha seca. E não pisa no gelo fino.") ,
                    M("lobos_gelo", "Caçador Inverno", "NpcMarinheiro", CACA, "lobo_neve", 4, "Uivos no gelo", "Afaste 4 lobos da neve das trilhas.", "Silêncio na tundra. Bom trabalho, herói do sorteio.", 320, 150,
                        "Os lobos da neve estão cada vez mais perto da vila.", "Quatro deles. Os outros vão entender o recado.") ,
                    M("pesca", "Pescador Granizo", "NpcMarinheiro", COLETA, "peixe congelado", 5, "Pesca no gelo", "Junte 5 peixes congelados pelos lagos gelados.", "Peixe-picolé! A vila janta bem hoje.", 30, 130,
                        "O frio congelou os peixes pulando. Viraram estátua!", "Pega cinco? Eles derretem bonitinho na panela.") } ,
                falas = new[] { "Brrr! Aqui até o fogo usa casaco.", "A Condessa Valéria tem medo do escuro. Mas não conta pra ninguém.", "Escorregou? Bem-vindo ao Reino do Gelo!", "Sopa quente e cobertor. É tudo que a gente pede.", "Neve é só chuva que penteou o cabelo." } },
            new Reino { id = "rubro", casas = new[] { "CasaRubro" }, mobs = new[] { "salamandra", "diabrete", "morcego_rubro" }, nivel = 7,
                arvores = new[] { "T:ArvoreRubra", "T:ArvoreRubra", "DeadTree_1", "DeadTree_5", "TwistedTree_2" },
                missoes = new[] {
                    M("salamandras", "Ferreira Brasa", "NpcFeirante", CACA, "salamandra", 4, "Salamandras na forja", "Expulse 4 salamandras que invadiram as forjas.", "A forja é minha de novo! Elas gostavam do calor. Eu também.", 120, 120,
                        "Salamandras invadiram as forjas e não deixam ninguém trabalhar.", "Quatro delas. Leva água. Muita água.") ,
                    M("carvao", "Mineiro Fuligem", "NpcLavrador", COLETA, "carvão rubro", 5, "Carvão rubro", "Junte 5 pedras de carvão rubro perto do vulcão.", "Carvão bom! Esse aqui aquece até coração gelado.", 220, 140,
                        "O carvão rubro só aparece perto do vulcão. E eu tenho medo do vulcão.", "Cinco pedras, herói. Não encosta na lava.") ,
                    M("diabretes", "Dama Escarlate", "NpcNobre", CACA, "diabrete", 3, "Diabretes no jardim", "Derrote 3 diabretes que rondam a vila.", "Meu jardim de pimentas está salvo. Elas eram pra ser picantes, não os diabretes.", 20, 130,
                        "Diabretes estão roubando as pimentas do meu jardim.", "Três deles. Eles riem enquanto fogem. Que falta de educação.") ,
                    M("morcegos_brasa", "Ermitão Chama", "NpcMonge", CACA, "morcego_rubro", 4, "Morcegos de brasa", "Derrote 4 morcegos de brasa perto das cavernas.", "Silêncio na caverna. Agora posso meditar sem chamuscar a barba.", 270, 130,
                        "Morcegos de brasa queimam minha barba toda noite.", "Quatro deles. Eu ofereceria ajuda, mas estou meditando.") } ,
                falas = new[] { "Aqui o chão é quente. Ande rápido e não pare pra pensar.", "O vulcão espirra todo dia às três. Pontualíssimo.", "A Madame Ponteira afia até o próprio humor.", "Cinza no cabelo é moda no Reino Rubro.", "Quer comprar uma pedra quente? Serve de aquecedor e de arma." } },
            new Reino { id = "crepusculo", casas = new[] { "CasaCrepusculo" }, mobs = new[] { "servo", "morto_vivo", "sombra" }, nivel = 8,
                arvores = new[] { "T:ArvoreCristal", "TwistedTree_1", "TwistedTree_3", "TwistedTree_5", "CherryBlossom_2" },
                missoes = new[] {
                    M("sombras", "Vigia Lusco", "NpcSoldado", CACA, "sombra", 4, "Sombras soltas", "Derrote 4 sombras que fogem da luz.", "Agora a vila tem sombra só embaixo das árvores. Como deve ser.", 60, 120,
                        "As sombras andam sozinhas por aqui. Sem dono nenhum.", "Derrota quatro? Elas detestam lanterna e herói.") ,
                    M("vagalumes", "Fusco", "NpcCrianca", COLETA, "vaga-lume estelar", 6, "Vaga-lumes estelares", "Pegue 6 vaga-lumes estelares para iluminar a vila.", "Agora o crepúsculo tem estrelas de bolso! Valeu!", 200, 130,
                        "Os vaga-lumes estelares fugiram do pote.", "Pega seis pra mim? Eles fazem cócegas.") ,
                    M("mortos", "Coveiro Sereno", "NpcMonge", CACA, "morto_vivo", 4, "Mortos-vivos teimosos", "Mande 4 mortos-vivos de volta ao descanso.", "Descansem em paz. E dessa vez de verdade, por favor.", 300, 150,
                        "Os mortos-vivos se recusam a descansar. Dizem que a cova é desconfortável.", "Quatro deles. Eu já troquei os travesseiros, não resolveu.") ,
                    M("relogio", "Relojoeira Ocaso", "NpcIdosa", VISITA, "o relógio parado", 1, "O relógio do crepúsculo", "Ache o grande relógio parado nas colinas do Crepúsculo.", "Ele marca cinco e meia desde sempre. Faz sentido. Aqui é sempre fim de tarde.", 200, 160,
                        "Existe um relógio gigante nas colinas. Parou quando o Rei Demônio chegou.", "Vai lá ver se ele ainda marca a hora. Eu fico daqui, torcendo.") } ,
                falas = new[] { "Aqui é sempre fim de tarde. O almoço nunca chega.", "As estrelas daqui piscam de propósito.", "Dizem que o Rei Demônio passeia por aqui de noite. Toda noite.", "Não segue a própria sombra. Ela erra o caminho.", "O crepúsculo é bonito. Só é meio longo." } },
        };

        static Dictionary<string, GameObject> _pfReinos;

        static void Reinos(Transform mundo, Dictionary<string, GameObject> pf)
        {
            _pfReinos = pf;
            var raiz = new GameObject("Reinos").transform; raiz.SetParent(mundo);
            foreach (var d in REINOS)
            {
                var r = Terreno.RegiaoPorId(d.id);
                if (r == null) continue;
                var reino = new GameObject(r.nome).transform; reino.SetParent(raiz);
                if (d.id == "pedraluz") { PedraluzViva(reino, d); continue; }
                if (d.id == "brumavale") { BrumavaleViva(reino, d); continue; }
                Vila(reino, r, d);
                Marcos(reino, r);
                NinhosReino(reino, r, d);
            }
        }

        /// <summary>Uma vila de reino: praça calçada, poço, barracas, dois anéis de casas (todas entráveis), estátua, missões e povo.</summary>
        static void Vila(Transform raiz, Terreno.Regiao r, Reino d)
        {
            var c = NoChao(r.centro.x, r.centro.z);
            var rng = new System.Random(d.id.GetHashCode());
            PracaDisco(raiz, c, 14f, d.id);
            // poço no meio
            if (!Peca("Poco", raiz, c, 0f, 3.2f)) { var p = Kit("Props", "Barrel", raiz, c, 0f, 1.5f, "prop"); if (p) ColisorPelosLimites(p); }
            // barracas da feira
            int bi = 0;
            foreach (float a in new[] { 40f, 140f, 220f, 320f })
            {
                var p = c + Dir(a) * 10.5f; p.y = Altura(p.x, p.z);
                float yaw = YawPara(p, c);
                if (!Peca("Barraca", raiz, p, yaw, 3.6f))
                {
                    var st = Kit("Props", bi % 2 == 0 ? "Stall_Empty" : "Stall_Cart_Empty", raiz, p, yaw, 1f, "prop");
                    if (st) ColisorPelosLimites(st, 0.85f);
                }
                bi++;
            }
            // lampiões
            foreach (float a in new[] { 0f, 90f, 180f, 270f })
            {
                var p = c + Dir(a + 20f) * 15.5f; p.y = Altura(p.x, p.z);
                var t = Kit("Props", "Torch_Metal", raiz, p, a, 1.4f, "prop");
                if (t) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0, 1.6f, 0); l.type = LightType.Point; l.range = 7f; l.intensity = 1.2f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None; }
            }
            // casas em dois anéis (portas para a praça); a primeira livre é a loja, a segunda a pousada
            int nCasa = 0;
            foreach (var (raio, qtd, larg) in new[] { (24f, 8, 9f), (43f, 13, 10f) })
                for (int i = 0; i < qtd; i++)
                {
                    float a = (i + (raio > 30f ? 0.5f : 0.25f)) * 360f / qtd;
                    var p = c + Dir(a) * raio; p.y = Altura(p.x, p.z) - 0.05f;
                    if (Terreno.DistEstrada(p.x, p.z) < 8.5f || Terreno.NaAgua(p.x, p.z) || Terreno.DistAgua(p.x, p.z) < 6f) continue;
                    string nome = d.casas[rng.Next(d.casas.Length)];
                    float yawFrente = YawPara(p, c);                     // a porta olha para a praça
                    float yawModelo = FRENTE_TRIPO > 0 ? yawFrente : yawFrente + 180f;
                    var casa = Peca(nome, raiz, p, yawModelo, larg * (0.9f + (float)rng.NextDouble() * 0.25f));
                    if (casa == null) { CasaU(raiz, p, yawFrente, 6, 6, 2, 900 + nCasa); }
                    float meia = casa ? MeiaProfundidade(casa) : 3f;
                    var porta = p + Quaternion.Euler(0, yawFrente, 0) * Vector3.forward * (meia + 0.9f);
                    string tipo = nCasa == 0 ? "loja" : nCasa == 1 ? "pousada" : "casa";
                    PortaDeCasa(raiz, porta, yawFrente, tipo);
                    if (tipo != "casa") NomeLugar(raiz, tipo == "loja" ? "Loja de " + r.nome : "Pousada de " + r.nome, porta, 5f);
                    nCasa++;
                }
            // estátua de viagem (uma por reino) na beira da praça
            EstatuaEm(raiz, d.id, r.nome, c + Dir(250f) * 7.5f, YawPara(c + Dir(250f) * 7.5f, c) + 180f);
            NomeLugar(raiz, r.nome, c, r.raio);
            // quem pede missão: perto da praça
            Missoes(raiz, r, d, c);
            // gente andando
            var falas = d.falas.Select(t => new Fala("Morador de " + r.nome, t)).ToList();
            PovoEm(raiz, d.id, c, 33.5f, 12f, 16, falas, new List<Vector3> { c + Dir(90f) * 8f, c + Dir(200f) * 9f });
        }

        static Vector3 Dir(float graus) => new(Mathf.Cos(graus * Mathf.Deg2Rad), 0, Mathf.Sin(graus * Mathf.Deg2Rad));

        /// <summary>Calçamento redondo da praça (malha) com o material das ruas.</summary>
        static void PracaDisco(Transform pai, Vector3 c, float raio, string id)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int seg = 48; float[] raios = { 0f, raio * 0.33f, raio * 0.66f, raio };
            for (int ri = 0; ri < raios.Length - 1; ri++)
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    var q = new[] { P(raios[ri], a0), P(raios[ri], a1), P(raios[ri + 1], a1), P(raios[ri + 1], a0) };
                    int i0 = v.Count;
                    foreach (var p in q) { v.Add(new Vector3(p.x, Altura(c.x + p.x, c.z + p.z) - c.y + 0.04f, p.z)); uv.Add(new Vector2(p.x, p.z) * 0.3f); }
                    t.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                }
            Vector3 P(float rr, float aa) => new(Mathf.Cos(aa) * rr, 0, Mathf.Sin(aa) * rr);
            var m = new Mesh { name = "Praca_" + id };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Salvar(m, $"{GERADO}/Praca_{id}.asset");
            var go = new GameObject("Praca"); go.transform.SetParent(pai); go.transform.position = c;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Calcamento.mat"); mr.shadowCastingMode = ShadowCastingMode.Off;
            Estatico(go);
        }

        static void Missoes(Transform raiz, Terreno.Regiao r, Reino d, Vector3 c)
        {
            if (d.missoes == null) return;
            int k = 0;
            foreach (var ms in d.missoes)
            {
                float a = 30f + k * (360f / d.missoes.Length) + 60f;
                var pos = c + Dir(a) * 6.5f;
                var conv = MoradorBase(ms.baseNpc, 7 + k * 3, pos, YawPara(pos, c) + 180f, ms.quem, raiz, k % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop");
                var s = conv.gameObject.AddComponent<Secundaria>();
                s.id = d.id + "_" + ms.id; s.titulo = ms.titulo; s.texto = ms.texto; s.tipo = ms.tipo; s.quantidade = ms.qtd;
                s.item = ms.item; s.nivelExtra = d.nivel;
                s.moedas = 60 + 25 * d.nivel + (ms.tipo == CACA ? 20 : 0); s.xp = 50 + 30 * d.nivel;
                if (ms.tipo == CACA && _pfReinos.TryGetValue(ms.alvo, out var pf)) s.inimigo = pf;
                s.area = AreaLivre(r.centro, ms.ang, ms.dist, d.id == "pedraluz" ? ms.id : null);
                s.raioArea = ms.tipo == VISITA ? 2f : 16f;
                s.corItem = ms.tipo == VISITA ? new Color(1f, 0.7f, 0.9f) : new Color(1f, 0.86f, 0.4f);
                // IDs das falas para as vozes: SEC_<reino>_<missão>_<P1,P2,R,L,E,D>
                string vid = ("SEC_" + d.id + "_" + ms.id + "_").ToUpperInvariant();
                int np = 0;
                s.pedido = ms.pedido.Select(t => new Fala(ms.quem, t, vid + "P" + (++np))).ToList();
                if (REACOES.TryGetValue(ms.id, out var re)) s.pedido.Add(new Fala(re.quem, re.texto, re.quem == "Lira" ? "" : vid + "R"));
                s.lembrete = new List<Fala> { new(ms.quem, ms.texto, vid + "L") };
                s.entrega = new List<Fala> { new(ms.quem, ms.entrega, vid + "E") };
                s.depois = new List<Fala> { new(ms.quem, "Valeu de novo, herói! Volte sempre que quiser.", vid + "D") };
                k++;
            }
        }

        /// <summary>Ponto em terra firme na direção pedida a partir do centro do reino (para áreas de missão e ninhos).</summary>
        static Vector3 AreaLivre(Vector3 centro, float ang, float dist, string especial = null)
        {
            if (especial == "paes") return Terreno.CAMPO;
            if (especial == "gato") return Terreno.TAVERNA + new Vector3(-12f, 0, -14f);
            for (int tent = 0; tent < 24; tent++)
            {
                float a = ang + tent * 37f, dd = dist + (tent % 3) * 15f;
                var p = centro + Dir(a) * dd;
                float h = Altura(p.x, p.z);
                if (Terreno.NaAgua(p.x, p.z) || Terreno.DistAgua(p.x, p.z) < 6f || h > 45f || p.x < Terreno.X0 + 140f || p.x > Terreno.X1 - 140f || p.z < Terreno.Z0 + 140f || p.z > Terreno.Z1 - 140f) continue;
                p.y = h;
                return p;
            }
            return centro + Dir(ang) * 60f;
        }

        static void NinhosReino(Transform raiz, Terreno.Regiao r, Reino d)
        {
            if (d.mobs == null || d.mobs.Length == 0) return;
            var rng = new System.Random(d.id.GetHashCode() ^ 77);
            for (int i = 0; i < 7; i++)
            {
                float ang = i * 51.4f + (float)rng.NextDouble() * 20f, dist = 110f + (float)rng.NextDouble() * 170f;
                var p = AreaLivre(r.centro, ang, dist);
                if (new Vector2(p.x - r.centro.x, p.z - r.centro.z).magnitude < 90f) continue;
                var go = new GameObject("Ninho " + d.id); go.transform.SetParent(raiz); go.transform.position = p;
                var n = go.AddComponent<Ninho>();
                var tipos = new List<GameObject>();
                foreach (var m in new[] { d.mobs[i % d.mobs.Length], d.mobs[(i + 1) % d.mobs.Length] }) if (_pfReinos.TryGetValue(m, out var x)) tipos.Add(x);
                n.tipos = tipos.ToArray(); n.quantidade = 3 + (i % 3 == 0 ? 1 : 0); n.etapaMinima = 13; n.nivelExtra = d.nivel;
            }
        }

        // ================================================================== Pedraluz e Brumavale com vida

        static void PedraluzViva(Transform raiz, Reino d)
        {
            var c = Terreno.PRACA;
            var falas = d.falas.Select(t => new Fala("Morador de Pedraluz", t)).ToList();
            PovoEm(raiz, "pedraluz", c, 31f, 13.5f, 24, falas, new List<Vector3> { new(-12f, 0, 4f), new(12f, 0, -9f), new(-4f, 0, 15.5f) });
            // casas da cidade e as do prólogo: todas entráveis
            int i = 0;
            foreach (var (porta, yaw, tipo) in _portasPedraluz) { PortaDeCasa(raiz, porta, yaw, i == 3 ? "loja" : tipo); i++; }
            // taverna do Javali Bêbado (por dentro: a pousada)
            var tav = Terreno.TAVERNA;
            PortaDeCasa(raiz, tav + Quaternion.Euler(0, 90f, 0) * Vector3.forward * 5.3f, 90f, "pousada");
            Missoes(raiz, Terreno.REGIOES[0], d, c + new Vector3(0, 0, 0.5f));
            // mais gente no prólogo: campos e quartel
            PovoEm(raiz, "campos", Terreno.CAMPO, 18f, 6f, 6, new List<Fala> { new("Lavrador", "Os javalis comeram a plantação de novo. Vou plantar javali pra ver se nasce trigo.") , new("Lavradora", "Herói, pisa só na terra, a couve tá com medo.") }, null);
        }

        static void BrumavaleViva(Transform raiz, Reino d)
        {
            var c = Terreno.BRUMAVALE; c.y = Altura(c.x, c.z);
            var rng = new System.Random(4242);
            // segundo anel de casas (mais vila)
            int n = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * 30f;
                var p = c + Dir(a) * 33f; p.y = Altura(p.x, p.z) - 0.05f;
                if (Terreno.DistEstrada(p.x, p.z) < 8f || Terreno.DistAgua(p.x, p.z) < 6f || new Vector2(p.x - Terreno.PANTANO.x, p.z - Terreno.PANTANO.z).magnitude < 30f) continue;
                float yawFrente = YawPara(p, c);
                var casa = Peca(d.casas[rng.Next(d.casas.Length)], raiz, p, FRENTE_TRIPO > 0 ? yawFrente : yawFrente + 180f, 8.5f);
                if (casa == null) continue;
                var porta = p + Quaternion.Euler(0, yawFrente, 0) * Vector3.forward * (MeiaProfundidade(casa) + 0.9f);
                PortaDeCasa(raiz, porta, yawFrente, n == 0 ? "loja" : n == 1 ? "pousada" : "casa");
                n++;
            }
            var falas = d.falas.Select(t => new Fala("Morador de Brumavale", t)).ToList();
            PovoEm(raiz, "brumavale", c, 26f, 11f, 14, falas, new List<Vector3> { c + new Vector3(-6f, 0, -8f) });
            Missoes(raiz, Terreno.RegiaoPorId("brumavale"), d, c + new Vector3(0, 0, -2f));
            NinhosReino(raiz, Terreno.RegiaoPorId("brumavale"), d);
        }

        // ================================================================== marcos de cada bioma

        static void Marcos(Transform raiz, Terreno.Regiao r)
        {
            var c = NoChao(r.centro.x, r.centro.z);
            var rng = new System.Random(r.id.GetHashCode() ^ 991);
            switch (r.bioma)
            {
                case Terreno.Bioma.Vento:
                    for (int i = 0; i < 4; i++)
                    {
                        var p = AreaLivre(r.centro, 20f + i * 90f, 75f + i * 6f);
                        if (!Peca("Moinho", raiz, p, (float)rng.NextDouble() * 360f, 0f, 16f)) TorreSimples(raiz, p, 14f, new Color(0.9f, 0.86f, 0.78f));
                    }
                    NomeLugar(raiz, "Campos dos Moinhos", AreaLivre(r.centro, 20f, 75f), 30f);
                    break;
                case Terreno.Bioma.Costa:
                {
                    // píer para o mar e o farol
                    var tabua = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tabua.mat");
                    var pier = new GameObject("Pier do Porto"); pier.transform.SetParent(raiz);
                    float x0 = Terreno.MAR_X - 20f;
                    for (int i = 0; i < 26; i++)
                    {
                        var p = new Vector3(x0 + i * 1.6f, 0.35f, r.centro.z + 18f);
                        var t = Primitiva(PrimitiveType.Cube, pier.transform, p, new Vector3(1.5f, 0.2f, 4f), tabua); t.AddComponent<BoxCollider>();
                        if (i % 3 == 0) foreach (float s in new[] { -1.8f, 1.8f }) Primitiva(PrimitiveType.Cylinder, pier.transform, p + new Vector3(0, -1f, s), new Vector3(0.3f, 1.4f, 0.3f), tabua);
                    }
                    var f = new Vector3(Terreno.MAR_X + 10f, 0, r.centro.z - 60f); f.y = Mathf.Max(Altura(f.x, f.z), 0.2f);
                    if (!Peca("Farol", raiz, f, 0f, 0f, 22f)) TorreSimples(raiz, f, 20f, new Color(0.95f, 0.95f, 0.95f));
                    NomeLugar(raiz, "Farol do Porto", f, 25f);
                    break;
                }
                case Terreno.Bioma.Deserto:
                {
                    var areia = NovoToon("Piramide", new Color(0.92f, 0.78f, 0.52f), null); Salvar(areia, MATS + "/Piramide.mat");
                    foreach (var (ang, dist, tam) in new[] { (60f, 150f, 34f), (85f, 190f, 22f), (40f, 200f, 18f) })
                    {
                        var p = AreaLivre(r.centro, ang, dist);
                        Piramide(raiz, p, tam, areia);
                    }
                    NomeLugar(raiz, "Pirâmides do Sono", AreaLivre(r.centro, 60f, 150f), 50f);
                    break;
                }
                case Terreno.Bioma.Floresta:
                {
                    var p = AreaLivre(r.centro, 200f, 150f);
                    var g = Kit("Natureza", "GiantPine_2", raiz, p, 0f, 5f, "arvore");
                    if (g) { var cc = g.AddComponent<CapsuleCollider>(); cc.radius = 1.2f; cc.height = 20f; cc.center = new Vector3(0, 10f, 0); }
                    NomeLugar(raiz, "Árvore Anciã", p, 25f);
                    break;
                }
                case Terreno.Bioma.Neve:
                case Terreno.Bioma.Crepusculo:
                {
                    bool neve = r.bioma == Terreno.Bioma.Neve;
                    var cor = neve ? new Color(0.7f, 0.9f, 1f) : new Color(0.75f, 0.5f, 1f);
                    var m = NovoToon(neve ? "Cristal_Gelo" : "Cristal_Crepusculo", cor, null);
                    m.SetFloat("_Emissao", 1f); m.SetColor("_EmissaoCor", cor * 0.35f); m.SetFloat("_RimForca", 0.6f);
                    Salvar(m, MATS + (neve ? "/Cristal_Gelo.mat" : "/Cristal_Crepusculo.mat"));
                    for (int i = 0; i < 9; i++)
                    {
                        var p = AreaLivre(r.centro, i * 40f + 15f, 80f + (float)rng.NextDouble() * 70f);
                        var cr = Primitiva(PrimitiveType.Cube, raiz, p + Vector3.up * 2.5f, new Vector3(1.6f, 5f + (float)rng.NextDouble() * 4f, 1.6f), m);
                        cr.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 20f - 10f);
                        cr.AddComponent<BoxCollider>();
                        if (!neve && i % 3 == 0) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(cr.transform, false); l.type = LightType.Point; l.range = 12f; l.intensity = 2f; l.color = cor; l.shadows = LightShadows.None; }
                    }
                    NomeLugar(raiz, neve ? "Campo de Cristais de Gelo" : "Jardim dos Cristais", AreaLivre(r.centro, 15f, 100f), 60f);
                    break;
                }
                case Terreno.Bioma.Vulcao:
                {
                    var v = Terreno.VULCAO; v.y = Altura(v.x, v.z);
                    var lava = NovoToon("Lava", new Color(1f, 0.45f, 0.15f), null); lava.SetFloat("_Emissao", 1f); lava.SetColor("_EmissaoCor", new Color(2.4f, 0.8f, 0.2f)); lava.SetFloat("_OutlineWidth", 0f);
                    Salvar(lava, MATS + "/Lava.mat");
                    Primitiva(PrimitiveType.Cylinder, raiz, v + Vector3.up * 1.5f, new Vector3(34f, 0.3f, 34f), lava);
                    var l = new GameObject("Luz da Lava").AddComponent<Light>(); l.transform.SetParent(raiz); l.transform.position = v + Vector3.up * 14f;
                    l.type = LightType.Point; l.range = 70f; l.intensity = 5f; l.color = new Color(1f, 0.45f, 0.2f); l.shadows = LightShadows.None;
                    NomeLugar(raiz, "Vulcão Rubro", v, 80f);
                    break;
                }
                case Terreno.Bioma.Montanha:
                    NomeLugar(raiz, "Mirante dos Picos", AreaLivre(r.centro, 270f, 120f), 30f);
                    break;
            }
        }

        static void TorreSimples(Transform pai, Vector3 p, float alt, Color cor)
        {
            var m = NovoToon("Torre_" + ColorUtility.ToHtmlStringRGB(cor), cor, null);
            var t = Primitiva(PrimitiveType.Cylinder, pai, p + Vector3.up * alt / 2f, new Vector3(4f, alt / 2f, 4f), m); t.AddComponent<CapsuleCollider>();
            var telh = NovoToon("Telhado_Torre", new Color(0.7f, 0.3f, 0.25f), null);
            Primitiva(PrimitiveType.Cylinder, pai, p + Vector3.up * (alt + 0.6f), new Vector3(5f, 0.6f, 5f), telh);
        }

        static void Piramide(Transform pai, Vector3 c, float tam, Material mat)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float h = tam * 0.75f, s = tam / 2f;
            var topo = new Vector3(0, h, 0);
            var b = new[] { new Vector3(-s, 0, -s), new Vector3(s, 0, -s), new Vector3(s, 0, s), new Vector3(-s, 0, s) };
            for (int i = 0; i < 4; i++)
            {
                int i0 = v.Count; v.Add(b[i]); v.Add(topo); v.Add(b[(i + 1) % 4]);
                t.AddRange(new[] { i0, i0 + 1, i0 + 2 });
            }
            var m = new Mesh { name = "Piramide" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("Pirâmide"); go.transform.SetParent(pai); go.transform.position = c - Vector3.up * 1f;
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
            Salvar(m, $"{GERADO}/Piramide_{(int)c.x}_{(int)c.z}.asset");
            Estatico(go);
        }

        // ================================================================== fila do cartório

        /// <summary>A "fila ao lado" que a escrivã cita: gente esperando para reconhecer firma.</summary>
        static void FilaCartorio(Transform pai, Vector3 cartorio)
        {
            var bases = BasesPovo();
            if (bases.Count == 0) return;
            var fila = new GameObject("Fila do Reconhecimento de Firma"); fila.transform.SetParent(pai);
            string[] falas =
            {
                "Estou nesta fila desde a primavera passada.", "Vim reconhecer firma. A minha firma nem me reconhece mais.",
                "Não fura a fila, herói. Nem com espada.", "Dizem que no fim da fila tem um carimbo. Ninguém nunca viu.",
                "Trouxe almoço, janta e um travesseiro.", "Quando eu entrei, o Rei ainda tinha cabelo.", "Senha 4.213. Estão chamando a 12.",
            };
            for (int i = 0; i < 7; i++)
            {
                var b = bases[i % bases.Count];
                var p = cartorio + new Vector3(-5.6f, 0.05f, -2.4f + i * 0.95f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(b.prefab, fila.transform);
                go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, 180f, 0);
                var f = go.GetComponent<Figurante>(); f.parado = true; f.clipeParado = i % 3 == 1 ? "Idle_Talking_Loop" : "";
                if (b.variantes.Count > 0) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = b.variantes[(i * 3 + 2) % b.variantes.Count];
                var conv = go.GetComponent<Conversavel>(); conv.nome = "Na fila"; conv.falas = new List<Fala> { new("Na fila", falas[i]) };
            }
            var mPapel = NovoToon("PlacaFila", new Color(0.98f, 0.95f, 0.85f), null);
            var placa = Primitiva(PrimitiveType.Cube, fila.transform, cartorio + new Vector3(-5.6f, 2.2f, -3.4f), new Vector3(1.6f, 0.6f, 0.06f), mPapel);
            Primitiva(PrimitiveType.Cylinder, fila.transform, cartorio + new Vector3(-5.6f, 1f, -3.5f), new Vector3(0.08f, 1f, 0.08f), AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tabua.mat"));
        }

        // ================================================================== generais dos capítulos 2–10 e o final

        /// <summary>
        /// Prefabs dos generais (e do Rei) para os capítulos: modelo do Tripo + controlador de chefe, sem o script.
        /// O capítulo põe a IA certa (MestreBordao, Ouraxes...) com AddComponent na hora da luta.
        /// </summary>
        static GameObject[] GeneraisPrefabs()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ARTE + "/Animadores/Chefe.controller");
            var lista = new List<GameObject>();
            var dados = new (string chave, float escala, float altura, float raio)[]
            {
                ("sirprotocolo", 1.3f, 2.1f, 0.5f), ("mestrebordao", 1.3f, 2.1f, 0.5f), ("almirantemaresia", 1.3f, 2.1f, 0.5f),
                ("ouraxes", 1.5f, 3.6f, 1.6f), ("mirabel", 1.25f, 2f, 0.5f), ("gorgo", 1.9f, 6f, 1.8f),
                ("ignatius", 1.35f, 2.2f, 0.55f), ("madameponteira", 1.3f, 2.1f, 0.5f), ("condessavaleria", 1.3f, 2.1f, 0.5f),
                ("mortimer", 1.3f, 2.1f, 0.5f), ("reidemonio", 1.3f, 2.6f, 0.6f), ("rei", 1f, 1.8f, 0.4f),
            };
            foreach (var (chave, escala, altura, raio) in dados)
            {
                if (TripoModelos.Prefab(chave) == null && chave != "rei") { Debug.LogWarning("[Heroi] General sem modelo do Tripo: " + chave); }
                var go = new GameObject(chave);
                go.layer = _camadaPersonagem;
                var cc = go.AddComponent<CharacterController>();
                cc.height = altura; cc.radius = raio; cc.center = new Vector3(0, altura / 2f + 0.02f, 0); cc.stepOffset = 0.4f;
                var m = Vrm(chave, go.transform);
                m.transform.localScale *= escala;
                var a = m.GetComponent<Animator>();
                bool humano = a && a.avatar && a.avatar.isHuman;
                if (humano && ac) { a.runtimeAnimatorController = ac; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                else if (a) Object.DestroyImmediate(a);
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
                if (!AssetDatabase.IsValidFolder(ARTE + "/Prefabs/Generais")) AssetDatabase.CreateFolder(ARTE + "/Prefabs", "Generais");
                var pref = PrefabUtility.SaveAsPrefabAsset(go, ARTE + "/Prefabs/Generais/" + chave + ".prefab");
                Object.DestroyImmediate(go);
                lista.Add(pref);
            }
            return lista.ToArray();
        }
    }
}
#endif
