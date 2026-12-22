using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>O fim do jogo (flags do final).</summary>
    public static class Final
    {
        public static bool Concluido => Progresso.Flags.Contains("final_feito");
    }

    /// <summary>
    /// Capítulo 10 — Os portões em greve (Castelo do Crepúsculo) e o FINAL: a sala do trono, o Rei Demônio,
    /// a revelação e a escolha do destino do Rei (depois, o epílogo em Pedraluz). Porte do crepusculo.gd.
    /// </summary>
    public class CapCrepusculo : Capitulo
    {
        static readonly Vector3 ACAMPAMENTO = V(0, 70), MURALHA = V(0, 25), PATIO = V(0, -10), TRONO = V(0, -62);
        readonly List<GameObject> _portao = new();
        Conversavel _cozinheiro;

        /// <summary>A sala do trono fica no fundo do castelo: quem reabrir o save lá dentro continua dali mesmo.</summary>
        public override float Folga => 110f;

        public CapCrepusculo() { cap = 10; regiaoId = "crepusculo"; titulo = "Os portões em greve"; origem = ACAMPAMENTO; }

        protected override void Montar()
        {
            var pedra = new Color(0.3f, 0.27f, 0.34f);
            var pedraEscura = new Color(0.26f, 0.23f, 0.3f);
            // muralha com portão
            foreach (float lado in new[] { -1f, 1f })
            {
                Pedrificar(Caixa(new Vector3(40, 10, 3), MURALHA + V(24f * lado, 5, 0), pedra), pedra * 1.45f);
                var torre = Cilindro(3.1f, 14f, MURALHA + V(5.5f * lado, 7, 0), pedraEscura);
                Modelo("TorreCastelo", Chao(MURALHA + V(5.5f * lado, 0, 0)), 0f, torre);
            }
            Modelo("ArcoPortao", Chao(MURALHA));
            if (!Feito)
            {
                foreach (float x in new[] { -2.5f, 0f, 2.5f }) _portao.Add(Caixa(new Vector3(2.4f, 8, 0.6f), MURALHA + V(x, 4, 0), new Color(0.35f, 0.22f, 0.18f)));
                var portas = Modelo("PortasPortao", Chao(MURALHA), 0f, _portao.ToArray());
                if (portas) _portao.Add(portas);
            }
            // pátio e paredes laterais
            foreach (float lado in new[] { -1f, 1f }) Pedrificar(Caixa(new Vector3(3, 10, 90), V(44f * lado, 5, -20), pedra), pedra * 1.45f);
            Pedrificar(Caixa(new Vector3(90, 10, 3), V(0, 5, -78), pedra), pedra * 1.45f);
            var piso = Caixa(new Vector3(85, 0.2f, 100), V(0, 0.05f, -28), new Color(0.32f, 0.3f, 0.36f));
            piso.GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.42f, 0.39f, 0.5f), "blocos", 7f, 0f);
            // caminho do portão ao trono: tapete, armaduras e tochas de fogo roxo; estandartes nas muralhas
            var passadeira = Caixa(new Vector3(4.2f, 0.02f, 70f), V(0, 0.16f, -15.5f), Color.white); Object.Destroy(passadeira.GetComponent<Collider>());
            passadeira.GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.62f, 0.14f, 0.28f), "papel", 2.4f, 0f);
            foreach (float lado in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    Solido(Modelo("Armadura", Chao(V(13f * lado, 0, 8 - i * 15)) + Vector3.up * 0.15f, -90f * lado, Vector3.one * 1.35f), 0.6f, 3f);
                    var pt = V(19f * lado, 0, 0.5f - i * 15);
                    Solido(Modelo("ColunaAntiga", Chao(pt) + Vector3.up * 0.1f, i * 40f, Vector3.one * 0.55f), 0.55f, 3.4f);
                    var fg = FogoVivo.Novo(raiz, Chao(pt) + Vector3.up * 3.5f, 1.25f, 12f, 2f); fg.claro = new Color(0.92f, 0.72f, 1f); fg.escuro = new Color(0.5f, 0.16f, 1f); fg.cor = new Color(0.72f, 0.42f, 1f);
                }
                for (int i = 0; i < 5; i++) Tingir(Modelo("Estandarte", Chao(V(42.35f * lado, 0, 6 - i * 17)) + Vector3.up * 3.4f, -90f * lado, Vector3.one * 1.7f), new Color(0.5f, 0.3f, 0.85f));
                for (int i = 0; i < 2; i++) Tingir(Modelo("Estandarte", Chao(V((16f + i * 15f) * lado, 0, -76.35f)) + Vector3.up * 3.4f, 0f, Vector3.one * 1.7f), new Color(0.5f, 0.3f, 0.85f));
            }
            // sala do trono: plataforma, trono e a almofada
            Caixa(new Vector3(30, 0.6f, 22), TRONO + V(0, 0.3f, 0), new Color(0.25f, 0.18f, 0.3f)).GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.62f, 0.52f, 0.78f), "xadrez", 5f, 0.6f);
            var tapete = Caixa(new Vector3(4.2f, 0.03f, 19f), TRONO + V(0, 0.615f, 1.5f), new Color(0.55f, 0.12f, 0.24f)); Object.Destroy(tapete.GetComponent<Collider>());
            tapete.GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.62f, 0.14f, 0.28f), "papel", 2.4f, 0f);
            foreach (float x in new[] { -5.2f, 5.2f }) foreach (float z in new[] { -8.6f, 0f, 8.6f }) Solido(Modelo("Candelabro", Chao(TRONO + V(x, 0, z)) + Vector3.up * 0.6f, x * 9f, Vector3.one * 1.5f), 0.32f, 2.4f);
            foreach (float x in new[] { -11f, 11f }) foreach (float z in new[] { -9f, 9f }) Solido(Modelo("ColunaPalacio", Chao(TRONO + V(x, 0, z)) + Vector3.up * 0.6f, 0f, new Vector3(1.1f, 1.15f, 1.1f)), 0.7f, 7f);
            var tronoCx = Caixa(new Vector3(3, 4.5f, 1.5f), TRONO + V(0, 2.85f, -9), new Color(0.4f, 0.2f, 0.45f));
            bool temTrono = Modelo("Trono", Chao(TRONO + V(0, 0, -9)) + Vector3.up * 0.6f, 0f, tronoCx);
            var alm = Caixa(new Vector3(1.6f, 0.35f, 1.2f), TRONO + V(0, temTrono ? 2.05f : 1.4f, temTrono ? -9.1f : -8.4f), new Color(0.85f, 0.75f, 0.35f), 6f);
            Object.Destroy(alm.GetComponent<Collider>());
            foreach (float x in new[] { -12f, 12f }) foreach (float z in new[] { -6f, 6f }) Luz(TRONO + V(x, 3f, z), new Color(0.75f, 0.45f, 1f), 2f, 12f);
            NomeLugar("Castelo do Crepúsculo", MURALHA + V(0, 10), 16f);
            NomeLugar("Sala do Trono", TRONO, 12f);
            // acampamento do grupo
            FogueiraEm(ACAMPAMENTO);
            NomeLugar("Acampamento do Grupo", ACAMPAMENTO, 10f);

            _cozinheiro = Npc("Demônio Cozinheiro", PATIO + V(-25, -10), Mathf.PI / 2f);
            Secundaria(_cozinheiro, "fuga", "O cozinheiro que quer fugir", "Escolte o Demônio Cozinheiro até a saída do castelo", new[]
            {
                L("Demônio Cozinheiro", "Psst! Herói! Eu só sei fazer sopa. Me tira daqui? Ninguém elogia minha sopa neste castelo.", "COZ_C10_001"),
                L("Hilda", "Sopa! Meu sonho do prólogo!", "HIL_C10_001"),
            }, Fuga);
        }

        public override void PosCapitulo()
        {
            foreach (var p in _portao) if (p) Object.Destroy(p);
            _portao.Clear();
        }

        GameObject Placa(string texto, Vector3 posMundo)
        {
            var go = new GameObject("Placa");
            go.transform.SetParent(raiz); go.transform.position = posMundo + new Vector3(0, 0, 0.07f); go.transform.rotation = Quaternion.Euler(0, 180f, 0);
            var cartaz = Modelo("PlacaGreve", posMundo + Vector3.down * 2.6f); if (cartaz) cartaz.transform.SetParent(go.transform, true);
            var tm = go.AddComponent<TextMesh>();
            tm.text = texto; tm.fontSize = 48; tm.characterSize = cartaz ? 0.032f : 0.06f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = cartaz ? new Color(0.5f, 0.1f, 0.14f) : new Color(0.98f, 0.9f, 0.7f);
            tm.font = Hud.Atual && Hud.Atual.cinzel ? Hud.Atual.cinzel : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            return go;
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("muralha"))
            {
                Principal("Rompa as defesas externas do castelo", MURALHA + V(0, 16));
                yield return Falar(
                    L("Dario", "O Castelo do Crepúsculo. O fim da linha.", "DAR_C10_001"),
                    L("Celestina", "Se a gente morrer aqui, ninguém me reembolsa. Então ninguém morre.", "CEL_C10_001"),
                    L("Lira", "(só sons, segurando o cajado lendário com as duas mãos) Hm.", "LIR_C10_001"),
                    L("Hilda", "Castelo grande. Muitas camas. Vamos.", "HIL_C10_002"));
                yield return IrAte(MURALHA + V(0, 24), "Chegue à muralha do castelo", 10f);
                var barricadas = new List<Barricada>();
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Barricada"); go.transform.SetParent(raiz);
                    go.transform.position = G(MURALHA + V(-14 + i * 14, 14));
                    barricadas.Add(go.AddComponent<Barricada>());
                }
                var defensores = Bando(new[] { "soldado", "morto_vivo", "diabrete" }, 6, MURALHA + V(0, 16), 10f);
                while (barricadas.Exists(b => b != null && b.Vivo))
                {
                    int n = barricadas.FindAll(b => b != null && b.Vivo).Count;
                    ObjetivoMundo($"Quebre as barricadas ({3 - n}/3) · golpes pesados ajudam!", G(MURALHA + V(0, 14)));
                    yield return new WaitForSeconds(0.3f);
                }
                yield return Derrotar(defensores, "Derrote os defensores da muralha");
                Marcar("muralha");
            }
            PosCapitulo();   // o portão abre
            // a greve e o Sir Protocolo do lado de cá
            Conversavel conv = null;
            if (Falta("mortimer")) conv = Personagem("sirprotocolo", "Sir Protocolo", G(MURALHA + V(6, 10)), 180f, L("Sir Protocolo", "Em três vias, por favor."));
            var protocolo = conv ? conv.gameObject : null;
            if (Falta("greve"))
            {
                string[] placas = { "HORA EXTRA JÁ!", "MAJESTADE, PAGUE\nA HORA EXTRA", "PLANO DENTAL\n(SOBROU POUCO DENTE)", "CAFÉ NO TURNO\nDA NOITE", "GREVE!" };
                var grevistas = new List<GameObject>();
                var pfMorto = host.PrefabInimigo("morto_vivo");
                for (int i = 0; i < 5; i++)
                {
                    var p = G(MURALHA + V(-6 + i * 3, -4));
                    GameObject g;
                    if (pfMorto)
                    {
                        g = Object.Instantiate(pfMorto, p, Quaternion.identity);
                        var e = g.GetComponent<Inimigo>(); if (e) Object.Destroy(e);
                        g.SetActive(true);
                    }
                    else g = new GameObject("Grevista");
                    g.transform.position = p;
                    grevistas.Add(g);
                    grevistas.Add(Placa(placas[i], p + Vector3.up * 2.6f));   // o cartaz vai embora junto com o grevista
                }
                yield return Falar(
                    L("Morto-vivo grevista", "Ninguém passa! Estamos em GREVE!", "MOR_C10_001"),
                    L("Dario", "\"Majestade, pague a hora extra\"? Majestade? Do Rei Demônio?", "DAR_C10_002"),
                    L("Morto-vivo grevista", "Ele chama a gente de \"meus súditos\". Súdito também tem direito!", "MOR_C10_002"));
                Pista(10);
                yield return Falar(
                    L("Sir Protocolo", "Pontual como sempre, Herói. Vim prestar meus serviços. Fui demitido do exército por \"excesso de formulários\".", "PRO_C10_001"),
                    L("Sir Protocolo", "Uma greve é um processo. E processo é comigo. Tragam as três reivindicações e eu redijo o acordo.", "PRO_C10_002"),
                    L("Dario", "Você... vai nos AJUDAR?", "DAR_C10_003"),
                    L("Sir Protocolo", "Mediante formulário. Já preenchi. Em três vias.", "PRO_C10_003"));
                yield return Coletar(new[] { PATIO + V(-20, 5), PATIO + V(18, -2), PATIO + V(0, 15) }, "reivindicação", "Ache as 3 reivindicações (café, dentadura, livro de ponto)", new Color(0.7f, 0.95f, 0.7f));
                yield return FalarCom(conv, "Leve as reivindicações ao Sir Protocolo");
                yield return Falar(
                    L("Sir Protocolo", "Café, dentaduras e o livro de ponto. Acordo redigido. Carimbo, carimbo, carimbo.", "PRO_C10_004"),
                    L("Morto-vivo grevista", "Ganhamos! Vitória da classe morta-viva! Vamos fundar um sindicato!", "MOR_C10_003"),
                    L("Celestina", "Sindicato? Cobrança de contribuição? Quero participar.", "CEL_C10_002"));
                foreach (var g in grevistas) if (g) Object.Destroy(g);
                foreach (Transform t in raiz) if (t.name == "Placa") Object.Destroy(t.gameObject);
                Marcar("greve");
            }
            if (Falta("mortimer"))
            {
                // o Mortimer sozinho
                yield return IrAte(PATIO + V(0, -8), "Entre no pátio do castelo", 6f);
                var m = General<Mortimer>("mortimer", PATIO + V(0, -18));
                yield return Falar(
                    L("Mortimer", "Meus mortos-vivos! Ataquem! ...Por que vocês estão sentados?", "MRT_C10_001"),
                    L("Morto-vivo grevista", "(de longe) Estamos no intervalo do café!", "MOR_C10_004"),
                    L("Mortimer", "Tá. TÁ BOM. Eu luto sozinho. Eu sou um necromante, eu sei fazer as coisas sozinho!", "MRT_C10_002"),
                    L("", "Cada vez que o Mortimer tenta invocar os mortos-vivos, eles se recusam, e ele fica atordoado de raiva."));
                yield return LutarChefe(m, "Derrote o Mortimer");
                yield return Falar(
                    L("Mortimer", "Ninguém me respeita... nem os mortos...", "MRT_C10_003"),
                    L("Sir Protocolo", "Mortimer, há uma vaga de tesoureiro no sindicato. Interessa?", "PRO_C10_005"),
                    L("Mortimer", "...Tem plano dental?", "MRT_C10_004"));
                if (m) Object.Destroy(m.gameObject);
                Progresso.Concluir("cap10");
                Progresso.GanharXp(300);
                Jogo.GanharMoedas(100);
                Marcar("mortimer");
            }
            yield return Espera(1f);
            yield return FinalDoJogo();
            if (protocolo) Object.Destroy(protocolo.gameObject);
            Progresso.Flags.Add("cap10_feito"); EsquecerMarcos();
            PosCapitulo();
            Progresso.Salvar();
            host.CapituloTerminou(this);
            // epílogo em Pedraluz
            var ped = host.Pedraluz;
            if (ped != null) yield return ped.Epilogo();
        }

        IEnumerator FinalDoJogo()
        {
            Progresso.NovaMissao("final", "Final — O Rei Demônio", "Suba à sala do trono", true, G(TRONO + V(0, 9)));
            yield return IrAte(TRONO + V(0, 9), "Suba à sala do trono", 5f);
            yield return Falar(
                L("Dario", "Uma almofada no trono. Com o brasão de Pedraluz bordado.", "DAR_FN_001"),
                L("Dario", "O carimbo. As moedas. O papel. A cópia com coroa. O enxofre. O \"chefe que nunca está de dia\".", "DAR_FN_002"),
                L("Celestina", "Não. Não, não, não. Ele paga em dia.", "CEL_FN_001"));
            yield return Falar(
                L("Hilda", "Gente. Antes de entrar. Eu durmo em todo lugar porque, acordada, eu tenho medo de não proteger vocês.", "HIL_FN_001"),
                L("Hilda", "Então hoje eu fico acordada. O tempo todo. ...Quase todo.", "HIL_FN_002"),
                L("Lira", "(só sons, segurando a mão de cada um, um por um, e depois apontando pro próprio peito) Hm.", "LIR_FN_001"),
                L("Dario", "Essa eu entendi, Lira. Todo mundo entendeu.", "DAR_FN_003"),
                L("Celestina", "Eu... vou curar vocês de graça hoje. Só hoje. Não se acostumem. E não contem pra ninguém.", "CEL_FN_002"),
                L("Dario", "Eu fui sorteado. Ninguém me escolheu. Mas eu escolho ficar. Vamos.", "DAR_FN_004"));
            var rd = General<ReiDemonio>("reidemonio", TRONO + V(0, 0.9f, -4));
            if (Gr) { Gr.guardarCataclisma = true; if (Gr.magia != Grupo.Magia.Pronta) Gr.magia = Grupo.Magia.Pronta; }
            Troca.Fichas[(int)Quem.Lira].recarga[3] = 0f;
            yield return Falar(
                L("Rei Demônio", "Então chegou, Herói da Loteria. Você não devia ter tanta sorte.", "RDM_FN_001"),
                L("Rei Demônio", "(a voz por trás da máscara parece... conhecida. E muito cansada.)"),
                L("Dario", "Eu também acho. Mas tenho.", "DAR_FN_005"));
            rd.FaseNova += f => host.StartCoroutine(FalasFase(f));
            yield return LutarChefe(rd, "Derrote o Rei Demônio");
            if (Gr) Gr.guardarCataclisma = false;
            yield return Revelacao();
            if (rd) Object.Destroy(rd.gameObject);
        }

        IEnumerator FalasFase(int f)
        {
            if (f == 2)
            {
                Rapida("Rei Demônio", "Eu... só vou fechar os olhos... um segundinho...");
                yield return Espera(2f);
                Rapida("Hilda", "Ele vai cochilar? Então eu também... zzz...");
                yield return Espera(2f);
                Rapida("Dario", "HILDA, NÃO!");
            }
            else if (f == 3)
            {
                Rapida("Rei Demônio", "CHEGA! Toda a minha energia! Toda a noite que eu não dormi!");
                yield return Espera(2.2f);
                Rapida("Lira", "(só sons, erguendo o cajado lendário) Hm!");
            }
        }

        IEnumerator Revelacao()
        {
            yield return Falar(
                L("", "A máscara do Rei Demônio racha e cai no chão."),
                L("", "Por baixo dela, de olheiras enormes, dormindo em pé: o Rei Aldemar III."),
                L("Celestina", "...Ele não paga em dia. Ele É o atraso.", "CEL_FN_003"),
                L("Rei Aldemar III", "(acordando) Hm? Ah. Herói. Você me achou. Finalmente.", "REI_FN_001"),
                L("Rei Aldemar III", "De dia eu governava Pedraluz. De noite, comandava o exército. Anos assim. Sem dormir.", "REI_FN_002"),
                L("Rei Aldemar III", "Eu não conseguia mais sair de nenhum dos dois. Então criei a loteria. Pra alguém me parar sem ninguém saber.", "REI_FN_003"),
                L("Rei Aldemar III", "Sorteei o homem mais sortudo do reino. Que azar o meu. Que sorte a de todo mundo.", "REI_FN_004"),
                L("Dario", "\"Boa sorte, Herói. Sinceramente.\"", "DAR_FN_006"),
                L("Rei Aldemar III", "Era literal.", "REI_FN_005"));
            yield return Escolha("", "O que o Dario faz com o Rei Aldemar?", "Perdoar (ele abdica e finalmente dorme)", "Prender (julgamento, com o Sir Protocolo)", "Deixar governar só de dia");
            int r = Mathf.Clamp(Escolhido, 0, 2);
            string[] escolhas = { "perdoar", "prender", "dia" };
            Progresso.Flags.Add("epilogo_" + escolhas[r]);
            string[] d = { "Vai dormir, Majestade. O senhor merece.", "O senhor vai responder por isso. Com papelada.", "O senhor fica. Mas de dia. E às dez da noite, cama." };
            string[] rr = { "Obrigado... (já roncando)", "Justo. Tem cama na cela?", "Com toque de recolher? ...Aceito. Aceito com lágrimas." };
            yield return Falar(
                L("Dario", d[r], $"DAR_FN_{7 + r:000}"),
                L("Rei Aldemar III", rr[r], $"REI_FN_{6 + r:000}"));
            Progresso.Concluir("final");
            Progresso.GanharXp(500);
            Jogo.GanharMoedas(300);
            Progresso.Flags.Add("final_feito");
            Hud.Atual?.Titulo("O REI DEMÔNIO FOI DERROTADO", new Color(1f, 0.86f, 0.45f), 60, 3f);
            yield return Espera(3.5f);
        }

        IEnumerator Fuga()
        {
            var c = _cozinheiro.transform;
            yield return Escolta(c, new[] { PATIO + V(-25, 10), MURALHA + V(0, -6), MURALHA + V(0, 14), ACAMPAMENTO + V(3, 4) }, 3.4f);
            yield return Falar(
                L("Demônio Cozinheiro", "Livre! Vou abrir uma sopa-taria em Pedraluz. A primeira tigela é sua.", "COZ_C10_002"),
                L("Hilda", "(já dormindo na tigela)", "HIL_C10_003"));
            Progresso.DarPocoes(3);
            ConcluirSecundaria("fuga", 200, 80);
        }
    }

    /// <summary>Barricada da muralha: aguenta vários golpes (pesados contam o dobro).</summary>
    public class Barricada : MonoBehaviour, IAlvo
    {
        float _vida = 160f;
        bool _morta;
        public bool Vivo => !_morta;
        public float AlturaMira => 1.2f;

        void Start()
        {
            var col = gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(5, 2.5f, 1.2f); col.center = new Vector3(0, 1.25f, 0);
            var pf = Resources.Load<GameObject>("Cenarios/Barricada");
            if (pf) { Instantiate(pf, transform.position, transform.rotation, transform); return; }
            for (int i = 0; i < 4; i++)
            {
                var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(t.GetComponent<Collider>());
                t.transform.SetParent(transform, false);
                t.transform.localPosition = new Vector3(0, 0.4f + i * 0.6f, 0); t.transform.localScale = new Vector3(5.2f, 0.5f, 0.4f);
                t.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-7f, 7f));
                t.GetComponent<Renderer>().sharedMaterial = Capitulo.Mat(new Color(0.45f, 0.3f, 0.22f));
            }
        }

        void OnEnable() => Combate.Registrar(this);
        void OnDisable() => Combate.Remover(this);

        public void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (_morta) return;
            _vida -= qtd * (pesado ? 2f : 1f);
            Efeitos.Poeira(transform.position + Vector3.up);
            Hud.Atual?.Numero(transform.position + Vector3.up * 2.4f, Mathf.RoundToInt(qtd * (pesado ? 2f : 1f)).ToString(), Color.white, false);
            if (_vida <= 0f)
            {
                _morta = true;
                Combate.Remover(this);
                Efeitos.Impacto(transform.position, 3f);
                Jogo.Aviso("Barricada quebrada!");
                Destroy(gameObject);
            }
        }
    }

    /// <summary>General 10 — Mortimer, necromante sem exército: tenta invocar, ninguém vem, e ele fica tonto de raiva.</summary>
    public class Mortimer : Chefe
    {
        protected override void Awake()
        {
            nome = "Mortimer"; apelido = "O Necromante com Mortos em Greve";
            vidaMax = 640f; danoBase = 20f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null || vulneravel) return Vector3.zero;
            var d = transform.position - a.transform.position; d.y = 0;
            Vector3 v = Vector3.zero;
            if (d.magnitude < 7f) v = AndarAte(transform.position + d.normalized * 4f, 3f, dt, 0.5f);
            else Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                if (Random.value < 0.35f)
                {
                    cd = 3f;
                    Acao("Spell_Simple_Shoot");
                    Grupo.Atual?.Falar("Mortimer", "Levantem-se, meus servos!");
                    string[] f = { "Tô de folga!", "Só com hora extra!", "Volta segunda!" };
                    StartCoroutine(Resposta(f[Random.Range(0, f.Length)]));
                    AbrirJanela(4f, "ESPUMANDO DE RAIVA!");
                }
                else
                {
                    cd = 1.8f;
                    Acao("OverhandThrow");
                    for (int i = 0; i < 2 + fase; i++)
                        Arremesso(a.transform.position + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)), danoBase, new Color(0.5f, 0.95f, 0.5f), 1f);
                }
            }
            return v;
        }

        IEnumerator Resposta(string t) { yield return new WaitForSeconds(1.4f); Grupo.Atual?.Falar("Morto-vivo grevista", t); }
    }

    /// <summary>
    /// O Rei Demônio. Fase 1: magia sombria e sombras dos generais. Fase 2: cochila entre ataques (janelas)
    /// e a Hilda tenta dormir junto. Fase 3: desespero; quase no fim, a Lira lança o Cataclisma guardado (golpe final).
    /// </summary>
    public class ReiDemonio : Chefe
    {
        float _tCochilo = 8f;
        bool _liraLancou;
        public event System.Action<int> FaseNova;
        static readonly string[] SOMBRAS = { "Sombra do Sir Protocolo", "Sombra do Mestre Bordão", "Sombra do Almirante", "Sombra do Ouraxes", "Sombra da Mirabel" };

        protected override void Awake()
        {
            nome = "Rei Demônio"; apelido = "Senhor do Castelo do Crepúsculo";
            vidaMax = 1500f; danoBase = 26f; multFora = 0.4f; multDentro = 1.5f;
            base.Awake();
        }

        protected override void FaseMudou(int f) { base.FaseMudou(f); FaseNova?.Invoke(f); }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (fase >= 2)
            {
                _tCochilo -= dt;
                if (_tCochilo <= 0f)
                {
                    _tCochilo = Random.Range(9f, 12f);
                    string[] f = { "zzz... (acorda) EU NÃO DORMI!", "Só... descansando... os olhos...", "Cinco minutinhos... ZZZ" };
                    Grupo.Atual?.Falar("Rei Demônio", f[Random.Range(0, f.Length)]);
                    AbrirJanela(4f, "COCHILOU!");
                    if (Grupo.Atual && Grupo.Atual.HildaIA && Random.value < 0.6f) Grupo.Atual.RoncarIA(6f, 0.3f);
                }
            }
            if (vulneravel) return Vector3.zero;
            if (fase == 3 && !_liraLancou && vida < vidaMax * 0.12f && Grupo.Atual && Grupo.Atual.lira) { _liraLancou = true; StartCoroutine(GolpeFinal()); }
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = dist > 6f ? AndarAte(a.transform.position, 3f + fase * 0.5f, dt, 5f) : Vector3.zero;
            if (dist <= 6f) Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                float r = Random.value;
                if (fase == 1 && r < 0.25f) { cd = 4f; InvocarSombras(); }
                else if (r < 0.6f)
                {
                    cd = 2.2f - fase * 0.3f;
                    Acao("Spell_Simple_Shoot");
                    for (int i = 0; i < 3 + fase * 2; i++)
                        Area(a.transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)), 2.2f, 1f + i * 0.1f, danoBase, new Color(0.55f, 0.2f, 0.8f));
                }
                else
                {
                    cd = 2.6f;
                    Acao("Sword_Heavy_A");
                    for (int k = 0; k < 3; k++) Area(transform.position, 3f + k * 3.5f, 0.9f + k * 0.35f, danoBase * 0.8f, new Color(0.4f, 0.1f, 0.6f));
                }
            }
            return v;
        }

        void InvocarSombras()
        {
            Grupo.Atual?.Falar("Rei Demônio", "Venham, sombras dos meus generais!");
            var pf = Capitulos.Atual ? Capitulos.Atual.PrefabInimigo("sombra") : null;
            if (pf == null) return;
            for (int i = 0; i < 2; i++)
            {
                var p = transform.position + new Vector3(Random.Range(-6f, 6f), 0.4f, Random.Range(2f, 6f));
                var go = Instantiate(pf, p, Quaternion.identity); go.SetActive(true);
                var e = go.GetComponent<Inimigo>(); if (e) e.Fortalecer(9);
                Hud.Atual?.Numero(p + Vector3.up * 2.4f, SOMBRAS[Random.Range(0, SOMBRAS.Length)], new Color(0.7f, 0.5f, 0.9f), false);
            }
        }

        IEnumerator GolpeFinal()
        {
            parado = true;
            var g = Grupo.Atual;
            g.Falar("Lira", "(pela primeira vez em todo o capítulo, com voz) AGORA É A MINHA VEZ!");
            g.guardarCataclisma = false;
            g.magia = Grupo.Magia.Pronta;
            bool caiu = false;
            System.Action<Vector3> ouvir = _ => caiu = true;
            g.CataclismaLancado += ouvir;
            g.Demonstrar(transform.position, 2.5f);
            float lim = 12f;
            while (!caiu && lim > 0f) { lim -= Time.deltaTime; yield return null; }
            g.CataclismaLancado -= ouvir;
            vulneravel = true;
            base.ReceberDano(vida / multDentro + 10f, true, Vector3.zero, true);
        }

        public override void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            // só o Cataclisma da Lira dá o golpe final
            float mult = vulneravel ? multDentro : multFora;
            float real = qtd >= 900f ? vidaMax * 0.3f : qtd * mult;
            if (!_liraLancou && vida - real <= vidaMax * 0.05f)
            {
                float maxReal = Mathf.Max(0f, vida - vidaMax * 0.05f);
                if (maxReal <= 0.5f) { Hud.Atual?.Numero(transform.position + Vector3.up * 3f, "Ainda não...", new Color(0.8f, 0.7f, 1f), false); return; }
                qtd = Mathf.Min(maxReal / mult, 899f);
            }
            base.ReceberDano(qtd, critico, empurrao, pesado);
        }
    }
}
