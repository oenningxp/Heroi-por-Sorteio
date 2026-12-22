using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Capítulo 6 — Pedraluz em pânico (o gigante Gorgo ataca a capital) e o epílogo do jogo. Porte do pedraluz.gd.
    /// </summary>
    public class CapPedraluz : Capitulo
    {
        static readonly Vector3 PRACA = V(0, 0);
        static readonly Vector3[] TORRES = { V(13, 14), V(-14, 11), V(12, -13) };
        Conversavel _fazendeira, _carpinteiro;
        readonly List<GameObject> _torres = new();

        public CapPedraluz() { cap = 6; regiaoId = "pedraluz"; titulo = "Pedraluz em pânico"; origem = PRACA; }

        protected override void Montar()
        {
            if (!Feito) foreach (var t in TORRES) Torre(t);
            if (Feito) SecundariasCap6();
        }

        /// <summary>
        /// Torre de vigia de madeira (modelo do Blender) com a escada virada para a praça. O piso fica a 3,6 m; uma rampa
        /// invisível acompanha os degraus, então dá para subir andando.
        /// </summary>
        void Torre(Vector3 b)
        {
            const float T = 3.6f, CORRE = 4.95f, Q = 1.76f;
            var u = Chao(b); var dir = Chao(PRACA) - u; dir.y = 0;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var t = new GameObject("Torre de Vigia").transform; t.SetParent(raiz, true); t.position = u; t.rotation = Quaternion.Euler(0, yaw, 0);
            void Col(Vector3 c, Vector3 tam, Quaternion? giro = null)
            {
                var g = new GameObject("Colisao"); g.transform.SetParent(t, false);
                g.transform.localPosition = c; g.transform.localRotation = giro ?? Quaternion.identity; g.AddComponent<BoxCollider>().size = tam;
            }
            Col(new Vector3(0, T - 0.15f, 0), new Vector3(4.05f, 0.3f, 4.05f));
            // escada: rampa e corrimãos
            var sobe = new Vector3(0, T, -CORRE); float comp = sobe.magnitude; var giroR = Quaternion.LookRotation(sobe); var meio = new Vector3(0, T / 2f, 2f + CORRE / 2f);
            Col(meio + Vector3.up * 0.16f + giroR * Vector3.down * 0.2f, new Vector3(1.62f, 0.4f, comp + 0.25f), giroR);
            foreach (float x in new[] { -0.9f, 0.9f }) Col(meio + new Vector3(x, 0.55f, 0), new Vector3(0.1f, 1.1f, comp), giroR);
            // postes e guarda-corpo
            foreach (float x in new[] { -Q, Q })
            {
                Col(new Vector3(x, 2.4f, Q), new Vector3(0.32f, 4.8f, 0.32f)); Col(new Vector3(x, 2.8f, -Q), new Vector3(0.32f, 5.6f, 0.32f));
                Col(new Vector3(x, T + 0.55f, 0), new Vector3(0.14f, 1.1f, 3.5f)); Col(new Vector3(x * 0.76f, T + 0.55f, Q), new Vector3(0.84f, 1.1f, 0.14f));
            }
            Col(new Vector3(0, T + 0.55f, -Q), new Vector3(3.5f, 1.1f, 0.14f));
            // quem anda pelo NavMesh contorna a torre e a escada
            foreach (var (c, tam) in new[] { (new Vector3(0, 1f, 0), new Vector3(4.4f, 2f, 4.4f)), (new Vector3(0, 1f, 2f + CORRE / 2f), new Vector3(2.1f, 2f, CORRE)) })
            {
                var o = new GameObject("Desvio").AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.transform.SetParent(t, false);
                o.shape = UnityEngine.AI.NavMeshObstacleShape.Box; o.center = c; o.size = tam; o.carving = true;
            }
            var m = Modelo("TorreVigia", u, yaw); if (m) m.transform.SetParent(t, true);
            _torres.Add(t.gameObject);
            NomeLugar("Torre de Vigia", b, 6f);
        }

        public override void PosCapitulo()
        {
            foreach (var t in _torres) if (t) Object.Destroy(t);
            _torres.Clear();
        }

        Vector3 Palacio => Terreno.PALACIO;

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("praca"))
            {
                Principal("Defenda a praça de Pedraluz!", PRACA);
                yield return Falar(
                    L("", "Pedraluz está em chamas. Soldados demônios na praça. E, ao fundo, passos enormes fazendo o chão tremer."),
                    L("Dario", "A gente sai pra salvar cinco reinos e atacam a NOSSA cidade?", "DAR_C6_001"),
                    L("Celestina", "Minhas economias estão aqui! As que sobraram!", "CEL_C6_001"));
                yield return IrAte(PRACA, "Volte à praça de Pedraluz", 14f);
                yield return Derrotar(Bando(new[] { "soldado", "soldado", "diabrete" }, 4, PRACA + V(0, 4), 7f), "Defenda a praça dos soldados demônios");
                yield return Derrotar(Bando(new[] { "soldado", "golem", "soldado", "diabrete" }, 5, PRACA + V(0, -4), 8f), "Mais soldados! Segure a praça");
                Marcar("praca");
            }
            if (Falta("gorgo"))
            {
                var g = General<Gorgo>("gorgo", V(0, -22));
                foreach (var t in TORRES) g.torres.Add(G(t));
                yield return Falar(
                    L("Gorgo", "EU SOU GORGO! EU VOU ESMAGAR PEDRALUZ!", "GOR_C6_001"),
                    L("Dario", "Por que ele só olha pro chão?", "DAR_C6_002"),
                    L("Hilda", "Eu também olho pro chão. É onde a gente deita.", "HIL_C6_001"),
                    L("Gorgo", "EU NÃO OLHO PRA CIMA. NUNCA. LÁ EM CIMA É ALTO. ALTO É HORRÍVEL.", "GOR_C6_002"),
                    L("Dario", "Um gigante com medo de altura. Torres de vigia, aí vou eu.", "DAR_C6_003"),
                    L("", "Suba numa TORRE DE VIGIA perto do Gorgo: ele entra em pânico e fica vulnerável."));
                yield return LutarChefe(g, "Suba nas torres para assustar o Gorgo e ataque!");
                yield return Falar(L("Gorgo", "Tá bom... tá bom... eu volto pro vale. Lá é baixinho. Baixinho é bom.", "GOR_C6_003"));
                if (g) Object.Destroy(g.gameObject);
                Marcar("gorgo");
            }
            yield return Falar(L("Guarda", "Herói! O Rei sumiu! Ninguém viu ele durante o ataque inteiro!", "GUA_C6_001"));
            var rei = Rei(Palacio + new Vector3(16f, 0, 8f), -90f);
            Heroi.Historia.ReiNoTrono(false);   // ele está aqui fora: o trono fica vazio enquanto isso
            yield return FalarCom(rei, "Procure o Rei (ao lado do palácio)");
            yield return Falar(
                L("Rei Aldemar III", "(ofegante) Herói! Que... que bom ver você. Eu estava... no porão. Escondido. Corajosamente.", "REI_C6_001"),
                L("Dario", "Majestade, o senhor está suado. E com cheiro de... enxofre?", "DAR_C6_004"),
                L("Rei Aldemar III", "Enxofre? É o meu perfume. Importado. Muito caro.", "REI_C6_002"),
                L("Celestina", "Perfume caro. Sabia que esse homem tinha bom gosto.", "CEL_C6_002"));
            Pista(6);
            yield return Falar(L("Rei Aldemar III", "Venham ao palácio. Vou dar uma audiência ao meu Herói. Rápida. Estou... cansado.", "REI_C6_003"));
            Jogo.EmCena = true;
            yield return Escurecer(0.5f);
            var sala = new Vector3(Terreno.INTERIOR_X, 0, 600);
            LevarMundo(sala + new Vector3(0, 0.1f, -6f), 180f);
            if (rei) Object.Destroy(rei.gameObject);   // a audiência é com ele sentado no trono (antes apareciam dois Reis)
            Heroi.Historia.ReiNoTrono(true);
            yield return Clarear(0.5f);
            Jogo.EmCena = false;
            yield return Falar(
                L("Rei Aldemar III", "Herói. Cinco generais derrotados. O reino está... impressionado.", "REI_C6_004"),
                L("Rei Aldemar III", "(boceja) Os próximos são mais perigosos. Picos de Cinza, Gelo-Eterno, Vale Rubro. E o castelo.", "REI_C6_005"),
                L("Dario", "Majestade, o senhor dorme quando? Essas olheiras...", "DAR_C6_005"),
                L("Rei Aldemar III", "Dormir? Ah, sim. Dormir. Um dia eu experimento.", "REI_C6_006"),
                L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente. De verdade. Mesmo.", "REI_C6_007"));
            yield return Falar(
                L("Dario", "Tem alguma coisa errada com esse rei. O carimbo, as moedas, o papel timbrado, a cópia, o enxofre...", "DAR_C6_006"),
                L("Celestina", "Ele só é velho e cansado. Rei é tudo assim. E paga em dia. Gosto dele.", "CEL_C6_003"),
                L("Lira", "(só sons, fazendo uma coroa com as mãos e depois chifres) Hm... hm-hm.", "LIR_C6_001"),
                L("Hilda", "Ela tá dizendo que o rei precisa de um cochilo. Concordo.", "HIL_C6_002"));
            Jogo.EmCena = true;
            yield return Escurecer(0.4f);
            Viajar.Levar(Terreno.PALACIO + new Vector3(0, 0.3f, 12f), 180f);
            yield return Clarear(0.4f);
            Jogo.EmCena = false;
            SecundariasCap6();
            yield return FimCapitulo();
        }

        /// <summary>O Rei Aldemar como morador (modelo do general "rei" com conversa).</summary>
        Conversavel Rei(Vector3 p, float yaw)
        {
            p.y = Terreno.EhInterior(p) ? p.y : Terreno.Altura(p.x, p.z);
            return Personagem("rei", "Rei Aldemar III", p, yaw, L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente."));
        }

        bool _secundarias;

        void SecundariasCap6()
        {
            if (_secundarias) return;
            _secundarias = true;
            _fazendeira = Npc("Fazendeira Nina", PRACA + V(-6, 12), Mathf.PI);
            var ptCarp = Terreno.TAVERNA + new Vector3(-12, 0, -4);
            _carpinteiro = Npc("Carpinteiro Toco", V(ptCarp.x, ptCarp.z), Mathf.PI / 2f);
            Secundaria(_fazendeira, "porco", "O porco, de novo", "Pegue o porco fugido (de novo)", new[]
            {
                L("Fazendeira Nina", "Herói! O porco fugiu de novo! O mesmo porco!", "NIN_C6_001"),
                L("Dario", "Aquele porco me persegue desde antes de eu ser herói.", "DAR_C6_007"),
            }, PorcoDeNovo);
            Secundaria(_carpinteiro, "taverna", "Reconstruir a taverna", "Junte 5 tábuas pela cidade para a taverna", new[]
            {
                L("Carpinteiro Toco", "O Gorgo pisou na Taverna do Javali Bêbado. Preciso de tábuas pra reconstruir.", "TOC_C6_001"),
                L("Hilda", "A taverna tinha o melhor banco pra dormir do reino. Isso é pessoal.", "HIL_C6_003"),
            }, Taverna);
        }

        IEnumerator PorcoDeNovo()
        {
            var h = Object.FindAnyObjectByType<Historia>();
            if (h == null || h.prefabPorco == null) { ConcluirSecundaria("porco", 100, 30); yield break; }
            var go = Object.Instantiate(h.prefabPorco, G(PRACA + V(3, 8)) + Vector3.up * 0.3f, Quaternion.identity);
            go.SetActive(true);
            var p = go.GetComponent<Porco>();
            p.centro = Terreno.PRACA;
            bool pego = false; p.Pego += () => pego = true;
            while (!pego && !p.FoiPego) { ObjetivoMundo("Pegue o porco fugido (de novo)", p.transform.position); yield return null; }
            p.fugindoDeVez = true; p.destinoFuga = Terreno.PORTAO_SUL + new Vector3(0, 0, 40);
            yield return Falar(
                L("Dario", "Peguei! ...Não, peguei a perna da MESMA senhora. Desculpa de novo, senhora!", "DAR_C6_008"),
                L("Fazendeira Nina", "Ele fugiu de novo, mas pelo menos agora vocês já são velhos conhecidos. Toma.", "NIN_C6_002"));
            ConcluirSecundaria("porco", 100, 30);
            yield return Espera(6f);
            if (go) Object.Destroy(go);
        }

        IEnumerator Taverna()
        {
            var tav = Terreno.TAVERNA;
            yield return Coletar(new[] { PRACA + V(18, 4), PRACA + V(-18, -6), V(5, 40), V(-10, 60), V(tav.x - 6, tav.z + 8) }, "tábua", "Junte as tábuas", new Color(0.85f, 0.65f, 0.4f));
            yield return FalarCom(_carpinteiro, "Leve as tábuas para o Carpinteiro Toco");
            yield return Falar(L("Carpinteiro Toco", "Tábua suficiente! A Taverna do Javali Bêbado vai voltar mais torta que nunca!", "TOC_C6_002"));
            ConcluirSecundaria("taverna", 100, 50);
        }

        // ------------------------------------------------------------ epílogo

        /// <summary>Falta mostrar o final? (o jogo foi fechado entre a queda do Rei Demônio e os créditos)</summary>
        public static bool EpilogoPendente => Final.Concluido && Progresso.Flags.Contains("cap10_feito") && !Progresso.Flags.Contains("epilogo_visto");

        public IEnumerator Epilogo()
        {
            GarantirMontado();
            string escolha = Progresso.Flags.Contains("epilogo_prender") ? "prender" : Progresso.Flags.Contains("epilogo_dia") ? "dia" : "perdoar";
            Jogo.EmCena = true;
            yield return Escurecer(0.6f);
            Viajar.Levar(Terreno.PRACA + new Vector3(0, 0.3f, 10f), 180f);
            if (Clima.Atual) Clima.Atual.noite = false;
            var rei = Rei(Terreno.PRACA + new Vector3(0, 0, 3f), 0f);
            if (rei) rei.enabled = false;
            yield return Clarear(0.8f);
            Hud.Atual?.Titulo("EPÍLOGO", new Color(1f, 0.86f, 0.45f), 72, 1.6f);
            yield return Espera(2f);
            Jogo.EmCena = false;
            switch (escolha)
            {
                case "perdoar":
                    yield return Falar(
                        L("", "O Rei Aldemar abdicou do trono. Na primeira noite, dormiu dezesseis horas seguidas."),
                        L("Hilda", "(roncando ao lado dele) ZZZ...", "HIL_EP_001"),
                        L("Aldemar", "(roncando em dueto) ZZZ...", "REI_EP_001"),
                        L("Dario", "Conselheiro do novo governo. Eu. O cara do porco.", "DAR_EP_001"),
                        L("Celestina", "Conselheiro ganha salário? Quanto? Eu cuido das finanças.", "CEL_EP_001"));
                    break;
                case "prender":
                    yield return Falar(
                        L("", "O Rei Aldemar foi a julgamento. O processo está no volume 412."),
                        L("Sir Protocolo", "Faltam apenas os anexos de 1 a 9.000. Em três vias. Previsão de sentença: daqui a quarenta anos.", "PRO_EP_001"),
                        L("Aldemar", "(deitado na cela, feliz) Quarenta anos de descanso? É o melhor dia da minha vida.", "REI_EP_002"),
                        L("Dario", "Acho que ele gostou da prisão.", "DAR_EP_002"));
                    break;
                default:
                    yield return Falar(
                        L("", "O Rei Aldemar dissolveu o exército demônio e continua rei. Só de dia."),
                        L("Hilda", "Dez da noite, Majestade. Cama.", "HIL_EP_002"),
                        L("Aldemar", "Mas eu só ia assinar mais um documen—", "REI_EP_003"),
                        L("Hilda", "CAMA.", "HIL_EP_003"),
                        L("Aldemar", "Sim, senhora.", "REI_EP_004"));
                    break;
            }
            yield return Falar(
                L("", "Os generais viraram funcionários do reino."),
                L("", "Sir Protocolo cuida do cartório. Mestre Bordão abriu uma loja de cajados. Os mortos-vivos do Mortimer fundaram um sindicato. Ouraxes doa o tesouro de longe, por correio."),
                L("Lira", "Gente. GENTE. Eu voltei a falar e preciso dizer: NINGUÉM entendeu NENHUMA mímica minha. NENHUMA!", "LIR_EP_001"),
                L("Hilda", "Eu entendi todas. Era tudo sobre cochilo.", "HIL_EP_004"),
                L("Lira", "NÃO ERA SOBRE COCHILO!", "LIR_EP_002"),
                L("Dario", "Olha só. Uma moeda no chão. Que sorte.", "DAR_EP_003"),
                L("Celestina", "ESSA MOEDA É MINHA!", "CEL_EP_002"));
            Jogo.GanharMoedas(1);
            Hud.Atual?.Titulo("FIM", new Color(1f, 0.86f, 0.45f), 110, 4f);
            yield return Espera(4.5f);
            Heroi.Historia.AtualizarTrono();
            Progresso.Flags.Add("epilogo_visto"); Progresso.Salvar();
            if (Hud.Atual) yield return Hud.Atual.RolarCreditos();
            if (rei) Object.Destroy(rei.gameObject);
        }
    }

    /// <summary>
    /// General 6 — Gorgo, o gigante com medo de altura: pisadas e ondas de choque. Se o herói estiver no alto
    /// (numa torre de vigia) perto dele, o Gorgo entra em pânico: janela de dano.
    /// </summary>
    public class Gorgo : Chefe
    {
        public readonly List<Vector3> torres = new();
        float _panico, _semSusto;

        protected override void Awake()
        {
            nome = "Gorgo"; apelido = "O Gigante com Medo de Altura";
            vidaMax = 880f; danoBase = 18f; alturaMira = 4.5f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (_panico > 0f)
            {
                _panico -= dt; _semSusto = 7f;
                if (modelo) modelo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 18f) * 3.5f);
                return Vector3.zero;
            }
            if (modelo) modelo.localRotation = Quaternion.identity;
            _semSusto -= dt;   // passou o susto: ele respira fundo e volta a bater (senão ficava em pânico para sempre com o herói parado na torre)
            var j = Dario.Atual;
            if (j && _semSusto <= 0f)
            {
                var jp = j.transform.position;
                if (jp.y - Terreno.Altura(jp.x, jp.z) > 2.8f && Vector3.Distance(jp, transform.position) < 18f) { Panico(); return Vector3.zero; }
            }
            var d = a.transform.position - transform.position; d.y = 0;
            Vector3 v = d.magnitude > 6f ? AndarAte(a.transform.position, 2.6f, dt, 5f) : Vector3.zero;
            if (d.magnitude <= 6f) Olhar(a.transform.position, dt, 3f);
            if (cd <= 0f)
            {
                if (Random.value < 0.55f)
                {
                    cd = 2.2f;
                    Acao("Sword_Heavy_A", 0.8f);
                    Area(a.transform.position, 3.5f, 1.1f, danoBase, new Color(0.7f, 0.55f, 0.35f));
                    if (fase >= 2) Area(a.transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)), 3f, 1.4f, danoBase, new Color(0.7f, 0.55f, 0.35f));
                }
                else
                {
                    cd = 3f;
                    Grupo.Atual?.Falar("Gorgo", "PISADÃO!");
                    foreach (float r in new[] { 4f, 7.5f, 11f }) Area(transform.position, r, 0.9f + r * 0.08f, danoBase * 0.8f, new Color(0.75f, 0.6f, 0.4f));
                }
            }
            return v;
        }

        void Panico()
        {
            _panico = 5f;
            string[] f = { "TÁ ALTO! TÁ MUITO ALTO! DESCE DAÍ!", "NÃO OLHA PRA BAIXO! QUER DIZER, PRA CIMA!", "MAMÃÃÃE!" };
            Grupo.Atual?.Falar("Gorgo", f[Random.Range(0, f.Length)]);
            AbrirJanela(5f, "PÂNICO!");
        }
    }
}
