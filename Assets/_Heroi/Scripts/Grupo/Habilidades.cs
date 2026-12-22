using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Habilidades do grupo jogável.
    ///   E (habilidade): Dario usa a da classe equipada (Espadachim, Arqueiro, Mago, Clérigo, Guardião);
    ///                   Celestina "Bênção Cobrada", Lira "Mímica Confusa", Hilda "Travesseirada".
    ///   Q (suprema):    Dario "Golpe da Sorte", Celestina "Milagre com Taxa", Lira "Cataclisma Estelar" (1x por dia),
    ///                   Hilda "Ronco Supremo". As três primeiras enchem com energia (bater e apanhar).
    /// Níveis (1 a 3) e classes ficam nas flags do Progresso (salvas junto com o jogo); pontos vêm do nível do grupo.
    /// Quem está na IA usa as mesmas habilidades sozinho (Grupo.cs decide quando).
    /// </summary>
    public class Habilidades : MonoBehaviour
    {
        public static Habilidades Atual { get; private set; }

        // ------------------------------------------------------------ dados

        public class Classe { public string id, nome, habilidade, texto; }

        public static readonly Classe[] CLASSES =
        {
            new() { id = "espadachim", nome = "Espadachim", habilidade = "Corte Giratório", texto = "Gira a espada e acerta todo mundo em volta." },
            new() { id = "arqueiro", nome = "Arqueiro", habilidade = "Flecha da Sorte", texto = "Um tiro em linha que atravessa vários inimigos. Crítico fácil." },
            new() { id = "mago", nome = "Mago", habilidade = "Bola de Fogo", texto = "Explosão no alvo. A Lira acha um plágio." },
            new() { id = "clerigo", nome = "Clérigo", habilidade = "Bênção de Graça", texto = "Cura o grupo todo. De graça (a Celestina odeia)." },
            new() { id = "guardiao", nome = "Guardião", habilidade = "Muralha", texto = "Puxa os inimigos e reduz muito o dano por 5 s." },
        };

        public static readonly string[] NOME_E = { "Classe", "Bênção Cobrada", "Mímica Confusa", "Travesseirada" };
        public static readonly string[] NOME_Q = { "Golpe da Sorte", "Milagre com Taxa", "Cataclisma Estelar", "Ronco Supremo" };
        public static readonly string[] TEXTO_E =
        {
            "Usa a habilidade da classe equipada.",
            "Cura todo o grupo por perto. Cobra 3 moedas, claro.",
            "Uma mímica tão confusa que os inimigos param para entender (atordoa).",
            "Travesseiro na cara: empurra, atordoa e provoca quem estiver perto.",
        };
        public static readonly string[] TEXTO_Q =
        {
            "Uma chuva de golpes com crítico fácil. Cada crítico acha uma moeda no chão.",
            "Cura total, levanta quem caiu e 3 s de proteção. A taxa cai com o nível.",
            "A magia de um dia inteiro. Depois a Lira fica muda até descansar.",
            "Ronca tão alto que todos os inimigos vão atrás dela, e ela quase não sente.",
        };

        public const float ENERGIA_SUPREMA = 100f;

        // ------------------------------------------------------------ níveis, pontos e classes (flags do Progresso)

        static string Chave(Quem q) => Troca.NOMES[(int)q].ToLowerInvariant();

        // guardados por alguns quadros: a tela e o combate perguntam o tempo todo, e a resposta mora nas marcas do save
        static readonly int[] _nivelE = new int[4], _nivelQ = new int[4]; static string _classe = "espadachim"; static int _lerEm;
        static void Atualizar()
        {
            if (Time.frameCount < _lerEm && _lerEm - Time.frameCount <= 30) return;
            _lerEm = Time.frameCount + 30;
            for (int i = 0; i < 4; i++) { _nivelE[i] = NivelDe((Quem)i, "E"); _nivelQ[i] = NivelDe((Quem)i, "Q"); }
            _classe = LerClasse();
        }
        /// <summary>Mudou alguma coisa (evoluiu, trocou de classe, save carregado): lê de novo na próxima pergunta.</summary>
        public static void Reler() => _lerEm = 0;

        public static int NivelE(Quem q) { Atualizar(); return _nivelE[(int)q]; }
        public static int NivelQ(Quem q) { Atualizar(); return _nivelQ[(int)q]; }
        static int NivelDe(Quem q, string tipo) { int n = 1; for (int i = 2; i <= 5; i++) if (Progresso.Flags.Contains($"hab:{Chave(q)}:{tipo}:{i}")) n = i; return n; }

        /// <summary>Nível máximo da E e da Q: 3, ou 5 depois da Pedra de Ascensão.</summary>
        public static int NivelMax(Quem q) => Ascendido(q) ? 5 : 3;
        public static bool Ascendido(Quem q) => Progresso.Flags.Contains("asc:" + Chave(q));

        /// <summary>Plantas que cada herói usa para evoluir (principal, secundária).</summary>
        public static (string a, string b) Materiais(Quem q) => q switch
        {
            Quem.Celestina => ("alga_perolada", "cacto_gota"),
            Quem.Lira => ("cogumelo_lunar", "flor_crepusculo"),
            Quem.Hilda => ("lirio_gelo", "musgo_alto"),
            _ => ("flor_sol", "erva_cura"),
        };

        /// <summary>Custo em materiais para chegar ao nível "alvo" (2 a 5). Também custa 1 ponto.</summary>
        public static (string id, int n)[] Custo(Quem q, int alvo)
        {
            var (a, b) = Materiais(q);
            return alvo switch
            {
                2 => new[] { (a, 4), ("fragmento_estelar", 2) },
                3 => new[] { (a, 6), (b, 3), ("cristal_estelar", 2) },
                4 => new[] { (a, 10), (b, 6), ("cristal_estelar", 3) },
                _ => new[] { (a, 14), (b, 10), ("cristal_estelar", 5) },
            };
        }

        public static bool Ascender(Quem q)
        {
            if (Ascendido(q)) return false;
            if (!Mochila.Gastar("pedra_ascensao", 1)) { Jogo.Aviso("Precisa de uma Pedra de Ascensão (baús esplêndidos)"); return false; }
            Progresso.Flags.Add("asc:" + Chave(q));
            Hud.Atual?.Titulo($"{Troca.NOMES[(int)q]} ascendeu! Níveis 4 e 5 liberados", new Color(1f, 0.8f, 0.35f), 40, 1.8f);
            Som.Tocar("nivel", 0.8f);
            Progresso.Salvar();
            return true;
        }

        public static bool ClasseLiberada(string id) => id == "espadachim" || Progresso.Flags.Contains("classe:" + id);

        public static string ClasseEquipada { get { Atualizar(); return _classe; } }
        static string LerClasse()
        {
            foreach (var c in CLASSES) if (Progresso.Flags.Contains("classeEq:" + c.id) && ClasseLiberada(c.id)) return c.id;
            return "espadachim";
        }

        public static Classe ClasseAtual { get { var id = ClasseEquipada; foreach (var c in CLASSES) if (c.id == id) return c; return CLASSES[0]; } }

        static int Gastos()
        {
            int n = 0;
            foreach (var f in Progresso.Flags) if (f.StartsWith("hab:") || f.StartsWith("classe:")) n++;
            return n;
        }

        /// <summary>2 pontos por nível do grupo acima do 3.</summary>
        public static int Pontos => Mathf.Max(0, 2 * (Jogo.Nivel - 3) + Extras() - Gastos());

        /// <summary>Estrelas de Habilidade achadas em baús (+1 ponto cada).</summary>
        static int Extras() { int n = 0; foreach (var f in Progresso.Flags) if (f.StartsWith("ptextra:")) n++; return n; }

        /// <summary>Sobe a E ou a Q (tipo "E"/"Q") de alguém. Custa 1 ponto.</summary>
        public static bool Melhorar(Quem q, string tipo)
        {
            int atual = tipo == "E" ? NivelE(q) : NivelQ(q);
            if (atual >= NivelMax(q)) { Jogo.Aviso(atual >= 5 ? "Já está no nível máximo" : "Nível máximo: use uma Pedra de Ascensão"); return false; }
            if (Pontos <= 0) { Jogo.Aviso("Sem pontos de habilidade (suba de nível)"); return false; }
            var custo = Custo(q, atual + 1);
            if (!Mochila.TemTudo(custo)) { Jogo.Aviso("Faltam materiais: " + Mochila.Texto(custo)); return false; }
            Mochila.GastarTudo(custo);
            Progresso.Flags.Add($"hab:{Chave(q)}:{tipo}:{atual + 1}"); Reler();
            Som.Tocar("nivel", 0.6f);
            Progresso.Salvar();
            return true;
        }

        public static bool LiberarClasse(string id)
        {
            if (ClasseLiberada(id)) return false;
            if (Pontos <= 0) { Jogo.Aviso("Sem pontos de habilidade (suba de nível)"); return false; }
            Progresso.Flags.Add("classe:" + id);
            EquiparClasse(id);
            Som.Tocar("nivel", 0.6f);
            return true;
        }

        public static void EquiparClasse(string id)
        {
            if (!ClasseLiberada(id)) return;
            Progresso.Flags.RemoveWhere(f => f.StartsWith("classeEq:"));
            Progresso.Flags.Add("classeEq:" + id); Reler();
            Progresso.Salvar();
        }

        // ------------------------------------------------------------ recargas

        public static float RecargaE(Quem q)
        {
            float b = q switch
            {
                Quem.Celestina => 10f,
                Quem.Lira => 12f,
                Quem.Hilda => 9f,
                _ => ClasseEquipada switch { "arqueiro" => 7f, "mago" => 10f, "clerigo" => 14f, "guardiao" => 15f, _ => 8f },
            };
            return b * (1f - 0.13f * (NivelE(q) - 1)) * Equipamento.FatorRecarga(q);
        }

        /// <summary>0 = acabou de usar, 1 = pronta.</summary>
        public static float ProntidaoE(Quem q) => 1f - Mathf.Clamp01(Troca.Fichas[(int)q].recargaE / RecargaE(q));

        /// <summary>0..1 da suprema (Lira: 1 se ainda tem a magia do dia).</summary>
        public static float ProntidaoQ(Quem q)
        {
            if (q == Quem.Lira) return Grupo.Atual && Grupo.Atual.magia == Grupo.Magia.Pronta ? 1f : 0f;
            return Troca.Fichas[(int)q].energia / ENERGIA_SUPREMA;
        }

        public static string NomeE(Quem q) => q == Quem.Dario ? ClasseAtual.habilidade : NOME_E[(int)q];

        // modificadores temporários do corpo do jogador (Muralha, Milagre, Ronco sonâmbulo)
        static float _protecaoAte, _protecaoFator = 1f;
        public static float FatorDanoRecebido => Time.time < _protecaoAte ? _protecaoFator : 1f;
        /// <summary>Golpes do jogador: arma, prato e +3% por nível acima do 4 (as habilidades já crescem com o nível em DanoBase).</summary>
        public static float BonusDano => Equipamento.MultDano(Troca.Ativo) * (1f + 0.03f * Mathf.Max(0, Jogo.Nivel - 4));

        static void Proteger(float segundos, float fator)
        {
            if (Time.time < _protecaoAte && _protecaoFator <= fator) { _protecaoAte = Mathf.Max(_protecaoAte, Time.time + segundos); return; }
            _protecaoAte = Time.time + segundos; _protecaoFator = fator;
        }

        // ------------------------------------------------------------ laço (teclas do jogador)

        void Awake() { Atual = this; _protecaoAte = 0f; }

        void Update()
        {
            if (Jogo.EmDialogo || Jogo.Pausado || Jogo.EmCena) return;
            var d = Dario.Atual;
            if (d == null || d.Morto) return;
            Controles.Garantir();
            Pedido(ref _querE, Controles.HabilidadeE.WasPressedThisFrame(), false);
            Pedido(ref _querQ, Controles.Suprema.WasPressedThisFrame(), true);
        }

        float _querE, _querQ;
        /// <summary>Guarda a tecla por um instante: apertou no meio de um golpe ou de um tranco, a habilidade sai assim que der.</summary>
        static void Pedido(ref float espera, bool apertou, bool suprema)
        {
            if (apertou) espera = 0.7f;
            if (espera <= 0f) return;
            espera -= Time.deltaTime;
            var d = Dario.Atual;
            if (suprema ? !d.PodeUsarSuprema : !d.PodeUsarHabilidade) return;
            espera = 0f;
            if (suprema) TentarQ(Troca.Ativo, true); else TentarE(Troca.Ativo, true);
        }

        /// <summary>Usa a E de alguém (jogador ou IA). True se usou.</summary>
        public static bool TentarE(Quem q, bool jogador)
        {
            if (Atual == null) return false;
            var f = Troca.Fichas[(int)q];
            if (f.recargaE > 0f) { if (jogador) Jogo.Aviso($"{NomeE(q)}: {Mathf.CeilToInt(f.recargaE)} s"); return false; }
            if (jogador && !Dario.Atual.PodeUsarHabilidade) return false;
            var corpo = Troca.CorpoDe(q);
            if (corpo == null) return false;
            f.recargaE = RecargaE(q);
            Atual.StartCoroutine(Atual.ExecutarE(q, jogador, corpo));
            return true;
        }

        /// <summary>Usa a Q de alguém (jogador ou IA). True se usou.</summary>
        public static bool TentarQ(Quem q, bool jogador)
        {
            if (Atual == null) return false;
            var corpo = Troca.CorpoDe(q);
            if (corpo == null) return false;
            if (q == Quem.Lira)
            {
                var g = Grupo.Atual;
                if (g != null && g.guardarCataclisma) { if (jogador) Jogo.Aviso("(a Lira aperta o cajado: está guardando a magia para o golpe final)"); return false; }
                if (g == null || g.magia != Grupo.Magia.Pronta)
                {
                    if (jogador) Jogo.Aviso(g != null && g.magia == Grupo.Magia.Usada ? "(Lira aponta a garganta: só amanhã)" : "Já está carregando!");
                    return false;
                }
                if (jogador) { if (!Dario.Atual.PodeUsarSuprema) return false; Atual.StartCoroutine(Atual.CataclismaJogador()); }
                else g.CarregarIA();
                return true;
            }
            var f = Troca.Fichas[(int)q];
            if (f.energia < ENERGIA_SUPREMA) { if (jogador) Jogo.Aviso($"{NOME_Q[(int)q]}: {Mathf.FloorToInt(f.energia)}%"); return false; }
            if (jogador && !Dario.Atual.PodeUsarSuprema) return false;
            f.energia = 0f;
            Atual.StartCoroutine(Atual.ExecutarQ(q, jogador, corpo));
            return true;
        }

        /// <summary>Troca de personagem: cancela o que o jogador estava conjurando.</summary>
        public static void AoTrocar(Quem velho, Quem novo)
        {
            if (Atual == null) return;
            if (Atual._cataclismaJogador) Atual.CancelarCataclismaJogador();
            Dario.Atual?.EncerrarHabilidade();
            var g = Grupo.Atual;
            if (g != null && (novo == Quem.Lira) && (g.magia == Grupo.Magia.Carregando || g.magia == Grupo.Magia.Aguardando)) g.CancelarMagia();
            if (Grupo.Isca == (IAliado)Dario.Atual) Grupo.Isca = null;
            _protecaoAte = 0f;
        }

        // ------------------------------------------------------------ utilidades de combate

        static List<IAlvo> Perto(Vector3 p, float raio)
        {
            var l = new List<IAlvo>();
            foreach (var a in Combate.Alvos.ToArray())
                if (a != null && a.Vivo && Vector3.Distance(a.transform.position, p) < raio) l.Add(a);
            return l;
        }

        static void Bater(IAlvo a, Vector3 origem, float dano, bool critico, float empurrao, bool pesado)
        {
            if (a == null || !a.Vivo) return;
            Vector3 dir = a.transform.position - origem; dir.y = 0;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            Combate.DaIA = _atacante != Troca.Ativo;
            try { a.ReceberDano(dano * (critico ? 1.8f : 1f) * Equipamento.MultDano(_atacante), critico, dir * empurrao, pesado); } finally { Combate.DaIA = false; }
            Efeitos.Faisca(a.transform.position + Vector3.up * a.AlturaMira, critico);
        }

        static Quem _atacante;   // quem está usando a habilidade agora (para o bônus da arma)
        static float DanoBase => 1f + 0.08f * (Jogo.Nivel - 4);

        static void AnimIA(Transform corpo, string estado, float vel = 1f, float voltar = 1f)
        {
            var c = corpo ? corpo.GetComponent<Companheira>() : null;
            if (c == null) return;
            c.Acao(estado, vel);
            Atual.StartCoroutine(Depois(voltar, () => { if (c && c.Roncando <= 0f && !c.Parado) c.VoltarLocomocao(); }));
        }

        /// <summary>Para onde o corpo está virado, em graus.</summary>
        static float Rumo(Transform corpo, bool jogador)
        {
            var f = jogador ? Dario.Atual.Frente() : corpo.TryGetComponent<Companheira>(out var c) && c.modelo ? c.modelo.forward : corpo.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        static Transform Mao(Transform corpo, bool jogador)
        {
            var a = jogador ? Dario.Atual.anim : corpo.TryGetComponent<Companheira>(out var c) ? c.anim : null;
            return a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.RightHand) : null;
        }

        /// <summary>Coluna de luz em cada um do grupo que estiver no alcance.</summary>
        static void LuzNoGrupo(Vector3 centro, float raio, Color cor)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                if (!Troca.NoGrupo(q)) continue;
                var t = Troca.CorpoDe(q);
                if (t && Vector3.Distance(t.position, centro) <= raio) Espetaculo.Coluna(t.position, cor, 0.7f, 3.2f);
            }
        }

        static void Olhar(Transform corpo, Vector3 p, bool jogador)
        {
            if (jogador) Dario.Atual.VirarPara(p);
            else { var c = corpo.GetComponent<Companheira>(); if (c) c.OlharPara(p); }
        }

        /// <summary>Arco feito de luz na mão esquerda durante o tiro do Arqueiro (o Dario não carrega um arco de verdade).</summary>
        static void ArcoDeLuz(Animator a, float dur)
        {
            if (!a || !a.isHuman) return;
            var mao = a.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!mao) return;
            var arco = new GameObject("ArcoDeLuz");
            arco.transform.SetParent(mao, false);
            arco.transform.localPosition = Vector3.zero;
            var lr = arco.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.positionCount = 13; lr.widthMultiplier = 0.035f;
            // x = para onde mira (o meio do arco fica na mão, as pontas voltam para o arqueiro), y = para cima
            float Xp(float ang) => Mathf.Cos(ang) * 0.32f - 0.32f;
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, ang = Mathf.Lerp(-1.1f, 1.1f, t);
                lr.SetPosition(i, new Vector3(Xp(ang), Mathf.Sin(ang) * 0.55f, 0f));
            }
            lr.SetPosition(11, new Vector3(Xp(1.1f), -Mathf.Sin(1.1f) * 0.55f, 0f));   // corda
            lr.SetPosition(12, new Vector3(Xp(1.1f), Mathf.Sin(1.1f) * 0.55f, 0f));
            lr.sharedMaterial = Efeitos.MaterialBrilho(new Color(1f, 0.88f, 0.5f));
            arco.transform.SetParent(null, true);
            var mira = arco.AddComponent<ArcoMira>();
            mira.mao = mao;
            mira.peito = a.GetBoneTransform(HumanBodyBones.UpperChest);
            if (!mira.peito) mira.peito = a.GetBoneTransform(HumanBodyBones.Chest);
            Object.Destroy(arco, dur);
        }

        static Vector3 MiraFrente(Transform corpo, bool jogador, float raio)
        {
            IAlvo a = jogador ? Dario.Atual.AlvoHabilidade(raio) : null;
            if (a == null)
            {
                float md = raio;
                foreach (var e in Combate.Alvos) if (e != null && e.Vivo) { float dd = Vector3.Distance(e.transform.position, corpo.position); if (dd < md) { md = dd; a = e; } }
            }
            if (a != null) return a.transform.position;
            Vector3 fr = jogador ? Dario.Atual.Frente() : corpo.forward;
            var c = corpo.GetComponent<Companheira>(); if (c && c.modelo) fr = c.modelo.forward;
            return corpo.position + fr * 8f;
        }

        static IEnumerator Depois(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        static void Falar(Quem q, string texto) => Grupo.Atual?.Falar(Troca.NOMES[(int)q], texto);

        /// <summary>Cura todo mundo do grupo num raio (porcentagem da vida máxima de cada um).</summary>
        static void CurarGrupo(Vector3 centro, float raio, float fracao)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                if (!Troca.NoGrupo(q)) continue;
                var t = Troca.CorpoDe(q);
                if (t == null || Vector3.Distance(t.position, centro) > raio) continue;
                if (q == Troca.Ativo) { var d = Dario.Atual; if (!d.Morto) d.Curar(d.vidaMax * fracao); }
                else { var c = Troca.CorpoIA(q); if (c) c.Curar(c.vidaMax * fracao); }
                Efeitos.Cura(t.position);
            }
        }

        // ------------------------------------------------------------ E

        IEnumerator ExecutarE(Quem q, bool jogador, Transform corpo)
        {
            int nv = NivelE(q);
            _atacante = q;
            float k = 1f + 0.3f * (nv - 1);
            var d = Dario.Atual;
            switch (q)
            {
                case Quem.Dario:
                    switch (ClasseEquipada)
                    {
                        case "arqueiro":
                        {
                            Vector3 alvo = MiraFrente(corpo, jogador, 18f);
                            Olhar(corpo, alvo, jogador);
                            if (jogador) { d.UsarHabilidade(d.anim && d.anim.HasState(0, Animator.StringToHash("Bow_Shoot")) ? "Bow_Shoot" : "OverhandThrow", 0.6f, 1.6f); ArcoDeLuz(d.anim, 0.6f); }
                            else AnimIA(corpo, "Sword_Regular_A", 1.2f, 0.7f);
                            Som.Tocar("golpe", 0.8f);
                            yield return new WaitForSeconds(0.25f);
                            Vector3 o = corpo.position + Vector3.up * 1.2f;
                            Vector3 dir = alvo - corpo.position; dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                            var luzFlecha = new Color(1f, 0.85f, 0.4f);
                            Espetaculo.Disparo(o, o + dir * 18f, luzFlecha, 0.3f, 0.14f, true);
                            Espetaculo.Corte(o + dir * 0.4f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 1.2f, luzFlecha, 120f, 90f);
                            if (jogador) { d.cam.KickFov(5f); d.cam.Tremer(0.2f); }
                            for (int i = 1; i <= 9; i++) Efeitos.Brilho(o + dir * i * 2f, new Color(1f, 0.9f, 0.55f));
                            foreach (var a in Combate.Alvos.ToArray())
                            {
                                if (a == null || !a.Vivo) continue;
                                Vector3 v = a.transform.position - corpo.position; v.y = 0;
                                float ao = Vector3.Dot(v, dir);
                                if (ao < 0f || ao > 18f) continue;
                                if ((v - dir * ao).magnitude > 1.4f) continue;
                                Bater(a, corpo.position, 22f * k * DanoBase, Random.value < 0.45f, 5f, false);
                            }
                            Troca.GanharEnergia(q, 6f);
                            break;
                        }
                        case "mago":
                        {
                            Vector3 alvo = MiraFrente(corpo, jogador, 14f);
                            Olhar(corpo, alvo, jogador);
                            if (jogador) d.UsarHabilidade("Spell_Simple_Shoot", 0.7f, 1.2f); else AnimIA(corpo, "Spell_Simple_Shoot", 1.2f, 0.9f);
                            Falar(Quem.Lira, "Ei! Isso é plágio!");
                            var fogo = new Color(1f, 0.45f, 0.12f);
                            var maoFogo = Mao(corpo, jogador);
                            Espetaculo.Carga(maoFogo, corpo.position + Vector3.up * 1.3f, fogo, 0.55f, 0.18f);
                            yield return new WaitForSeconds(0.18f);
                            Espetaculo.Disparo(maoFogo ? maoFogo.position : corpo.position + Vector3.up * 1.3f, alvo + Vector3.up * 0.8f, fogo, 0.6f, 0.17f);
                            yield return new WaitForSeconds(0.17f);
                            Efeitos.Explosao(alvo, 4f);
                            Espetaculo.Coluna(alvo, fogo, 2.6f, 5f);
                            if (jogador) { d.cam.Tremer(0.35f); d.cam.KickFov(4f); }
                            Som.Tocar("magia_fogo", 0.7f);
                            foreach (var a in Perto(alvo, 4.5f)) Bater(a, alvo, 26f * k * DanoBase, Random.value < 0.2f, 7f, true);
                            Troca.GanharEnergia(q, 8f);
                            break;
                        }
                        case "clerigo":
                            if (jogador) d.UsarHabilidade("Spell_Simple_Shoot", 0.7f, 1.2f); else AnimIA(corpo, "Spell_Simple_Shoot", 1.2f, 0.9f);
                            yield return new WaitForSeconds(0.3f);
                            CurarGrupo(corpo.position, 14f, 0.15f * k);
                            LuzNoGrupo(corpo.position, 14f, new Color(0.45f, 1f, 0.55f));
                            Som.Tocar("cura", 0.8f);
                            Falar(Quem.Celestina, "De GRAÇA?! Isso é concorrência desleal!");
                            break;
                        case "guardiao":
                            if (jogador) { d.UsarHabilidade("Sword_Heavy_A", 0.6f, 1.1f); Proteger(5f, 0.4f / k); Grupo.Isca = d; }
                            else AnimIA(corpo, "Sword_Regular_A", 1f, 0.8f);
                            Efeitos.Ondas(corpo.position);
                            Espetaculo.Escudo(corpo, new Color(0.45f, 0.7f, 1f), 5f);
                            Espetaculo.Coluna(corpo.position, new Color(0.45f, 0.7f, 1f), 1.6f, 4f, 0.7f);
                            if (jogador) d.cam.Tremer(0.3f);
                            Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "MURALHA!", new Color(0.8f, 0.9f, 1f), true);
                            Som.Tocar("acerto", 0.6f);
                            if (jogador)
                            {
                                yield return new WaitForSeconds(5f);
                                if (Grupo.Isca == (IAliado)d) Grupo.Isca = null;
                            }
                            break;
                        default: // espadachim: corte giratório
                            if (jogador) { d.UsarHabilidade("Sword_Light_C", 0.75f, 1.3f, 720f, false, 0.5f); StartCoroutine(Espetaculo.Salto(d, 0.7f, 0.5f)); } else AnimIA(corpo, "Sword_Regular_A", 1.3f, 0.8f);
                            Som.Tocar("golpe", 1f);
                            var aco = new Color(0.55f, 0.85f, 1f);
                            float giro = Rumo(corpo, jogador);
                            Espetaculo.Corte(corpo.position + Vector3.up * 1.2f, giro, 3f, aco, 340f, 8f);
                            yield return new WaitForSeconds(0.15f);
                            Espetaculo.Corte(corpo.position + Vector3.up * 0.8f, giro + 180f, 3.4f, aco, 340f, -10f);
                            Som.Tocar("golpe", 0.9f);
                            yield return new WaitForSeconds(0.15f);
                            Efeitos.Impacto(corpo.position, 3.4f);
                            Efeitos.Poeira(corpo.position);
                            bool acertou = false;
                            foreach (var a in Perto(corpo.position, 3.4f)) { Bater(a, corpo.position, 18f * k * DanoBase, Random.value < (jogador ? d.chanceCritico : 0.15f), 7f, true); acertou = true; }
                            if (acertou) { Som.Tocar("acerto", 1f); if (jogador) d.cam.Tremer(0.25f); Troca.GanharEnergia(q, 8f); }
                            break;
                    }
                    break;

                case Quem.Celestina:
                    if (jogador) d.UsarHabilidade("Spell_Simple_Shoot", 0.8f, 1.2f); else AnimIA(corpo, "Spell_Simple_Shoot", 1.2f, 1f);
                    yield return new WaitForSeconds(0.35f);
                    CurarGrupo(corpo.position, 13f, 0.2f + 0.05f * (nv - 1));
                    LuzNoGrupo(corpo.position, 13f, new Color(1f, 0.7f, 0.82f));
                    Espetaculo.Moedas(corpo.position + Vector3.up * 1.6f, 3);
                    Jogo.GastarMoedas(3);
                    Som.Tocar("cura", 0.8f);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "-3 moedas", new Color(1f, 0.85f, 0.35f), false);
                    if (Random.value < 0.5f) Falar(q, Random.value < 0.5f ? "Luz sagrada! ...Três moedas, por favor." : "Bênção coletiva. Tarifa coletiva!");
                    Troca.GanharEnergia(q, 10f);
                    break;

                case Quem.Lira:
                {
                    if (jogador) d.UsarHabilidade("Spell_Double_Shoot_Loop", 0.9f, 1.4f); else AnimIA(corpo, "Spell_Double_Shoot_Loop", 1.4f, 1f);
                    string[] mm = { "(Lira imita uma galinha botando um meteoro)", "(Lira dança e aponta para o céu, muito séria)", "(Lira faz uma mímica de... uma ponte? Um sapo?)", "(Lira desenha um mapa no ar, de cabeça para baixo)" };
                    Hud.Atual?.FalaRapida("Lira", mm[Random.Range(0, mm.Length)]);
                    yield return new WaitForSeconds(0.4f);
                    float dur = 2.5f + 0.5f * (nv - 1);
                    int n = 0;
                    foreach (var a in Perto(corpo.position, 6.5f))
                    {
                        if (a is Inimigo ini) { ini.Atordoar(dur); n++; Destroy(Efeitos.Estrelinhas(a.transform, a.AlturaMira + 0.8f), dur); }
                        Hud.Atual?.Numero(a.transform.position + Vector3.up * (a.AlturaMira + 1f), "???", new Color(0.85f, 0.8f, 1f), false);
                    }
                    Efeitos.Ondas(corpo.position);
                    Espetaculo.Coluna(corpo.position, new Color(0.7f, 0.55f, 1f), 1.4f, 4.5f);
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.6f, 0f, 6.5f, new Color(0.7f, 0.55f, 1f), 360f, 0f, 1f, 0.5f);
                    Som.Tocar("magia2", 0.7f);
                    if (n > 0) Troca.GanharEnergia(q, 5f);
                    break;
                }

                case Quem.Hilda:
                    if (jogador) d.UsarHabilidade("Sword_Heavy_A", 0.6f, 1.25f); else AnimIA(corpo, "Sword_Regular_A", 1.2f, 0.8f);
                    yield return new WaitForSeconds(0.14f);
                    Espetaculo.Travesseiro(corpo.position, Rumo(corpo, jogador));
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.9f, Rumo(corpo, jogador), 3f, new Color(1f, 0.94f, 0.78f), 230f, -8f);
                    yield return new WaitForSeconds(0.14f);
                    Efeitos.Impacto(corpo.position, 3.2f);
                    Efeitos.Estouro(corpo.position + Vector3.up * 1.2f, Color.white, 40, 5f, 0.16f, 1.1f, 0.5f);   // penas
                    if (jogador) d.cam.Tremer(0.4f);
                    Som.Tocar("acerto", 0.9f);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "FOFT!", new Color(1f, 0.94f, 0.78f), true);
                    foreach (var a in Perto(corpo.position, 3.4f))
                    {
                        Bater(a, corpo.position, 14f * k * DanoBase, false, 11f, true);
                        if (a is Inimigo ini) ini.Atordoar(1.5f);
                    }
                    // provoca por 3 s
                    IAliado quem = jogador ? (IAliado)d : corpo.GetComponent<Companheira>();
                    if (quem != null && (Grupo.Isca == null || Grupo.Isca == quem)) { Grupo.Isca = quem; yield return new WaitForSeconds(3f); if (Grupo.Isca == quem) Grupo.Isca = null; }
                    break;
            }
        }

        // ------------------------------------------------------------ Q

        IEnumerator ExecutarQ(Quem q, bool jogador, Transform corpo)
        {
            int nv = NivelQ(q);
            _atacante = q;
            var d = Dario.Atual;
            Hud.Atual?.Clarao(Troca.CorDe(q), 0.35f);
            switch (q)
            {
                case Quem.Dario:
                {
                    Jogo.Aviso("GOLPE DA SORTE!");
                    int golpes = 6 + 2 * (nv - 1);
                    float chance = 0.5f + 0.1f * (nv - 1);
                    var sorte = new Color(1f, 0.8f, 0.25f);
                    if (jogador)
                    {
                        Combate.CameraLenta(0.35f, 0.5f); d.cam.KickFov(9f);
                        d.UsarHabilidade("Sword_Light_C", 0.15f * golpes + 0.3f, 1.6f, 900f, false, 0.15f * golpes + 1.3f);
                    }
                    else AnimIA(corpo, "Sword_Regular_A", 1.6f, 1.2f);
                    Espetaculo.Coluna(corpo.position, sorte, 1.8f, 6f);
                    Efeitos.Ondas(corpo.position);
                    for (int i = 0; i < golpes; i++)
                    {
                        var alvos = Perto(corpo.position, 6f);
                        if (alvos.Count > 0)
                        {
                            var a = alvos[Random.Range(0, alvos.Count)];
                            bool crit = Random.value < chance;
                            Bater(a, corpo.position, 16f * DanoBase, crit, 4f, crit);
                            Espetaculo.Corte(a.transform.position + Vector3.up * a.AlturaMira, Random.Range(0f, 360f), 1.6f, crit ? sorte : Color.white, 200f, Random.Range(-70f, 70f), i % 2 == 0 ? 1f : -1f);
                            if (crit) { Espetaculo.Moedas(a.transform.position + Vector3.up * a.AlturaMira, 2); Jogo.GanharMoedas(1); Hud.Atual?.Numero(a.transform.position + Vector3.up * 1.4f, "+1 moeda", new Color(1f, 0.85f, 0.35f), false); }
                            Som.Tocar("acerto", crit ? 1f : 0.7f);
                            if (jogador) d.cam.Tremer(crit ? 0.2f : 0.1f);
                        }
                        Espetaculo.Corte(corpo.position + Vector3.up * (0.7f + 0.25f * (i % 3)), i * 137f, 2.8f, sorte, 260f, (i % 3 - 1) * 14f);
                        yield return new WaitForSeconds(0.15f);
                    }
                    // fecho: salto e pancada no chão (só o espetáculo: o dano já foi nos golpes)
                    if (jogador && !d.Morto && Troca.Ativo == Quem.Dario)
                    {
                        d.UsarHabilidade("Sword_GroundPound", 0.75f, 1.5f, 0f, false, 0.9f);
                        yield return Espetaculo.Salto(d, 1.7f, 0.45f);
                        Efeitos.Impacto(corpo.position, 6f);
                        Espetaculo.Coluna(corpo.position, sorte, 3f, 8f);
                        Espetaculo.Corte(corpo.position + Vector3.up * 0.3f, 0f, 6f, sorte, 360f, 0f, 1f, 0.45f);
                        Espetaculo.Moedas(corpo.position + Vector3.up * 1.2f, 10);
                        Som.Tocar("critico", 1f);
                        d.cam.Tremer(0.6f); d.cam.KickFov(7f);
                    }
                    break;
                }

                case Quem.Celestina:
                {
                    Jogo.Aviso("MILAGRE COM TAXA!");
                    if (jogador) d.UsarHabilidade("Spell_Double_Shoot_Loop", 1.1f, 1f, 0f, false, 1.2f); else AnimIA(corpo, "Spell_Double_Shoot_Loop", 1f, 1.3f);
                    Som.Tocar("cura", 1f);
                    yield return new WaitForSeconds(0.5f);
                    CurarGrupo(corpo.position, 40f, 1f);
                    var graca = new Color(1f, 0.85f, 0.5f);
                    Espetaculo.Coluna(corpo.position, graca, 3.5f, 14f, 1.6f);
                    LuzNoGrupo(corpo.position, 40f, graca);
                    Espetaculo.Moedas(corpo.position + Vector3.up * 3f, 20);
                    Efeitos.Ondas(corpo.position);
                    if (jogador) d.cam.KickFov(8f);
                    for (int i = 0; i < 4; i++) Troca.Fichas[i].caida = 0f;
                    if (d.Morto) d.Reviver(false);
                    Proteger(3f, 0f);
                    int taxa = 20 - 5 * (nv - 1);
                    Jogo.GastarMoedas(taxa);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.4f, $"-{taxa} moedas", new Color(1f, 0.85f, 0.35f), true);
                    Falar(q, nv >= 3 ? "Milagre em promoção! Só hoje!" : "Milagre realizado. A nota fiscal sai depois.");
                    break;
                }

                case Quem.Hilda:
                {
                    float dur = 8f + 3f * (nv - 1);
                    if (jogador)
                    {
                        // sonâmbula: o jogador continua lutando dormindo, puxando todo mundo
                        Jogo.Aviso("RONCO SUPREMO!");
                        Grupo.Isca = d;
                        Proteger(dur, 0.35f - 0.1f * (nv - 1));
                        Efeitos.Ondas(corpo.position);
                        Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "RRROOONC!", new Color(1f, 0.94f, 0.78f), true);
                        Voz.Tocar("HIL_P_020");
                        Falar(q, "Zzz... eu luto melhor dormindo... zzz...");
                        for (float t = 0; t < dur; t += 0.7f)
                        {
                            if (Troca.Ativo != Quem.Hilda) break;
                            Hud.Atual?.Numero(d.transform.position + Vector3.up * 1.9f + Random.insideUnitSphere * 0.3f, "Z", new Color(0.85f, 0.9f, 1f), false);
                            d.Curar(d.vidaMax * 0.014f);
                            Espetaculo.Corte(d.transform.position + Vector3.up * 0.4f, t * 90f, 3.5f, new Color(0.6f, 0.75f, 1f), 360f, 0f, 1f, 0.65f);
                            yield return new WaitForSeconds(0.7f);
                        }
                        if (Grupo.Isca == (IAliado)d) Grupo.Isca = null;
                    }
                    else Grupo.Atual?.RoncarIA(dur, 0.3f - 0.1f * (nv - 1));
                    break;
                }
            }
        }

        // ------------------------------------------------------------ Cataclisma com o jogador

        bool _cataclismaJogador;
        GameObject _circulo, _anel;

        IEnumerator CataclismaJogador()
        {
            var g = Grupo.Atual; var d = Dario.Atual;
            int nv = NivelQ(Quem.Lira);
            float carga = Mathf.Max(1f, 4f - 0.75f * (nv - 1));
            g.magia = Grupo.Magia.Carregando;
            _cataclismaJogador = true;
            d.UsarHabilidade("Spell_Double_Idle_Loop", carga + 1.4f, 1f, 0f, false, carga + 1.5f);   // protegida enquanto carrega
            _circulo = Efeitos.CirculoMagico(d.transform, new Color(0.75f, 0.6f, 1f));
            g.Falar("Lira", "Ó forças primordiais, rasguem o céu e ouçam o meu chamado!", "LIR_P_005");
            for (float t = 0; t < carga; t += Time.deltaTime)
            {
                if (!_cataclismaJogador) yield break;
                if (_circulo) { _circulo.transform.Rotate(0, 120f * Time.deltaTime, 0); _circulo.transform.localScale = Vector3.one * (1f + 0.3f * t / carga); }
                yield return null;
            }
            if (!_cataclismaJogador) yield break;
            Vector3 alvo = MiraFrente(d.transform, true, 22f);
            d.VirarPara(alvo);
            g.Falar("Lira", "Pronta! Saiam da frente!", "LIR_P_007");
            _anel = Efeitos.AnelChao(alvo, 6.6f, new Color(1f, 0.35f, 0.3f));
            yield return new WaitForSeconds(1.0f);
            if (!_cataclismaJogador) yield break;
            if (_circulo) Destroy(_circulo);
            if (_anel) Destroy(_anel);
            _cataclismaJogador = false;
            Combate.CameraLenta(0.3f, 0.6f);
            d.cam.KickFov(10f); d.cam.Tremer(0.6f);
            Espetaculo.Coluna(alvo, new Color(0.75f, 0.6f, 1f), 6f, 22f, 1.4f);
            g.LancarEm(alvo, 15f + 3f * (nv - 1));
        }

        void CancelarCataclismaJogador()
        {
            _cataclismaJogador = false;
            if (_circulo) Destroy(_circulo);
            if (_anel) Destroy(_anel);
            var g = Grupo.Atual;
            if (g != null && g.magia == Grupo.Magia.Carregando) g.magia = Grupo.Magia.Pronta;
        }

        /// <summary>Tempo de carga do Cataclisma quando a Lira está na IA (nível da suprema).</summary>
        public static float CargaCataclismaIA => Mathf.Max(3f, 15f - 3f * (NivelQ(Quem.Lira) - 1));
        public static float RaioCataclisma => 15f + 3f * (NivelQ(Quem.Lira) - 1);
    }
}
