using UnityEngine;

namespace Heroi
{
    public enum Quem { Dario, Celestina, Lira, Hilda }

    /// <summary>
    /// Grupo jogável: Q (toque: o próximo; segurando: a roda), ou LB no controle, troca quem o jogador controla, até no meio da luta.
    /// O corpo do jogador (Dario.cs: câmera, controle, alvo dos inimigos) fica onde está e recebe o modelo
    /// da personagem escolhida; o corpo dela (Companheira.cs) recebe o modelo de quem saiu e passa a agir sozinho.
    /// Cada personagem tem a sua ficha: vida e a recarga de cada uma das 4 skills.
    /// </summary>
    public class Troca : MonoBehaviour
    {
        public class Ficha
        {
            public float vida = -1f, vidaMax = 200f, caida;
            public readonly float[] recarga = new float[4];   // segundos que faltam para cada skill
        }

        public static Troca Atual { get; private set; }
        public static Quem Ativo = Quem.Dario;
        public static readonly Ficha[] Fichas = { new(), new(), new(), new() };
        public static readonly string[] NOMES = { "Dario", "Celestina", "Lira", "Hilda" };
        public static event System.Action Trocou;
        /// <summary>A história precisa do Dario no comando por um momento.</summary>
        public static bool Presa;

        RuntimeAnimatorController _ctrlHeroi, _ctrlCompanheira;
        Transform _espadaDario;
        Companheira[] _corpos;
        float _cdTroca;

        void Awake()
        {
            Atual = this;
            Ativo = Quem.Dario; Presa = false;
            for (int i = 0; i < 4; i++) Fichas[i] = new Ficha();
        }

        void Start()
        {
            var d = Dario.Atual; var g = Grupo.Atual;
            if (d == null || g == null) { enabled = false; return; }
            _ctrlHeroi = d.anim ? d.anim.runtimeAnimatorController : null;
            _espadaDario = d.espada;
            _corpos = new[] { g.Referencia("Celestina"), g.Referencia("Lira"), g.Referencia("Hilda") };
            foreach (var c in _corpos)
            {
                if (c == null) continue;
                c.quemOriginal = c.quem = c.papel == Companheira.Papel.Curandeira ? Quem.Celestina : c.papel == Companheira.Papel.Maga ? Quem.Lira : Quem.Hilda;
                if (_ctrlCompanheira == null && c.anim) _ctrlCompanheira = c.anim.runtimeAnimatorController;
            }
            AtualizarVidaMax();
            Fichas[0].vida = d.vida;
            foreach (var c in _corpos) if (c) { c.vidaMax = Fichas[(int)c.quem].vidaMax; c.vida = c.vidaMax; Fichas[(int)c.quem].vida = c.vida; }
            AplicarAtributos(d);
            Trocou?.Invoke();
        }

        // ------------------------------------------------------------ consultas

        /// <summary>Vida máxima de cada um conforme o nível do grupo (o Dario usa a do Progresso).</summary>
        public static float VidaMaxDe(Quem q)
        {
            float b = Progresso.VidaDoNivel(Jogo.Nivel);
            return q switch { Quem.Celestina => b * 0.8f, Quem.Lira => b * 0.7f, Quem.Hilda => b * 1.35f, _ => b };
        }

        static void AtualizarVidaMax() { for (int i = 0; i < 4; i++) Fichas[i].vidaMax = VidaMaxDe((Quem)i); }

        /// <summary>A personagem está no grupo agora? (a história apresenta cada uma no seu momento)</summary>
        public static bool NoGrupo(Quem q)
        {
            if (q == Quem.Dario) return true;
            var g = Grupo.Atual;
            if (g == null) return false;
            return q switch { Quem.Celestina => g.celestina != null, Quem.Lira => g.lira != null, _ => g.hilda != null };
        }

        /// <summary>O corpo controlado pela IA onde a personagem está agora (null se o jogador está com ela ou ela não está no grupo).</summary>
        public static Companheira CorpoIA(Quem q)
        {
            if (q == Ativo || !NoGrupo(q)) return null;
            var t = Atual;
            if (t == null || t._corpos == null)
            {
                // antes do Start: mapeamento original
                var g = Grupo.Atual;
                if (g == null) return null;
                return q switch { Quem.Celestina => g.celestina, Quem.Lira => g.lira, Quem.Hilda => g.hilda, _ => null };
            }
            foreach (var c in t._corpos) if (c && c.quem == q && c.gameObject.activeInHierarchy) return c;
            return null;
        }

        /// <summary>Posição de quem quer que seja (jogador ou IA).</summary>
        public static Transform CorpoDe(Quem q)
        {
            if (q == Ativo) return Dario.Atual ? Dario.Atual.transform : null;
            var c = CorpoIA(q);
            return c ? c.transform : null;
        }

        public static float Vida01(Quem q)
        {
            if (q == Ativo && Dario.Atual) return Dario.Atual.vida / Mathf.Max(1f, Dario.Atual.vidaMax);
            var c = CorpoIA(q);
            if (c) return c.Vida01;
            var f = Fichas[(int)q];
            return f.vida < 0 ? 1f : f.vida / Mathf.Max(1f, f.vidaMax);
        }

        public static float VidaDoDario()
        {
            if (Ativo == Quem.Dario && Dario.Atual) return Dario.Atual.vida;
            var c = CorpoIA(Quem.Dario);
            return c ? c.vida : Fichas[0].vida;
        }

        // ------------------------------------------------------------ laço

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _cdTroca -= dt;
            for (int i = 0; i < 4; i++)
            {
                var f = Fichas[i];
                for (int k = 0; k < 4; k++) if (f.recarga[k] > 0f) f.recarga[k] -= dt;
                if (f.caida > 0f) f.caida -= dt;
                // fora de luta todo mundo recupera devagar (a vida de quem está na IA fica no próprio corpo)
                if (!Jogo.EmCombateAgora && (Quem)i != Ativo)
                {
                    var c = CorpoIA((Quem)i);
                    if (c && c.vida < c.vidaMax) c.vida = Mathf.Min(c.vidaMax, c.vida + c.vidaMax * 0.04f * dt);
                }
            }
            // passou a recarga do Cataclisma: a Lira recupera a voz
            var g = Grupo.Atual;
            if (g && g.magia == Grupo.Magia.Usada && Fichas[(int)Quem.Lira].recarga[3] <= 0f) { g.magia = Grupo.Magia.Pronta; if (NoGrupo(Quem.Lira)) Jogo.Aviso("A Lira recuperou a voz: Cataclisma pronto"); }

            // história, diálogo e cenas sempre com o Dario (as falas e as posições contam com ele)
            if (Ativo != Quem.Dario && (Jogo.EmCena || Jogo.EmDialogo)) { var era = Ativo; TrocarPara(Quem.Dario, true); _voltarPara = era; _tVoltar = 0.8f; return; }

            if (Jogo.EmDialogo || Jogo.Pausado || Jogo.EmCena) { FecharRoda(); if (_voltarPara != Quem.Dario) _tVoltar = 0.8f; return; }
            // acabou a porta, a viagem ou a conversa: volta para quem o jogador estava usando
            if (_voltarPara != Quem.Dario)
            {
                var q = _voltarPara;
                if (Ativo != Quem.Dario || Presa || DarioCaido) _voltarPara = Quem.Dario;
                else if ((_tVoltar -= dt) <= 0f) { _voltarPara = Quem.Dario; if (NoGrupo(q) && Fichas[(int)q].caida <= 0f && CorpoIA(q) != null) TrocarPara(q, true); }
            }
            Controles.Garantir();
            Roda();
        }

        // ------------------------------------------------------------ Q: toque troca, segurar abre a roda

        const float SEGURAR = 0.22f;
        /// <summary>A roda de personagens está aberta (a câmera não gira e as skills esperam).</summary>
        public static bool RodaAberta { get; private set; }
        /// <summary>Quem o mouse (ou o analógico) está apontando na roda.</summary>
        public static int RodaEscolha { get; private set; }
        float _qDesde = -1f; Vector2 _mira;

        void Roda()
        {
            if (Controles.Trocar.WasPressedThisFrame())
            {
                if (Presa) { Jogo.Aviso("Agora não dá para trocar"); return; }
                _qDesde = Time.unscaledTime; _mira = Vector2.zero;
            }
            if (_qDesde < 0f) return;
            if (!RodaAberta && Controles.Trocar.IsPressed() && Time.unscaledTime - _qDesde >= SEGURAR)
            {
                RodaAberta = true; RodaEscolha = (int)Ativo;
                Habilidades.Atual?.Cancelar();
                Som.Tocar("ui_seleciona", 0.6f);
            }
            if (RodaAberta)
            {
                Combate.CameraLenta(0.2f, 0.12f);
                _mira += Controles.Olhar.ReadValue<Vector2>();
                _mira = Vector2.ClampMagnitude(_mira, 120f);
                var pad = Controles.OlharControle.ReadValue<Vector2>();
                if (pad.sqrMagnitude > 0.25f) _mira = pad * 120f;
                if (_mira.magnitude > 30f)
                {
                    // em cima Dario, à direita Celestina, embaixo Lira, à esquerda Hilda
                    int novo = Mathf.Abs(_mira.y) >= Mathf.Abs(_mira.x) ? (_mira.y > 0 ? 0 : 2) : (_mira.x > 0 ? 1 : 3);
                    if (novo != RodaEscolha) { RodaEscolha = novo; Som.Tocar("clique", 0.4f); }
                }
            }
            if (!Controles.Trocar.IsPressed())
            {
                if (!RodaAberta) Proximo();
                else if (RodaEscolha != (int)Ativo) TrocarPara((Quem)RodaEscolha);
                FecharRoda();
            }
        }

        void FecharRoda() { RodaAberta = false; _qDesde = -1f; }
        void OnDisable() => FecharRoda();

        void Proximo()
        {
            for (int k = 1; k <= 3; k++)
            {
                var q = (Quem)(((int)Ativo + k) % 4);
                if (NoGrupo(q) && Fichas[(int)q].caida <= 0f && CorpoIA(q) != null) { TrocarPara(q); return; }
            }
            Jogo.Aviso("Ninguém para trocar agora");
        }

        /// <summary>A história pediu o Dario: volta para ele e fica (não devolve o controle a quem estava antes).</summary>
        public static void VoltarDario() { if (!Atual) return; Atual._voltarPara = Quem.Dario; if (Ativo != Quem.Dario) Atual.TrocarPara(Quem.Dario, true); }
        Quem _voltarPara = Quem.Dario; float _tVoltar;
        static bool DarioCaido => Dario.Atual && Dario.Atual.Morto;

        // ------------------------------------------------------------ a troca

        public bool TrocarPara(Quem novo, bool forcar = false)
        {
            if (novo == Ativo) return false;
            var d = Dario.Atual;
            var corpo = CorpoIA(novo);
            if (d == null || corpo == null) { if (!forcar) Jogo.Aviso(NOMES[(int)novo] + " não está no grupo"); return false; }
            if (!forcar)
            {
                if (_cdTroca > 0f || d.Morto) return false;
                if (Fichas[(int)novo].caida > 0f) { Jogo.Aviso($"{NOMES[(int)novo]} ainda está tonta ({Mathf.CeilToInt(Fichas[(int)novo].caida)} s)"); return false; }
            }
            _cdTroca = 0.8f;
            Quem velho = Ativo;
            Habilidades.AoTrocar(velho, novo);

            var fVelho = Fichas[(int)velho]; var fNovo = Fichas[(int)novo];
            fVelho.vida = d.vida;
            fNovo.vida = corpo.vida;

            // troca os modelos (cada um mantém o próprio Animator; o controlador segue o corpo)
            Transform mJog = d.modelo, mCorpo = corpo.modelo;
            Animator aJog = d.anim, aCorpo = corpo.anim;
            Quaternion rotJog = mJog.rotation, rotCorpo = mCorpo.rotation;
            mJog.SetParent(corpo.transform, false); mJog.localPosition = Vector3.zero; mJog.rotation = rotCorpo;
            mCorpo.SetParent(d.transform, false); mCorpo.localPosition = Vector3.zero; mCorpo.rotation = rotJog;
            if (aCorpo && _ctrlHeroi) aCorpo.runtimeAnimatorController = _ctrlHeroi;
            if (aJog && _ctrlCompanheira) aJog.runtimeAnimatorController = _ctrlCompanheira;

            // corpo da IA: agora é quem saiu
            corpo.anim = aJog; corpo.modelo = mJog;
            corpo.quem = velho;
            corpo.papel = PapelDe(velho);
            corpo.Roncando = 0f; corpo.Parado = false; corpo.AlvoForcado = null;
            corpo.vidaMax = fVelho.vidaMax; corpo.vida = Mathf.Max(1f, fVelho.vida);
            corpo.VoltarLocomocao();
            if (Grupo.Isca == (IAliado)corpo || Grupo.Isca == (IAliado)d) Grupo.Isca = null;

            // corpo do jogador: agora é a escolhida
            Ativo = novo;
            d.AssumirCorpo(aCorpo, mCorpo, novo == Quem.Dario ? _espadaDario : null, fNovo.vidaMax, fNovo.vida);
            AplicarAtributos(d);

            // a conversa da Celestina só funciona com ela no próprio corpo
            foreach (var c in _corpos) if (c) { var conv = c.GetComponent<Conversavel>(); if (conv) conv.enabled = c.quem == c.quemOriginal; }

            if (!forcar)
            {
                Efeitos.Brilho(d.transform.position + Vector3.up, CorDe(novo));
                Efeitos.Brilho(corpo.transform.position + Vector3.up, CorDe(velho));
                Som.Tocar("ui_seleciona", 0.8f);
            }
            Trocou?.Invoke();
            return true;
        }

        static Companheira.Papel PapelDe(Quem q) => q switch
        {
            Quem.Celestina => Companheira.Papel.Curandeira,
            Quem.Lira => Companheira.Papel.Maga,
            Quem.Hilda => Companheira.Papel.Tanque,
            _ => Companheira.Papel.Aventureiro,
        };

        public static Color CorDe(Quem q) => q switch
        {
            Quem.Celestina => new Color(0.95f, 0.76f, 0.84f),
            Quem.Lira => new Color(0.8f, 0.74f, 0.97f),
            Quem.Hilda => new Color(0.66f, 0.86f, 0.81f),
            _ => new Color(1f, 0.85f, 0.64f),
        };

        /// <summary>Força de golpe e resistência de cada uma quando o jogador está com ela.</summary>
        static void AplicarAtributos(Dario d)
        {
            d.multDano = Ativo switch { Quem.Celestina => 0.65f, Quem.Lira => 0.55f, Quem.Hilda => 1.15f, _ => 1f };
            d.fatorDanoRecebido = Ativo switch { Quem.Celestina => 1f, Quem.Lira => 1.1f, Quem.Hilda => 0.6f, _ => 1f };
            d.usaRastro = Ativo == Quem.Dario;
        }

        /// <summary>O jogador caiu com uma companheira: ela fica tonta e o controle volta para o Dario. True se tratou.</summary>
        public static bool AoCair()
        {
            if (Atual == null || Ativo == Quem.Dario) return false;
            var f = Fichas[(int)Ativo];
            f.caida = 25f;
            var quem = Ativo;
            var d = Dario.Atual;
            Atual.TrocarPara(Quem.Dario, true);
            var c = CorpoIA(quem);
            if (c) c.vida = c.vidaMax * 0.3f;
            Grupo.Atual?.Falar(NOMES[(int)quem], quem switch
            {
                Quem.Celestina => "Ai! Isso vai custar uma consulta... pra mim mesma.",
                Quem.Lira => "(Lira cai de bunda e faz um X com os braços)",
                _ => "Zzz... só um cochilo rápido...",
            });
            Jogo.Aviso($"{NOMES[(int)quem]} ficou tonta. Dario de volta!");
            return true;
        }

        /// <summary>Pousada / novo dia: todo mundo com vida cheia e ninguém tonto.</summary>
        public static void Descansar()
        {
            for (int i = 0; i < 4; i++) { Fichas[i].caida = 0f; System.Array.Clear(Fichas[i].recarga, 0, 4); }
            if (Atual == null || Atual._corpos == null) return;
            foreach (var c in Atual._corpos) if (c) c.vida = c.vidaMax;
            Dario.Atual?.Curar(99999f);
        }

        /// <summary>Subiu de nível: todo mundo ganha vida máxima nova (e cura).</summary>
        public static void SubiuNivel()
        {
            AtualizarVidaMax();
            if (Atual == null || Atual._corpos == null) return;
            foreach (var c in Atual._corpos) if (c) { c.vidaMax = Fichas[(int)c.quem].vidaMax; c.vida = c.vidaMax; }
            var d = Dario.Atual;
            if (d) { d.vidaMax = Fichas[(int)Ativo].vidaMax; d.Curar(9999f); }
        }
    }
}
