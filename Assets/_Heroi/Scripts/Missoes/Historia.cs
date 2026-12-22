using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// A história em Pedraluz e arredores (porte do pedraluz.gd e do capítulo 1, brumavale.gd), com as mesmas falas e IDs de dublagem.
    /// Etapas (Progresso.Etapa): 0 porco · 1 cartório · 2 palácio · 3 Celestina · 4 portão · 5 campos · 6 taverna/Lira ·
    /// 8 quartel/Hilda · 9 clareira · 10 fim do prólogo · 11..16 capítulo 1 · 20 capítulo 1 concluído.
    /// </summary>
    public class Historia : MonoBehaviour
    {
        [Header("Moradores")]
        public Conversavel arauto, escriva, rei, guarda;
        public GameObject[] multidao;
        public Conversavel prefeita, curandeira, cozinheiro, escriturario;

        [Header("Portas")]
        public Portal portaCartorio, portaPalacio, saidaCartorio, saidaPalacio;
        public Vector3 salaTrono, salaCartorio;

        [Header("Cenário")]
        public GameObject colina, barreiraPonte, fogueira;
        public GameObject prefabPorco;

        [Header("Inimigos e chefe")]
        public GameObject javali, lobo, sapo, sapoGigante, burocrata, sirProtocolo;
        public GameObject[] bestiario;

        Grupo G => Grupo.Atual;
        Dario D => Dario.Atual;
        int _proxBestiario;

        static Fala L(string quem, string texto, string id = "") => new(quem, texto, id);

        void Start()
        {
            StartCoroutine(Comecar());
        }

#if UNITY_EDITOR
        void Update()
        {
            // só no Editor: F8 chama o próximo monstro do bestiário (para conferir os modelos)
            var tec = UnityEngine.InputSystem.Keyboard.current;
            if (tec != null && tec.f8Key.wasPressedThisFrame && bestiario != null && bestiario.Length > 0 && D)
            {
                var pf = bestiario[_proxBestiario++ % bestiario.Length];
                var go = Instantiate(pf, D.transform.position + D.Frente() * 7f + Vector3.up, Quaternion.identity);
                go.SetActive(true);
                Jogo.Aviso(go.GetComponent<Inimigo>()?.nomeExibido);
            }
        }
#endif

        // ================================================================== estado inicial / continuar

        IEnumerator Comecar()
        {
            yield return null;   // espera o Progresso e o Grupo acordarem
            int e = Progresso.Etapa;
            Montar(Progresso.Fase);
            if (e == 0) yield return Prologo();
            else yield return Continuar(e);
        }

        /// <summary>Deixa o mundo como ele está na etapa (quem está no grupo, colina, barreira, portas).</summary>
        void Montar(int e)
        {
            G?.Membro("Celestina", e >= 4, false);
            G?.Membro("Lira", e >= 7, false);
            G?.Membro("Hilda", e >= 9, false);
            if (G && Progresso.Flags.Contains("_magia_usada")) { G.magia = Grupo.Magia.Usada; Troca.Fichas[(int)Quem.Lira].recarga[3] = Habilidades.RecargaTotal(Quem.Lira, 3); Progresso.Flags.Remove("_magia_usada"); }
            if (colina) colina.SetActive(e < 7);
            if (barreiraPonte) barreiraPonte.SetActive(e < 20);
            if (fogueira) fogueira.SetActive(false);
            if (portaCartorio)
            {
                portaCartorio.podeEntrar = () => Progresso.Fase >= 1;
                portaCartorio.trancada = new List<Fala> { L("Dario", "Agora não, tenho um porco pra pegar!") };
            }
            if (portaPalacio)
            {
                portaPalacio.podeEntrar = () => Progresso.Fase >= 2;
                portaPalacio.trancada = new List<Fala> { L("Guarda", "O palácio só abre ao meio-dia, pro sorteio. Volte mais tarde, aventureiro.") };
                portaPalacio.aoPassar = () => { if (Progresso.Etapa == 2) StartCoroutine(CenaSorteio()); };
            }
            if (saidaPalacio) saidaPalacio.aoPassar = () => { if (Progresso.Etapa == 3) StartCoroutine(Celestina()); };
            if (guarda) guarda.falas = new List<Fala> { L("Guarda", e < 2 ? "O palácio só abre ao meio-dia, pro sorteio." : "Boa sorte, Herói. Sinceramente. De verdade.") };
            if (arauto) arauto.falas = new List<Fala> { L("Arauto", "Todo aventureiro registrado concorre! Que o destino escolha o mais... disponível!") };
            if (rei) rei.falas = new List<Fala> { L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente.") };
            AtualizarTrono();
            if (escriva) escriva.falas = new List<Fala> { L("Escrivã", "Próximo!") };
            if (multidao != null) foreach (var m in multidao) if (m) m.SetActive(e <= 2);
            D?.DefinirPontoSeguro(Terreno.INICIO + Vector3.up * 0.2f);
        }

        /// <summary>Põe ou tira o Rei do trono (para não haver dois ao mesmo tempo quando ele aparece em outro lugar).</summary>
        public static void ReiNoTrono(bool sentado)
        {
            var h = FindAnyObjectByType<Historia>();
            if (h && h.rei) h.rei.gameObject.SetActive(sentado);
        }

        /// <summary>Depois do final, o trono fica vazio se o Rei abdicou ou foi preso.</summary>
        public static void AtualizarTrono() => ReiNoTrono(!Progresso.Flags.Contains("epilogo_perdoar") && !Progresso.Flags.Contains("epilogo_prender"));

        IEnumerator Continuar(int e)
        {
            if (e < 4 && D && Terreno.EhInterior(D.transform.position)) Viajar.Levar(Terreno.INICIO + Vector3.up * 0.2f, 180f);
            switch (e)
            {
                case 1: Objetivo1(); break;
                case 2: Objetivo2(); break;
                case 3: yield return Celestina(); break;
                case 4: yield return Portao(); break;
                case 5: case 51: yield return Campos(); break;
                case 6: case 61: yield return Taverna(); break;
                case 7: case 8: case 81: yield return Quartel(); break;
                case 9: case 91: yield return Clareira(); break;
                case 10: case 11: yield return Capitulo1(11); break;
                case 12: case 13: case 14: case 15: case 16: yield return Capitulo1(e); break;
                default: PosCapitulo1(); break;
            }
        }

        // ================================================================== ajudantes

        IEnumerator Falar(params Fala[] falas)
        {
            while (Jogo.EmDialogo) yield return null;
            bool fim = false;
            Dialogo.Atual.Abrir(falas, null, null, () => fim = true);
            while (!fim) yield return null;
        }

        IEnumerator Esperar(float s) { yield return new WaitForSeconds(s); }

        void Etapa(int e) { Progresso.Etapa = e; Progresso.Salvar(); }

        void Principal(string id, string titulo, string texto, Vector3? alvo) => Progresso.NovaMissao(id, titulo, texto, true, alvo);

        IEnumerator IrAte(Vector3 p, float raio, string titulo, string texto)
        {
            Progresso.Objetivo(titulo, texto, p);
            while (D == null || Plano(D.transform.position - p).magnitude > raio) yield return null;
        }

        static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

        IEnumerator FalarCom(Conversavel npc, string titulo, string texto)
        {
            Progresso.Objetivo(titulo, texto, npc.transform.position);
            bool falou = false;
            npc.acaoCustom = () => falou = true;
            while (!falou) yield return null;
            npc.acaoCustom = null;
        }

        List<Inimigo> Bando(GameObject pf, int n, Vector3 centro, float raio, int nivel = 0)
        {
            var l = new List<Inimigo>();
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.value * 0.5f;
                float x = centro.x + Mathf.Cos(a) * raio, z = centro.z + Mathf.Sin(a) * raio;
                var go = Instantiate(pf, Espaco.Vago(new Vector3(x, Terreno.Altura(x, z), z), 0.6f, Espaco.DoHeroi) + Vector3.up * 0.4f, Quaternion.Euler(0, Random.value * 360f, 0));
                go.SetActive(true);
                var e = go.GetComponent<Inimigo>();
                if (e) { e.Fortalecer(nivel); l.Add(e); }
            }
            return l;
        }

        IEnumerator Derrotar(List<Inimigo> l)
        {
            while (l.Exists(e => e != null && e.Vivo)) yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Espera o bando cair com a estrela apontando para o inimigo mais perto.</summary>
        IEnumerator Derrotar(List<Inimigo> l, string titulo, string texto)
        {
            while (l.Exists(e => e != null && e.Vivo))
            {
                Vector3? perto = null; float md = 1e9f;
                foreach (var e in l) if (e != null && e.Vivo) { float d = Vector3.Distance(e.transform.position, D.transform.position); if (d < md) { md = d; perto = e.transform.position; } }
                Progresso.Objetivo(titulo, texto, perto);
                yield return new WaitForSeconds(0.3f);
            }
        }

        void Titulo(string t, Color c, float tam, float dur) => Hud.Atual?.Titulo(t, c, tam, dur);

        void Rapida(string quem, string texto, string id = "") => G?.Falar(quem, texto, id);

        Companheira Ref(string nome) => G ? G.Referencia(nome) : null;

        /// <summary>Mostra uma companheira no mundo antes de ela entrar no grupo (parada, esperando o Dario).</summary>
        Companheira Aparecer(string nome, Vector3 pos, Vector3 olhar)
        {
            var c = Ref(nome);
            if (c == null) return null;
            c.gameObject.SetActive(true);
            c.Parado = true;
            pos.y = Terreno.Altura(pos.x, pos.z);
            c.Teleportar(pos);
            c.OlharPara(olhar);
            return c;
        }

        void Entrar(string nome, Color cor)
        {
            var c = Ref(nome);
            if (c) c.Parado = false;
            G?.Membro(nome, true, false);
            Titulo(nome + " entrou no grupo!", cor, 48, 1.6f);
            Som.Tocar("nivel", 0.8f);
        }

        // ================================================================== PRÓLOGO

        IEnumerator Prologo()
        {
            Progresso.Missoes.RemoveAll(m => m.principal);
            Viajar.Levar(Terreno.INICIO + Vector3.up * 0.2f, 180f);
            Jogo.EmCena = true;
            yield return Esperar(0.6f);
            Titulo("PRÓLOGO", new Color(1f, 0.86f, 0.45f), 80, 1.6f);
            yield return Esperar(2.4f);
            Titulo("Pedraluz, capital de Vale-Trigo", Color.white, 44, 1.6f);
            yield return Esperar(2.0f);
            Jogo.EmCena = false;

            // Cena 1: o porco
            var porcoGo = Instantiate(prefabPorco, new Vector3(-1, 0.3f, 4), Quaternion.identity);
            porcoGo.SetActive(true);
            var porco = porcoGo.GetComponent<Porco>();
            porco.centro = Terreno.PRACA;
            Principal("prologo", "Prólogo: o herói por sorteio", "Pegue o porco fugido! (5 moedas)", null);
            Progresso.Objetivo("Prólogo: o porco fugido", "Pegue o porco fugido! (5 moedas)", null);
            bool pego = false;
            porco.Pego += () => pego = true;
            yield return Falar(L("Dario", "Volta aqui, seu presunto ambulante! São cinco moedas se eu te pegar!", "DAR_P_001"));
            float t = 0f;
            while (!pego && !porco.FoiPego) { t += Time.deltaTime; if (porco) Progresso.ObjetivoPos = porco.transform.position; yield return null; }
            yield return Falar(L("Dario", "Peguei! ...Não, peguei a perna de uma senhora. Desculpa, senhora!", "DAR_P_002"));
            porco.fugindoDeVez = true; porco.destinoFuga = Terreno.PORTAO_SUL + new Vector3(0, 0, 30);

            // o Arauto
            yield return Esperar(0.8f);
            yield return Falar(
                L("Arauto", "Atenção, povo de Pedraluz! Por decreto de Sua Majestade, o Rei Aldemar Terceiro, fica criada a Loteria do Herói!", "ARA_P_001"),
                L("Arauto", "Todo aventureiro registrado concorre! O sorteado receberá o título de Herói Oficial e a honra de derrotar o Rei Demônio!", "ARA_P_002"),
                L("Dario", "Honra. Quando eles falam \"honra\", é porque não tem pagamento.", "DAR_P_003"),
                L("Arauto", "O sorteio acontece hoje, ao meio-dia, no palácio!", "ARA_P_003"),
                L("Dario", "Beleza. É só eu cancelar meu registro de aventureiro antes do meio-dia. Fácil.", "DAR_P_004"));
            Hud.Atual?.Titulo("Dica: Esc abre o menu · segure Alt para soltar o mouse", new Color(1f, 0.92f, 0.6f), 26, 3f);
            Etapa(1);
            Objetivo1();
        }

        void Objetivo1()
        {
            Progresso.Objetivo("Prólogo: o cartório", "Cancele seu registro no Cartório de Aventureiros (oeste da praça)", portaCartorio ? portaCartorio.transform.position : Terreno.CARTORIO);
            if (escriva) escriva.acaoCustom = () => { escriva.acaoCustom = null; StartCoroutine(CenaEscriva()); };
        }

        IEnumerator CenaEscriva()
        {
            yield return Falar(
                L("Escrivã", "Cancelamento de registro? Formulário 7-B, em três vias, com firma reconhecida.", "ESC_P_001"),
                L("Dario", "E onde eu reconheço firma?", "DAR_P_005"),
                L("Escrivã", "Na fila ao lado. Previsão de atendimento: depois de amanhã.", "ESC_P_002"),
                L("Dario", "O sorteio é hoje!", "DAR_P_006"),
                L("Escrivã", "Então parabéns. O senhor está concorrendo.", "ESC_P_003"));
            Titulo("CONCORRENDO", new Color(0.85f, 0.16f, 0.16f), 96, 1.4f);
            yield return Esperar(1.8f);
            Etapa(2);
            if (guarda) guarda.falas = new List<Fala> { L("Guarda", "Boa sorte, Herói. Sinceramente. De verdade.") };
            Objetivo2();
        }

        void Objetivo2()
        {
            Progresso.Objetivo("Prólogo: o sorteio", "Vá ao Palácio Real (norte da praça): o sorteio é ao meio-dia", portaPalacio ? portaPalacio.transform.position : Terreno.PALACIO);
        }

        IEnumerator CenaSorteio()
        {
            Jogo.EmCena = true;
            Viajar.Levar(salaTrono + new Vector3(-0.8f, 0.1f, -1f), 180f);
            yield return Esperar(0.8f);
            yield return Falar(
                L("Rei Aldemar III", "Bom dia... ou boa tarde. Que horas são? Não importa. Vamos ao sorteio.", "REI_P_001"),
                L("Rei Aldemar III", "E o Herói Oficial do reino é...", "REI_P_002"));
            Hud.Atual?.Bilhete("DARIO");
            yield return Esperar(2.6f);
            Hud.Atual?.GuardarBilhete();
            yield return Falar(
                L("Rei Aldemar III", "Dario. Sem sobrenome, sem família, sem... perfeito. Quer dizer, que honra!", "REI_P_003"),
                L("Dario", "Não. Não, não, não. Tem algum engano. Eu nunca ganho nada!", "DAR_P_007"),
                L("Dario", "...Mentira. Eu ganho tudo. Só hoje achei três moedas no chão.", "DAR_P_008"),
                L("Dario", "Alguém quer trocar? Eu pago! Dou o porco de brinde!", "DAR_P_009"));
            Hud.Atual?.FecharBilhete();
            // a multidão foge
            if (multidao != null)
                foreach (var m in multidao) if (m) StartCoroutine(Fugir(m.transform, salaTrono + new Vector3(Random.Range(-1f, 1f), 0, 16f)));
            yield return Falar(L("", "A multidão inteira foge do salão."));
            Viajar.Levar(salaTrono + new Vector3(0, 0.1f, -6f), 180f);
            yield return Falar(
                L("Rei Aldemar III", "Herói Dario, o reino conta com você. Aqui está o seu Kit do Herói.", "REI_P_004"),
                L("Dario", "Uma espada enferrujada, cinquenta moedas e um mapa desenhado à mão. Isso aqui é o castelo do Rei Demônio ou uma batata?", "DAR_P_010"));
            yield return Esperar(1.0f);
            yield return Falar(
                L("Rei Aldemar III", "É uma estimativa. Ninguém volta de lá pra confirmar.", "REI_P_005"),
                L("Dario", "Muito animador, Majestade.", "DAR_P_011"),
                L("Rei Aldemar III", "Só falta assinar o seu decreto... pronto. Perdão pela mancha, derramei chá de camomila. Sem ele eu não aguento o dia.", "REI_P_006"),
                L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente. De verdade. Muita.", "REI_P_007"),
                L("Dario", "Ele disse boa sorte três vezes. Isso nunca é bom sinal.", "DAR_P_012"));
            Jogo.EmCena = false;
            Jogo.GanharMoedas(50); Progresso.DarPocoes(2);   // junto com a etapa: fechar o jogo no meio da cena não dá o kit duas vezes
            Etapa(3);
            Progresso.Objetivo("Prólogo: o sorteio", "Saia do palácio", saidaPalacio ? saidaPalacio.transform.position : (Vector3?)null);
        }

        IEnumerator Fugir(Transform m, Vector3 alvo)
        {
            Vector3 ini = m.position; float dur = Random.Range(1.0f, 1.6f);
            var a = m.GetComponentInChildren<Animator>();
            if (a) a.speed = 2.2f;
            m.rotation = Quaternion.LookRotation(Plano(alvo - ini));
            for (float t = 0; t < dur; t += Time.deltaTime) { m.position = Vector3.Lerp(ini, alvo, t / dur); yield return null; }
            m.gameObject.SetActive(false);
        }

        IEnumerator Celestina()
        {
            var pos = Terreno.PALACIO + new Vector3(-3f, 0, 15f);
            var cel = Aparecer("Celestina", pos, Terreno.PRACA);
            Progresso.Objetivo("Prólogo: a sacerdotisa", "Alguém está esperando perto do palácio...", pos);
            var conv = cel ? cel.GetComponent<Conversavel>() : null;
            bool falou = false;
            if (conv) conv.acaoCustom = () => falou = true;
            while (!falou && (D == null || Vector3.Distance(D.transform.position, cel.transform.position) > 5f)) yield return null;
            if (conv) conv.acaoCustom = null;
            if (cel) cel.OlharPara(D.transform.position);
            yield return Falar(
                L("Celestina", "Que a luz dos céus o abençoe, Herói Oficial!", "CEL_P_001"),
                L("Dario", "Até que enfim alguém simpático hoje.", "DAR_P_013"),
                L("Celestina", "Sou Celestina, arquisacerdotisa da Igreja de Pedraluz. Soube que o Herói Oficial recebe verba da Igreja para despesas de cura.", "CEL_P_002"),
                L("Dario", "E você soube disso quando?", "DAR_P_014"),
                L("Celestina", "Há sete minutos. Vim correndo.", "CEL_P_003"));
            Hud.Atual?.Quadro("TABELA DE SERVIÇOS", "Arranhão ..................... 2 moedas", "Osso quebrado .............. 20 moedas", "Ressurreição ....................... ???");
            yield return Falar(
                L("Celestina", "Aqui está minha tabela. Cura de arranhão: duas moedas. Osso quebrado: vinte. Ressurreição...", "CEL_P_004"),
                L("Dario", "Quanto custa uma ressurreição?", "DAR_P_015"),
                L("Celestina", "Depende de quanto você gostava da pessoa.", "CEL_P_005"),
                L("Dario", "Você cobra até dos colegas de grupo?", "DAR_P_016"),
                L("Celestina", "Claro que não! Colega de grupo tem dez por cento de desconto.", "CEL_P_006"),
                L("Dario", "Bem-vinda ao grupo, eu acho.", "DAR_P_017"));
            Hud.Atual?.FecharQuadro();
            Entrar("Celestina", new Color(0.96f, 0.8f, 0.35f));
            Etapa(4);
            yield return Portao();
        }

        IEnumerator Portao()
        {
            yield return IrAte(Terreno.PORTAO_SUL + new Vector3(0, 0, 8f), 7f, "Prólogo: a estrada", "Saia da cidade pelo Portão Sul");
            Etapa(5);
            yield return Campos();
        }

        IEnumerator Campos()
        {
            D?.DefinirPontoSeguro(Terreno.PORTAO_SUL + new Vector3(0, 0.3f, 6f));
            var arena = Terreno.CAMPO + new Vector3(-22f, 0, 0);
            yield return IrAte(arena, 12f, "Prólogo: os campos", "Atravesse os campos de trigo (a oeste da estrada)");
            Etapa(51);
            Jogo.EmCena = true;
            Titulo("TUTORIAL DE COMBATE", new Color(1f, 0.86f, 0.45f), 64, 1.6f);
            var c = arena;
            var javalis = new List<Inimigo>();
            foreach (var p in new[] { c + new Vector3(-4, 0, -8), c + new Vector3(-8, 0, 6), c + new Vector3(2, 0, 10) })
                javalis.AddRange(Bando(javali, 1, p, 0.1f));
            yield return Esperar(1.4f);
            yield return Falar(
                L("", "Atacar: clique esquerdo (segure para carregar) · X no Xbox ou Quadrado no PS. Rolar: clique direito · B ou Círculo."),
                L("", "Os javalis investem em linha reta. Desvie bem na frente da cerca e eles batem a cabeça!"));
            Jogo.EmCena = false;
            Progresso.Objetivo("Prólogo: os campos", "Derrote os javalis (faça eles baterem na cerca!)", c);
            Rapida("Dario", "Javalis. Tudo bem, é só bater... ai. Minha espada entortou.", "DAR_P_018");
            bool primeira = false;
            foreach (var j in javalis) j.Atordoou += () => { if (!primeira) { primeira = true; Rapida("Dario", "Eles só correm em linha reta... Isso! Cabeça dura contra cerca!", "DAR_P_019"); } };
            yield return Derrotar(javalis);
            yield return Esperar(1.0f);
            yield return Falar(L("Dario", "Opa, uma bolsinha de moedas no meio do trigo. Que sorte!", "DAR_P_021"));
            Jogo.GanharMoedas(15);
            yield return Falar(
                L("Celestina", "Engraçado, eu tinha uma bolsinha igualzinha a essa...", "CEL_P_009"),
                L("Dario", "Coincidência. Vamos pra taverna.", "DAR_P_022"));
            Etapa(6);
            yield return Taverna();
        }

        IEnumerator Taverna()
        {
            var tav = Terreno.TAVERNA + new Vector3(9f, 0, -5f);
            var lira = Aparecer("Lira", tav + new Vector3(1.5f, 0, -1f), Terreno.TAVERNA + new Vector3(20, 0, 0));
            yield return IrAte(tav, 6f, "Prólogo: a taverna", "Vá até a Taverna do Javali Bêbado (leste da estrada)");
            Etapa(61);
            if (lira) lira.OlharPara(D.transform.position);
            yield return Falar(
                L("Dario", "\"Procura-se grupo. Qualquer um, menos o do herói sorteado.\" Pronto, já sabem de mim.", "DAR_P_023"),
                L("Lira", "Finalmente! O destino nos uniu, Herói da Loteria!", "LIR_P_001"),
                L("Dario", "E você é...?", "DAR_P_024"),
                L("Lira", "Lira! A maior maga que a Academia de Magia já expulsou!", "LIR_P_002"),
                L("Dario", "Expulsou?", "DAR_P_025"),
                L("Lira", "Um pequeno incidente na prova final. A ala leste da Academia não existe mais. A oeste está bem. Quase toda.", "LIR_P_003"),
                L("Lira", "Meu poder é o mais devastador do reino, mas só posso usar uma vez por dia. Quer ver?", "LIR_P_004"),
                L("Dario", "Aqui dentro, não!", "DAR_P_026"),
                L("Lira", "Lá fora, então! Tá vendo aquela colina? Ninguém mora nela. Ainda.", "LIR_P_013"),
                L("", $"O Cataclisma Estelar é a suprema da Lira: troque para ela (segure {Controles.Rotulo("Trocar")} e aponte), aperte {(Controles.Atual == Controles.Dispositivo.Teclado ? "4" : "RB + A")}, escolha o lugar no chão e {(Controles.Atual == Controles.Dispositivo.Teclado ? "clique com o botão esquerdo" : "aperte " + Controles.Rotulo("Atacar"))} para lançar. Depois leva 5 minutos para recarregar."));
            Entrar("Lira", new Color(0.67f, 0.63f, 1f));
            Etapa(7);
            Progresso.Objetivo("Prólogo: a maga", "Fique longe da colina atrás da taverna: a Lira vai mostrar o Cataclisma", Terreno.COLINA);
            yield return Esperar(1.0f);
            bool caiu = false;
            System.Action<Vector3> ouvir = _ => caiu = true;
            if (G) G.CataclismaLancado += ouvir;
            G?.Demonstrar(Terreno.COLINA + Vector3.up * 4f, 5f);
            Rapida("Dario", "Lira, espera, a gente nem combinou— ...tá bom, mira na colina!", "DAR_P_027");
            float limite = 12f;
            while (!caiu && limite > 0f) { limite -= Time.deltaTime; yield return null; }
            if (G) G.CataclismaLancado -= ouvir;
            if (colina) { Efeitos.Explosao(Terreno.COLINA, 14f); colina.SetActive(false); }
            yield return Esperar(2.6f);
            yield return Falar(
                L("", "A colina desaparece. Silêncio. Lira abre a boca e não sai som nenhum."),
                L("Lira", "(só sons) Hmm! Hm-hm! Hmmmm!", "LIR_P_009"),
                L("Dario", "Você tá... com fome?", "DAR_P_029"),
                L("Celestina", "Ela está pedindo uma cura. Cura de garganta: cinco moedas.", "CEL_P_010"),
                L("Lira", "(só sons) HM! Hm-hm-hmmm!", "LIR_P_010"),
                L("Dario", "Ninguém entendeu nada. Bem-vinda ao grupo.", "DAR_P_030"));
            Etapa(8);
            yield return Quartel();
        }

        IEnumerator Quartel()
        {
            var q = Terreno.QUARTEL;
            var hilda = Aparecer("Hilda", q + new Vector3(0, 0, 0), q + new Vector3(-20, 0, 0));
            if (hilda) hilda.Acao("IdleToLay", 1f);
            yield return IrAte(q + new Vector3(-4, 0, 0), 9f, "Prólogo: o quartel", "Vá ao Quartel de Pedraluz (oeste da estrada, depois dos campos)");
            Etapa(81);
            yield return Falar(
                L("", "Uma mulher enorme, de armadura completa, dorme no meio do pátio."),
                L("Hilda", "(ronco longo e alto)", "HIL_P_001"),
                L("Dario", "Com licença... moça? Moça da armadura?", "DAR_P_031"));
            if (hilda) { hilda.Acao("LayToIdle", 1f); hilda.OlharPara(D.transform.position); }
            yield return Esperar(0.8f);
            yield return Falar(
                L("Hilda", "Hm? Já chegou minha vez na fila?", "HIL_P_002"),
                L("Dario", "Que fila? Isso aqui é o pátio do quartel.", "DAR_P_032"),
                L("Hilda", "Hilda Travesseiro... alistada como... guarda-costas do Herói Oficial. Ué. Eu tava na fila do exército.", "HIL_P_003"),
                L("Dario", "Pelo jeito você dormiu e entrou na fila errada.", "DAR_P_033"),
                L("Hilda", "Acontece toda semana. Semana passada acordei de padeira. Fiz pão por três dias.", "HIL_P_004"));
            Entrar("Hilda", new Color(0.96f, 0.57f, 0.39f));
            var lobos = new List<Inimigo>();
            foreach (var p in new[] { q + new Vector3(-14, 0, -3), q + new Vector3(-14, 0, 3), q + new Vector3(-17, 0, 0), q + new Vector3(-18, 0, -5) })
                lobos.AddRange(Bando(lobo, 1, p, 0.1f));
            yield return Falar(
                L("", "Lobos invadem o pátio!"),
                L("Hilda", "Muitos lobos... Ótimo. Vou tirar um cochilo bem no meio deles.", "HIL_P_010"),
                L("", $"O ronco da Hilda puxa os inimigos pra cima dela por 8 segundos: aproveite pra atacar pelas costas. Desta vez ela cochila sozinha. Depois é com você: troque para ela (segure {Controles.Rotulo("Trocar")} e aponte) e aperte {(Controles.Atual == Controles.Dispositivo.Teclado ? "4" : "RB + A")}."));
            G?.ProntoParaRoncar();
            Progresso.Objetivo("Prólogo: o quartel", "Derrote os lobos (a Hilda ronca sozinha e segura eles)", q);
            yield return Derrotar(lobos);
            yield return Esperar(1.0f);
            yield return Falar(
                L("Hilda", "Ganhamos? Que bom. Eu tava sonhando com sopa.", "HIL_P_007"),
                L("Celestina", "Que maravilha ter alguém pra proteger o grupo. Menos gente pra curar... quer dizer, menos sofrimento!", "CEL_P_011"));
            Etapa(9);
            yield return Clareira();
        }

        IEnumerator Clareira()
        {
            var c = Terreno.CLAREIRA;
            yield return IrAte(c, 9f, "Prólogo: a estrada", "Siga a estrada pro sul e acampe na clareira antes de anoitecer");
            Etapa(91);
            Jogo.EmCena = true;
            if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, 0.8f);
            if (Clima.Atual) Clima.Atual.noite = true;
            if (fogueira) fogueira.SetActive(true);
            Viajar.Levar(c + new Vector3(-3.2f, 0.1f, 0), 90f);
            var lugares = new (string, Vector3)[] { ("Celestina", new Vector3(-1.6f, 0, -2.6f)), ("Lira", new Vector3(2.4f, 0, -2.0f)), ("Hilda", new Vector3(3.0f, 0, 2.0f)) };
            foreach (var (n, off) in lugares)
            {
                var m = Ref(n); if (m == null) continue;
                m.Parado = true; m.Teleportar(c + off); m.OlharPara(c);
            }
            Ref("Hilda")?.Acao("IdleToLay", 1f);
            yield return Esperar(1.2f);
            Titulo("Noite, na estrada", new Color(0.8f, 0.85f, 1f), 44, 1.6f);
            if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, 0.8f);
            yield return Falar(
                L("Celestina", "O jantar fica três moedas por pessoa. O Herói paga, claro.", "CEL_P_012"),
                L("Dario", "Quem caçou o coelho fui eu!", "DAR_P_036"),
                L("Celestina", "Mas quem rezou pela alma do coelho fui eu.", "CEL_P_013"),
                L("Lira", "(só sons) Hm! Hm-hm! Mmmm-hm!", "LIR_P_011"),
                L("Hilda", "Acho que ela quer o pedaço maior. Ou tá dizendo que vai chover. Ou os dois.", "HIL_P_008"),
                L("Dario", "Uma santa gananciosa, uma maga de um tiro só e uma muralha que dorme. Tô ferrado.", "DAR_P_037"),
                L("Dario", "...Pelo menos achei mais umas moedas aqui do lado da fogueira.", "DAR_P_038"));
            Jogo.GanharMoedas(3);
            yield return Falar(L("Celestina", "Essas são minhas!", "CEL_P_014"), L("Dario", "Prova.", "DAR_P_039"));
            // a coruja com a carta
            var coruja = Coruja();
            Vector3 ini = c + new Vector3(30, 22, 25), fim = D.transform.position + new Vector3(0.8f, 2.4f, 0);
            for (float t = 0; t < 2.2f; t += Time.deltaTime) { coruja.position = Vector3.Lerp(ini, fim, Mathf.SmoothStep(0, 1, t / 2.2f)); coruja.rotation = Quaternion.LookRotation(Plano(fim - ini)); BaterAsas(coruja, t); yield return null; }
            Hud.Atual?.Quadro("Ao Senhor Herói Oficial", "Prezado Herói,", "solicito o agendamento de nossa batalha.", "Quinta-feira, às 15h, na Ponte Turva de Brumavale.", "Favor confirmar em três vias.", "", "(selo de cera roxa)");
            yield return Falar(
                L("", "Uma coruja negra pousa e entrega uma carta com selo de cera roxa."),
                L("Dario", "\"Ao Senhor Herói Oficial...\"", "DAR_P_040"),
                L("Sir Protocolo", "Prezado Herói. Eu, Sir Protocolo, General do Exército de Malgrath, venho por meio desta solicitar o agendamento de nossa batalha.", "PRO_P_001"),
                L("Sir Protocolo", "Sugiro quinta-feira, às quinze horas. Favor confirmar presença em três vias. Atenciosamente.", "PRO_P_002"),
                L("Dario", "Um general do Rei Demônio marcou horário pra me matar. E ainda quer em três vias.", "DAR_P_041"),
                L("Hilda", "(ronco curto)", "HIL_P_009"),
                L("Lira", "(só sons, apontando a carta) Hmm-hm!", "LIR_P_012"));
            Hud.Atual?.FecharQuadro();
            ini = coruja.position; fim = c + new Vector3(-40, 30, -30);
            for (float t = 0; t < 2.0f; t += Time.deltaTime) { coruja.position = Vector3.Lerp(ini, fim, t / 2f); coruja.rotation = Quaternion.LookRotation(Plano(fim - ini)); BaterAsas(coruja, t); yield return null; }
            Destroy(coruja.gameObject);
            Titulo("FIM DO PRÓLOGO", new Color(1f, 0.86f, 0.45f), 88, 3.5f);
            yield return Esperar(4.2f);
            // amanhece: novo dia
            if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, 0.8f);
            if (Clima.Atual) Clima.Atual.noite = false;
            if (fogueira) fogueira.SetActive(false);
            foreach (var (n, _) in lugares) { var m = Ref(n); if (m) m.Parado = false; }
            Ref("Hilda")?.Acao("LayToIdle", 1f);
            G?.NovoDia();
            yield return Esperar(0.6f);
            if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, 0.8f);
            Jogo.EmCena = false;
            Progresso.Concluir("prologo");
            Progresso.GanharXp(80);
            Etapa(10);
            yield return Capitulo1(11);
        }

        Transform Coruja()
        {
            var raiz = new GameObject("Coruja").transform;
            var corpo = Resources.Load<GameObject>("Cenarios/Coruja"); var asa = Resources.Load<GameObject>("Cenarios/CorujaAsa");
            if (corpo) Instantiate(corpo, raiz);
            if (asa) foreach (float lado in new[] { -1f, 1f })
                {
                    var a = Instantiate(asa, raiz); a.name = "Asa"; a.transform.localPosition = new Vector3(0.2f * lado, 0.14f, 0);
                    a.transform.localScale = Vector3.Scale(a.transform.localScale, new Vector3(-lado, 1f, 1f));   // o +X do Blender vira -X aqui
                }
            return raiz;
        }

        static void BaterAsas(Transform coruja, float t)
        {
            float g = Mathf.Sin(t * 15f) * 34f + 8f; int k = 0;
            foreach (Transform a in coruja) if (a.name == "Asa") a.localRotation = Quaternion.Euler(0, 0, k++ == 0 ? -g : g);
        }

        // ================================================================== CAPÍTULO 1 — A ponte dos formulários

        IEnumerator Capitulo1(int desde)
        {
            var vila = Terreno.BRUMAVALE;
            var ponte = Terreno.PONTE_TURVA;
            Secundarias();   // continuando um save do meio do capítulo: a bolsa e o cozinheiro também voltam
            if (desde <= 11)
            {
                Etapa(11);
                Titulo("CAPÍTULO 1", new Color(1f, 0.86f, 0.45f), 72, 1.6f);
                yield return Esperar(2.2f);
                Titulo("A ponte dos formulários", Color.white, 44, 1.6f);
                Principal("cap1", "Capítulo 1: A ponte dos formulários", "Siga a estrada pro sul até Brumavale", vila);
                Progresso.NovaMissao("explorar", "O mundo livre", "Passe perto das estátuas de viagem para ativar.", false); Progresso.AtualizarExplorar();
                yield return Falar(
                    L("Dario", "Brumavale. Dizem que lá a névoa é tão grossa que dá pra cortar com faca.", "DAR_C1_001"),
                    L("Celestina", "Cortar névoa com faca gasta a lâmina. Afiação: quatro moedas.", "CEL_C1_002"),
                    L("Hilda", "Névoa é bom. Parece cobertor.", "HIL_C1_001"));
                // emboscada na estrada
                yield return IrAte(vila + new Vector3(0, 0, -50f), 10f, "Capítulo 1: A ponte dos formulários", "Siga a estrada pro sul até Brumavale");
                Rapida("Dario", "Sapos! Do tamanho de cachorro! Por que tudo nesse reino é do tamanho errado?");
                var sapos = Bando(sapo, 4, vila + new Vector3(0, 0, -42f), 6f, 1);
                Progresso.Objetivo("Capítulo 1: A ponte dos formulários", "Derrote os sapos da estrada", vila + new Vector3(0, 0, -42f));
                yield return Derrotar(sapos);
                Etapa(12);
            }
            if (desde <= 12)
            {
                yield return FalarCom(prefeita, "Capítulo 1: A ponte dos formulários", "Fale com a Prefeita Garoa na vila");
                yield return Falar(
                    L("Prefeita Garoa", "Graças aos céus, o Herói Oficial! Estamos presos há três semanas.", "GAR_C1_001"),
                    L("Prefeita Garoa", "Um cavaleiro muito educado fechou a ponte \"para vistoria\". Sem a ponte, não chega comida nem remédio.", "GAR_C1_002"),
                    L("Dario", "Um cavaleiro educado que fecha pontes. Esse é novo.", "DAR_C1_002"),
                    L("Prefeita Garoa", "Ele diz que reabre se alguém apresentar o Formulário de Desinterdição com sete carimbos.", "GAR_C1_003"),
                    L("Prefeita Garoa", "Mas antes: a Erva-Doce precisa de ervas do brejo para os doentes. Pode ajudar?", "GAR_C1_004"));
                Etapa(13);
                Secundarias();
            }
            if (desde <= 13)
            {
                var pan = Terreno.PANTANO;
                var guardas = Bando(sapo, 3, pan, 9f, 1);
                int faltam = 5; var ervas = new List<Pegavel>();
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    ervas.Add(Pegavel.Criar("erva do brejo", pan + new Vector3(Mathf.Cos(a) * 12f, 0, Mathf.Sin(a) * 12f), new Color(0.6f, 1f, 0.5f), () => faltam--));
                }
                while (faltam > 0)
                {
                    // a estrela aponta para a erva mais perto
                    Vector3 alvo = pan; float md = 1e9f;
                    foreach (var pg in ervas) if (pg) { float dd = Vector3.Distance(pg.transform.position, D.transform.position); if (dd < md) { md = dd; alvo = pg.transform.position; } }
                    Progresso.Objetivo("Capítulo 1: A ponte dos formulários", $"Colete as ervas do brejo no pântano ({5 - faltam}/5)", alvo);
                    yield return new WaitForSeconds(0.2f);
                }
                yield return Derrotar(guardas, "Capítulo 1: A ponte dos formulários", "Espante os sapos do brejo");
                yield return FalarCom(curandeira, "Capítulo 1: A ponte dos formulários", "Leve as ervas para a Erva-Doce");
                yield return Falar(
                    L("Erva-Doce", "Que lindas! Com isso faço xarope pra vila toda.", "ERV_C1_001"),
                    L("Celestina", "Xarope eu faço de graça... não, espera, eu nunca faço nada de graça.", "CEL_C1_003"),
                    L("Erva-Doce", "Leva essas poções. Por conta da casa.", "ERV_C1_002"),
                    L("Celestina", "\"Por conta da casa\"... que expressão linda e estranha.", "CEL_C1_004"));
                Progresso.DarPocoes(3);
                Progresso.GanharXp(40);
                Etapa(14);
            }
            if (desde <= 14)
            {
                yield return FalarCom(escriturario, "Capítulo 1: A ponte dos formulários", "Fale com o Escriturário na ponte");
                yield return Falar(
                    L("Escriturário", "Bom dia. Formulário de Desinterdição, modelo 7-B. Em três vias.", "ESC_C1_001"),
                    L("Escriturário", "São necessários sete carimbos. Os guichês estão espalhados pelo vale. Alguns guichês... resistem.", "ESC_C1_002"),
                    L("Dario", "Resistem como?", "DAR_C1_003"),
                    L("Escriturário", "Com violência burocrática.", "ESC_C1_003"));
                Etapa(15);
            }
            if (desde <= 15)
            {
                var pontos = new[] { new Vector3(30, 0, 20), new Vector3(45, 0, -20), new Vector3(-30, 0, -25), new Vector3(-75, 0, 40), new Vector3(60, 0, 55), new Vector3(-40, 0, 70), new Vector3(20, 0, -32) };
                var resistentes = new List<Inimigo>();
                foreach (int k in new[] { 0, 2, 4 })
                {
                    resistentes.AddRange(Bando(burocrata, 2, vila + pontos[k], 5f, 1));
                    resistentes.AddRange(Bando(sapo, 1, vila + pontos[k], 5f, 1));
                }
                int faltam = pontos.Length;
                foreach (var p in pontos) Pegavel.Criar("carimbo", vila + p, new Color(0.95f, 0.5f, 0.45f), () => faltam--);
                StartCoroutine(LiraGastaMagia());
                while (faltam > 0)
                {
                    // a estrela aponta para o carimbo mais perto
                    Vector3? perto = null; float md = 1e9f;
                    foreach (var pg in FindObjectsByType<Pegavel>())
                        if (pg.nome == "carimbo") { float dd = Vector3.Distance(pg.transform.position, D.transform.position); if (dd < md) { md = dd; perto = pg.transform.position; } }
                    Progresso.Objetivo("Capítulo 1: A ponte dos formulários", $"Consiga os carimbos espalhados pelo vale ({pontos.Length - faltam}/{pontos.Length})", perto);
                    yield return new WaitForSeconds(0.25f);
                }
                yield return Derrotar(resistentes, "Capítulo 1: A ponte dos formulários", "Termine com os guichês que resistem");
                yield return Falar(
                    L("Dario", "Sete carimbos. Esse aqui é estranho... é igualzinho ao do Cartório Real de Pedraluz.", "DAR_C1_004"),
                    L("Celestina", "Carimbo é tudo igual. Igual moeda. Aliás, cadê a minha bolsa?", "CEL_C1_005"));
                Progresso.Flags.Add("pista_1");
                Etapa(16);
            }
            // a luta na ponte
            yield return IrAte(ponte + new Vector3(0, 0, -11f), 5f, "Capítulo 1: A ponte dos formulários", "Leve o formulário carimbado à ponte");
            yield return LutaProtocolo(ponte);
            if (barreiraPonte) { Efeitos.Poeira(barreiraPonte.transform.position); barreiraPonte.SetActive(false); }
            yield return Falar(
                L("Prefeita Garoa", "A ponte está aberta! Brumavale está livre!", "GAR_C1_005"),
                L("Lira", "(só sons, pulando) Hm! Hm-hm!", "LIR_C1_001"),
                L("Hilda", "Ela tá dizendo que tá feliz. Ou que tem sapo na bota dela.", "HIL_C1_002"));
            Titulo("CAPÍTULO 1 CONCLUÍDO", new Color(1f, 0.86f, 0.45f), 72, 2.5f);
            Progresso.Concluir("cap1");
            Progresso.GanharXp(150);
            Jogo.GanharMoedas(100);
            Etapa(20);
            PosCapitulo1();
        }

        IEnumerator LiraGastaMagia()
        {
            yield return Esperar(6f);
            if (G == null || G.lira == null || G.magia != Grupo.Magia.Pronta) yield break;
            var alvo = Bando(sapo, 1, D.transform.position + D.Frente() * 7f, 0.1f);
            yield return Falar(
                L("Lira", "Um inimigo! Esse é meu!", "LIR_C1_002"),
                L("Dario", "Lira, é um sapinho. Um sapo pequenininho.", "DAR_C1_005"),
                L("Lira", "Ó forças primordiais...!", "LIR_C1_003"));
            bool caiu = false;
            System.Action<Vector3> ouvir = _ => caiu = true;
            G.CataclismaLancado += ouvir;
            if (alvo.Count > 0 && alvo[0]) G.Demonstrar(alvo[0].transform.position, 2f);
            float limite = 10f;
            while (!caiu && limite > 0f) { limite -= Time.deltaTime; yield return null; }
            G.CataclismaLancado -= ouvir;
            yield return Esperar(1.5f);
            yield return Falar(
                L("Dario", "...Você explodiu um sapo. Com uma estrela.", "DAR_C1_006"),
                L("Lira", "(só sons, orgulhosa) Hm-hm!", "LIR_C1_004"),
                L("Celestina", "E agora ela fica muda até amanhã. Ótimo investimento.", "CEL_C1_006"));
        }

        IEnumerator LutaProtocolo(Vector3 ponte)
        {
            var go = Instantiate(sirProtocolo, ponte + new Vector3(0, 0.5f, -3f), Quaternion.identity);
            go.SetActive(true);
            var sir = go.GetComponent<Chefe>();
            yield return Falar(
                L("Sir Protocolo", "Ah, o Herói Oficial! Pontual. Aprecio pontualidade.", "PRO_C1_001"),
                L("Sir Protocolo", "Vejo que trouxe o modelo 7-B. Infelizmente, desde ontem, exigimos o modelo 7-C.", "PRO_C1_002"),
                L("Dario", "Vocês mudaram o formulário ONTEM?", "DAR_C1_007"),
                L("Sir Protocolo", "Conforme o parágrafo terceiro, inciso doze. Mas podemos resolver isto em combate, mediante agendamento prévio...", "PRO_C1_003"),
                L("", "Quando o Sir Protocolo começa a discursar, ataque para interromper! Se o discurso terminar, o grupo \"desiste\" e todos levam dano."));
            bool venceu = false;
            sir.Derrotado += () => venceu = true;
            Progresso.Objetivo("Capítulo 1: A ponte dos formulários", "Derrote o Sir Protocolo (interrompa os discursos atacando!)", null);
            yield return sir.Entrada();
            while (!venceu) yield return null;
            yield return Esperar(2.0f);
            yield return Falar(
                L("Sir Protocolo", "Inaceitável... quer dizer... aceito a derrota. Vou protocolar a minha rendição.", "PRO_C1_004"),
                L("Sir Protocolo", "Saiba, Herói, que meu superior é extremamente ocupado. Trabalha de dia e de noite.", "PRO_C1_005"),
                L("Dario", "Igual a todo mundo.", "DAR_C1_008"),
                L("Sir Protocolo", "Não, não. LITERALMENTE de dia e de noite. Em dois expedientes. Enfim. Com licença.", "PRO_C1_006"));
            if (go) Destroy(go);
        }

        void PosCapitulo1()
        {
            // o objetivo (qual reino vem agora) é do Capitulos.ObjetivoLivre
            Secundarias();
        }

        // ================================================================== secundárias de Brumavale

        bool _secundariasLigadas;

        void Secundarias()
        {
            if (_secundariasLigadas || Progresso.Fase < 13) return;
            _secundariasLigadas = true;
            if (cozinheiro && !Progresso.Flags.Contains("sapos_feito"))
                cozinheiro.acaoCustom = () => { cozinheiro.acaoCustom = null; StartCoroutine(Sapos()); };
            if (!Progresso.Flags.Contains("bolsa_feito"))
                Pegavel.Criar("bolsa da Celestina", Terreno.PANTANO + new Vector3(-14f, 0, 10f), new Color(1f, 0.85f, 0.4f), () =>
                {
                    Progresso.Flags.Add("bolsa_feito");
                    Jogo.GanharMoedas(40);
                    Rapida("Celestina", "Minha bolsa! ...Cadê as quarenta moedas que tinham dentro?");
                    StartCoroutine(Depois(2.2f, () => Rapida("Dario", "Que quarenta moedas?")));
                    Progresso.Concluir("bolsa");
                });
            if (!Progresso.Flags.Contains("bolsa_feito"))
                Progresso.NovaMissao("bolsa", "A bolsa no pântano", "A Celestina perdeu a bolsa em algum lugar do pântano (leste de Brumavale).", false, Terreno.PANTANO);
        }

        IEnumerator Depois(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        IEnumerator Sapos()
        {
            yield return Falar(
                L("Cozinheiro Brejo", "Sem ponte, sem comida. Mas o pântano está cheio de sapo gigante...", "BRE_C1_001"),
                L("Cozinheiro Brejo", "Me traz três e eu faço um ensopado que a vila inteira come por uma semana!", "BRE_C1_002"),
                L("Celestina", "Ensopado de sapo. Vou cobrar a bênção da panela à parte.", "CEL_C1_001"));
            Progresso.NovaMissao("sapos", "Sapos para o cozinheiro", "Cace 3 sapos gigantes no pântano (leste de Brumavale)", false, Terreno.PANTANO);
            var l = new List<Inimigo>();
            for (int i = 0; i < 3; i++) l.AddRange(Bando(sapoGigante, 1, Terreno.PANTANO + new Vector3(-10 + i * 10, 0, -8 + i * 6), 0.1f, 1));
            yield return Derrotar(l);
            Jogo.Aviso("Volte ao Cozinheiro Brejo");
            Progresso.Acompanhar("sapos", "Volte ao Cozinheiro Brejo", cozinheiro.transform.position);
            bool falou = false;
            cozinheiro.acaoCustom = () => falou = true;
            while (!falou) yield return null;
            cozinheiro.acaoCustom = null;
            yield return Falar(L("Cozinheiro Brejo", "Três sapos gigantes! A vila não vai passar fome. Toma, é pouco mas é de coração."));
            Jogo.GanharMoedas(30); Progresso.GanharXp(30); Progresso.DarPocoes(1);
            Progresso.Flags.Add("sapos_feito");
            Progresso.Concluir("sapos");
            cozinheiro.falas = new List<Fala> { L("Cozinheiro Brejo", "O ensopado tá no fogo! Volta mais tarde que tem um prato pra você.") };
        }
    }
}
