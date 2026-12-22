using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Os desenhos das skills (pacote Swordsman Skills e os feitos para o jogo), ligados pelo montador da cena.</summary>
    public class IconesSkills : MonoBehaviour
    {
        public List<Texture2D> texturas = new();
        static Dictionary<string, Texture2D> _mapa;

        void Awake() { _mapa = new(); foreach (var t in texturas) if (t) _mapa[t.name] = t; }

        public static Texture2D Pegar(string nome) => _mapa != null && _mapa.TryGetValue(nome, out var t) ? t : null;
    }
}
