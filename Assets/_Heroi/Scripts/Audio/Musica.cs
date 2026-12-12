using UnityEngine;

namespace Heroi
{
    /// <summary>Trilha com troca suave entre a música do lugar e a de luta.</summary>
    public class Musica : MonoBehaviour
    {
        public static Musica Atual { get; private set; }
        public AudioClip calma, luta;
        public float volume = 0.45f;
        AudioSource _a, _b;
        bool _luta;

        void Awake()
        {
            Atual = this;
            _a = Fonte(calma); _b = Fonte(luta);
            _a.volume = volume; _b.volume = 0f;
            if (calma) _a.Play();
        }

        AudioSource Fonte(AudioClip c)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f;
            return s;
        }

        public void DefinirLuta(bool sim)
        {
            if (sim == _luta) return;
            _luta = sim;
            if (sim && luta && !_b.isPlaying) _b.Play();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _a.volume = Mathf.MoveTowards(_a.volume, _luta ? 0f : volume, dt * 0.5f);
            _b.volume = Mathf.MoveTowards(_b.volume, _luta ? volume : 0f, dt * 0.7f);
            if (!_luta && _b.volume <= 0f && _b.isPlaying) _b.Stop();
        }
    }
}
