using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Capítulo 4 — O tesouro que dá alergia (Areias de Solcaldo). Porte do solcaldo.gd.</summary>
    public class CapSolcaldo : Capitulo
    {
        static readonly Vector3 OASIS = V(0, 45), RUINAS = V(-45, -20), COVIL = V(35, -60);
        Conversavel _caravaneira, _joqueta;

        public CapSolcaldo() { cap = 4; regiaoId = "solcaldo"; titulo = "O tesouro que dá alergia"; origem = OASIS; }

        protected override void Montar()
        {
            // ruínas: colunas quebradas
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 2f * i / 10f, alt = Random.Range(1.5f, 5.5f);
                var col = Cilindro(0.85f, alt, RUINAS + V(Mathf.Cos(a) * 11f, alt / 2f, Mathf.Sin(a) * 11f), new Color(0.85f, 0.75f, 0.6f));
                Modelo("ColunaAntiga", Chao(RUINAS + V(Mathf.Cos(a) * 11f, 0, Mathf.Sin(a) * 11f)), a * Mathf.Rad2Deg, new Vector3(1f, alt / 6.3f, 1f), col);
            }
            NomeLugar("Ruínas do Sol", RUINAS, 14f);
            // covil: anel de rochas e montes de ouro
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.PI * 2f * i / 14f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 20f) continue;
                Rochedo(Caixa(new Vector3(5, 7, 4), COVIL + V(Mathf.Cos(a) * 19f, 3.5f, Mathf.Sin(a) * 19f), new Color(0.7f, 0.55f, 0.38f), -a * Mathf.Rad2Deg), new Color(0.7f, 0.55f, 0.38f));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 2f * i / 5f + 0.3f;
                var po = COVIL + V(Mathf.Cos(a) * 12f, 0, Mathf.Sin(a) * 12f);
                var monte = Modelo("MonteOuro", Chao(po), i * 73f);
                if (monte) Solido(monte, 1.35f, 1.3f); else Cilindro(1.6f, 1.2f, po + V(0, 0.6f, 0), new Color(1f, 0.82f, 0.25f));
            }
            NomeLugar("Covil do Tesouro", COVIL, 18f);

            _caravaneira = Npc("Caravaneira Duna", OASIS + V(0, -9), Mathf.PI);
            _joqueta = Npc("Joqueta Miragem", OASIS + V(9, 2), -Mathf.PI / 2f);
            Secundaria(_joqueta, "camelos", "Corrida de camelos", "Fale com a Joqueta Miragem para correr", new[]
            {
                L("Joqueta Miragem", "Corrida de camelos! Cinco bandeiras antes de o sol mexer. Topa?", "MIR_C4_001"),
                L("Dario", "Eu não tenho camelo.", "DAR_C4_001"),
                L("Joqueta Miragem", "Você corre a pé. Os camelos também. É uma corrida justa.", "MIR_C4_002"),
            }, CorridaCamelos);
            if (Feito) SecundariaTesouro();
        }

        void SecundariaTesouro()
        {
            Secundaria(_caravaneira, "tesouro", "Devolver o tesouro", "Leve os 3 baús do covil para a Caravaneira Duna", new[]
            {
                L("Caravaneira Duna", "O tesouro! As cidades vão poder respirar. Me ajuda a levar os baús?", "DUN_C4_005"),
            }, Tesouro);
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("caravana")) { yield return Caravana(); Marcar("caravana"); }
            if (Falta("marcas")) { yield return MarcasDeEspirro(); Marcar("marcas"); }
            yield return IrAte(COVIL + V(0, 12), "Entre no covil do tesouro", 5f);
            yield return LutaOuraxes();
            yield return FimCapitulo();
            SecundariaTesouro();
        }

        IEnumerator Caravana()
        {
            Principal("Chegue ao oásis de Solcaldo", OASIS);
            yield return Falar(
                L("Celestina", "Que calor. Bênção de sombra: duas moedas por minuto.", "CEL_C4_001"),
                L("Hilda", "Areia quente. Parece cama de pedra aquecida. Gostei.", "HIL_C4_001"));
            yield return FalarCom(_caravaneira, "Fale com a Caravaneira Duna no oásis");
            yield return Falar(
                L("Caravaneira Duna", "Um dragão roubou o ouro de todas as cidades do deserto e se escondeu.", "DUN_C4_001"),
                L("Caravaneira Duna", "O estranho é que ele espirra o tempo todo. Dá pra ouvir de longe: ATCHIM!", "DUN_C4_002"),
                L("Dario", "Um dragão alérgico... a quê?", "DAR_C4_002"),
                L("Caravaneira Duna", "Ninguém sabe. Minha caravana vai até as ruínas. Me escolta e eu mostro o caminho.", "DUN_C4_003"));
            var camelo = Veiculo(OASIS + V(-6, -12), new Color(0.82f, 0.65f, 0.4f), new Vector3(1.4f, 1.4f, 2.6f));
            var bichos = Bando(new[] { "escorpiao", "mumia" }, 3, V(-20, 15), 6f);
            bichos.AddRange(Bando(new[] { "escorpiao", "escorpiao", "mumia" }, 3, RUINAS + V(10, 18), 6f));
            yield return Escolta(camelo, new[] { V(-20, 15), RUINAS + V(7, 17) }, 3.2f);   // para antes do anel de colunas
            yield return Derrotar(bichos, "Derrote os bichos do deserto");
            yield return Falar(
                L("Caravaneira Duna", "Chegamos às ruínas! Daqui pra frente vocês seguem sozinhos.", "DUN_C4_004"),
                L("", "Ao longe, ecoando nas pedras: ATCHIIIIM!"),
                L("Lira", "(só sons, imitando um espirro enorme) Hm... HMM-CHIM!", "LIR_C4_001"));
            if (camelo) Object.Destroy(camelo.gameObject);
        }

        IEnumerator MarcasDeEspirro()
        {
            var marcas = new[] { RUINAS + V(15, -15), V(10, -40), COVIL + V(0, 24) };
            string[] falas = { "Areia queimada... e moedas espalhadas. Ele espirrou aqui.", "Mais uma. Esse dragão espirra ouro?", "Tá perto. Dá pra sentir o cheiro de... moeda velha." };
            foreach (var m in marcas) Cilindro(2.5f, 0.06f, m + V(0, 0.05f, 0), new Color(0.3f, 0.25f, 0.2f), false);
            for (int i = 0; i < marcas.Length; i++)
            {
                yield return IrAte(marcas[i], $"Siga as marcas de espirro ({i + 1}/3)", 4f);
                Rapida("Dario", falas[i]);
                Jogo.GanharMoedas(8);
                if (i == 1) yield return Derrotar(Bando(new[] { "mumia", "escorpiao" }, 3, marcas[i] + V(0, -6), 5f), "Defenda-se!");
            }
            yield return Falar(
                L("Dario", "Um mapa do tesouro jogado na entrada. Olha o papel... tem o timbre do palácio de Pedraluz.", "DAR_C4_003"),
                L("Celestina", "Papel de rico. Deixa eu guardar, vale alguma coisa.", "CEL_C4_002"));
            Pista(4);
        }

        IEnumerator LutaOuraxes()
        {
            var d = General<Ouraxes>("ouraxes", COVIL + V(0, -4));
            yield return Falar(
                L("Ouraxes", "Quem invade o covil do grande Ouraxes, senhor do tesou— ATCHIIIM!", "OUR_C4_001"),
                L("Dario", "Saúde.", "DAR_C4_004"),
                L("Ouraxes", "Obrigado. Quer dizer: MORRAM! (fungada)", "OUR_C4_002"),
                L("Dario", "Ele espirra perto do ouro... É alérgico a OURO!", "DAR_C4_005"),
                L("", $"Aperte {Controles.Rotulo("Interagir")} perto do dragão para jogar 5 moedas nele: ele espirra e fica vulnerável. Pise nos montes de ouro para pegar mais \"munição\"."),
                L("Celestina", "Jogar... MOEDAS? Fora. Fora de cogitação. Absurdo.", "CEL_C4_003"));
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 2f * i / 5f + 0.3f;
                host.StartCoroutine(Monte(COVIL + V(Mathf.Cos(a) * 12f, Mathf.Sin(a) * 12f), d));
            }
            d.FaseNova += f => { if (f == 3 && !Progresso.Flags.Contains("celestina_jogou")) host.StartCoroutine(CelestinaJoga(d)); };
            yield return LutarChefe(d, $"Derrote o Ouraxes (jogue moedas nele com {Controles.Rotulo("Interagir")})");
            yield return Falar(
                L("Ouraxes", "Chega... chega de ouro... eu nunca quis esse tesouro, eu só... ATCHIM... fui mandado guardar.", "OUR_C4_003"),
                L("Ouraxes", "Podem levar tudo. Eu vou morar numa caverna de prata. Prata eu tolero.", "OUR_C4_004"));
            if (d) Object.Destroy(d.gameObject);
        }

        IEnumerator Monte(Vector3 g, Ouraxes d)
        {
            while (d && d.Vivo)
            {
                bool pegou = false;
                while (Jogo.Moedas >= 60 && d && d.Vivo) yield return new WaitForSeconds(0.5f);   // é munição para quem está sem, não mina de ouro
                if (!d || !d.Vivo) yield break;
                var pg = Pegavel.Criar("punhado de ouro", G(g), new Color(1f, 0.85f, 0.3f), () => pegou = true);
                while (!pegou && d && d.Vivo) yield return new WaitForSeconds(0.2f);
                if (!pegou) { if (pg) Object.Destroy(pg.gameObject); yield break; }
                Jogo.GanharMoedas(10);
                yield return new WaitForSeconds(8f);
            }
        }

        IEnumerator CelestinaJoga(Ouraxes d)
        {
            Progresso.Flags.Add("celestina_jogou");
            yield return Falar(
                L("Celestina", "...Tá bom. TÁ BOM! Se é pra salvar o deserto...", "CEL_C4_004"),
                L("Celestina", "Adeus, minhas economias. Adeus, minha aposentadoria. Adeus, minha bolsinha de veludo.", "CEL_C4_005"),
                L("Celestina", "TOMA, SEU LAGARTO ALÉRGICO!", "CEL_C4_006"));
            if (d) d.Espirrar(9f, true);
            yield return Espera(2f);
            Rapida("Celestina", "(chorando baixinho) Eu vou pedir reembolso pro reino.");
        }

        IEnumerator CorridaCamelos()
        {
            yield return Corrida(new[] { OASIS + V(25, 10), V(40, 50), V(20, 75), V(-25, 70), OASIS + V(-12, 12) }, 55f, "CORRIDA DE CAMELOS");
            if (Ganhou)
            {
                yield return Falar(
                    L("Joqueta Miragem", "Você ganhou dos camelos! A pé! Leva o prêmio.", "MIR_C4_003"),
                    L("Hilda", "Os camelos dormiram no meio da corrida. Me identifiquei.", "HIL_C4_002"));
                ConcluirSecundaria("camelos", 80, 60);
            }
            else
            {
                yield return Falar(L("Joqueta Miragem", "Os camelos ganharam. Eles sempre ganham. Tenta de novo!", "MIR_C4_004"));
                DesistirSecundaria("camelos");
            }
        }

        IEnumerator Tesouro()
        {
            yield return Coletar(new[] { COVIL + V(-6, -6), COVIL + V(6, -8), COVIL + V(0, -12) }, "baú do tesouro", "Pegue os baús no covil", new Color(1f, 0.8f, 0.2f));
            yield return FalarCom(_caravaneira, "Leve os baús para a Caravaneira Duna");
            yield return Escolha("Celestina", "A Celestina quer ficar com \"só uma partezinha\" do tesouro.", "Devolver tudo", "Deixar ela pegar uma moedinha");
            if (Escolhido == 0)
            {
                yield return Falar(
                    L("Caravaneira Duna", "Tudo devolvido! As cidades do deserto agradecem, Herói honesto.", "DUN_C4_006"),
                    L("Celestina", "Honesto. Que palavra feia.", "CEL_C4_007"));
                ConcluirSecundaria("tesouro", 140, 40);
            }
            else
            {
                yield return Falar(
                    L("Celestina", "Só uma moedinha... de cada baú... das grandes...", "CEL_C4_008"),
                    L("Caravaneira Duna", "Vou fingir que não vi. Leva isso também, vai.", "DUN_C4_007"));
                ConcluirSecundaria("tesouro", 90, 120);
            }
        }
    }

    /// <summary>
    /// General 4 — Ouraxes, o dragão alérgico a ouro. F perto dele joga 5 moedas: espirro = janela de dano.
    /// Ataques: bafo de fogo em fila, rabada em volta e voo com pancada no chão.
    /// </summary>
    public class Ouraxes : Chefe
    {
        float _espirrando;
        public event System.Action<int> FaseNova;

        protected override void Awake()
        {
            nome = "Ouraxes"; apelido = "O Dragão Alérgico a Ouro";
            vidaMax = 760f; danoBase = 16f; alturaMira = 3f;
            base.Awake();
        }

        protected override void FaseMudou(int f) { base.FaseMudou(f); FaseNova?.Invoke(f); }

        protected override void Update()
        {
            base.Update();
            if (morto || parado || Jogo.EmDialogo || Jogo.Pausado) return;
            if (Controles.Interagir.WasPressedThisFrame()) JogarMoedas();
        }

        void JogarMoedas()
        {
            var j = Dario.Atual;
            if (j == null) return;
            float dist = Vector3.Distance(j.transform.position, transform.position);
            if (dist > 40f) return;   // longe da luta o F é de quem estiver por perto
            if (dist > 14f) { Jogo.Aviso("Chegue mais perto do dragão para jogar moedas!"); return; }
            if (Jogo.Moedas < 5) { Jogo.Aviso("Sem moedas! Pise nos montes de ouro."); return; }
            Jogo.GastarMoedas(5);
            Efeitos.Faisca(transform.position + Vector3.up * 3f, true);
            string[] r = { "Minhas moedas!", "Isso é dinheiro do GRUPO!", "Cada moeda é um pedaço do meu coração!" };
            if (Random.value < 0.5f) Grupo.Atual?.Falar("Celestina", r[Random.Range(0, r.Length)]);
            Espirrar(4.5f, false);
        }

        public void Espirrar(float seg, bool grande)
        {
            _espirrando = seg;
            Hud.Atual?.Titulo(grande ? "ATCHIIIIIIIIIIIIM!!!" : "ATCHIIIIM!", new Color(1f, 0.9f, 0.5f), grande ? 90 : 64, 1f);
            Dario.Atual?.cam.Tremer(grande ? 1f : 0.4f);
            AbrirJanela(seg);
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (_espirrando > 0f)
            {
                _espirrando -= dt;
                if (modelo) modelo.localRotation = Quaternion.Euler(Mathf.Sin(t * 14f) * 12f, 0, 0);
                return Vector3.zero;
            }
            if (modelo) modelo.localRotation = Quaternion.identity;
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = dist > 8f ? AndarAte(a.transform.position, 3f, dt, 7f) : Vector3.zero;
            if (dist <= 8f) Olhar(a.transform.position, dt, 3f);
            if (cd <= 0f)
            {
                float r = Random.value;
                var frente = a.transform.position - transform.position; frente.y = 0; frente = frente.normalized;
                if (r < 0.45f)
                {
                    cd = 2.6f;
                    Grupo.Atual?.Falar("Ouraxes", "Bafo de fogo!");
                    for (int i = 0; i < 4 + fase; i++)
                        Area(transform.position + frente * (3.5f + i * 2.6f), 1.8f + i * 0.25f, 0.8f + i * 0.12f, danoBase, new Color(1f, 0.45f, 0.1f));
                }
                else if (r < 0.75f)
                {
                    cd = 2f;
                    Area(transform.position, 6f, 1.1f, danoBase * 1.2f, new Color(0.8f, 0.25f, 0.15f));
                }
                else
                {
                    cd = 3.2f;
                    StartCoroutine(Voo(a.transform.position));
                }
            }
            return v;
        }

        IEnumerator Voo(Vector3 alvo)
        {
            Area(alvo, 4f, 1f, danoBase * 1.5f, new Color(0.9f, 0.3f, 0.2f));
            Vector3 ini = transform.position, fim = Vector3.Lerp(ini, new Vector3(alvo.x, ini.y, alvo.z), 0.6f);
            for (float k = 0; k < 1f; k += Time.deltaTime)
            {
                float h = k < 0.6f ? Mathf.Lerp(0, 6f, k / 0.6f) : Mathf.Lerp(6f, 0, (k - 0.6f) / 0.4f);
                if (modelo) modelo.localPosition = new Vector3(0, h, 0);
                cc.enabled = false; transform.position = Vector3.Lerp(ini, fim, k); cc.enabled = true;
                yield return null;
            }
            if (modelo) modelo.localPosition = Vector3.zero;
            Dario.Atual?.cam.Tremer(0.5f);
        }
    }
}
