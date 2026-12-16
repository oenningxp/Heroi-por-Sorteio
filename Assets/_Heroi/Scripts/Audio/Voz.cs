using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Dublagem: toca a fala pelo ID (o mesmo do docs/falas_para_dublar.md) quando existe um clipe com esse nome
    /// em Audio/Falas. Sem o arquivo, fica só a legenda.
    /// </summary>
    public class Voz : MonoBehaviour
    {
        public static Voz Atual { get; private set; }
        public List<AudioClip> falas = new();
        public float volume = 1f;
        readonly Dictionary<string, AudioClip> _mapa = new();
        AudioSource _fonte;

        void Awake()
        {
            Atual = this;
            foreach (var c in falas) if (c) _mapa[c.name.ToUpperInvariant()] = c;
            _fonte = gameObject.AddComponent<AudioSource>();
            _fonte.playOnAwake = false; _fonte.spatialBlend = 0f;
            volume = PlayerPrefs.GetFloat("Heroi.Vozes", volume);
        }

        public static void Parar() { if (Atual && Atual._fonte) Atual._fonte.Stop(); }

        public static bool Tocar(string id)
        {
            if (Atual == null || string.IsNullOrEmpty(id)) return false;
            if (!Atual._mapa.TryGetValue(id.ToUpperInvariant(), out var c)) return false;
            Atual._fonte.Stop();
            Atual._fonte.clip = c; Atual._fonte.volume = Atual.volume;
            Atual._fonte.Play();
            return true;
        }
    }
}
