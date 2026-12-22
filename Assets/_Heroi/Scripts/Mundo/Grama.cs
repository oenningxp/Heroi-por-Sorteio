using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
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

        /// <summary>Gramado aparado dentro de uma vila: grade de 0,5 m com o que está livre de calçamento, casa e objeto (o montador preenche).</summary>
        [System.Serializable] public class Gramado { public float x0, z0; public int lado; public byte[] livre; }
        public List<Gramado> gramados = new();
        public const float PASSO_GRAMADO = 0.5f;

        Mesh _lamina;
        RenderParams _rp;

        class Bloco { public Vector2Int k; public Vector3 centro; public float alto; public Matrix4x4[] matrizes; }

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

        // ------------------------------------------------------------ blocos em segundo plano
        // O mundo é grande demais para espalhar tudo no começo: cada bloco de 16 m nasce quando a câmera chega perto.
        // A conta (altura do chão, estrada, bioma) roda em tarefas fora do quadro principal: feita aqui ela custava
        // de 50 a 170 ms por bloco e derrubava o FPS por alguns segundos sempre que o herói mudava de lugar.
        readonly Dictionary<Vector2Int, Bloco> _mapa = new();
        readonly List<Vector2Int> _fila = new();
        readonly HashSet<Vector2Int> _pedidos = new();
        readonly ConcurrentQueue<Bloco> _prontos = new();
        readonly Plane[] _planos = new Plane[6];
        int _rodando, _maxTarefas;
        Vector2Int _celulaAtual = new(1 << 20, 0);   // longe de tudo: o primeiro quadro conta como viagem
        float _distPedida;

        public static Grama Atual { get; private set; }

        /// <summary>A grama em volta da câmera já nasceu? (as viagens esperam isto com a tela escura)</summary>
        public bool Pronta => _fila.Count == 0 && _rodando == 0 && _prontos.IsEmpty;

        void Espalhar()
        {
            Atual = this;
            _maxTarefas = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 4);
            Terreno.Altura(0f, 0f); Terreno.Relevo(0f, 0f);   // cria as tabelas do terreno antes das tarefas
        }

        /// <summary>Espalha as lâminas de um bloco. Roda fora do quadro principal: só contas, nada de objetos da Unity.</summary>
        Bloco Gerar(Vector2Int k)
        {
            var rng = new System.Random(k.x * 73856093 ^ k.y * 19349663);
            int porBloco = (int)(tamBloco * tamBloco * densidade + 0.5f);
            float bx = k.x * tamBloco, bz = k.y * tamBloco;

            // alturas na mesma grade da malha do chão: a lâmina nasce exatamente no chão que se vê
            float passo = Terreno.PassoChao(bx + tamBloco * 0.5f, bz + tamBloco * 0.5f);
            int gx0 = Mathf.FloorToInt((bx - Terreno.X0) / passo), gz0 = Mathf.FloorToInt((bz - Terreno.Z0) / passo);
            int n = Mathf.CeilToInt(tamBloco / passo) + 2;
            var alt = new float[n * n]; var livre = new float[n * n];
            float hMin = float.MaxValue, hMax = float.MinValue;
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    float x = Terreno.X0 + (gx0 + ix) * passo, z = Terreno.Z0 + (gz0 + iz) * passo;
                    float h = Terreno.Altura(x, z);
                    alt[iz * n + ix] = h;
                    livre[iz * n + ix] = Terreno.BiomaSemGrama(x, z) ? 0f : 1f;
                    if (h < hMin) hMin = h; if (h > hMax) hMax = h;
                }

            if (_rascunho == null || _rascunho.Length < porBloco) _rascunho = new Matrix4x4[porBloco];   // uma por tarefa, reaproveitada
            var lista = _rascunho; int feitas = 0;
            float meio = tamBloco * 0.5f, diag = tamBloco * 0.7072f;
            bool pertoEstrada = Terreno.DistEstrada(bx + meio, bz + meio) < 3.2f + diag;
            for (int i = 0; i < porBloco; i++)
            {
                float x = bx + (float)rng.NextDouble() * tamBloco, z = bz + (float)rng.NextDouble() * tamBloco;
                double sorteio = rng.NextDouble();
                float altura = 0.28f + (float)rng.NextDouble() * 0.32f, larg = 0.8f + (float)rng.NextDouble() * 0.6f;
                float ax = ((float)rng.NextDouble() * 16f - 8f) * Mathf.Deg2Rad, ay = (float)rng.NextDouble() * Mathf.PI * 2f, az = ((float)rng.NextDouble() * 16f - 8f) * Mathf.Deg2Rad;

                // célula da grade e triângulo (a malha do chão divide cada quadrado pela diagonal b–d)
                float fx = (x - Terreno.X0) / passo - gx0, fz = (z - Terreno.Z0) / passo - gz0;
                int cx = Mathf.Clamp((int)fx, 0, n - 2), cz = Mathf.Clamp((int)fz, 0, n - 2);
                fx -= cx; fz -= cz;
                int a = cz * n + cx, b = a + 1, d = a + n, e = d + 1;
                // transição de bioma: a grama rareia aos poucos em vez de acabar numa linha
                float vaga = Mathf.Lerp(Mathf.Lerp(livre[a], livre[b], fx), Mathf.Lerp(livre[d], livre[e], fx), fz);
                if (sorteio >= vaga) continue;
                float h, dx, dz;
                if (fx + fz <= 1f) { dx = alt[b] - alt[a]; dz = alt[d] - alt[a]; h = alt[a] + dx * fx + dz * fz; }
                else { dx = alt[e] - alt[d]; dz = alt[e] - alt[b]; h = alt[e] - dx * (1f - fx) - dz * (1f - fz); }
                bool vila = Terreno.LugarSemGrama(x, z);
                if (h > 40f || (h < 0.1f && !vila)) continue;   // beira d'água não tem grama (o chão das vilas é plano, na altura zero)
                dx /= passo; dz /= passo;
                if (dx * dx + dz * dz > 0.78f) continue;                          // barranco (~ normal.y < 0,75)
                if (vila) { if (!NoGramado(x, z)) continue; altura *= 0.52f; larg *= 0.9f; }
                if (Bloqueado(x, z)) continue;
                if (pertoEstrada && Terreno.DistEstrada(x, z) < 3.2f) continue;
                lista[feitas++] = Matriz(x, h - 0.03f, z, ax, ay, az, larg, altura);
            }
            var so = feitas == 0 ? System.Array.Empty<Matrix4x4>() : new Matrix4x4[feitas];
            System.Array.Copy(lista, so, feitas);
            return new Bloco { k = k, centro = new Vector3(bx + meio, (hMin + hMax) * 0.5f, bz + meio), alto = (hMax - hMin) * 0.5f + 1f, matrizes = so };
        }
        [System.ThreadStatic] static Matrix4x4[] _rascunho;

        /// <summary>Posição, giro (Z, X, Y) e escala numa matriz, sem chamar a Unity.</summary>
        static Matrix4x4 Matriz(float x, float y, float z, float ax, float ay, float az, float larg, float alto)
        {
            float sx = Mathf.Sin(ax), cx = Mathf.Cos(ax), sy = Mathf.Sin(ay), cy = Mathf.Cos(ay), sz = Mathf.Sin(az), cz = Mathf.Cos(az);
            var m = new Matrix4x4();
            m.m00 = (cy * cz + sy * sx * sz) * larg; m.m01 = (-cy * sz + sy * sx * cz) * alto; m.m02 = sy * cx * larg; m.m03 = x;
            m.m10 = cx * sz * larg; m.m11 = cx * cz * alto; m.m12 = -sx * larg; m.m13 = y;
            m.m20 = (-sy * cz + cy * sx * sz) * larg; m.m21 = (sy * sz + cy * sx * cz) * alto; m.m22 = cy * cx * larg; m.m23 = z;
            m.m33 = 1f;
            return m;
        }

        void Pedir(Vector3 c)
        {
            var celula = new Vector2Int(Mathf.FloorToInt(c.x / tamBloco), Mathf.FloorToInt(c.z / tamBloco));
            if (celula != _celulaAtual || _distPedida != distancia)
            {
                bool longe = Mathf.Abs(celula.x - _celulaAtual.x) > 6 || Mathf.Abs(celula.y - _celulaAtual.y) > 6;
                _celulaAtual = celula; _distPedida = distancia;
                // viajou: o que ainda não começou do lugar antigo não interessa mais
                if (longe) { foreach (var k in _fila) _pedidos.Remove(k); _fila.Clear(); }
                int r = Mathf.CeilToInt(distancia / tamBloco);
                float lim = (distancia + tamBloco) * (distancia + tamBloco);
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        var k = new Vector2Int(celula.x + dx, celula.y + dz);
                        if (_mapa.ContainsKey(k) || _pedidos.Contains(k)) continue;
                        float ex = (k.x + 0.5f) * tamBloco - c.x, ez = (k.y + 0.5f) * tamBloco - c.z;
                        if (ex * ex + ez * ez > lim) continue;
                        _fila.Add(k); _pedidos.Add(k);
                    }
                // os mais próximos primeiro (tira do fim da lista)
                _fila.Sort((p, q) => Dist2(q, celula).CompareTo(Dist2(p, celula)));
                // esquece blocos muito longe
                if (_mapa.Count > 320)
                {
                    var fora = new List<Vector2Int>();
                    foreach (var kv in _mapa)
                    {
                        float ex = kv.Value.centro.x - c.x, ez = kv.Value.centro.z - c.z;
                        if (ex * ex + ez * ez > 6f * distancia * distancia) fora.Add(kv.Key);
                    }
                    foreach (var k in fora) { _mapa.Remove(k); _pedidos.Remove(k); }
                }
            }
            while (_prontos.TryDequeue(out var b)) { _rodando--; _mapa[b.k] = b; }
            while (_rodando < _maxTarefas && _fila.Count > 0)
            {
                var k = _fila[_fila.Count - 1]; _fila.RemoveAt(_fila.Count - 1);
                _rodando++;
                Task.Run(() =>
                {
                    Bloco b;
                    try { b = Gerar(k); }
                    catch (System.Exception e) { Debug.LogWarning("[Heroi] Grama: " + e.Message); b = new Bloco { k = k, matrizes = System.Array.Empty<Matrix4x4>() }; }
                    _prontos.Enqueue(b);
                });
            }
        }

        static int Dist2(Vector2Int a, Vector2Int b) { int dx = a.x - b.x, dz = a.y - b.y; return dx * dx + dz * dz; }

        // clareiras pequenas em volta de plantas colhíveis e baús (grade de 0,5 m), para a grama não esconder
        static readonly HashSet<long> _clareiras = new();
        static long Celula(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        public static void Clareira(Vector3 p, float raio)
        {
            int r = Mathf.CeilToInt(raio * 2f), cx = Mathf.FloorToInt(p.x * 2f), cz = Mathf.FloorToInt(p.z * 2f);
            lock (_clareiras)   // as tarefas da grama leem esta lista
                for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) if (i * i + j * j <= r * r) _clareiras.Add(Celula(cx + i, cz + j));
        }

        bool NoGramado(float x, float z)
        {
            foreach (var g in gramados)
            {
                int ix = (int)((x - g.x0) / PASSO_GRAMADO), iz = (int)((z - g.z0) / PASSO_GRAMADO);
                if (x >= g.x0 && z >= g.z0 && ix < g.lado && iz < g.lado) return g.livre[iz * g.lado + ix] != 0;
            }
            return false;
        }

        bool Bloqueado(float x, float z)
        {
            lock (_clareiras) if (_clareiras.Count > 0 && _clareiras.Contains(Celula(Mathf.FloorToInt(x * 2f), Mathf.FloorToInt(z * 2f)))) return true;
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
            if (Terreno.EhInterior(c)) return;   // dentro de casa não há grama (antes gerava blocos à toa)
            Pedir(c);
            float d2 = distancia * distancia;
            _rp.camera = cam;   // o minimapa não precisa de grama
            GeometryUtility.CalculateFrustumPlanes(cam, _planos);
            foreach (var b in _mapa.Values)
            {
                if (b.matrizes.Length == 0) continue;
                float dx = b.centro.x - c.x, dz = b.centro.z - c.z;
                float dd = dx * dx + dz * dz;
                if (dd > d2) continue;
                // atrás da câmera: não desenha
                if (dd > 400f && !GeometryUtility.TestPlanesAABB(_planos, new Bounds(b.centro, new Vector3(tamBloco + 1f, b.alto * 2f, tamBloco + 1f)))) continue;
                // de longe desenha só parte das lâminas
                float k = Mathf.Clamp01(1.25f - Mathf.Sqrt(dd) / distancia) * qualidade;
                int n = Mathf.Clamp(Mathf.RoundToInt(b.matrizes.Length * k), 0, b.matrizes.Length);
                for (int i = 0; i < n; i += 1023)
                    Graphics.RenderMeshInstanced(_rp, _lamina, 0, b.matrizes, Mathf.Min(1023, n - i), i);
            }
        }
    }
}
