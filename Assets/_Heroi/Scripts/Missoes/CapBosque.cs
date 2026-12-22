using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Capítulo 5 — O festival da floresta (Bosque Sussurrante). Porte do bosque.gd.</summary>
    public class CapBosque : Capitulo
    {
        static readonly Vector3 FESTA = V(0, 25), ILUSOES = V(0, -25), CLAREIRA = V(0, -70);
        Conversavel _ancia, _dancarina, _espirito;

        public CapBosque() { cap = 5; regiaoId = "bosque"; titulo = "O festival da floresta"; origem = FESTA; }

        protected override void Montar()
        {
            // lanternas do festival
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                var p = FESTA + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 11f;
                var haste = Cilindro(0.06f, 3f, p + V(0, 1.5f, 0), new Color(0.4f, 0.28f, 0.2f), false);
                Solido(Modelo("PosteLanterna", Chao(p), i * 30f, haste), 0.14f, 3f);
                var lan = GameObject.CreatePrimitive(PrimitiveType.Sphere); lan.transform.SetParent(raiz, true);
                lan.transform.position = Chao(p) + Vector3.up * 3.1f; lan.transform.localScale = new Vector3(0.52f, 0.66f, 0.52f);
                Object.Destroy(lan.GetComponent<Collider>());
                lan.GetComponent<Renderer>().sharedMaterial = Efeitos.MaterialBrilho(new Color(1f, new[] { 0.55f, 0.75f, 0.5f }[i % 3], new[] { 0.4f, 0.5f, 0.8f }[i % 3]));
                if (i % 3 == 0) Luz(p + V(0, 3f, 0), new Color(1f, 0.7f, 0.5f), 1.5f, 7f);
            }
            Modelo("PalcoFestival", Chao(FESTA + V(0, 0, -6)), 0f, Caixa(new Vector3(8, 0.6f, 5), FESTA + V(0, 0.3f, -6), new Color(0.6f, 0.42f, 0.3f)));
            NomeLugar("Festival da Colheita", FESTA, 14f);
            NomeLugar("Bosque das Ilusões", ILUSOES, 14f);
            NomeLugar("Clareira da Mirabel", CLAREIRA, 16f);

            _ancia = Npc("Anciã Folha", FESTA + V(0, 4), Mathf.PI);
            _dancarina = Npc("Dançarina Brisa", FESTA + V(-3, -4), Mathf.PI);
            _espirito = Npc("Espírito do Carvalho", V(45, -10), -Mathf.PI / 2f);
            Secundaria(_dancarina, "danca", "Concurso de dança", "Fale com a Dançarina Brisa para dançar", new[]
            {
                L("Dançarina Brisa", "Concurso de dança do festival! Siga o ritmo e impressione os jurados!", "BRI_C5_001"),
                L("Lira", "(só sons, já dançando) Hm! Hm! Hm-hm!", "LIR_C5_001"),
            }, Danca);
            Secundaria(_espirito, "espirito", "O espírito da floresta", "Acenda as 4 lanternas espirituais pelo bosque", new[]
            {
                L("Espírito do Carvalho", "As ilusões apagaram minhas lanternas. Sem luz, eu esqueço quem sou...", "ESP_C5_001"),
                L("Hilda", "Esquecer quem é. Acontece comigo toda manhã.", "HIL_C5_001"),
            }, Espirito);
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("elfos"))
            {
                Principal("Participe do festival da colheita", FESTA);
                yield return FalarCom(_ancia, "Fale com a Anciã Folha no festival");
                yield return Falar(
                    L("Anciã Folha", "Bem-vindos ao Festival da Colheita! Comam, dancem, celebrem!", "FOL_C5_001"),
                    L("Celestina", "De graça?", "CEL_C5_001"),
                    L("Anciã Folha", "De graça.", "FOL_C5_002"),
                    L("Celestina", "(emocionada) Eu amo os elfos.", "CEL_C5_002"),
                    L("Anciã Folha", "Só uma coisa esquisita: tem elfo repetido na festa. O mesmo rosto, em vários lugares.", "FOL_C5_003"));
                var lugares = new[] { FESTA + V(14, 8), FESTA + V(-15, -5), FESTA + V(5, -16), FESTA + V(-6, 15) };
                var repetidos = new List<Conversavel>();
                foreach (var p in lugares) repetidos.Add(Npc("Elfo Sorridente", p, Random.value * 6.28f));
                string[] falas = { "Olá! Eu sou um elfo normal!", "Olá! Eu sou um elfo normal! ...De novo.", "Olá! Por que todo mundo me olha assim?", "Tá bom, tá bom! Eu sou uma CÓPIA!" };
                for (int i = 0; i < repetidos.Count; i++)
                {
                    var e = repetidos[i];
                    yield return FalarCom(e, $"Ache os elfos repetidos ({i}/4)");
                    yield return Falar(L("Elfo Sorridente", falas[i]));
                    var pos = e.transform.position;
                    Object.Destroy(e.gameObject);
                    Efeitos.Brilho(pos + Vector3.up, new Color(0.8f, 0.6f, 1f));
                    var copias = new List<Inimigo>();
                    for (int k = 0; k < 2 + i; k++) { var c = InimigoMundo(host.PrefabInimigo("copia"), pos + new Vector3(Random.Range(-3f, 3f), 0.4f, Random.Range(-3f, 3f))); if (c) copias.Add(c); }
                    yield return Derrotar(copias, "As cópias atacam!");
                }
                yield return Falar(
                    L("Dario", "Cópias. Alguém está enchendo a festa de clones.", "DAR_C5_001"),
                    L("Anciã Folha", "Só pode ser a Mirabel, a ilusionista do Rei Demônio. O esconderijo dela fica além do bosque das ilusões.", "FOL_C5_004"));
                Marcar("elfos");
            }
            if (Falta("ilusoes"))
            {
                yield return IrAte(ILUSOES + V(0, 18), "Atravesse o bosque das ilusões (norte)", 5f);
                yield return Falar(L("", "As árvores giram... e o caminho some."));
                Jogo.EmCena = true;
                yield return Escurecer(0.3f);
                Levar(ILUSOES + V(0, 30));
                yield return Clarear(0.3f);
                Jogo.EmCena = false;
                Rapida("Dario", "Eu já passei por aqui. Tenho certeza que já passei por aqui.");
                yield return Espera(2f);
                Rapida("Hilda", "Andar em círculo é ótimo. Parece cama giratória.");
                var trilha = new[] { ILUSOES + V(-12, 8), ILUSOES + V(10, -4), ILUSOES + V(-4, -18) };
                var flores = new List<GameObject>();
                foreach (var p in trilha) { var f = Cilindro(1.2f, 0.1f, p + V(0, 0.08f, 0), Color.white, false); f.GetComponent<Renderer>().sharedMaterial = Efeitos.MaterialBrilho(new Color(0.75f, 0.6f, 1f)); flores.Add(f); }
                for (int i = 0; i < trilha.Length; i++)
                {
                    yield return IrAte(trilha[i], $"Siga as flores que brilham ({i + 1}/3)", 4f);
                    if (flores[i]) Object.Destroy(flores[i]);
                    if (i < 2) yield return Derrotar(Bando(new[] { "copia", "espirito" }, 3, trilha[i] + V(0, -6), 5f), "Ilusões no caminho!");
                }
                Marcar("ilusoes");
            }
            yield return IrAte(CLAREIRA + V(0, 14), "Chegue à clareira da Mirabel", 5f);
            yield return LutaMirabel();
            yield return FimCapitulo();
        }

        IEnumerator LutaMirabel()
        {
            var real = General<Mirabel>("mirabel", CLAREIRA + V(0, -4));
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 2f * i / 4f + 0.4f;
                real.falsas.Add(real.NovaFalsa(G(CLAREIRA + V(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f - 2f))));
            }
            yield return Falar(
                L("Mirabel", "Bem-vindos à minha festa particular! Eu sou a Mirabel! E eu! E eu! E eu também!", "MIR_C5_001"),
                L("Dario", "Qual é a verdadeira?", "DAR_C5_002"),
                L("Mirabel", "Sou eu! Quer dizer... espera. Sou eu? Ou é aquela?", "MIR_C5_002"),
                L("", "A Mirabel verdadeira é a que fica CONFUSA olhando as cópias (aparecem estrelinhas em cima dela). Ataque essa!"));
            host.StartCoroutine(CopiaDoRei());
            foreach (var f in real.falsas) if (f) f.Ativar();
            yield return LutarChefe(real, "Ache e derrote a Mirabel verdadeira (a confusa, com estrelinhas)");
            foreach (var f in real.falsas) if (f) Object.Destroy(f.gameObject);
            yield return Falar(
                L("Mirabel", "Tá bom, tá bom, eu me rendo! Todas nós nos rendemos!", "MIR_C5_003"),
                L("Mirabel", "E esquece aquela cópia. Aquela com coroa. Foi sem querer. Totalmente sem querer.", "MIR_C5_004"),
                L("Dario", "Por que você faria uma cópia do Rei Aldemar sem querer?", "DAR_C5_003"),
                L("Mirabel", "(vermelha) PORQUE EU VEJO O ROSTO DELE TODO DIA, OK? ...Digo. Nas moedas. Nas moedas!", "MIR_C5_005"));
            Pista(5);
            if (real) Object.Destroy(real.gameObject);
        }

        IEnumerator CopiaDoRei()
        {
            yield return Espera(8f);
            var pf = host.PrefabGeneral("rei");
            var p = G(CLAREIRA + V(9, 4));
            var c = pf ? Object.Instantiate(pf, p, Quaternion.Euler(0, -90f, 0)) : null;
            if (c) { c.SetActive(true); foreach (var mb in c.GetComponents<MonoBehaviour>()) mb.enabled = false; }
            Rapida("Dario", "Espera... aquela cópia tem a cara do REI ALDEMAR?!");
            yield return Espera(1.8f);
            Rapida("Mirabel", "NÃO OLHA PRA ESSA! Essa não conta!");
            yield return Espera(2f);
            Efeitos.Brilho(p + Vector3.up, new Color(0.8f, 0.6f, 1f));
            if (c) Object.Destroy(c);
        }

        IEnumerator Danca()
        {
            yield return IrAte(FESTA + V(0, -6), "Suba no palco do festival", 4f);
            yield return MinigameTempo("CONCURSO DE DANÇA", 6, 4, 0.75f);
            yield return Falar(
                L("Dançarina Brisa", "E o vencedor do concurso de dança é...", "BRI_C5_002"),
                L("Dançarina Brisa", "...a moça das mímicas! Ela não disse uma palavra e contou uma história inteira!", "BRI_C5_003"),
                L("Lira", "(só sons, fazendo reverência) Hm-hm!", "LIR_C5_002"),
                L("Dario", Ganhou ? "E eu? Eu acertei todos os passos!" : "Pelo menos eu não caí.", Ganhou ? "DAR_C5_004" : "DAR_C5_005"),
                L("Dançarina Brisa", "Você dançou como um javali de pedra. Com carinho.", "BRI_C5_004"));
            DarItem("Trevo da Sorte", "trevo");
            ConcluirSecundaria("danca", 80, 30);
        }

        IEnumerator Espirito()
        {
            yield return Coletar(new[] { V(60, 20), V(55, -40), V(30, -55), V(70, -15) }, "lanterna espiritual", "Acenda as lanternas espirituais", new Color(0.6f, 1f, 0.8f));
            yield return FalarCom(_espirito, "Volte ao Espírito do Carvalho");
            yield return Falar(
                L("Espírito do Carvalho", "Lembrei! Eu sou um carvalho! Obrigado, pequeno humano sortudo.", "ESP_C5_002"),
                L("Espírito do Carvalho", "Tome uma bênção. A sacerdotisa não precisa cobrar por esta.", "ESP_C5_003"),
                L("Celestina", "Não preciso, mas posso.", "CEL_C5_003"));
            Progresso.DarPocoes(2);
            ConcluirSecundaria("espirito", 90, 20);
        }
    }

    /// <summary>
    /// General 5 — Mirabel, a ilusionista. A verdadeira não ataca: anda entre as cópias e às vezes fica confusa
    /// (estrelinhas), e só aí leva dano cheio. As falsas atacam e somem com um golpe; a verdadeira repõe as que somem.
    /// </summary>
    public class Mirabel : Chefe
    {
        public bool falsa;
        public Mirabel real;
        public readonly List<Mirabel> falsas = new();
        float _tConfusa = 3f;
        GameObject _estrelas;

        protected override void Awake()
        {
            nome = "Mirabel"; apelido = "A Ilusionista que se Perde nas Próprias Cópias";
            vidaMax = 500f; danoBase = 13f; multFora = 0.15f; multDentro = 1.8f;
            base.Awake();
        }

        void Start()
        {
            if (falsa) return;
            _estrelas = Efeitos.Estrelinhas(transform, 2.6f);
            if (_estrelas) _estrelas.SetActive(false);
        }

        public Mirabel NovaFalsa(Vector3 p)
        {
            var pf = Capitulos.Atual ? Capitulos.Atual.PrefabGeneral("mirabel") : null;
            var go = pf ? Instantiate(pf, p, transform.rotation) : new GameObject("Mirabel?", typeof(CharacterController));
            go.transform.position = p;
            go.SetActive(true);
            var m = go.AddComponent<Mirabel>();
            m.falsa = true; m.real = this; m.nome = "Mirabel?"; m.vidaMax = 1f; m.vida = 1f;
            m.anim = go.GetComponentInChildren<Animator>();
            var mt = go.transform.Find("Modelo"); m.modelo = mt ? mt : go.transform;
            return m;
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (falsa)
            {
                float dist = Vector3.Distance(transform.position, a.transform.position);
                Vector3 v = dist > 4f ? AndarAte(a.transform.position, 3.2f, dt, 3.5f) : Vector3.zero;
                if (dist <= 4f) Olhar(a.transform.position, dt);
                if (cd <= 0f)
                {
                    cd = Random.Range(2.2f, 3.4f);
                    Acao("Spell_Simple_Shoot");
                    Area(a.transform.position, 2.2f, 1f, danoBase, new Color(0.75f, 0.45f, 1f));
                }
                return v;
            }
            _tConfusa -= dt;
            if (vulneravel)
            {
                if (_estrelas) _estrelas.SetActive(true);
                foreach (var f in falsas) if (f) { Olhar(f.transform.position, dt, 4f); break; }
                return Vector3.zero;
            }
            if (_estrelas) _estrelas.SetActive(false);
            var vel = AndarAte(a.transform.position + new Vector3(Mathf.Sin(t * 0.7f) * 6f, 0, Mathf.Cos(t * 0.5f) * 6f), 2.4f, dt, 1f);
            if (_tConfusa <= 0f)
            {
                _tConfusa = Random.Range(6f, 9f) - fase;
                string[] f = { "Espera, qual de nós é a de verdade?", "Eu sou eu? Ou sou ela?", "Quantas eu fiz mesmo?" };
                Grupo.Atual?.Falar("Mirabel", f[Random.Range(0, f.Length)]);
                AbrirJanela(4f);
            }
            if (cd <= 0f) { cd = 5f - fase; ReporFalsas(); }
            return vel;
        }

        void ReporFalsas()
        {
            for (int i = 0; i < falsas.Count; i++)
            {
                if (falsas[i] != null && falsas[i].Vivo) continue;
                var f = NovaFalsa(transform.position + new Vector3(Random.Range(-6f, 6f), 0.3f, Random.Range(-6f, 6f)));
                f.Ativar();
                falsas[i] = f;
                Efeitos.Brilho(f.transform.position + Vector3.up, new Color(0.8f, 0.6f, 1f));
                return;
            }
        }

        public override void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (falsa)
            {
                if (morto) return;
                morto = true;
                Combate.Remover(this);
                Efeitos.Brilho(transform.position + Vector3.up * 1.2f, new Color(0.8f, 0.6f, 1f));
                Hud.Atual?.Numero(transform.position + Vector3.up * 2.5f, "Era uma cópia!", new Color(0.85f, 0.7f, 1f), true);
                Destroy(gameObject);
                return;
            }
            base.ReceberDano(qtd, critico, empurrao, pesado);
        }
    }
}
