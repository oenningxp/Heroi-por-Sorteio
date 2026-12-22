using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Gente de uma vila: quando o Dario chega perto, nascem figurantes (8 modelos base × 10 variações de cor) andando
    /// pela rua e pela praça, cada um com uma fala curta. Quando ele vai embora, somem (economiza).
    /// </summary>
    public class Povo : MonoBehaviour
    {
        [System.Serializable]
        public class Base { public GameObject prefab; public List<Material> variantes = new(); }

        public List<Base> bases = new();
        public string regiao = "";
        public float raioRua = 30f, raioPraca = 12f;
        public int quantidade = 16;
        public float distanciaAcordar = 150f;
        public List<Fala> falas = new();
        [Tooltip("Pontos fixos (barracas, portas): alguns figurantes ficam parados conversando ali.")]
        public List<Vector3> pontosParados = new();

        readonly List<GameObject> _vivos = new();
        bool _ativo;
        float _tChecar;
        static readonly List<Povo> _todos = new();

        void OnEnable() { _todos.Add(this); Viajar.Chegou += ChecarJa; }
        void OnDisable() { _todos.Remove(this); Viajar.Chegou -= ChecarJa; Limpar(); }

        /// <summary>Uma viagem acabou de levar o herói para outro lugar: confere já, com a tela ainda escura.</summary>
        void ChecarJa() => _tChecar = 0f;

        void Update()
        {
            _tChecar -= Time.unscaledDeltaTime;   // conta também na tela inicial: a vila já aparece cheia atrás do menu
            if (_tChecar > 0f) return;
            _tChecar = 0.7f;
            var d = Dario.Atual;
            if (d == null || bases.Count == 0) return;
            var a = d.transform.position; a.y = 0; var c = transform.position; c.y = 0;
            float dist = Vector3.Distance(a, c);
            int qtd = Mathf.RoundToInt(quantidade * Mathf.Lerp(0.5f, 1f, Graficos.QualidadeGente));
            if (!_ativo && dist < distanciaAcordar) { _ativo = true; Nascer(qtd); }
            else if (_ativo && dist > distanciaAcordar + 40f)
            {
                _ativo = false; _leva++;
                foreach (var g in _vivos) { var some = g; AosPoucos.Fazer(() => { if (some) Destroy(some); }); }   // um por vez, sem tranco
                _vivos.Clear();
            }
        }

        void Limpar()
        {
            _leva++;   // o que ainda estava na fila para nascer não nasce mais
            foreach (var g in _vivos) if (g) Destroy(g);
            _vivos.Clear();
        }

        int _leva;
        /// <summary>Um morador por vez, quando houver folga no quadro.</summary>
        void Agendar(System.Random rng, Vector3 p, float yaw, bool parado, string clipe)
        {
            int leva = _leva;
            AosPoucos.Fazer(() => { if (this && _ativo && leva == _leva) _vivos.Add(Criar(rng, p, yaw, parado, clipe)); });
        }

        void Nascer(int qtd)
        {
            var rng = new System.Random(regiao.GetHashCode());
            for (int i = 0; i < qtd; i++)
            {
                bool praca = i % 4 == 3;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = praca ? Mathf.Lerp(5f, raioPraca, (float)rng.NextDouble()) : raioRua + ((float)rng.NextDouble() - 0.5f) * 2.4f;
                var p = transform.position + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                Agendar(rng, p, (float)rng.NextDouble() * 360f, false, "");
            }
            // grupinhos conversando nos pontos fixos
            for (int i = 0; i < pontosParados.Count; i++)
            {
                var p = pontosParados[i];
                for (int k = 0; k < 2; k++)
                {
                    var off = new Vector3(k == 0 ? -0.6f : 0.6f, 0, 0);
                    Agendar(rng, p + off, k == 0 ? 90f : -90f, true, "Idle_Talking_Loop");
                }
            }
        }

        GameObject Criar(System.Random rng, Vector3 pos, float yaw, bool parado, string clipe)
        {
            var b = bases[rng.Next(bases.Count)];
            pos.y = Terreno.Altura(pos.x, pos.z);
            var go = Instantiate(b.prefab, pos, Quaternion.Euler(0, yaw, 0), transform);
            go.SetActive(true);
            var f = go.GetComponent<Figurante>();
            if (f)
            {
                f.centro = transform.position; f.raioRua = raioRua; f.raioPraca = raioPraca;
                f.parado = parado; f.clipeParado = clipe;
                f.vel = 1.05f + (float)rng.NextDouble() * 0.45f;
                if (b.variantes.Count > 0) f.Vestir(b.variantes[rng.Next(b.variantes.Count)]);
            }
            var conv = go.GetComponent<Conversavel>();
            if (conv) conv.girar = parado;   // quem passeia vira sozinho para onde anda (os dois giros juntos faziam o morador andar de lado)
            if (conv && falas.Count > 0)
            {
                var fala = falas[rng.Next(falas.Count)];
                conv.nome = fala.quem; conv.falas = new List<Fala> { fala };
            }
            return go;
        }

        /// <summary>Figurante solto (interiores, fila do cartório): escolhe base e cor por semente.</summary>
        public static GameObject Avulso(Vector3 pos, float yaw, int semente, string clipe, Transform pai)
        {
            Povo p = _todos.Count > 0 ? _todos[0] : null;
            if (p == null || p.bases.Count == 0) return null;
            var rng = new System.Random(semente);
            var b = p.bases[rng.Next(p.bases.Count)];
            var go = Instantiate(b.prefab, pos, Quaternion.Euler(0, yaw, 0), pai);
            go.SetActive(true);
            var f = go.GetComponent<Figurante>();
            if (f) { f.parado = true; f.clipeParado = clipe; if (b.variantes.Count > 0) f.Vestir(b.variantes[rng.Next(b.variantes.Count)]); }
            return go;
        }
    }
}
