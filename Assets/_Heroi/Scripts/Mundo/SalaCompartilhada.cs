using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Sala compartilhada (casa por dentro): há vários tipos de casa e cada porta do mundo leva sempre para o mesmo tipo.
    /// Ao entrar, aparecem os moradores daquela porta (modelo, cor e fala sorteados por ela), então cada casa tem sua família.
    /// </summary>
    public class SalaCompartilhada : MonoBehaviour
    {
        public string tipo = "casa";
        [Tooltip("Onde ficam os moradores: x, y, z e giro (graus).")]
        public List<Vector4> lugares = new();
        public List<Fala> falas = new();
        readonly List<GameObject> _moradores = new();

        void OnEnable() => Portal.AoEntrarEmCasa += Entrou;
        void OnDisable() => Portal.AoEntrarEmCasa -= Entrou;

        void Entrou(Portal p)
        {
            if (p.tipoInterior != tipo) return;
            foreach (var m in _moradores) if (m) Destroy(m);
            _moradores.Clear();
            int semente = Mathf.Abs(Mathf.RoundToInt(p.transform.position.x * 13f + p.transform.position.z * 7f));
            // às vezes só um está em casa
            int quantos = lugares.Count < 2 || semente % 3 == 0 ? Mathf.Min(1, lugares.Count) : lugares.Count;
            for (int i = 0; i < quantos; i++)
            {
                var l = lugares[(i + semente) % lugares.Count];
                var go = Povo.Avulso(new Vector3(l.x, l.y, l.z), l.w, semente + i * 101, "", transform);
                if (go == null) continue;
                _moradores.Add(go);
                var conv = go.GetComponent<Conversavel>();
                if (conv && falas.Count > 0)
                {
                    var f = falas[(semente + i) % falas.Count];
                    conv.nome = f.quem; conv.falas = new List<Fala> { f };
                }
            }
        }
    }
}
