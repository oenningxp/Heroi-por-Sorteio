using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Baú do mundo aberto: abre uma vez só (salvo nas flags "bau_id"). Comum, Precioso, Esplêndido ou Guardado
    /// (o guardado chama um bando quando o herói chega e só abre depois de derrotá-lo).
    /// </summary>
    public class Bau : MonoBehaviour, Coleta.IColetavel
    {
        public enum Tipo { Comum, Precioso, Esplendido, Guardado }

        public string id;
        public Tipo tipo;
        public string regiao = "pedraluz";
        public int nivel;                 // nível do reino (mais moedas)
        public Transform tampa;
        public Light luz;                 // brilho do esplêndido (liga só perto)
        public GameObject[] guardas;      // prefabs do bando (Guardado)
        [System.NonSerialized] public bool trancado;      // desafio (tochas) ainda não resolvido
        [System.NonSerialized] public string dica = "";

        public static readonly List<Bau> Todos = new();
        readonly List<Inimigo> _vivos = new();
        bool _aberto, _bandoChamado, _livre;
        Quaternion _tampa0;   // tampa fechada, relativa ao baú

        /// <summary>Gira a tampa em volta do eixo X do baú (dobradiça atrás; frente em +Z sobe).</summary>
        void Tampa(float angulo)
        {
            if (tampa) tampa.rotation = transform.rotation * Quaternion.AngleAxis(-angulo, Vector3.right) * _tampa0;
        }

        public bool Aberto => _aberto;
        public Vector3 Posicao => transform.position;
        public float Raio => 2.4f;
        public bool Disponivel => !_aberto;
        public string Acao => trancado ? "Baú selado: " + dica : tipo == Tipo.Guardado && !_livre ? "Derrote os guardas do baú" : "Abrir baú " + NomeTipo(tipo).ToLowerInvariant();

        public static string NomeTipo(Tipo t) => t switch { Tipo.Precioso => "Precioso", Tipo.Esplendido => "Esplêndido", Tipo.Guardado => "Guardado", _ => "Comum" };

        void Awake() { Todos.Add(this); Grama.Clareira(transform.position, 1.1f); }
        void OnDestroy() { Todos.Remove(this); Coleta.Remover(this); }

        void Start()
        {
            if (tampa) _tampa0 = Quaternion.Inverse(transform.rotation) * tampa.rotation;
            _aberto = Progresso.Flags.Contains("bau_" + id);
            if (_aberto) { Tampa(105f); if (luz) luz.enabled = false; enabled = false; return; }
            _livre = tipo != Tipo.Guardado;
            Coleta.Registrar(this);
        }

        void Update()
        {
            var d = Dario.Atual; if (!d) return;
            float dist2 = (d.transform.position - transform.position).sqrMagnitude;
            if (luz) luz.enabled = dist2 < 70f * 70f;
            if (tipo != Tipo.Guardado || _livre) return;
            _vivos.RemoveAll(e => e == null || !e.Vivo);
            if (!_bandoChamado && dist2 < 32f * 32f && Progresso.Fase >= 10) ChamarBando();
            else if (_bandoChamado && _vivos.Count == 0) { _livre = true; Jogo.Aviso("Os guardas caíram. O baú está livre!"); Som.Tocar("ui_confirma", 0.7f); }
            else if (_bandoChamado && dist2 > 120f * 120f)
            {
                foreach (var e in _vivos) if (e) Destroy(e.gameObject);
                _vivos.Clear(); _bandoChamado = false;
            }
        }

        void ChamarBando()
        {
            if (guardas == null || guardas.Length == 0) { _livre = true; return; }
            _bandoChamado = true;
            int n = 3 + nivel / 3;
            for (int i = 0; i < n; i++)
            {
                var pf = guardas[i % guardas.Length]; if (!pf) continue;
                float a = i * Mathf.PI * 2f / n;
                float x = transform.position.x + Mathf.Cos(a) * 5f, z = transform.position.z + Mathf.Sin(a) * 5f;
                var go = Instantiate(pf, new Vector3(x, Terreno.Altura(x, z) + 0.4f, z), Quaternion.Euler(0, Random.value * 360f, 0));
                go.SetActive(true);
                var e = go.GetComponent<Inimigo>();
                if (e) { e.Fortalecer(nivel + 1); _vivos.Add(e); }
            }
            Jogo.Aviso("Um baú guardado! Derrote o bando.");
        }

        public void Coletar()
        {
            if (_aberto) return;
            if (trancado) { Jogo.Aviso("Selado! " + dica); return; }
            if (!_livre) { Jogo.Aviso("Ainda tem guardas por perto!"); return; }
            _aberto = true;
            Progresso.Flags.Add("bau_" + id);
            Coleta.Remover(this);
            StartCoroutine(Abrir());
        }

        IEnumerator Abrir()
        {
            Som.Tocar("porta", 0.8f, transform.position);
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                Tampa(Mathf.Lerp(0f, 105f, 1f - Mathf.Pow(1f - t / 0.55f, 3f)));
                yield return null;
            }
            var cor = tipo == Tipo.Esplendido ? new Color(1f, 0.8f, 0.3f) : tipo == Tipo.Comum ? new Color(1f, 0.92f, 0.7f) : new Color(0.7f, 0.75f, 1f);
            Efeitos.Brilho(transform.position + Vector3.up * 0.9f, cor);
            if (luz) luz.enabled = false;
            yield return Saque();
            int total = 0, abertos = 0;
            foreach (var b in Todos) if (b.regiao == regiao) { total++; if (b._aberto) abertos++; }
            var r = Terreno.RegiaoPorId(regiao);
            Jogo.Aviso($"Baús {(r != null ? r.De : "de " + regiao)}: {abertos}/{total}");
            Progresso.Salvar();
        }

        IEnumerator Saque()
        {
            var plantas = Coleta.PlantasDe(regiao);
            var pos = transform.position + Vector3.up * 0.6f;
            float k = 1f + 0.25f * nivel;
            var l = new List<System.Action>();
            int moedas = tipo switch
            {
                Tipo.Comum => Random.Range(15, 41),
                Tipo.Precioso => Random.Range(50, 91),
                Tipo.Guardado => Random.Range(60, 111),
                _ => Random.Range(150, 251),
            };
            moedas = Mathf.RoundToInt(moedas * k);
            l.Add(() => { Jogo.GanharMoedas(moedas); Som.Tocar("moedas", 0.8f); Hud.Atual?.Numero(pos + Vector3.up * 0.8f, $"+{moedas} moedas", new Color(1f, 0.86f, 0.4f), true); });
            int nPl = tipo switch { Tipo.Comum => Random.Range(2, 4), Tipo.Esplendido => 4, _ => Random.Range(3, 6) };
            var dadas = new Dictionary<string, int>();
            for (int i = 0; i < nPl; i++) { var p = plantas[Random.Range(0, plantas.Length)]; dadas[p] = (dadas.TryGetValue(p, out int x) ? x : 0) + 1; }
            foreach (var kv in dadas) { var id = kv.Key; int n = kv.Value; l.Add(() => Mochila.Dar(id, n, pos)); }
            int frag = tipo switch { Tipo.Comum => Random.value < 0.5f ? Random.Range(1, 3) : 0, Tipo.Esplendido => 4, _ => Random.Range(2, 4) };
            if (frag > 0) l.Add(() => Mochila.Dar("fragmento_estelar", frag, pos));
            int cris = tipo switch { Tipo.Comum => 0, Tipo.Precioso => Random.value < 0.6f ? 1 : 0, Tipo.Guardado => 1, _ => 2 };
            if (cris > 0) l.Add(() => Mochila.Dar("cristal_estelar", cris, pos));
            if (tipo == Tipo.Esplendido) l.Add(() => Mochila.Dar("pedra_ascensao", 1, pos));
            bool estrela = tipo == Tipo.Esplendido || (tipo == Tipo.Precioso && Random.value < 0.25f) || (tipo == Tipo.Guardado && Random.value < 0.4f);
            if (estrela) l.Add(() =>
            {
                Progresso.Flags.Add("ptextra:" + id);
                Hud.Atual?.Titulo("Estrela de Habilidade! +1 ponto", new Color(1f, 0.86f, 0.45f), 40, 1.6f);
                Som.Tocar("nivel", 0.7f);
            });
            foreach (var a in l) { a(); yield return new WaitForSeconds(0.28f); }
        }
    }
}
