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

        List<int>[] _instPorTipo;
        List<Parte>[] _partesPorTipo;
        Vector3[] _pos;
        readonly List<Matrix4x4> _visiveis = new(1024);
        Matrix4x4[] _buf = new Matrix4x4[1023];

        void Awake()
        {
            int nt = tipoMiudo.Count;
            _instPorTipo = new List<int>[nt]; _partesPorTipo = new List<Parte>[nt];
            for (int i = 0; i < nt; i++) { _instPorTipo[i] = new List<int>(); _partesPorTipo[i] = new List<Parte>(); }
            _pos = new Vector3[matrizes.Count];
            for (int i = 0; i < matrizes.Count; i++) { _instPorTipo[tipos[i]].Add(i); _pos[i] = matrizes[i].GetColumn(3); }
            foreach (var p in partes) if (p.mesh && p.mat) _partesPorTipo[p.tipo].Add(p);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _instPorTipo == null) return;
            Vector3 c = cam.transform.position, f = cam.transform.forward; f.y = 0; f.Normalize();
            for (int t = 0; t < _instPorTipo.Length; t++)
            {
                bool miudo = tipoMiudo[t];
                float dmax = miudo ? DistMiudo : DistArvore, d2 = dmax * dmax;
                _visiveis.Clear();
                foreach (int i in _instPorTipo[t])
                {
                    Vector3 v = _pos[i] - c; v.y = 0;
                    float dd = v.sqrMagnitude;
                    if (dd > d2) continue;
                    // atrás da câmera e longe: não desenha
                    if (dd > 400f && Vector3.Dot(v, f) < -0.35f * Mathf.Sqrt(dd)) continue;
                    _visiveis.Add(matrizes[i]);
                }
                if (_visiveis.Count == 0) continue;
                foreach (var p in _partesPorTipo[t])
                {
                    var rp = new RenderParams(p.mat)
                    {
                        shadowCastingMode = p.sombra && !miudo ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        layer = miudo ? camadaMiudo : camadaArvore,
                        worldBounds = new Bounds(c, Vector3.one * dmax * 2.2f),
                    };
                    for (int ini = 0; ini < _visiveis.Count; ini += 1023)
                    {
                        int n = Mathf.Min(1023, _visiveis.Count - ini);
                        for (int k = 0; k < n; k++) _buf[k] = _visiveis[ini + k] * p.local;
                        Graphics.RenderMeshInstanced(rp, p.mesh, p.sub, _buf, n);
                    }
                }
            }
        }
    }
}
