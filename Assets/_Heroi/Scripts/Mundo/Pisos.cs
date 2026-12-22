using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Onde há calçamento de pedra (as ruas e praças não têm colisor: o montador anota os quadradinhos cobertos).</summary>
    public class Pisos : MonoBehaviour
    {
        public const float LADO = 0.75f;
        public List<long> calcados = new();
        static HashSet<long> _mapa;

        void Awake() => _mapa = new HashSet<long>(calcados);

        public static long Celula(float x, float z) => ((long)Mathf.FloorToInt(x / LADO) << 32) ^ (uint)Mathf.FloorToInt(z / LADO);
        public static bool Calcado(float x, float z) => _mapa != null && _mapa.Contains(Celula(x, z));
    }
}
