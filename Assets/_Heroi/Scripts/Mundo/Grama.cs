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

        void Espalhar()
        {
            var rng = new System.Random(1234);
            Vector3 o = transform.position - new Vector3(area.x, 0, area.y) * 0.5f;
            int nx = Mathf.CeilToInt(area.x / tamBloco), nz = Mathf.CeilToInt(area.y / tamBloco);
            int porBloco = Mathf.RoundToInt(tamBloco * tamBloco * densidade);
            var lista = new List<Matrix4x4>(porBloco);
            for (int bx = 0; bx < nx; bx++)
                for (int bz = 0; bz < nz; bz++)
                {
                    lista.Clear();
                    Vector3 b0 = o + new Vector3(bx * tamBloco, 0, bz * tamBloco);
                    for (int i = 0; i < porBloco; i++)
                    {
                        float x = b0.x + (float)rng.NextDouble() * tamBloco;
                        float z = b0.z + (float)rng.NextDouble() * tamBloco;
                        if (Bloqueado(x, z)) continue;
                        if (!chao.Raycast(new Ray(new Vector3(x, 200f, z), Vector3.down), out var hit, 400f)) continue;
                        if (hit.normal.y < 0.75f) continue;
                        float alt = 0.28f + (float)rng.NextDouble() * 0.32f;
                        float larg = 0.8f + (float)rng.NextDouble() * 0.6f;
                        var rot = Quaternion.Euler((float)rng.NextDouble() * 16f - 8f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 16f - 8f);
                        lista.Add(Matrix4x4.TRS(hit.point - Vector3.up * 0.03f, rot, new Vector3(larg, alt, larg)));
                    }
                    if (lista.Count > 0) _blocos.Add(new Bloco { centro = b0 + new Vector3(tamBloco, 0, tamBloco) * 0.5f, matrizes = lista.ToArray() });
                }
        }

        bool Bloqueado(float x, float z)
        {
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
            float d2 = distancia * distancia;
            foreach (var b in _blocos)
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
