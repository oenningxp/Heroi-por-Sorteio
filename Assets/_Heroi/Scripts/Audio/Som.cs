using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Efeitos sonoros por nome. "acerto" toca acerto1, acerto2 ou acerto3 ao acaso.
    /// A lista de clipes é preenchida pelo montador da cena.
    /// </summary>
    public class Som : MonoBehaviour
    {
        public static Som Atual { get; private set; }
        public List<AudioClip> clipes = new();
        public float volume = 0.8f;

        readonly Dictionary<string, List<AudioClip>> _grupos = new();
        AudioSource[] _fontes;
        int _prox;

        void Awake()
        {
            Atual = this;
            foreach (var c in clipes)
            {
                if (!c) continue;
                string n = c.name.ToLowerInvariant();
                Add(n, c);
                string semNum = n.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '_');
                if (semNum != n) Add(semNum, c);
            }
            _fontes = new AudioSource[10];
            for (int i = 0; i < _fontes.Length; i++)
            {
                var go = new GameObject("Fonte" + i);
                go.transform.SetParent(transform);
                _fontes[i] = go.AddComponent<AudioSource>();
                _fontes[i].playOnAwake = false;
            }
        }

        void Add(string n, AudioClip c)
        {
            if (!_grupos.TryGetValue(n, out var l)) _grupos[n] = l = new List<AudioClip>();
            l.Add(c);
        }

        public static bool Tem(string nome) => Atual != null && Atual._grupos.ContainsKey(nome);
        public static void Tocar(string nome, float vol = 1f) => Atual?.TocarInterno(nome, vol, null);
        public static void Tocar(string nome, float vol, Vector3 pos) => Atual?.TocarInterno(nome, vol, pos);

        void TocarInterno(string nome, float vol, Vector3? pos)
        {
            if (!_grupos.TryGetValue(nome.ToLowerInvariant(), out var l) || l.Count == 0) return;
            var f = _fontes[_prox];
            _prox = (_prox + 1) % _fontes.Length;
            f.clip = l[Random.Range(0, l.Count)];
            f.volume = vol * volume;
            f.pitch = Random.Range(0.93f, 1.07f) * Mathf.Max(0.5f, Time.timeScale < 0.5f ? 0.85f : 1f);
            if (pos.HasValue) { f.spatialBlend = 0.7f; f.transform.position = pos.Value; f.minDistance = 3f; f.maxDistance = 40f; }
            else f.spatialBlend = 0f;
            f.Play();
        }
    }
}
