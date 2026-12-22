using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Capítulo 8 — O inverno atrasado (Gelo-Eterno). Porte do gelo.gd.</summary>
    public class CapGelo : Capitulo
    {
        static readonly Vector3 VILA = V(0, 55), TORRE = V(0, -60);
        static readonly Vector3[] FAROIS = { V(-45, 10), V(45, 0), V(-10, -30) };
        Conversavel _guia, _tropeiro;

        public CapGelo() { cap = 8; regiaoId = "gelo"; titulo = "O inverno atrasado"; origem = VILA; }

        protected override void Montar()
        {
            // torre do relógio
            var corpoTorre = Cilindro(4.8f, 18f, TORRE + V(0, 9f, -14), new Color(0.55f, 0.55f, 0.62f));
            Modelo("TorreGelo", Chao(TORRE + V(0, 0, -14)), 0f, corpoTorre);
            Modelo("MostradorRelogio", Chao(TORRE + V(0, 0, -9.25f)) + Vector3.up * 15f);
            Cilindro(16f, 0.1f, TORRE + V(0, 0.05f, 0), new Color(0.75f, 0.82f, 0.9f), false).GetComponent<Renderer>().sharedMaterial = Texturado(new Color(0.8f, 0.88f, 0.98f), "blocos", 5f, 0f);
            NomeLugar("Torre do Relógio", TORRE, 16f);
            foreach (var f in FAROIS) { Modelo("FarolGelo", Chao(f), 0f, Cilindro(1f, 4.5f, f + V(0, 2.25f, 0), new Color(0.6f, 0.7f, 0.85f))); NomeLugar("Farol de Gelo", f, 6f); }
            // fogueira da vila
            FogueiraEm(VILA);
            if (Feito) AcenderFarois();

            _guia = Npc("Guia Nevasca", VILA + V(0, -6), Mathf.PI);
            _tropeiro = Npc("Tropeiro Floco", VILA + V(8, 3), -Mathf.PI / 2f);
            Secundaria(_guia, "treno", "Corrida de trenó", "Fale com a Guia Nevasca para a corrida de trenó", new[]
            {
                L("Guia Nevasca", "Corrida de trenó! Passa por todas as bandeiras antes do sino.", "NEV_C8_001"),
                L("Hilda", "Trenó é cama com patins. Já gostei.", "HIL_C8_001"),
            }, Treno);
            Secundaria(_tropeiro, "caravana", "A caravana congelada", "Resgate os 3 viajantes presos no gelo (oeste)", new[]
            {
                L("Tropeiro Floco", "Minha caravana ficou presa no gelo a oeste. Três viajantes lá fora, e bonecos de neve atacando!", "FLO_C8_001"),
                L("Celestina", "Resgate na neve: taxa de frio. Dez moedas.", "CEL_C8_001"),
            }, Caravana);
        }

        void AcenderFarol(Vector3 f)
        {
            Luz(f + V(0, 5.2f, 0), new Color(0.6f, 0.85f, 1f), 4f, 14f);
            var fg = FogoVivo.Novo(raiz, Chao(f) + Vector3.up * 4.55f, 1.5f, 6f, 1f, 160f);
            fg.claro = new Color(0.7f, 0.95f, 1f); fg.escuro = new Color(0.2f, 0.45f, 1f); fg.cor = new Color(0.6f, 0.85f, 1f);
        }

        void AcenderFarois() { foreach (var f in FAROIS) AcenderFarol(f); }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("hilda"))
            {
                Principal("Atravesse a nevasca até a vila", VILA);
                yield return Falar(
                    L("Dario", "Gelo-Eterno. O inverno que atrasou e veio parar até no vulcão.", "DAR_C8_001"),
                    L("Celestina", "Meus dedos congelaram. Contar moedas vai ficar difícil. Mas não impossível.", "CEL_C8_002"));
                yield return IrAte(VILA + V(0, 18), "Atravesse a nevasca até a vila", 10f);
                yield return Derrotar(Bando(new[] { "lobo_neve", "lobo_neve", "boneco_neve" }, 4, VILA + V(0, 28), 7f), "Lobos da nevasca!");
                var hilda = Gr && Gr.hilda ? Corpo("Hilda") : null;
                if (hilda)
                {
                    yield return Falar(
                        L("Dario", "Hilda? Hilda, cadê você?", "DAR_C8_002"),
                        L("", "A Hilda dormiu em pé no meio da nevasca. Agora é uma estátua de gelo perfeita, roncando por dentro."),
                        L("Lira", "(só sons, batendo no gelo) Hm! HM!", "LIR_C8_001"),
                        L("Celestina", "Descongelamento milagroso: quinze moedas. Ou a gente carrega ela até a fogueira de graça.", "CEL_C8_003"),
                        L("Dario", "De graça. A gente carrega.", "DAR_C8_003"));
                    Troca.VoltarDario(); Troca.Presa = true;   // ninguém assume o controle de um picolé
                    hilda.Parado = true;
                    var gelo = Peca(PrimitiveType.Cube, hilda.transform, new Vector3(0, 0.9f, 0), new Vector3(0.9f, 1.9f, 0.9f), Color.white);
                    var mg = Efeitos.MaterialBrilho(new Color(0.7f, 0.9f, 1f)); gelo.GetComponent<Renderer>().sharedMaterial = mg;
                    // carregar: a Hilda congelada acompanha o Dario até a fogueira
                    var fog = G(VILA + V(0, 2));
                    while (Plano(D.transform.position - fog).magnitude > 4f)
                    {
                        ObjetivoMundo("Leve a Hilda congelada até a fogueira da vila", fog);
                        hilda.Teleportar(D.transform.position - D.Frente() * 1.6f);
                        yield return null;
                    }
                    hilda.Teleportar(G(VILA + V(1.5f, 1)));
                    yield return Espera(1f);
                    if (gelo) Object.Destroy(gelo);
                    hilda.Parado = false; Troca.Presa = false;
                    yield return Falar(
                        L("Hilda", "(derretendo) ...Ué. Por que tá todo mundo me olhando? Foi só um cochilo.", "HIL_C8_002"),
                        L("Dario", "Você virou PICOLÉ.", "DAR_C8_004"),
                        L("Hilda", "Picolé que dorme bem. Recomendo.", "HIL_C8_003"));
                }
                Marcar("hilda");
            }
            if (Falta("guia"))
            {
                yield return FalarCom(_guia, "Fale com a Guia Nevasca");
                yield return Falar(
                    L("Guia Nevasca", "O inverno devia ter acabado há meses. Mas a Madame Ponteira, a bruxa do tempo, prendeu as estações na torre do relógio.", "NEV_C8_002"),
                    L("Guia Nevasca", "Acendam os três faróis de gelo. Eles abrem o caminho pela nevasca até a torre.", "NEV_C8_003"));
                Marcar("guia");
            }
            for (int i = 0; i < FAROIS.Length; i++)
            {
                if (!Falta("farol" + i)) { AcenderFarol(FAROIS[i]); continue; }   // já aceso antes de fechar o jogo
                yield return IrAte(FAROIS[i], $"Acenda os faróis de gelo ({i}/3)", 5f);
                yield return Derrotar(Bando(new[] { "boneco_neve", "lobo_neve" }, 3, FAROIS[i] + V(0, -7), 6f), "Defenda o farol!");
                AcenderFarol(FAROIS[i]); Marcar("farol" + i);
                Rapida("Dario", $"Farol aceso! Faltam {FAROIS.Length - i - 1}.");
            }
            yield return IrAte(TORRE + V(0, 10), "Chegue à torre do relógio", 5f);
            yield return LutaPonteira();
            yield return FimCapitulo();
        }

        IEnumerator LutaPonteira()
        {
            yield return Falar(
                L("Dario", "Chegamos. Cadê ela?", "DAR_C8_005"),
                L("", "Silêncio. Um minuto. Dois minutos. O vento assobia."),
                L("Celestina", "Atrasada pra própria luta. Isso é falta de respeito com o cliente.", "CEL_C8_004"),
                L("Hilda", "Ótimo. Dá tempo de cochilar.", "HIL_C8_004"));
            yield return Espera(2f);
            var mp = General<MadamePonteira>("madameponteira", TORRE + V(0, -6));
            Efeitos.Brilho(mp.transform.position + Vector3.up * 1.5f, new Color(0.7f, 0.85f, 1f));
            yield return Falar(
                L("Madame Ponteira", "Desculpem o atraso! O relógio adiantou, depois atrasou, depois eu esqueci de olhar!", "PON_C8_001"),
                L("Madame Ponteira", "E o chefe mudou a reunião DE NOVO, \"por causa do expediente no palácio\". Que palácio tem expediente à noite?!", "PON_C8_002"),
                L("Dario", "...Que palácio, hein?", "DAR_C8_006"),
                L("", "Os feitiços da Madame Ponteira caem com ATRASO: veja onde vão cair e saia. Quando ela para pra dar corda no relógio, ataque!"));
            Pista(8);
            yield return LutarChefe(mp, "Derrote a Madame Ponteira (desvie dos feitiços atrasados)");
            yield return Falar(
                L("Madame Ponteira", "Tá bom, tá bom... eu solto as estações. A primavera chega... na terça. Ou quarta. Mais ou menos.", "PON_C8_003"),
                L("", "O gelo começa a derreter. Lá no sul, o vulcão ferve de novo."));
            if (mp) Object.Destroy(mp.gameObject);
        }

        IEnumerator Treno()
        {
            yield return Corrida(new[] { VILA + V(30, -5), V(50, 40), V(15, 80), V(-30, 70), VILA + V(-12, 4) }, 50f, "CORRIDA DE TRENÓ");
            if (Ganhou)
            {
                yield return Falar(L("Guia Nevasca", "Recorde! Toma, prêmio dos campeões.", "NEV_C8_004"));
                Progresso.DarPocoes(2);
                ConcluirSecundaria("treno", 120, 50);
            }
            else
            {
                yield return Falar(L("Guia Nevasca", "O sino tocou antes. Tenta de novo!", "NEV_C8_005"));
                DesistirSecundaria("treno");
            }
        }

        IEnumerator Caravana()
        {
            var leste = V(70, 30);
            var b = Bando(new[] { "boneco_neve", "lobo_neve" }, 4, leste, 7f);
            yield return Coletar(new[] { leste + V(-5, 3), leste + V(4, -4), leste + V(2, 6) }, "viajante resgatado", "Resgate os viajantes", new Color(0.7f, 0.85f, 1f));
            yield return Derrotar(b, "Espante os bichos da neve");
            yield return FalarCom(_tropeiro, "Volte ao Tropeiro Floco");
            yield return Falar(L("Tropeiro Floco", "Todo mundo vivo e descongelado! Leva isso, Herói.", "FLO_C8_002"));
            ConcluirSecundaria("caravana", 130, 70);
        }
    }

    /// <summary>
    /// General 8 — Madame Ponteira, a bruxa do tempo sempre atrasada: os feitiços marcam o chão e só caem bem depois.
    /// De tempos em tempos para e dá corda no relógio de bolso: janela de dano.
    /// </summary>
    public class MadamePonteira : Chefe
    {
        float _tCorda = 9f;

        protected override void Awake()
        {
            nome = "Madame Ponteira"; apelido = "A Bruxa do Tempo Sempre Atrasada";
            vidaMax = 820f; danoBase = 22f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            _tCorda -= dt;
            if (_tCorda <= 0f)
            {
                _tCorda = Random.Range(10f, 13f) - fase;
                string[] f = { "Opa, o relógio parou! Um minutinho...", "Corda, corda, corda...", "Que horas são? Que DIA é hoje?" };
                Grupo.Atual?.Falar("Madame Ponteira", f[Random.Range(0, f.Length)]);
                Acao("Idle_Talking_Loop");
                AbrirJanela(4.5f, "DANDO CORDA!");
            }
            if (vulneravel) return Vector3.zero;
            var d = transform.position - a.transform.position; d.y = 0;
            Vector3 v = Vector3.zero;
            if (d.magnitude < 6f) v = AndarAte(transform.position + d.normalized * 5f, 3f, dt, 0.5f);
            else Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                cd = 1.6f - fase * 0.2f;
                Acao("Spell_Simple_Shoot");
                int n = 3 + fase * 2;
                for (int i = 0; i < n; i++)
                {
                    var p = i == 0 ? a.transform.position : a.transform.position + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f));
                    Area(p, 2.4f, 2.4f + Random.Range(0f, 0.8f), danoBase, new Color(0.55f, 0.7f, 1f));
                }
            }
            return v;
        }
    }
}
