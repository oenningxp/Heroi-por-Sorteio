using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Progresso do jogo: etapa da história, missões, nível/XP, moedas, poções, estátuas ativadas e posição.
    /// Salva em JSON (Application.persistentDataPath/save0.json) nos marcos da história e a cada minuto.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class Progresso : MonoBehaviour
    {
        [System.Serializable]
        public class Missao
        {
            public string id, titulo, texto;
            public bool principal, feita;
            public Vector3 alvo; public bool temAlvo;
        }

        [System.Serializable]
        class Dados
        {
            public int etapa, moedas, xp, nivel = 4, pocoes;
            public float vida = -1f;
            public Vector3 pos; public bool temPos;
            public List<string> flags = new();
            public List<string> estatuas = new();
            public List<Missao> missoes = new();
            public bool magiaUsada;
            public List<string> mochila = new();
            public string explorado = "";
            public float hora = 9f;
            public string prato = ""; public float pratoResta;
        }

        public static Progresso Atual { get; private set; }
        public static int Etapa;
        /// <summary>
        /// Etapa para comparar com maior/menor. As subetapas do prólogo (51, 61, 81 e 91) valem 5, 6, 8 e 9: comparadas direto,
        /// passavam de 20 e o jogo achava que o capítulo 1 já tinha acabado (capítulos, feras e eventos no meio do prólogo).
        /// </summary>
        public static int Fase => Etapa > 50 ? Etapa / 10 : Etapa;
        public static int Pocoes;
        public static readonly HashSet<string> Flags = new();
        public static readonly HashSet<string> Estatuas = new();
        public static readonly List<Missao> Missoes = new();
        public static event System.Action Mudou;

        /// <summary>Objetivo atual (estrela na tela e no minimapa).</summary>
        public static string ObjetivoTexto = "";
        public static Vector3? ObjetivoPos;

        static string Caminho => Path.Combine(Application.persistentDataPath, NomeDoSave);

        /// <summary>
        /// Nome do arquivo do save. Os testes usam outro arquivo (no Editor: SessionState "Heroi.SaveTeste";
        /// no jogo pronto: linha de comando -save nome) para nunca mexer no save de quem joga.
        /// </summary>
        public static string NomeDoSave
        {
            get
            {
#if UNITY_EDITOR
                string t = UnityEditor.SessionState.GetString("Heroi.SaveTeste", "");
                if (!string.IsNullOrEmpty(t)) return t;
#endif
                string a = Argumento("-save");
                return string.IsNullOrEmpty(a) ? "save0.json" : "save_" + a + ".json";
            }
        }

        /// <summary>Valor de um argumento da linha de comando (null se não veio).</summary>
        public static string Argumento(string nome)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++) if (a[i] == nome) return i + 1 < a.Length ? a[i + 1] : "";
            return null;
        }
        /// <summary>Enquanto a história segura o herói num lugar de onde não se sai andando (o convés de um navio), o save guarda este ponto.</summary>
        public static Vector3? PontoDeVolta;
        /// <summary>Motivo para a viagem rápida esperar ("" = pode viajar).</summary>
        public static string SemViagem = "";
        static Vector3? _ultimaRua;   // último lugar seco fora das casas: é o que vai para o save de quem fecha o jogo lá dentro, nadando ou no ar

        float _tSalvar = 60f;
        bool _carregou;
        Vector3? _posCarregada;
        float _vidaCarregada = -1f;
        bool _nevoaAntiga;

        void Awake()
        {
            Atual = this;
            Etapa = 0; Pocoes = 0; Flags.Clear(); Estatuas.Clear(); Missoes.Clear(); SecundariaId = "";
            ObjetivoTexto = ""; ObjetivoPos = null; PontoDeVolta = null; SemViagem = ""; _ultimaRua = null;
            Mochila.Limpar();
            Exploracao.Limpar();
            Carregar();
            Equipamento.Reler(); Habilidades.Reler();
        }

        public static bool TemSave => File.Exists(Caminho);

        // o save guarda o texto das missões: os de saves antigos ganham a tecla, os nomes dos reinos e a direção que valem hoje
        static readonly (string antes, string hoje)[] TROCAS =
        {
            ("aperte E nelas", "aperte F nelas"), ("oeste de Brumavale", "leste de Brumavale"),
            ("de Porto dos Mares", "das Marés de Coral"), ("em Porto dos Mares", "nas Marés de Coral"), ("Porto dos Mares", "as Marés de Coral"),
            ("dos Picos Altos", "do Vale Rubro"), ("nos Picos Altos", "no Vale Rubro"), ("os Picos Altos", "o Vale Rubro"), ("Picos Altos", "o Vale Rubro"),
            ("do Reino Rubro", "dos Picos de Cinza"), ("no Reino Rubro", "nos Picos de Cinza"), ("o Reino Rubro", "os Picos de Cinza"), ("Reino Rubro", "os Picos de Cinza"),
            ("Reino do Bosque", "Bosque Sussurrante"), ("Reino do Gelo", "Gelo-Eterno"),
        };
        static string TextoDeHoje(string s) { if (!string.IsNullOrEmpty(s)) foreach (var (antes, hoje) in TROCAS) s = s.Replace(antes, hoje); return s; }

        void Carregar()
        {
            // o arquivo do jogo e, se ele estiver estragado, a cópia anterior (.bak)
            foreach (var arq in new[] { Caminho, Caminho + ".bak" })
            {
                if (!File.Exists(arq)) { if (arq == Caminho) return; continue; }   // sem save: jogo novo (não ressuscita uma cópia velha)
                if (Ler(arq)) return;
                Etapa = 0; Pocoes = 0; Flags.Clear(); Estatuas.Clear(); Missoes.Clear(); Mochila.Limpar(); Exploracao.Limpar(); _posCarregada = null;
            }
        }

        bool Ler(string arq)
        {
            try
            {
                var d = JsonUtility.FromJson<Dados>(File.ReadAllText(arq));
                if (d == null) return false;
                Etapa = d.etapa; Pocoes = d.pocoes;
                Jogo.Moedas = d.moedas; Jogo.Xp = d.xp; Jogo.Nivel = Mathf.Max(1, d.nivel);
                foreach (var f in d.flags) Flags.Add(f);
                Flags.Remove("_magia_usada");   // saves antigos guardavam isto para sempre: a Lira ficava sem a suprema mesmo depois de descansar
                foreach (var e in d.estatuas) Estatuas.Add(e);
                Missoes.AddRange(d.missoes);
                foreach (var m in Missoes) { m.titulo = TextoDeHoje(m.titulo); m.texto = TextoDeHoje(m.texto); }
                if (d.temPos) _posCarregada = d.pos;
                _vidaCarregada = d.vida;
                if (d.magiaUsada) Flags.Add("_magia_usada");
                Mochila.Carregar(d.mochila);
                Exploracao.Carregar(d.explorado);
                Clima.Hora = d.hora;
                Culinaria.Restaurar(d.prato, d.pratoResta);
                // save antigo sem névoa: descobre o que já foi visitado (estátuas ativas e onde ele está)
                if (Exploracao.Descobertas == 0)
                {
                    _nevoaAntiga = true;
                    if (d.temPos) Exploracao.Marcar(d.pos, 200f);
                    Exploracao.Marcar(Vector3.zero, 220f);
                }
                _carregou = true;
                foreach (var m in Missoes) if (!m.principal && !m.feita) SecundariaId = m.id;   // volta a acompanhar a última em aberto
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[Heroi] Save com problema (" + Path.GetFileName(arq) + "): " + e.Message); return false; }
        }

        void Start()
        {
            var dario = Dario.Atual;
            if (dario)
            {
                dario.nivel = Jogo.Nivel;
                dario.vidaMax = VidaDoNivel(Jogo.Nivel);
                dario.vida = _vidaCarregada > 0f ? Mathf.Min(_vidaCarregada, dario.vidaMax) : dario.vidaMax;
                dario.Curar(0f);
                if (_carregou && _posCarregada.HasValue && Etapa > 0) dario.Teleportar(_posCarregada.Value);
            }
            Jogo.GanharMoedas(0);
            AtualizarExplorar();
            if (_nevoaAntiga) foreach (var e in Estatua.Todas) if (Estatuas.Contains(e.id)) Exploracao.Marcar(e.transform.position, 220f);
            Mudou?.Invoke();
        }

        void Update()
        {
            var her = Dario.Atual;
            if (her && her.NoSeco && !Terreno.EhInterior(her.transform.position)) _ultimaRua = her.transform.position;
            _tSalvar -= Time.unscaledDeltaTime;
            if (_tSalvar <= 0f) { _tSalvar = 60f; if (!Jogo.EmDialogo && !Jogo.EmCena && Etapa > 0) Salvar(); }
            Controles.Garantir();
            if (Controles.Pocao.WasPressedThisFrame() && !Jogo.EmDialogo && !Jogo.Pausado) BeberPocao();
        }

        /// <summary>Chegada por estátua, porta ou missão: o lugar novo já vale para o save (sem esperar o herói pisar).</summary>
        public static void GuardarLugar(Vector3 p) { if (!Terreno.EhInterior(p)) _ultimaRua = p; }

        public static float VidaDoNivel(int n) => 140f + 15f * n;
        public static int XpParaSubir(int n) => 60 + 30 * n;

        public static void GanharXp(int q)
        {
            Jogo.Xp += q;
            while (Jogo.Xp >= XpParaSubir(Jogo.Nivel))
            {
                Jogo.Xp -= XpParaSubir(Jogo.Nivel);
                Jogo.Nivel++;
                var d = Dario.Atual;
                if (d) { d.nivel = Jogo.Nivel; if (Troca.Atual) Troca.SubiuNivel(); else { d.vidaMax = VidaDoNivel(Jogo.Nivel); d.Curar(9999f); } }
                Jogo.Aviso($"Nível {Jogo.Nivel}! +2 pontos de habilidade");
                Som.Tocar("nivel", 0.9f);
            }
            Mudou?.Invoke();
        }

        public static void DarPocoes(int q) { Pocoes += q; Jogo.Aviso($"+{q} " + (q > 1 ? "poções" : "poção")); Mudou?.Invoke(); }

        public static void BeberPocao()
        {
            var d = Dario.Atual;
            if (d == null || d.Morto) return;
            if (Pocoes <= 0) { Jogo.Aviso("Sem poções"); return; }
            if (d.vida >= d.vidaMax) { Jogo.Aviso("Vida cheia"); return; }
            Pocoes--;
            d.Curar(80f + 6f * Jogo.Nivel);
            Efeitos.Cura(d.transform.position);
            Som.Tocar("cura", 0.8f);
            Mudou?.Invoke();
        }

        // ------------------------------------------------------------ missões

        public static Missao NovaMissao(string id, string titulo, string texto, bool principal, Vector3? alvo = null)
        {
            var m = Missoes.Find(x => x.id == id);
            if (m == null) { m = new Missao { id = id }; Missoes.Add(m); if (!principal) Jogo.Aviso("Nova missão: " + titulo); }
            m.titulo = titulo; m.texto = texto; m.principal = principal; m.feita = false;
            m.temAlvo = alvo.HasValue; m.alvo = alvo ?? Vector3.zero;
            if (principal) Objetivo(titulo, texto, alvo); else SecundariaId = id;
            Mudou?.Invoke();
            return m;
        }

        // ------------------------------------------------------------ secundária acompanhada (segunda estrela na tela)

        /// <summary>Missão secundária que a tela acompanha: a última em que o jogador mexeu ou a escolhida no diário.</summary>
        public static string SecundariaId = "";
        public static Missao SecundariaAtual => string.IsNullOrEmpty(SecundariaId) ? null : Missoes.Find(m => m.id == SecundariaId && !m.feita);

        /// <summary>Atualiza o texto e o lugar de uma secundária em andamento.</summary>
        public static void Acompanhar(string id, string texto, Vector3? alvo)
        {
            var m = Missoes.Find(x => x.id == id); if (m == null || m.feita) return;
            bool igual = m.texto == texto && m.temAlvo == alvo.HasValue && (!alvo.HasValue || (m.alvo - alvo.Value).sqrMagnitude < 1f) && SecundariaId == id;
            m.texto = texto; m.temAlvo = alvo.HasValue; m.alvo = alvo ?? Vector3.zero; SecundariaId = id;
            if (!igual) Mudou?.Invoke();
        }

        const int ESTATUAS_EXPLORAR = 3;
        /// <summary>A missão que ensina a viajar: termina quando três estátuas estão ativas.</summary>
        public static void AtualizarExplorar()
        {
            var m = Missoes.Find(x => x.id == "explorar"); if (m == null || m.feita) return;
            if (Estatuas.Count >= ESTATUAS_EXPLORAR) { Concluir("explorar"); return; }
            m.texto = $"Passe perto das estátuas de viagem para ativar ({Estatuas.Count}/{ESTATUAS_EXPLORAR}). Com {Controles.Rotulo("Interagir")} nelas, ou pelo mapa ({Controles.Rotulo("Mapa")}), você viaja na hora.";
            Mudou?.Invoke();
        }

        public static void Concluir(string id)
        {
            var m = Missoes.Find(x => x.id == id);
            if (m == null || m.feita) return;
            m.feita = true;
            if (!m.principal) Jogo.Aviso("Missão concluída: " + m.titulo);
            Mudou?.Invoke();
        }

        /// <summary>Muda o objetivo principal (texto na HUD + estrela).</summary>
        public static void Objetivo(string titulo, string texto, Vector3? alvo)
        {
            ObjetivoTexto = texto; ObjetivoPos = alvo;
            Hud.Atual?.Missao(titulo, texto);
            var m = Missoes.Find(x => x.principal && !x.feita);
            if (m != null) { m.titulo = titulo; m.texto = texto; m.temAlvo = alvo.HasValue; m.alvo = alvo ?? Vector3.zero; }
            Mudou?.Invoke();
        }

        // ------------------------------------------------------------ salvar

        public static void Salvar()
        {
            var d = new Dados
            {
                etapa = Etapa, moedas = Jogo.Moedas, xp = Jogo.Xp, nivel = Jogo.Nivel, pocoes = Pocoes,
                flags = SemTemporarias(), estatuas = new List<string>(Estatuas), missoes = new List<Missao>(Missoes),
                magiaUsada = Grupo.Atual && Grupo.Atual.magia == Grupo.Magia.Usada,
                mochila = Mochila.Serializar(),
                explorado = Exploracao.Serializar(),
                hora = Clima.Hora,
                prato = Culinaria.Ativo != null ? Culinaria.Ativo.id : "", pratoResta = Culinaria.Resta,
            };
            var dario = Dario.Atual;
            if (dario)
            {
                // dentro de casa vale a rua em frente; nadando, a margem de onde saiu; no meio do mar, o cais
                Vector3? p = PontoDeVolta ?? _ultimaRua ?? (Terreno.EhInterior(dario.transform.position) ? (Vector3?)null : dario.transform.position);
                if (p.HasValue) { d.pos = p.Value + Vector3.up * 0.2f; d.temPos = true; }
                d.vida = Troca.VidaDoDario();
            }
            try
            {
                // grava num arquivo ao lado e só então troca: se o PC desligar no meio, o save anterior continua inteiro
                string tmp = Caminho + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(Caminho)) File.Replace(tmp, Caminho, Caminho + ".bak"); else File.Move(tmp, Caminho);
            }
            catch (System.Exception e) { Debug.LogWarning("[Heroi] Não deu para salvar: " + e.Message); }
        }

        /// <summary>As marcas que vão para o arquivo (as que começam com "_" só valem na sessão).</summary>
        static List<string> SemTemporarias() { var l = new List<string>(); foreach (var f in Flags) if (!f.StartsWith("_")) l.Add(f); return l; }

        public static void ApagarSave()
        {
            try { if (File.Exists(Caminho)) File.Delete(Caminho); }
            catch (System.Exception e) { Debug.LogWarning("[Heroi] Não deu para apagar o save: " + e.Message); }
        }

        void OnApplicationQuit() { if (Etapa > 0) Salvar(); }
    }
}
