using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Fogo de lareira, fogão ou caldeirão: partículas e uma luz que tremula. Só existe com o herói por perto
    /// (as salas ficam longe do mapa e não devem custar nada enquanto ninguém está nelas).
    /// </summary>
    public class FogoVivo : MonoBehaviour
    {
        public float tamanho = 1f, alcance = 7f, forca = 2.4f;
        public Color cor = new(1f, 0.6f, 0.3f);
        public bool chamas = true;

        ParticleSystem _ps; Light _luz; float _fase, _t; bool _perto;

        void Start() { _fase = Random.value * 50f; }

        void Update()
        {
            _t -= Time.unscaledDeltaTime;
            if (_t <= 0f)
            {
                _t = 0.4f;
                var d = Dario.Atual;
                bool perto = d && (d.transform.position - transform.position).sqrMagnitude < 30f * 30f;
                if (perto != _perto)
                {
                    _perto = perto;
                    if (perto && !_luz) Criar();
                    if (_luz) _luz.enabled = perto;
                    if (_ps) { if (perto) _ps.Play(); else _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
                }
            }
            if (_perto && _luz) _luz.intensity = forca * (0.82f + 0.36f * Mathf.PerlinNoise(Time.time * 5f, _fase));
        }

        void Criar()
        {
            var go = new GameObject("Luz"); go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0.45f * tamanho, 0.35f * tamanho);
            _luz = go.AddComponent<Light>(); _luz.type = LightType.Point; _luz.color = cor; _luz.range = alcance; _luz.shadows = LightShadows.None;
            if (!chamas) return;
            var f = new GameObject("Fogo"); f.transform.SetParent(transform, false);
            _ps = f.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = _ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * tamanho, 1.1f * tamanho);
            m.startSize = new ParticleSystem.MinMaxCurve(0.18f * tamanho, 0.42f * tamanho); m.maxParticles = 70;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.42f, 0.1f));
            var em = _ps.emission; em.rateOverTime = 42f;
            var sh = _ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.6f * tamanho, 0.05f, 0.22f * tamanho);
            sh.rotation = new Vector3(-90, 0, 0);
            var sz = _ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
            var co = _ps.colorOverLifetime; co.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.92f, 0.5f), 0), new GradientColorKey(new Color(1f, 0.3f, 0.1f), 1) }, new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0f, 1) });
            co.color = g;
            var r = f.GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mats/Particula"); if (mat) r.sharedMaterial = mat;
            _ps.Play();
        }
    }
}
