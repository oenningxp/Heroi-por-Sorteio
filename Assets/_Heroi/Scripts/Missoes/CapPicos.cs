using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Capítulo 7 — O vulcão resfriado (Picos de Cinza). Porte do picos.gd.
    /// Na Unity acontece no reino do vulcão (região "rubro", bioma Vulcão).
    /// </summary>
    public class CapPicos : Capitulo
    {
        static readonly Vector3 VILA = V(0, 50), CRATERA = V(0, -55), LAVA = V(-40, 0);
        Conversavel _mestra, _cacadora;

        public CapPicos() { cap = 7; regiaoId = "rubro"; titulo = "O vulcão resfriado"; origem = VILA; }

        protected override void Montar()
        {
            // a cratera: anel de rocha com lava endurecida no meio
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.PI * 2f * i / 16f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 17f) continue;
                Rochedo(Caixa(new Vector3(6, 5, 3), CRATERA + V(Mathf.Cos(a) * 20f, 2.5f, Mathf.Sin(a) * 20f), new Color(0.25f, 0.22f, 0.22f), -a * Mathf.Rad2Deg + 90f), new Color(0.3f, 0.24f, 0.24f));
            }
            Cilindro(17f, 0.08f, CRATERA + V(0, 0.04f, 0), new Color(0.2f, 0.17f, 0.17f), false).GetComponent<Renderer>().sharedMaterial = Lava();
            foreach (float x in new[] { -9f, 9f }) Luz(CRATERA + V(x, 1.6f, 0), new Color(1f, 0.42f, 0.15f), 1.8f, 14f);
            NomeLugar("Cratera do Ignatius", CRATERA, 18f);
            // rio de lava endurecida
            var rio = Caixa(new Vector3(12, 0.08f, 70), LAVA + V(0, 0.04f, 0), new Color(0.18f, 0.15f, 0.15f));
            Object.Destroy(rio.GetComponent<Collider>());
            rio.GetComponent<Renderer>().sharedMaterial = Lava();
            NomeLugar("Rio de Lava Fria", LAVA, 12f);
            // forjas apagadas da vila
            for (int i = 0; i < 3; i++)
            {
                var p = VILA + V(-8 + i * 8, -10);
                var bx = Caixa(new Vector3(2.2f, 1.6f, 2.2f), p + V(0, 0.8f, 0), new Color(0.3f, 0.28f, 0.28f));
                var ch = Cilindro(0.45f, 3f, p + V(0, 3f, 0), new Color(0.35f, 0.3f, 0.3f));
                Modelo("ForjaPedra", Chao(p), 0f, Vector3.one * 0.85f, bx, ch);
            }
            if (Progresso.Flags.Contains("cap7_forjas_feita")) AcenderForjas();
            _mestra = Npc("Mestra Brasa", VILA + V(0, -4), Mathf.PI);
            _cacadora = Npc("Caçadora Fuligem", VILA + V(8, 4), -Mathf.PI / 2f);
            Secundaria(_mestra, "forjas", "Reacender as forjas", "Traga 3 brasas vivas do rio de lava para as forjas", new[]
            {
                L("Mestra Brasa", "Sem o vulcão, as forjas apagaram. Mas ainda tem brasa viva no rio de lava endurecida.", "BRA_C7_001"),
                L("Hilda", "Brasa é quentinha. Posso dormir em cima?", "HIL_C7_001"),
                L("Mestra Brasa", "...Não.", "BRA_C7_002"),
            }, Forjas);
            Secundaria(_cacadora, "salamandras", "Caça às salamandras", "Cace 5 salamandras de fogo no rio de lava", new[]
            {
                L("Caçadora Fuligem", "As salamandras de fogo ficaram loucas com o frio. Estão atacando quem passa.", "FUL_C7_001"),
            }, Salamandras);
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("vila"))
            {
                Principal("Chegue à vila dos Picos de Cinza", VILA);
                yield return Falar(
                    L("Dario", "Picos de Cinza. Deveria estar fervendo. Tá... frio?", "DAR_C7_001"),
                    L("Celestina", "Cobertor abençoado: seis moedas.", "CEL_C7_001"),
                    L("Hilda", "(encostada numa rocha) Essa pedra ainda tá quente. Fico aqui. Não sinto frio nenhum.", "HIL_C7_002"));
                yield return FalarCom(_mestra, "Fale com a Mestra Brasa na vila");
                yield return Falar(
                    L("Mestra Brasa", "O vulcão esfriou e a lava endureceu. O reino inteiro tá congelando.", "BRA_C7_003"),
                    L("Mestra Brasa", "O guardião do vulcão é o Ignatius, um demônio do fogo. E ele... pegou um resfriado.", "BRA_C7_004"),
                    L("Dario", "Um demônio do fogo gripado.", "DAR_C7_002"),
                    L("Mestra Brasa", "Cada espirro dele apaga a própria chama. Por isso o vulcão apagou.", "BRA_C7_005"));
                Marcar("vila");
            }
            if (Falta("subida"))
            {
                var subida = new[] { V(30, 25), V(35, -15), CRATERA + V(10, 30) };
                for (int i = 0; i < subida.Length; i++)
                {
                    yield return IrAte(subida[i], $"Suba a montanha vulcânica ({i + 1}/3)", 6f);
                    yield return Derrotar(Bando(new[] { "salamandra", "diabrete", "salamandra" }, 3 + i, subida[i] + V(0, -6), 6f), "Criaturas do vulcão!");
                }
                yield return Coletar(new[] { CRATERA + V(-12, 26), CRATERA + V(12, 24) }, "amostra de lava fria", "Pegue amostras da lava endurecida", new Color(0.9f, 0.5f, 0.3f));
                yield return Falar(
                    L("Dario", "Essa lava não esfriou sozinha. Tem gelo DENTRO dela. Gelo que veio do norte.", "DAR_C7_003"),
                    L("Lira", "(só sons, fazendo um relógio com o dedo e depois tremendo de frio) Hm-hm!", "LIR_C7_001"),
                    L("Hilda", "Ela disse que tá com frio. Eu não tô.", "HIL_C7_003"));
                Marcar("subida");
            }
            yield return IrAte(CRATERA + V(0, 16), "Entre na cratera", 5f);
            yield return LutaIgnatius();
            yield return Falar(
                L("Ignatius Atchim", "O frio não é culpa minha! Alguém atrasou o inverno lá no norte. O inverno passou aqui e não foi embora!", "IGN_C7_001"),
                L("Ignatius Atchim", "ATCHIM! ...Ops. Caiu um papel.", "IGN_C7_002"),
                L("Dario", "\"Ordens: segurem os heróis no norte. Assinado:\" ...e só tem uma coroa desenhada.", "DAR_C7_004"),
                L("Ignatius Atchim", "Ah, isso é do chefe. Ele assina assim quando tá com pressa. Ele SEMPRE tá com pressa.", "IGN_C7_003"));
            Pista(7);
            yield return FimCapitulo();
        }

        IEnumerator LutaIgnatius()
        {
            var ig = General<Ignatius>("ignatius", CRATERA + V(0, -4));
            var montes = new List<MontePoeira>();
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 2f * i / 5f;
                var go = new GameObject("Monte de Poeira");
                go.transform.SetParent(raiz);
                go.transform.position = G(CRATERA + V(Mathf.Cos(a) * 10f, Mathf.Sin(a) * 10f));
                var m = go.AddComponent<MontePoeira>(); m.chefe = ig;
                montes.Add(m);
            }
            yield return Falar(
                L("Ignatius Atchim", "Quem... (fungada) ...quem ousa entrar na minha cratera? Eu sou Ignatius, o Terrível, o Ardente, o— ATCHIM!", "IGN_C7_004"),
                L("Dario", "Saúde.", "DAR_C7_005"),
                L("Ignatius Atchim", "OBRIGADO. QUER DIZER: QUEIMEM!", "IGN_C7_005"),
                L("", "Bata nos MONTES DE POEIRA perto do Ignatius: a poeira faz ele espirrar, a chama apaga e ele fica vulnerável."));
            ig.FaseNova += f => { if (f == 2) host.StartCoroutine(CelestinaCura(ig)); };
            yield return LutarChefe(ig, "Derrote o Ignatius (bata na poeira perto dele para ele espirrar)");
            foreach (var m in montes) if (m) Object.Destroy(m.gameObject);
            yield return Falar(
                L("Ignatius Atchim", "Chega... me rendo... e ainda tô gripado...", "IGN_C7_006"),
                L("Celestina", "A cura completa do resfriado sai por vinte moedas. A primeira dose você já pagou.", "CEL_C7_002"),
                L("Ignatius Atchim", "Fechado! (paga) ...Uau. Respiro! RESPIRO!", "IGN_C7_007"),
                L("", "A chama do Ignatius volta a arder. A lava amolece. O vulcão ruge, quentinho."));
            Jogo.GanharMoedas(20);
            if (ig) Object.Destroy(ig.gameObject);
        }

        IEnumerator CelestinaCura(Ignatius ig)
        {
            yield return Falar(
                L("Celestina", "Ei, demônio! Remédio pra gripe: cinco moedas a dose. Quer?", "CEL_C7_003"),
                L("Ignatius Atchim", "Você... você vende remédio NO MEIO DA LUTA?", "IGN_C7_008"),
                L("Celestina", "Negócio é negócio.", "CEL_C7_004"),
                L("Ignatius Atchim", "...Quero. (paga e toma) Ahh, melhorou! Agora eu queimo MAIS!", "IGN_C7_009"),
                L("Dario", "CELESTINA! Você deixou ele mais forte!", "DAR_C7_006"),
                L("Celestina", "Ele espirra do mesmo jeito com poeira. E agora o grupo tem mais cinco moedas.", "CEL_C7_005"));
            Jogo.GanharMoedas(5);
            if (ig) ig.danoBase *= 1.15f;
        }

        IEnumerator Forjas()
        {
            yield return Coletar(new[] { LAVA + V(0, -25), LAVA + V(-3, 5), LAVA + V(2, 28) }, "brasa viva", "Pegue as brasas no rio de lava", new Color(1f, 0.55f, 0.2f));
            yield return FalarCom(_mestra, "Leve as brasas para a Mestra Brasa");
            yield return Falar(L("Mestra Brasa", "As três forjas acesas! Ferrovento que se cuide. Toma, uma armadura forjada no capricho.", "BRA_C7_006"));
            DarItem("Armadura de Brasa", "armadura_brasa");
            AcenderForjas();
            ConcluirSecundaria("forjas", 120, 40);
        }

        void AcenderForjas()
        {
            for (int i = 0; i < 3; i++) FogoVivo.Novo(raiz, Chao(VILA + V(-8 + i * 8, 0, -9.87f)) + Vector3.up * 1.02f, 0.95f, 10f, 2.8f);
        }

        IEnumerator Salamandras()
        {
            var s = new List<Inimigo>();
            for (int i = 0; i < 5; i++) { var e = Inimigo("salamandra", LAVA + V(Random.Range(-4f, 4f), -30 + i * 14)); if (e) s.Add(e); }
            yield return Derrotar(s, "Cace as salamandras no rio de lava");
            yield return FalarCom(_cacadora, "Volte à Caçadora Fuligem");
            yield return Falar(L("Caçadora Fuligem", "Cinco salamandras! O caminho tá livre de novo. Valeu, Herói.", "FUL_C7_002"));
            ConcluirSecundaria("salamandras", 110, 60);
        }
    }

    /// <summary>General 7 — Ignatius Atchim, demônio do fogo gripado. Quando espirra, a chama apaga (janela).</summary>
    public class Ignatius : Chefe
    {
        GameObject _chama;
        float _tEspirro = 10f;
        public event System.Action<int> FaseNova;

        protected override void Awake()
        {
            nome = "Ignatius Atchim"; apelido = "O Demônio do Fogo Resfriado";
            vidaMax = 800f; danoBase = 18f;
            base.Awake();
        }

        void Start()
        {
            var ps = Chamas.Criar(transform, new Vector3(0, 2.15f, 0), 1.7f, new Color(1f, 0.86f, 0.42f), new Color(1f, 0.32f, 0.08f), 0.4f, 0.4f);
            _chama = ps.gameObject; ps.Play();
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(transform, false); luz.transform.localPosition = new Vector3(0, 2.4f, 0);
            luz.type = LightType.Point; luz.color = new Color(1f, 0.5f, 0.2f); luz.intensity = 2.5f; luz.range = 10f;
        }

        protected override void FaseMudou(int f) { base.FaseMudou(f); FaseNova?.Invoke(f); }

        public void Espirrar()
        {
            if (vulneravel) return;
            _tEspirro = Random.Range(12f, 16f);
            Hud.Atual?.Titulo("ATCHIM!", new Color(1f, 0.85f, 0.5f), 64, 0.8f);
            StartCoroutine(Apagar());
            AbrirJanela(5f, "CHAMA APAGOU!");
        }

        IEnumerator Apagar()
        {
            if (_chama) _chama.SetActive(false);
            yield return new WaitForSeconds(5f);
            if (_chama) { _chama.SetActive(true); _chama.GetComponent<ParticleSystem>().Play(); }
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            _tEspirro -= dt;
            if (_tEspirro <= 0f) Espirrar();
            if (vulneravel) return Vector3.zero;
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = dist > 5f ? AndarAte(a.transform.position, 3.4f, dt, 4f) : Vector3.zero;
            if (dist <= 5f) Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                cd = 2.4f - fase * 0.3f;
                if (Random.value < 0.5f)
                {
                    Acao("OverhandThrow");
                    for (int i = 0; i < 3 + fase; i++)
                        Arremesso(a.transform.position + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)), danoBase, new Color(1f, 0.5f, 0.15f), 1f);
                }
                else
                {
                    Acao("Spell_Simple_Shoot");
                    Grupo.Atual?.Falar("Ignatius Atchim", "Anel de fogo!");
                    Area(transform.position, 7f, 1.2f, danoBase * 1.3f, new Color(1f, 0.4f, 0.1f));
                }
            }
            return v;
        }
    }

    /// <summary>Monte de poeira de cinza: bater solta uma nuvem. Se o Ignatius estiver perto, ele espirra.</summary>
    public class MontePoeira : MonoBehaviour, IAlvo
    {
        public Ignatius chefe;
        float _cd;
        public bool Vivo => chefe != null && chefe.Vivo;
        public float AlturaMira => 0.6f;
        public bool SoDoJogador => true;

        void Start()
        {
            // montinho de cinza: três calombos macios (o do meio é o sólido)
            for (int i = 0; i < 3; i++)
            {
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.transform.SetParent(transform, false);
                vis.transform.localPosition = i == 0 ? new Vector3(0, 0.1f, 0) : Quaternion.Euler(0, 70f + i * 130f, 0) * new Vector3(0, 0.02f, 0.75f);
                vis.transform.localScale = i == 0 ? new Vector3(2.3f, 1.7f, 2.3f) : new Vector3(1.5f, 0.85f, 1.5f);
                vis.GetComponent<Renderer>().sharedMaterial = Capitulo.Liso(i == 0 ? new Color(0.66f, 0.62f, 0.6f) : new Color(0.56f, 0.52f, 0.52f));
                if (i > 0) Destroy(vis.GetComponent<Collider>());
            }
        }

        void OnEnable() => Combate.Registrar(this);
        void OnDisable() => Combate.Remover(this);
        void Update() => _cd -= Time.deltaTime;

        public void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (_cd > 0f || Combate.DaIA) return;
            _cd = 1f;
            Efeitos.Poeira(transform.position + Vector3.up * 0.6f);
            if (chefe && Vector3.Distance(chefe.transform.position, transform.position) < 9f) chefe.Espirrar();
            else Hud.Atual?.Numero(transform.position + Vector3.up * 1.8f, "Longe demais do Ignatius!", new Color(0.85f, 0.8f, 0.75f), false);
        }
    }
}
