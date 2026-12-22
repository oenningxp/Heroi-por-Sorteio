using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Capítulo 2 — O ferreiro de cajados (Ferrovento). Porte do ferrovento.gd.</summary>
    public class CapFerrovento : Capitulo
    {
        static readonly Vector3 VILA = V(0, 10), MINA = V(48, -30), FORJA = V(-45, -62);
        Conversavel _capita, _tunico, _mineiro;
        readonly List<GameObject> _passagem = new();

        public CapFerrovento() { cap = 2; regiaoId = "ferrovento"; titulo = "O ferreiro de cajados"; origem = VILA; }

        protected override void Montar()
        {
            // entrada da mina: um túnel de pedra
            for (int z = 0; z < 5; z++)
            {
                var pe = Caixa(new Vector3(1.2f, 4f, 3f), MINA + V(-3f, 2f, -z * 3f), new Color(0.38f, 0.34f, 0.3f));
                var pd = Caixa(new Vector3(1.2f, 4f, 3f), MINA + V(3f, 2f, -z * 3f), new Color(0.38f, 0.34f, 0.3f));
                var vg = Caixa(new Vector3(7.2f, 1f, 3f), MINA + V(0, 4.5f, -z * 3f), new Color(0.34f, 0.3f, 0.27f));
                Modelo("EscoraMina", Chao(MINA + V(0, 0, -z * 3f)), 0f, pe, pd, vg);
            }
            NomeLugar("Mina do Rochedo", MINA, 10f);
            // forja secreta: salão com a parede de cajados
            var chaoF = Caixa(new Vector3(26f, 0.12f, 27.5f), FORJA + V(0, 0.02f, 0.4f), Color.white); Object.Destroy(chaoF.GetComponent<Collider>());
            chaoF.GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.5f, 0.45f, 0.42f), "blocos", 4.6f, 0f);
            foreach (float lado in new[] { -1f, 1f }) Caixa(new Vector3(1f, 6f, 26f), FORJA + V(13f * lado, 3f, 0), new Color(0.3f, 0.27f, 0.25f));
            Caixa(new Vector3(27f, 6f, 1f), FORJA + V(0, 3f, -13f), new Color(0.3f, 0.27f, 0.25f));
            for (int i = 0; i < 5; i++) Modelo("SuporteCajados", Chao(FORJA + V(-8.4f + i * 4.2f, 0, -12.46f)));
            Luz(FORJA + V(0, 3, -8), new Color(1f, 0.55f, 0.25f), 4f, 16f);
            var fj = Caixa(new Vector3(3, 1.2f, 2), FORJA + V(6, 0.6f, -9), new Color(0.25f, 0.22f, 0.22f));
            if (Modelo("ForjaPedra", Chao(FORJA + V(6, 0, -9)), 0f, fj)) FogoVivo.Novo(raiz, Chao(FORJA + V(6, 0, -8.85f)) + Vector3.up * 1.2f, 1.1f, 12f, 3f);
            NomeLugar("Forja Secreta", FORJA, 12f);
            if (!Feito)
                for (int i = 0; i < 3; i++)
                {
                    var pd = Caixa(new Vector3(3.5f, 3.5f, 3.5f), FORJA + V(-3.5f + i * 3.5f, 1.75f, 14.5f), new Color(0.45f, 0.42f, 0.4f), 17f * i);
                    _passagem.Add(pd); var rc = Rochedo(pd, new Color(0.45f, 0.42f, 0.4f)); if (rc) _passagem.Add(rc);
                }

            _capita = Npc("Capitã Bigorna", VILA + V(0, 8), Mathf.PI, 0.8f);
            _tunico = Npc("Tunico", VILA + V(-7, 3), Mathf.PI / 2f, 0.8f);
            _mineiro = Npc("Mineiro Cascalho", MINA + V(-5, 6), Mathf.PI * 0.75f, 0.8f);

            Secundaria(_mineiro, "carrinho", "O carrinho de minério", "Escolte o carrinho de minério até a vila", new[]
            {
                L("Mineiro Cascalho", "Herói! O carrinho de minério tem que chegar na vila, mas a trilha está cheia de golens!", "CAS_C2_001"),
                L("Mineiro Cascalho", "Fica perto dele que ele anda. Se você se afastar, ele para. É um carrinho medroso.", "CAS_C2_002"),
            }, Carrinho);
            Secundaria(_tunico, "namorada", "Um cajado para a amada", "Ache 3 cristais na mina para decorar o cajado do Tunico", new[]
            {
                L("Tunico", "A Rubi me largou. Disse que eu não tenho \"brilho\".", "TUN_C2_001"),
                L("Tunico", "Se eu der a ela um cajado decorado com cristais da mina, ela volta. Tenho certeza. Mais ou menos.", "TUN_C2_002"),
                L("Hilda", "Cristal é bom. Brilha no escuro. Dá pra dormir olhando.", "HIL_C2_001"),
            }, Namorada);
        }

        public override void PosCapitulo()
        {
            foreach (var p in _passagem) if (p) Object.Destroy(p);
            _passagem.Clear();
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("vila"))
            {
                Principal("Suba a trilha da montanha até Ferrovento", V(0, 55));
                yield return Falar(
                    L("Dario", "Ferrovento. Cidade dos anões. Dizem que eles fazem as melhores espadas do reino.", "DAR_C2_001"),
                    L("Celestina", "E os piores descontos.", "CEL_C2_001"));
                yield return IrAte(V(0, 52), "Suba a trilha da montanha", 8f);
                yield return Derrotar(Bando(new[] { "golem", "morcego", "morcego" }, 3, V(0, 44), 6f), "Os golens da trilha atacam!");
                yield return FalarCom(_capita, "Fale com a Capitã Bigorna na vila");
                yield return Falar(
                    L("Capitã Bigorna", "Herói Oficial? Que alívio. Alguém anda espancando meus guardas com um cajado.", "BIG_C2_001"),
                    L("Capitã Bigorna", "Sem magia, sem feitiço. Só cajadada. Muito bem dada, aliás.", "BIG_C2_002"),
                    L("Dario", "Um mago que não usa magia?", "DAR_C2_002"),
                    L("Capitã Bigorna", "Os ataques sempre vêm da Mina do Rochedo. Investigue lá.", "BIG_C2_003"));
                Marcar("vila");
            }
            _capita.falas = new List<Fala> { L("Capitã Bigorna", "A Mina do Rochedo fica a leste. Cuidado com os morcegos.") };
            if (Falta("mina"))
            {
                yield return IrAte(MINA + V(0, 4), "Investigue a Mina do Rochedo (leste)", 5f);
                var morcegos = Bando(new[] { "morcego", "golem" }, 4, MINA + V(0, -8), 4f);
                yield return Coletar(new[] { MINA + V(0, -6), MINA + V(-1.5f, -11), MINA + V(1.5f, -14) }, "lasca de cajado", "Procure pistas dentro da mina", new Color(0.85f, 0.6f, 0.35f));
                yield return Derrotar(morcegos, "Derrote os bichos da mina");
                yield return Falar(
                    L("Dario", "Lascas de cajado. Madeira de primeira, polida, leve... quem bate com isso sabe o que faz.", "DAR_C2_003"),
                    L("Dario", "E tem um recibo aqui: \"Cajado nº 312 — pago em moedas de Pedraluz. Comprador: anônimo.\"", "DAR_C2_004"),
                    L("Celestina", "Moedas de Pedraluz? Deixa eu ver se não são minhas.", "CEL_C2_002"));
                Pista(2);
                Marcar("mina");
            }
            if (Falta("pedras"))
            {
                yield return IrAte(FORJA + V(0, 20), "Siga o rastro de lascas até a forja secreta (noroeste)", 6f);
                yield return Falar(
                    L("Hilda", "Pedra no caminho. Deixa comigo.", "HIL_C2_002"),
                    L("", "A Hilda se deita contra as pedras... e o ronco faz tudo rolar ladeira abaixo."));
                foreach (var p in _passagem) host.StartCoroutine(Afundar(p));
                _passagem.Clear();
                yield return Espera(1.2f);
                Marcar("pedras");
            }
            else PosCapitulo();   // as pedras já tinham rolado
            yield return IrAte(FORJA + V(0, 6), "Entre na forja secreta", 5f);
            yield return LutaBordao();
            yield return FimCapitulo();
        }

        IEnumerator LutaBordao()
        {
            var b = General<MestreBordao>("mestrebordao", FORJA + V(0, -5));
            b.parede = G(FORJA + V(0, -11));
            yield return Falar(
                L("Mestre Bordão", "Visitas! Vieram aprender magia com o grande Mestre Bordão?", "BOR_C2_001"),
                L("Dario", "Você é o mago que bate nos guardas?", "DAR_C2_005"),
                L("Mestre Bordão", "Eu lanço feitiços! O feitiço da... cajadada. Muito poderoso.", "BOR_C2_002"),
                L("Lira", "Hm-hm! (aponta pro cajado, fascinada)", "LIR_C2_001"),
                L("", "Cada cajadada gasta o cajado. Quando ele quebrar, o Bordão corre até a parede pegar outro: ataque nessa hora!"));
            yield return LutarChefe(b, "Derrote o Mestre Bordão (ataque quando o cajado quebrar)");
            yield return Falar(
                L("Mestre Bordão", "Ai... ai. Tá bom. Eu não sei magia. Nunca soube.", "BOR_C2_003"),
                L("Mestre Bordão", "Só fui deixando o cajado mais leve, mais duro, mais firme... e quando vi, eram os melhores cajados do mundo.", "BOR_C2_004"),
                L("Lira", "(só sons, fazendo gestos enormes de cajado e estrela) Hm! Hmmm-hm!", "LIR_C2_002"),
                L("Mestre Bordão", "Você quer um cajado que aguente o Cataclisma Estelar sem rachar? Entendi perfeitamente.", "BOR_C2_005"),
                L("Dario", "...Você ENTENDEU a mímica dela?", "DAR_C2_006"),
                L("Mestre Bordão", "Óbvio. Ela fala igual eu penso. Toma, mocinha. O nº 1. Nunca vendi esse.", "BOR_C2_006"),
                L("Lira", "(chorando de alegria, sem som)", "LIR_C2_003"),
                L("Mestre Bordão", "Ah, e um comprador anônimo me paga em moedas de Pedraluz por cajado. Sempre à noite. Esquisito.", "BOR_C2_007"));
            DarItem("Cajado Lendário da Lira", "cajado_lendario");
            if (b) Object.Destroy(b.gameObject);
        }

        IEnumerator Carrinho()
        {
            var c = Veiculo(MINA + V(-6, 10), new Color(0.4f, 0.35f, 0.3f), new Vector3(1.6f, 0.9f, 2.4f), "CarrinhoMina");
            var ondas = Bando(new[] { "golem" }, 2, MINA + V(-18, 24), 4f);
            ondas.AddRange(Bando(new[] { "morcego", "golem" }, 3, V(30, 4), 5f));
            yield return Escolta(c, new[] { MINA + V(-15, 20), V(27, 5.5f), VILA + V(12, 6) }, 3f);
            yield return Derrotar(ondas, "Derrote os golens que sobraram");
            yield return Falar(L("Mineiro Cascalho", "O carrinho chegou inteiro! E eu achando que ele ia fugir de medo.", "CAS_C2_003"));
            if (c) Object.Destroy(c.gameObject);
            ConcluirSecundaria("carrinho", 90, 50);
        }

        IEnumerator Namorada()
        {
            yield return Coletar(new[] { MINA + V(-2, -4), MINA + V(2, -9), MINA + V(0, -13) }, "cristal azul", "Ache os cristais na mina", new Color(0.5f, 0.8f, 1f));
            yield return FalarCom(_tunico, "Leve os cristais para o Tunico");
            yield return Falar(
                L("Tunico", "Cristais! Agora o cajado brilha! A Rubi vai voltar!", "TUN_C2_003"),
                L("", "Uma anã ruiva passa, vê o cajado brilhando e para."),
                L("Rubi", "...Tunico? Isso é pra mim? É horrível. Eu amei.", "RUB_C2_001"),
                L("Celestina", "Casamento? Cerimônia completa, cinquenta moedas. Com desconto de amigos, cinquenta moedas.", "CEL_C2_003"));
            ConcluirSecundaria("namorada", 80, 40);
        }
    }

    /// <summary>
    /// General 2 — Mestre Bordão: dá cajadadas em área. Cada cajadada (e cada golpe pesado do herói) gasta o cajado;
    /// quando quebra, ele corre até a parede pegar outro: janela de dano.
    /// </summary>
    public class MestreBordao : Chefe
    {
        public Vector3 parede;
        int _durabilidade = 3;
        bool _buscando;
        float _pegando;

        protected override void Awake()
        {
            nome = "Mestre Bordão"; apelido = "O Mago que Não Sabe Magia";
            vidaMax = 560f; danoBase = 13f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (_buscando)
            {
                if (_pegando > 0f)
                {
                    _pegando -= dt;
                    if (_pegando <= 0f)
                    {
                        _buscando = false; _durabilidade = 3 + fase; vulneravel = false;
                        Grupo.Atual?.Falar("Mestre Bordão", $"Cajado novo! Esse é o nº {Random.Range(300, 999)}!");
                        cd = 1f;
                    }
                    return Vector3.zero;
                }
                var v = AndarAte(parede, 5f, dt, 1.5f);
                if (v == Vector3.zero) { _pegando = 2.2f; Acao("Spell_Simple_Shoot"); }
                return v;
            }
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 vel = dist > 3f ? AndarAte(a.transform.position, 4.2f + fase * 0.4f, dt, 2.5f) : Vector3.zero;
            if (dist <= 3f) Olhar(a.transform.position, dt);
            if (cd <= 0f && dist < 7f)
            {
                cd = 1.8f - fase * 0.25f;
                Cajadada(a.transform.position);
            }
            return vel;
        }

        void Cajadada(Vector3 alvo)
        {
            Acao("Sword_Heavy_A", 1.2f);
            var frente = alvo - transform.position; frente.y = 0; frente = frente.normalized;
            var cor = new Color(0.85f, 0.6f, 0.2f);
            Area(transform.position + frente * 2.5f, 2.8f, 0.75f, danoBase, cor);
            if (fase >= 2)
            {
                Area(transform.position + Quaternion.Euler(0, 52f, 0) * frente * 3.2f, 2.2f, 1f, danoBase, cor);
                Area(transform.position + Quaternion.Euler(0, -52f, 0) * frente * 3.2f, 2.2f, 1f, danoBase, cor);
            }
            Gastar();
        }

        void Gastar()
        {
            _durabilidade--;
            if (_durabilidade <= 0 && !_buscando)
            {
                _buscando = true;
                AbrirJanela(9f, "QUEBROU O CAJADO!");
            }
        }

        protected override void AoApanhar(float qtd, bool pesado) { if (pesado && !_buscando) Gastar(); }
    }
}
