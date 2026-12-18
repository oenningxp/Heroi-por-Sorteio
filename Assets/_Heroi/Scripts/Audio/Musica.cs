using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Trilha do jogo. Cada reino tem a sua (dia e noite), os interiores têm uma calma,
    /// e há uma de luta comum e uma de chefe. As faixas ficam em Resources/Musicas/&lt;nome&gt;;
    /// se uma faixa ainda não existir, usa as duas do Inspector (calma e luta).
    /// Troca suave entre duas fontes (crossfade).
    /// </summary>
    public class Musica : MonoBehaviour
    {
        public static Musica Atual { get; private set; }
        public AudioClip calma, luta;
        public float volume = 0.45f;

        AudioSource _a, _b;          // _a toca, _b é a que está entrando
        string _faixa;
        float _tVer;
        AudioClip _forcada;          // cenas (créditos, tela inicial) podem fixar uma faixa

        void Awake()
        {
            Atual = this;
            volume = PlayerPrefs.GetFloat("Heroi.Musica", volume);
            _a = Fonte(); _b = Fonte();
            _a.volume = volume; _b.volume = 0f;
            if (calma) { _a.clip = calma; _a.Play(); }
        }

        AudioSource Fonte()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f;
            return s;
        }

        bool _luta;
        /// <summary>Chamado pelo Jogo: há inimigos perto?</summary>
        public void DefinirLuta(bool sim) => _luta = sim;

        /// <summary>Fixa uma faixa (Resources/Musicas/nome) até chamar Liberar().</summary>
        public void Fixar(string nome) { _forcada = Carregar(nome) ?? calma; Tocar(_forcada); }
        public void Liberar() { _forcada = null; _faixa = null; }

        static AudioClip Carregar(string nome) => string.IsNullOrEmpty(nome) ? null : Resources.Load<AudioClip>("Musicas/" + nome);

        /// <summary>Nome da faixa que deveria tocar agora.</summary>
        string Escolher(out AudioClip reserva)
        {
            reserva = calma;
            bool chefe = false;
            foreach (var a in Combate.Alvos) if (a is Chefe c && c && c.isActiveAndEnabled) { chefe = true; break; }
            if (chefe) { reserva = luta; return "chefe"; }
            if (_luta) { reserva = luta; return "luta"; }
            var d = Dario.Atual;
            if (!d) return "pedraluz";
            var p = d.transform.position;
            if (Terreno.EhInterior(p)) return "interior";
            var r = Terreno.RegiaoDe(p.x, p.z);
            return r.id + (Clima.EhNoite ? "_noite" : "");
        }

        void Tocar(AudioClip c)
        {
            if (!c || _a.clip == c) return;
            if (_b.clip == c) { (_a, _b) = (_b, _a); return; }
            // a nova entra em _b, depois troca de papel
            _b.Stop(); _b.clip = c; _b.volume = 0f; _b.Play();
            (_a, _b) = (_b, _a);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _tVer -= dt;
            if (_forcada == null && _tVer <= 0f)
            {
                _tVer = 0.5f;
                string f = Escolher(out var reserva);
                if (f != _faixa)
                {
                    _faixa = f;
                    var c = Carregar(f);
                    if (!c && f.EndsWith("_noite")) c = Carregar(f.Substring(0, f.Length - 6));   // sem versão noturna: a do dia
                    if (!c && f == "chefe") c = Carregar("luta");
                    Tocar(c ? c : reserva);
                }
            }
            bool rapido = _faixa == "luta" || _faixa == "chefe";
            _a.volume = Mathf.MoveTowards(_a.volume, volume, dt * (rapido ? 0.8f : 0.35f));
            _b.volume = Mathf.MoveTowards(_b.volume, 0f, dt * (rapido ? 0.8f : 0.35f));
            if (_b.isPlaying && _b.volume <= 0f) _b.Stop();
        }
    }
}
