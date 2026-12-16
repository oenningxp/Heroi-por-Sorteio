using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi
{
    /// <summary>
    /// Grama densa por GPU instancing (RenderMeshInstanced): lâminas espalhadas sobre o chão, desenhadas só perto
    /// da câmera em blocos, com degradê de cor e vento no shader Heroi/Grama.
    /// </summary>
    public class Grama : MonoBehaviour
    {
        public Material material;
        public Collider chao;
        public Vector2 area = new(220, 220);
        public float densidade = 7f;           // lâminas por m²
        public float distancia = 55f;          // até onde desenha
        public float tamBloco = 16f;
        [Range(0, 1)] public float qualidade = 1f;
        public Texture2D mascara;              // R = onde pode ter grama (opcional)
        public List<Vector4> zonasSemGrama = new();  // x,z = centro, w = raio (praça, estrada…)

        Mesh _lamina;
        readonly List<Bloco> _blocos = new();
        RenderParams _rp;

        class Bloco { public Vector3 centro; public Matrix4x4[] matrizes; }

        void Start()
        {
            _lamina = CriarLamina();
            _rp = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
            Espalhar();
        }

        static Mesh CriarLamina()
        {
            // 3 segmentos que afinam até a ponta; uv.y = altura (0 raiz, 1 ponta)
            var m = new Mesh { name = "Lamina" };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float[] h = { 0f, 0.35f, 0.7f, 1f }; float[] w = { 0.035f, 0.03f, 0.018f, 0f };
            for (int i = 0; i < 4; i++)
            {
                float curva = h[i] * h[i] * 0.12f;
                v.Add(new Vector3(-w[i], h[i], curva)); uv.Add(new Vector2(0, h[i]));
                v.Add(new Vector3(w[i], h[i], curva)); uv.Add(new Vector2(1, h[i]));
            }
            for (int i = 0; i < 3; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.up * 0.5f, Vector3.one * 2f);
            return m;
        }

        // blocos gerados sob demanda perto da câmera (o mundo é grande demais para espalhar tudo no começo)
        readonly Dictionary<Vector2Int, Bloco> _mapa = new();
        readonly Queue<Vector2Int> _fila = new();
        readonly HashSet<Vector2Int> _naFila = new();

        void Espalhar() { }

        Bloco Gerar(Vector2Int k)
        {
            var rng = new System.Random(k.x * 73856093 ^ k.y * 19349663);
            int porBloco = Mathf.RoundToInt(tamBloco * tamBloco * densidade);
            var lista = new List<Matrix4x4>(porBloco);
            Vector3 b0 = new(k.x * tamBloco, 0, k.y * tamBloco);
            for (int i = 0; i < porBloco; i++)
            {
                float x = b0.x + (float)rng.NextDouble() * tamBloco;
                float z = b0.z + (float)rng.NextDouble() * tamBloco;
                if (Bloqueado(x, z) || Terreno.SemGrama(x, z)) continue;
                // altura e inclinação direto da forma do mundo (o chão agora é feito de vários pedaços)
                float h = Terreno.Altura(x, z);
                float hx = Terreno.Altura(x + 0.8f, z) - h, hz = Terreno.Altura(x, z + 0.8f) - h;
                if (hx * hx + hz * hz > 0.8f * 0.8f * 0.78f) continue;   // ~ normal.y < 0.75
                var hit = new { point = new Vector3(x, h, z) };
                float alt = 0.28f + (float)rng.NextDouble() * 0.32f;
                float larg = 0.8f + (float)rng.NextDouble() * 0.6f;
                var rot = Quaternion.Euler((float)rng.NextDouble() * 16f - 8f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 16f - 8f);
                lista.Add(Matrix4x4.TRS(hit.point - Vector3.up * 0.03f, rot, new Vector3(larg, alt, larg)));
            }
            return new Bloco { centro = b0 + new Vector3(tamBloco, 0, tamBloco) * 0.5f, matrizes = lista.ToArray() };
        }

        void Pedir(Vector3 c)
        {
            int r = Mathf.CeilToInt(distancia / tamBloco);
            int cx = Mathf.FloorToInt(c.x / tamBloco), cz = Mathf.FloorToInt(c.z / tamBloco);
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    var k = new Vector2Int(cx + dx, cz + dz);
                    if (_mapa.ContainsKey(k) || _naFila.Contains(k)) continue;
                    Vector3 centro = new((k.x + 0.5f) * tamBloco, 0, (k.y + 0.5f) * tamBloco);
                    if ((centro - new Vector3(c.x, 0, c.z)).sqrMagnitude > (distancia + tamBloco) * (distancia + tamBloco)) continue;
                    _fila.Enqueue(k); _naFila.Add(k);
                }
            // gera poucos blocos por quadro para não travar
            int orcamento = _mapa.Count < 8 ? 64 : 3;
            while (_fila.Count > 0 && orcamento-- > 0)
            {
                var k = _fila.Dequeue(); _naFila.Remove(k);
                _mapa[k] = Gerar(k);
            }
            // esquece blocos muito longe
            if (_mapa.Count > 900)
            {
                var longe = new List<Vector2Int>();
                foreach (var kv in _mapa) if ((kv.Value.centro - c).sqrMagnitude > 4f * distancia * distancia) longe.Add(kv.Key);
                foreach (var k in longe) _mapa.Remove(k);
            }
        }

        // clareiras pequenas em volta de plantas colhíveis e baús (grade de 0,5 m), para a grama não esconder
        static readonly HashSet<long> _clareiras = new();
        static long Celula(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        public static void Clareira(Vector3 p, float raio)
        {
            int r = Mathf.CeilToInt(raio * 2f), cx = Mathf.FloorToInt(p.x * 2f), cz = Mathf.FloorToInt(p.z * 2f);
            for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) if (i * i + j * j <= r * r) _clareiras.Add(Celula(cx + i, cz + j));
        }

        bool Bloqueado(float x, float z)
        {
            if (_clareiras.Count > 0 && _clareiras.Contains(Celula(Mathf.FloorToInt(x * 2f), Mathf.FloorToInt(z * 2f)))) return true;
            foreach (var zz in zonasSemGrama)
            {
                float dx = x - zz.x, dz = z - zz.z;
                if (zz.y > 0f)
                {
                    // retângulo: y = meia largura em x, w = meio comprimento em z
                    if (Mathf.Abs(dx) < zz.y && Mathf.Abs(dz) < zz.w) return true;
                }
                else if (dx * dx + dz * dz < zz.w * zz.w) return true;
            }
            return false;
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || material == null) return;
            Vector3 c = cam.transform.position;
            Pedir(c);
            float d2 = distancia * distancia;
            foreach (var b in _mapa.Values)
            {
                float dx = b.centro.x - c.x, dz = b.centro.z - c.z;
                float dd = dx * dx + dz * dz;
                if (dd > d2) continue;
                // de longe desenha só parte das lâminas
                float k = Mathf.Clamp01(1.25f - Mathf.Sqrt(dd) / distancia) * qualidade;
                int n = Mathf.Clamp(Mathf.RoundToInt(b.matrizes.Length * k), 0, b.matrizes.Length);
                for (int i = 0; i < n; i += 1023)
                    Graphics.RenderMeshInstanced(_rp, _lamina, 0, b.matrizes, Mathf.Min(1023, n - i), i);
            }
        }
    }
}
