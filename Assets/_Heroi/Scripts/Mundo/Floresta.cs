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
        List<Matrix4x4>[] _visiveis;
        Matrix4x4[] _buf = new Matrix4x4[1023];

        void Awake()
        {
            int nt = tipoMiudo.Count;
            _partesPorTipo = new List<Parte>[nt]; _visiveis = new List<Matrix4x4>[nt];
            for (int i = 0; i < nt; i++) { _partesPorTipo[i] = new List<Parte>(); _visiveis[i] = new List<Matrix4x4>(256); }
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

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _celulas == null) return;
            if (Terreno.EhInterior(cam.transform.position)) return;
            Vector3 c = cam.transform.position, f = cam.transform.forward; f.y = 0; f.Normalize();
            int nt = _partesPorTipo.Length;
            for (int t = 0; t < nt; t++) _visiveis[t].Clear();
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
                    for (int t = 0; t < nt; t++)
                    {
                        var lista = porTipo[t];
                        if (lista == null) continue;
                        bool miudo = tipoMiudo[t];
                        float d2 = miudo ? dM2 : dA2;
                        if (dCel > d2) continue;
                        var vis = _visiveis[t];
                        foreach (int i in lista)
                        {
                            Vector3 v = _pos[i] - c; v.y = 0;
                            float dd = v.sqrMagnitude;
                            if (dd > d2) continue;
                            if (dd > 400f && Vector3.Dot(v, f) < -0.35f * Mathf.Sqrt(dd)) continue;
                            vis.Add(matrizes[i]);
                        }
                    }
                }
            for (int t = 0; t < nt; t++)
            {
                var vis = _visiveis[t];
                if (vis.Count == 0) continue;
                bool miudo = tipoMiudo[t];
                float dmax = miudo ? DistMiudo : DistArvore;
                foreach (var p in _partesPorTipo[t])
                {
                    var rp = new RenderParams(p.mat)
                    {
                        shadowCastingMode = p.sombra && !miudo ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        layer = miudo ? camadaMiudo : camadaArvore,
                        worldBounds = new Bounds(c, Vector3.one * dmax * 2.2f),
                    };
                    for (int ini = 0; ini < vis.Count; ini += 1023)
                    {
                        int n = Mathf.Min(1023, vis.Count - ini);
                        for (int k = 0; k < n; k++) _buf[k] = vis[ini + k] * p.local;
                        Graphics.RenderMeshInstanced(rp, p.mesh, p.sub, _buf, n);
                    }
                }
            }
        }
    }
}
