using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// O grupo do Dario. Quem não está com o jogador (Tab troca) decide tudo sozinho (porte do grupo.gd, mesmos números),
    /// usando as mesmas habilidades E e Q (Habilidades.cs). Os campos celestina/lira/hilda marcam quem está no grupo;
    /// o corpo onde cada uma está agora vem de Troca.CorpoIA.
    ///   Celestina: cura quem está mal (cobrando), revive o Dario e perde a bolsa pelo caminho.
    ///   Lira: carrega o Cataclisma Estelar quando 3+ inimigos estão juntos e lança no maior bolo. Depois fica muda (mímicas).
    ///   Hilda: vai para cima dos inimigos e solta o Ronco quando o grupo está apertado (os inimigos vão atrás dela).
    /// </summary>
    public class Grupo : MonoBehaviour
    {
        public static Grupo Atual { get; private set; }
        public Companheira celestina, lira, hilda;
        public GameObject prefabBolsa;

        // Lira
        public enum Magia { Pronta, Carregando, Aguardando, Usada }
        public Magia magia = Magia.Pronta;
        public float tempoCarga = 15f;
        /// <summary>Luta final: a Lira guarda o Cataclisma para o golpe final (o Rei Demônio pede).</summary>
        public bool guardarCataclisma;

        /// <summary>Opção do jogador: o grupo usa a suprema sozinho? Desligado: a suprema de quem está na IA fica guardada para você.</summary>
        public static bool SupremaAutomatica
        {
            get => PlayerPrefs.GetInt("Heroi.SupremaIA", 0) == 1;
            set => PlayerPrefs.SetInt("Heroi.SupremaIA", value ? 1 : 0);
        }
        float _magiaT;
        bool _falouMeio;
        float _tMimica = 30f;
        GameObject _circulo, _avisoChao;
        // Hilda
        float _roncoCd;
        public float roncoDuracao = 8f;
        bool _roncoUsado;
        // Celestina
        float _tBolsa = 150f;
        bool _revivendo;
        float _cdCuraCel;

        /// <summary>Quem os inimigos devem atacar agora (a Hilda roncando atrai todo mundo).</summary>
        public static IAliado Isca;

        static readonly string[][] MIMICAS =
        {
            new[] { "(Lira aponta o próprio pescoço e faz um X com os braços)", "Dario", "Já entendi, sem voz até amanhã." },
            new[] { "(Lira imita uma explosão gigante e faz pose de vitória)", "Dario", "Sim, foi incrível. Pela décima vez." },
            new[] { "(Lira finge comer e aponta para a barriga)", "Dario", "Fome de novo? A gente comeu faz uma hora!" },
            new[] { "(Lira desenha um coração no ar e aponta para a Celestina)", "Celestina", "Carinho não paga consulta, querida." },
            new[] { "(Lira imita a Hilda roncando, com direito a baba)", "Hilda", "...eu ouvi isso." },
        };

        Companheira _cel, _lir, _hil;

        void Awake()
        {
            Atual = this; Isca = null; _cel = celestina; _lir = lira; _hil = hilda;
            if (!GetComponent<Troca>()) gameObject.AddComponent<Troca>();
            if (!GetComponent<Habilidades>()) gameObject.AddComponent<Habilidades>();
        }

        // corpos da IA de cada uma agora (null se o jogador está com ela ou ela não está no grupo)
        Companheira C => Troca.CorpoIA(Quem.Celestina);
        Companheira L => Troca.CorpoIA(Quem.Lira);
        Companheira H => Troca.CorpoIA(Quem.Hilda);
        Companheira D => Troca.CorpoIA(Quem.Dario);
        /// <summary>A Hilda controlada pela IA (os inimigos podem mirar nela). Null se o jogador está com ela, ou se ela apagou de cansaço (fora do ronco supremo).</summary>
        public Companheira HildaIA { get { var h = H; return h && (Troca.Fichas[(int)Quem.Hilda].caida <= 0f || Isca == (IAliado)h) ? h : null; } }

        /// <summary>Põe ou tira uma companheira do grupo (a história apresenta cada uma no seu momento).</summary>
        public void Membro(string nome, bool noGrupo, bool teleportar = true)
        {
            Troca.VoltarDario();
            Companheira c = nome == "Celestina" ? _cel : nome == "Lira" ? _lir : _hil;
            if (c == null) return;
            if (nome == "Celestina") celestina = noGrupo ? c : null;
            else if (nome == "Lira") lira = noGrupo ? c : null;
            else hilda = noGrupo ? c : null;
            c.gameObject.SetActive(noGrupo);
            if (noGrupo && teleportar && Dario.Atual) c.Teleportar(Dario.Atual.transform.position - Dario.Atual.Frente() * 2f + c.lado * 0.5f);
            Hud.Atual?.MembroVisivel(nome == "Celestina" ? 0 : nome == "Lira" ? 1 : 2, noGrupo);
        }

        /// <summary>A Lira lançou o Cataclisma (centro da explosão).</summary>
        public event System.Action<Vector3> CataclismaLancado;
        Vector3? _alvoForcado;

        /// <summary>Tutorial/história: a Lira carrega rápido e mira num ponto (a colina, o sapinho...).</summary>
        public void Demonstrar(Vector3 alvo, float carga)
        {
            Troca.VoltarDario();
            if (lira == null) return;
            if (magia != Magia.Pronta) { magia = Magia.Pronta; Cancelar(); }
            _alvoForcado = alvo; tempoCarga = carga; _demonstrando = true;
            Carregar();
        }
        bool _demonstrando;

        /// <summary>Libera o ronco da Hilda agora (luta do quartel).</summary>
        public void ProntoParaRoncar() { _roncoCd = 0f; _roncoLiberado = true; }

        public Companheira Referencia(string nome) => nome == "Celestina" ? _cel : nome == "Lira" ? _lir : _hil;

        void Start()
        {
            if (Dario.Atual) Dario.Atual.Caiu += DarioCaiu;
        }

        bool EmCombate => Jogo.EmCombateAgora && Combate.Alvos.Count > 0;
        bool PodeAgir => !Jogo.EmDialogo && !Jogo.Pausado;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _roncoCd -= dt;
            _cdCuraCel -= dt;
            Lira(dt);
            Hilda(dt);
            Celestina(dt);
            DarioIA(dt);
            Bolsa(dt);
            AtualizarHud();
        }

        // ============================================================ Lira

        (Vector3 centro, float nota) MelhorAlvo()
        {
            Vector3 melhor = Vector3.zero; float nota = 0f;
            var lista = Combate.Alvos;
            foreach (var a in lista)
            {
                if (a == null || !a.Vivo || a.SoDoJogador) continue;
                Vector3 soma = Vector3.zero; int qtd = 0; float n = 0f;
                foreach (var b in lista)
                {
                    if (b == null || !b.Vivo) continue;
                    if (Vector3.Distance(a.transform.position, b.transform.position) < 7f) { soma += b.transform.position; qtd++; n += 1f; }
                }
                if (n > nota) { nota = n; melhor = soma / qtd; }
            }
            return (melhor, nota);
        }

        Vector3 AlvoAtual()
        {
            if (_alvoForcado.HasValue) return _alvoForcado.Value;
            var m = MelhorAlvo();
            if (m.nota > 0f) return m.centro;
            var d = Dario.Atual;
            return d.transform.position + d.Frente() * 12f;
        }

        void Lira(float dt)
        {
            var lira = L;
            if (lira == null) return;
            // E: mímica confusa quando dois ou mais chegam perto dela
            if (PodeAgir && EmCombate && !lira.Parado && Troca.Fichas[(int)Quem.Lira].recargaE <= 0f && ContarPerto(lira.transform.position, 5f) >= 2)
                Habilidades.TentarE(Quem.Lira, false);
            switch (magia)
            {
                case Magia.Pronta:
                    if (!PodeAgir || !EmCombate || guardarCataclisma) { Cajadada(); return; }
                    // vale a pena: 3 ou mais inimigos juntos
                    if (SupremaAutomatica && MelhorAlvo().nota >= 3f) Carregar();
                    else Cajadada();
                    break;
                case Magia.Carregando:
                    _magiaT += dt;
                    if (_circulo) { _circulo.transform.Rotate(0, 120f * dt, 0); _circulo.transform.localScale = Vector3.one * (1f + 0.25f * _magiaT / tempoCarga); }
                    if (!_falouMeio && _magiaT > tempoCarga * 0.5f) { _falouMeio = true; Falar("Lira", "Ainda não tá pronta! Para de olhar pra mim!", "LIR_P_006"); }
                    if (!EmCombate && !_demonstrando) { Cancelar(); Falar("Lira", "Acabou?! Eu tava QUASE! ...Tá, guardo pra próxima."); return; }
                    if (_magiaT >= tempoCarga)
                    {
                        magia = Magia.Aguardando; _magiaT = 0f;
                        Falar("Lira", "Pronta! Saiam da frente!", "LIR_P_007");
                        _avisoChao = Efeitos.AnelChao(AlvoAtual(), 6.6f, new Color(1f, 0.35f, 0.3f));
                    }
                    break;
                case Magia.Aguardando:
                    _magiaT += dt;
                    if (_avisoChao) { _avisoChao.transform.position = AlvoAtual() + Vector3.up * 0.1f; _avisoChao.transform.Rotate(0, 240f * dt, 0); }
                    if (_magiaT >= 1.3f) Lancar();
                    break;
                case Magia.Usada:
                    Cajadada();
                    _tMimica -= dt;
                    if (_tMimica <= 0f && !EmCombate && PodeAgir)
                    {
                        _tMimica = Random.Range(45f, 80f);
                        var mm = MIMICAS[Random.Range(0, MIMICAS.Length)];
                        Falar("Lira", mm[0]);
                        StartCoroutine(Depois(1.8f, () => Falar(mm[1], mm[2])));
                    }
                    break;
            }
        }

        /// <summary>Sem magia (ou esperando): cajadada fraquinha em quem chegar perto.</summary>
        void Cajadada()
        {
            var lira = L;
            if (lira == null) return;
            if (!lira.Pronta || !EmCombate || lira.Parado || !PodeAgir) return;
            var e = InimigoPerto(lira.transform.position, 2.2f);
            if (e == null) return;
            lira.Usou(2.2f);
            lira.OlharPara(e.transform.position);
            lira.Acao("Melee_Hook", 1.2f);
            StartCoroutine(Depois(0.3f, () => { if (lira && e != null && e.Vivo) Combate.BaterIA(e, 4f, false, (e.transform.position - lira.transform.position).normalized * 0.4f); }));
            StartCoroutine(Depois(0.9f, () => { if (lira) lira.VoltarLocomocao(); }));
        }

        /// <summary>A IA da Lira começa a carregar o Cataclisma (Habilidades.TentarQ).</summary>
        public void CarregarIA() => Carregar();

        void Carregar()
        {
            var lira = L;
            if (magia != Magia.Pronta || lira == null) return;
            if (!_demonstrando) tempoCarga = Habilidades.CargaCataclismaIA;
            magia = Magia.Carregando; _magiaT = 0f; _falouMeio = false;
            lira.Parado = true;
            lira.Acao("Spell_Double_Idle_Loop");
            _circulo = Efeitos.CirculoMagico(lira.transform, new Color(0.75f, 0.6f, 1f));
            Falar("Lira", "Ó forças primordiais, rasguem o céu e ouçam o meu chamado!", "LIR_P_005");
        }

        public void CancelarMagia() => Cancelar();

        void Cancelar()
        {
            magia = Magia.Pronta;
            var lira = L;
            if (lira) { lira.Parado = false; lira.VoltarLocomocao(); }
            if (_circulo) Destroy(_circulo);
            if (_avisoChao) Destroy(_avisoChao);
        }

        void Lancar()
        {
            Vector3 alvo = AlvoAtual();
            if (_circulo) Destroy(_circulo);
            if (_avisoChao) Destroy(_avisoChao);
            var lira = L;
            if (lira)
            {
                lira.Acao("Spell_Simple_Shoot", 1f);
                StartCoroutine(Depois(1.0f, () => { if (lira) { lira.Parado = false; lira.VoltarLocomocao(); } }));
            }
            LancarEm(alvo, _demonstrando ? 15f : Habilidades.RaioCataclisma);
        }

        /// <summary>A explosão do Cataclisma (IA ou jogador com a Lira).</summary>
        public void LancarEm(Vector3 alvo, float raio)
        {
            magia = Magia.Usada;
            _tMimica = 25f;
            Jogo.Aviso("CATACLISMA ESTELAR!");
            Voz.Tocar("LIR_P_008");
            Hud.Atual?.Clarao(new Color(1f, 1f, 0.95f), 0.6f);
            Dario.Atual?.cam.Tremer(1f);
            Efeitos.Explosao(alvo, raio - 1f);
            Som.Tocar("magia_fogo", 1f);
            foreach (var e in Combate.Alvos.ToArray())
                if (e != null && e.Vivo && Vector3.Distance(e.transform.position, alvo) < raio)
                    e.ReceberDano(999f, true, (e.transform.position - alvo).normalized * 10f, true);
            _alvoForcado = null; _demonstrando = false; tempoCarga = 15f;
            CataclismaLancado?.Invoke(alvo);
        }

        /// <summary>Um novo dia (pousada/acampamento): a Lira recupera a voz e a magia.</summary>
        public void NovoDia()
        {
            Troca.Descansar();
            if (lira == null) return;
            magia = Magia.Pronta;
            Falar("Lira", "Bom dia! Voltei a falar! Ninguém entendeu NADA ontem, né?");
        }

        // ============================================================ Hilda

        void Hilda(float dt)
        {
            var hilda = H;
            if (hilda == null) return;
            var d = Dario.Atual;
            // tanque: encara o inimigo mais perto durante a luta
            var alvo = EmCombate ? InimigoPerto(hilda.transform.position, 14f) : null;
            hilda.AlvoForcado = hilda.Roncando > 0f ? null : alvo?.transform;
            if (hilda.Roncando > 0f) return;
            // E: travesseirada em quem chegar colado
            if (alvo != null && PodeAgir && Troca.Fichas[(int)Quem.Hilda].recargaE <= 0f && Vector3.Distance(alvo.transform.position, hilda.transform.position) < 2.6f)
            { hilda.Usou(1f); Habilidades.TentarE(Quem.Hilda, false); return; }
            if (alvo != null && hilda.Pronta && PodeAgir && Vector3.Distance(alvo.transform.position, hilda.transform.position) < 2.4f)
            {
                hilda.Usou(1.4f);
                hilda.OlharPara(alvo.transform.position);
                hilda.Acao("Sword_Regular_A", 1.1f);
                StartCoroutine(Depois(0.35f, () => { if (alvo != null && alvo.Vivo && hilda) { Combate.BaterIA(alvo, (6f + 0.5f * Jogo.Nivel) * Equipamento.MultDano(Quem.Hilda), false, (alvo.transform.position - hilda.transform.position).normalized * 0.4f); Som.Tocar("acerto", 0.5f, hilda.transform.position); } }));
                StartCoroutine(Depois(0.9f, () => { if (hilda && hilda.Roncando <= 0f) hilda.VoltarLocomocao(); }));
            }
            if (!EmCombate || _roncoCd > 0f || !PodeAgir || d == null) return;
            if (Troca.Fichas[(int)Quem.Hilda].energia < Habilidades.ENERGIA_SUPREMA && !_roncoLiberado) return;
            if (!SupremaAutomatica && !_roncoLiberado) return;
            int perto = 0; bool emCimaDoDario = false;
            foreach (var e in Combate.Alvos)
            {
                if (e == null || !e.Vivo) continue;
                if (Vector3.Distance(e.transform.position, hilda.transform.position) < 12f) perto++;
                if (Vector3.Distance(e.transform.position, d.transform.position) < 5f) emCimaDoDario = true;
            }
            bool darioMal = d.vida < d.vidaMax * 0.4f;
            if (perto >= 3 || (darioMal && emCimaDoDario))
            {
                if (_roncoLiberado) { _roncoLiberado = false; Troca.Fichas[(int)Quem.Hilda].energia = Habilidades.ENERGIA_SUPREMA; }
                Habilidades.TentarQ(Quem.Hilda, false);
            }
        }

        bool _roncoLiberado;

        /// <summary>A suprema da Hilda na IA: deita e ronca; os inimigos vão todos atrás dela.</summary>
        public void RoncarIA(float duracao, float fator)
        {
            var hilda = H;
            if (hilda == null) return;
            roncoDuracao = duracao;
            hilda.fatorRonco = Mathf.Max(0.05f, fator);
            Roncar(hilda);
        }

        void Roncar(Companheira hilda)
        {
            _roncoCd = 16f;
            hilda.Roncando = roncoDuracao;
            hilda.AlvoForcado = null;
            hilda.Acao("IdleToLay", 1f);
            Isca = hilda;
            Voz.Tocar("HIL_P_005");
            Hud.Atual?.Numero(hilda.transform.position + Vector3.up * 2.2f, "RRROOONC!", new Color(1f, 0.94f, 0.78f), true);
            Efeitos.Ondas(hilda.transform.position);
            StartCoroutine(Zzz(hilda));
            if (!_roncoUsado)
            {
                _roncoUsado = true;
                Falar("Hilda", "Deixa comigo... zzz...");
                StartCoroutine(Depois(1.6f, () => Falar("Dario", "Ela dormiu... e os inimigos foram todos pra cima dela?!", "DAR_P_035")));
                StartCoroutine(Depois(3.6f, () => Falar("Hilda", "Mais cinco minutinhos, mãe...", "HIL_P_006")));
            }
            else
            {
                string[] f = { "Zzz... podem bater... zzz...", "Hmm... isso, mais forte... zzz", "Zzz... só um cochilinho tático..." };
                Falar("Hilda", f[Random.Range(0, f.Length)]);
            }
        }

        IEnumerator Zzz(Companheira hilda)
        {
            while (hilda && hilda.Roncando > 0f)
            {
                Hud.Atual?.Numero(hilda.transform.position + Vector3.up * 1.4f + Random.insideUnitSphere * 0.3f, "Z", new Color(0.85f, 0.9f, 1f), false);
                yield return new WaitForSeconds(0.7f);
            }
        }

        public void HildaAcordou(Companheira quem) { if (Isca == (IAliado)quem) Isca = null; }

        // ============================================================ Celestina

        void Celestina(float dt)
        {
            var celestina = C;
            if (celestina == null || _revivendo || !PodeAgir || _cdCuraCel > 0f) return;
            var d = Dario.Atual;
            var hilda = H;
            // Q: milagre quando o jogador está quase caindo
            if (SupremaAutomatica && d != null && !d.Morto && d.vida < d.vidaMax * 0.3f && EmCombate && Troca.Fichas[(int)Quem.Celestina].energia >= Habilidades.ENERGIA_SUPREMA)
            {
                _cdCuraCel = 3f;
                celestina.OlharPara(d.transform.position);
                Habilidades.TentarQ(Quem.Celestina, false);
                return;
            }
            bool alguemMal = (d != null && !d.Morto && d.vida < d.vidaMax * 0.55f) || (hilda != null && hilda.vida < hilda.vidaMax * 0.4f);
            if (!alguemMal) return;
            if (Troca.Fichas[(int)Quem.Celestina].recargaE <= 0f)
            {
                // E: bênção cobrada no grupo todo (vai até perto do jogador)
                _cdCuraCel = 2f;
                if (d) celestina.OlharPara(d.transform.position);
                if (d != null && Vector3.Distance(d.transform.position, celestina.transform.position) > 11f) celestina.Teleportar(d.transform.position - d.Frente() * 2.5f);
                Habilidades.TentarE(Quem.Celestina, false);
                if (Random.value < 0.4f) Falar("Celestina", "Luz sagrada, cure este pobre coitado! ...São duas moedas.", "CEL_P_007");
                return;
            }
            // sem a E: a cura simples de sempre só no jogador
            if (d != null && !d.Morto && d.vida < d.vidaMax * 0.55f)
            {
                _cdCuraCel = 7f;
                celestina.OlharPara(d.transform.position);
                celestina.Acao("Spell_Simple_Shoot", 1.2f);
                StartCoroutine(Depois(1.0f, () => { if (celestina) celestina.VoltarLocomocao(); }));
                d.Curar(40f + 4f * d.nivel);
                Efeitos.Cura(d.transform.position);
                Jogo.GastarMoedas(2);
                Troca.GanharEnergia(Quem.Celestina, 8f);
            }
        }

        // ============================================================ Dario na IA (quando o jogador está com outra)

        float _cdGolpeDario;

        void DarioIA(float dt)
        {
            var dario = D;
            _cdGolpeDario -= dt;
            if (dario == null) return;
            var alvo = EmCombate ? InimigoPerto(dario.transform.position, 14f) : null;
            dario.AlvoForcado = alvo?.transform;
            if (alvo == null || !PodeAgir) return;
            if (SupremaAutomatica && Troca.Fichas[(int)Quem.Dario].energia >= Habilidades.ENERGIA_SUPREMA && ContarPerto(dario.transform.position, 5f) >= 2) { Habilidades.TentarQ(Quem.Dario, false); return; }
            if (Troca.Fichas[(int)Quem.Dario].recargaE <= 0f && ContarPerto(dario.transform.position, 4f) >= 2) { Habilidades.TentarE(Quem.Dario, false); _cdGolpeDario = 1f; return; }
            if (_cdGolpeDario > 0f || Vector3.Distance(alvo.transform.position, dario.transform.position) > 2.4f) return;
            _cdGolpeDario = 1.1f;
            dario.OlharPara(alvo.transform.position);
            dario.Acao("Sword_Regular_A", 1.2f);
            float dano = (10f + Jogo.Nivel) * (Random.value < 0.25f ? 1.8f : 1f);
            StartCoroutine(Depois(0.32f, () =>
            {
                if (alvo != null && alvo.Vivo && dario) { Combate.BaterIA(alvo, dano, dano > 15f + Jogo.Nivel, (alvo.transform.position - dario.transform.position).normalized * 0.4f); Som.Tocar("acerto", 0.5f, dario.transform.position); Troca.GanharEnergia(Quem.Dario, 4f); }
            }));
            StartCoroutine(Depois(0.9f, () => { if (dario && dario.Roncando <= 0f) dario.VoltarLocomocao(); }));
        }

        static int ContarPerto(Vector3 p, float raio)
        {
            int n = 0;
            foreach (var e in Combate.Alvos) if (e != null && e.Vivo && !e.SoDoJogador && Vector3.Distance(e.transform.position, p) < raio) n++;
            return n;
        }

        void DarioCaiu()
        {
            if (_revivendo) return;
            if (Troca.AoCair()) return;   // caiu com uma companheira: ela fica tonta e o Dario volta
            StartCoroutine(Reviver());
        }

        IEnumerator Reviver()
        {
            _revivendo = true;
            var d = Dario.Atual;
            yield return new WaitForSeconds(1.0f);
            var celestina = C;
            if (celestina != null)
            {
                // corre até o Dario e reza
                celestina.Parado = true;
                Vector3 ini = celestina.transform.position, fim = d.transform.position + new Vector3(1f, 0, 0.6f);
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { celestina.Teleportar(Vector3.Lerp(ini, fim, t / 0.6f)); yield return null; }
                celestina.OlharPara(d.transform.position);
                celestina.Acao("Spell_Double_Shoot_Loop", 1f);
                Efeitos.Cura(d.transform.position);
                yield return new WaitForSeconds(0.8f);
                int preco = 10 + d.nivel * 2;
                Falar("Celestina", $"Ressurreição com desconto de colega: {preco} moedas.");
                Jogo.GastarMoedas(preco);
                celestina.Parado = false; celestina.VoltarLocomocao();
                d.Reviver(false);
            }
            else d.Reviver(true);
            _revivendo = false;
        }

        /// <summary>De vez em quando a Celestina perde a bolsa no caminho. O Dario acha.</summary>
        void Bolsa(float dt)
        {
            var celestina = C;
            if (celestina == null || EmCombate || !PodeAgir) return;
            _tBolsa -= dt;
            if (_tBolsa > 0f) return;
            _tBolsa = Random.Range(140f, 220f);
            if (prefabBolsa == null) return;
            var b = Instantiate(prefabBolsa, celestina.transform.position + Vector3.up * 0.1f, Quaternion.identity);
            b.SetActive(true);
            Falar("Celestina", "...alguém viu minha bolsa? Tinha um troco aí dentro!");
        }

        // ============================================================ utilidades

        static IAlvo InimigoPerto(Vector3 p, float raio)
        {
            IAlvo melhor = null; float md = raio;
            foreach (var e in Combate.Alvos)
            {
                if (e == null || !e.Vivo || e.SoDoJogador) continue;
                float dd = Vector3.Distance(e.transform.position, p);
                if (dd < md) { md = dd; melhor = e; }
            }
            return melhor;
        }

        public void Falar(string quem, string texto, string id = "")
        {
            Hud.Atual?.FalaRapida(quem, texto);
            if (!string.IsNullOrEmpty(id)) Voz.Tocar(id);
        }

        static IEnumerator Depois(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        void AtualizarHud()
        {
            var h = Hud.Atual;
            if (h == null) return;
            var celestina = C; var lira = L; var hilda = H;
            string sCel = _revivendo ? "Rezando" : _cdCuraCel > 0f ? "Cobrando" : "Cura pronta";
            string sLira = magia switch
            {
                Magia.Pronta => "Pronto",
                Magia.Carregando => $"Carregando {Mathf.RoundToInt(_magiaT / tempoCarga * 100f)}%",
                Magia.Aguardando => "Lá vai!",
                _ => "Muda",
            };
            string sHilda = hilda && hilda.Roncando > 0f ? "zZz" : _roncoCd > 0f ? "Acordada" : "Com sono";
            var dario = D;
            string sDario = Troca.Fichas[0].energia >= Habilidades.ENERGIA_SUPREMA ? "Suprema!" : dario && dario.AlvoForcado ? "Lutando" : "Sortudo";
            h.StatusMembro(Quem.Dario, sDario, Troca.Vida01(Quem.Dario));
            h.StatusMembro(Quem.Celestina, sCel, Troca.Vida01(Quem.Celestina));
            h.StatusMembro(Quem.Lira, sLira, Troca.Vida01(Quem.Lira));
            h.StatusMembro(Quem.Hilda, sHilda, Troca.Vida01(Quem.Hilda));
        }
    }
}
