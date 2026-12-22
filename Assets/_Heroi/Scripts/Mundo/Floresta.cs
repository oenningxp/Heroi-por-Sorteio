using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi
{
    /// <summary>
    /// Vegetação do mundo aberto desenhada por instanciamento na GPU (RenderMeshInstanced): árvores, flores, arbustos e pedras.
    /// O montador guarda só a matriz de cada planta; aqui elas são desenhadas por distância (sem um GameObject por planta).
    /// </summary>
    public class Floresta : MonoBehaviour
    {
        [System.Serializable]
        public class Parte { public Mesh mesh; public int sub; public Material mat; public Matrix4x4 local; public int tipo; public bool sombra; }

        public List<Parte> partes = new();
        public List<bool> tipoMiudo = new();
        public List<Matrix4x4> matrizes = new();
        public List<int> tipos = new();
        public int camadaArvore = 9, camadaMiudo = 10;

        public static float DistArvore = 175f, DistMiudo = 50f;

        // grade de células (64 m): cada célula guarda, por tipo, as instâncias dela (o mundo tem dezenas de milhares de plantas)
        const float CEL = 64f;
        List<Parte>[] _partesPorTipo;
        Dictionary<Vector2Int, List<int>[]> _celulas;
        Vector3[] _pos;
        // por tipo: perto e à vista (desenha e faz sombra), longe e à vista (sem sombra), perto e fora da vista (só a sombra) e as do minimapa
        List<Matrix4x4>[] _visiveis, _longe, _soSombra, _noMapa;
        readonly Matrix4x4[] _buf = new Matrix4x4[1023];
        readonly Plane[] _planos = new Plane[6];

        void Awake()
        {
            int nt = tipoMiudo.Count;
            _partesPorTipo = new List<Parte>[nt];
            for (int i = 0; i < nt; i++) _partesPorTipo[i] = new List<Parte>();
            _visiveis = Listas(nt); _longe = Listas(nt); _soSombra = Listas(nt); _noMapa = Listas(nt);
            _pos = new Vector3[matrizes.Count];
            _celulas = new Dictionary<Vector2Int, List<int>[]>();
            for (int i = 0; i < matrizes.Count; i++)
            {
                _pos[i] = matrizes[i].GetColumn(3);
                var k = new Vector2Int(Mathf.FloorToInt(_pos[i].x / CEL), Mathf.FloorToInt(_pos[i].z / CEL));
                if (!_celulas.TryGetValue(k, out var porTipo)) { porTipo = new List<int>[nt]; _celulas[k] = porTipo; }
                (porTipo[tipos[i]] ??= new List<int>()).Add(i);
            }
            foreach (var p in partes) if (p.mesh && p.mat) _partesPorTipo[p.tipo].Add(p);
        }

        static List<Matrix4x4>[] Listas(int n) { var l = new List<Matrix4x4>[n]; for (int i = 0; i < n; i++) l[i] = new List<Matrix4x4>(128); return l; }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _celulas == null) return;
            if (Terreno.EhInterior(cam.transform.position)) return;
            Vector3 c = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, _planos);
            Plane esq = _planos[0], dir = _planos[1];
            float sombra = Graficos.DistSombra + COPA, sombra2 = sombra * sombra;
            // o minimapa desenha a cada 3 quadros (Hud): nesses quadros entram também as árvores em volta do herói, em todas as direções
            var camMapa = Hud.Atual && Time.frameCount % 3 == 0 ? Hud.Atual.cameraMapa : null;
            Vector3 cm = camMapa ? camMapa.transform.position : c; float mapa2 = camMapa ? Mathf.Pow(camMapa.orthographicSize * 1.45f, 2f) : -1f;
            int nt = _partesPorTipo.Length;
            for (int t = 0; t < nt; t++) { _visiveis[t].Clear(); _longe[t].Clear(); _soSombra[t].Clear(); _noMapa[t].Clear(); }
            float dMaior = Mathf.Max(DistArvore, DistMiudo);
            int r = Mathf.CeilToInt(dMaior / CEL);
            int cx = Mathf.FloorToInt(c.x / CEL), cz = Mathf.FloorToInt(c.z / CEL);
            float dA2 = DistArvore * DistArvore, dM2 = DistMiudo * DistMiudo;
            for (int ix = cx - r; ix <= cx + r; ix++)
                for (int iz = cz - r; iz <= cz + r; iz++)
                {
                    if (!_celulas.TryGetValue(new Vector2Int(ix, iz), out var porTipo)) continue;
                    // célula inteira longe demais
                    float ddx = Mathf.Max(0f, Mathf.Abs((ix + 0.5f) * CEL - c.x) - CEL * 0.5f), ddz = Mathf.Max(0f, Mathf.Abs((iz + 0.5f) * CEL - c.z) - CEL * 0.5f);
                    float dCel = ddx * ddx + ddz * ddz;
                    if (dCel > dA2) continue;
                    bool celVista = GeometryUtility.TestPlanesAABB(_planos, new Bounds(new Vector3((ix + 0.5f) * CEL, 15f, (iz + 0.5f) * CEL), new Vector3(CEL + COPA * 2f, 90f, CEL + COPA * 2f)));
                    if (!celVista && dCel > sombra2 && dCel > mapa2) continue;
                    for (int t = 0; t < nt; t++)
                    {
                        var lista = porTipo[t];
                        if (lista == null) continue;
                        bool miudo = tipoMiudo[t];
                        float d2 = miudo ? dM2 : dA2;
                        if (dCel > d2 || (miudo && !celVista)) continue;
                        List<Matrix4x4> perto = _visiveis[t], longe = _longe[t], soSombra = _soSombra[t], noMapa = _noMapa[t];
                        float folga = miudo ? 2.5f : COPA;
                        foreach (int i in lista)
                        {
                            Vector3 p = _pos[i]; float vx = p.x - c.x, vz = p.z - c.z, dd = vx * vx + vz * vz;
                            if (dd > d2) continue;
                            if (!miudo && mapa2 > 0f && (p.x - cm.x) * (p.x - cm.x) + (p.z - cm.z) * (p.z - cm.z) < mapa2) noMapa.Add(matrizes[i]);
                            bool vista = celVista && (dd < 100f || (esq.GetDistanceToPoint(p) > -folga && dir.GetDistanceToPoint(p) > -folga));
                            if (miudo) { if (vista) perto.Add(matrizes[i]); }
                            else if (dd < sombra2) (vista ? perto : soSombra).Add(matrizes[i]);
                            else if (vista) longe.Add(matrizes[i]);
                        }
                    }
                }
            for (int t = 0; t < nt; t++)
            {
                bool miudo = tipoMiudo[t]; int camada = miudo ? camadaMiudo : camadaArvore;
                foreach (var p in _partesPorTipo[t])
                {
                    bool faz = p.sombra && !miudo;
                    Desenhar(_visiveis[t], p, cam, faz ? ShadowCastingMode.On : ShadowCastingMode.Off, camada, c, miudo ? DistMiudo : sombra);
                    if (miudo) continue;
                    Desenhar(_longe[t], p, cam, ShadowCastingMode.Off, camada, c, DistArvore);
                    if (faz) Desenhar(_soSombra[t], p, cam, ShadowCastingMode.ShadowsOnly, camada, c, sombra);
                    if (camMapa) Desenhar(_noMapa[t], p, camMapa, ShadowCastingMode.Off, camada, cm, camMapa.orthographicSize * 1.5f);
                }
            }
        }

        const float COPA = 9f;   // raio folgado da maior copa

        void Desenhar(List<Matrix4x4> l, Parte p, Camera cam, ShadowCastingMode modo, int camada, Vector3 c, float alcance)
        {
            if (l.Count == 0) return;
            var rp = new RenderParams(p.mat) { camera = cam, shadowCastingMode = modo, receiveShadows = true, layer = camada, worldBounds = new Bounds(c, new Vector3(alcance * 2.2f, 400f, alcance * 2.2f)) };
            for (int ini = 0; ini < l.Count; ini += 1023)
            {
                int n = Mathf.Min(1023, l.Count - ini);
                for (int k = 0; k < n; k++) _buf[k] = l[ini + k] * p.local;
                Graphics.RenderMeshInstanced(rp, p.mesh, p.sub, _buf, n);
            }
        }
    }
}
