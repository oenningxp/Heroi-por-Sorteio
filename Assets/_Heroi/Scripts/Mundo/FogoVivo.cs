using UnityEngine;

namespace Heroi
{
    /// <summary>Partículas de fogo do jogo: línguas de fogo em pé com miolo claro, mais algumas faíscas.</summary>
    public static class Chamas
    {
        static Material _fogo, _brilho;

        /// <summary>Cria o fogo parado (quem chama decide quando dar Play). A base das chamas fica no ponto local.</summary>
        public static ParticleSystem Criar(Transform pai, Vector3 local, float tam, Color claro, Color escuro, float largura = 0.55f, float fundo = 0.22f)
        {
            if (!_fogo) _fogo = Resources.Load<Material>("Mats/Fogo");
            if (!_brilho) _brilho = Resources.Load<Material>("Mats/Particula");
            var go = new GameObject("Chamas"); go.transform.SetParent(pai, false); go.transform.localPosition = local;
            var ps = Novo(go, _fogo ? _fogo : _brilho);
            var m = ps.main; m.maxParticles = 48; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.85f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.35f * tam, 0.8f * tam);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f * tam, 0.95f * tam); m.startColor = new ParticleSystem.MinMaxGradient(claro, Color.Lerp(claro, escuro, 0.7f));
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(largura * tam, fundo * tam, 0.02f); sh.rotation = new Vector3(-90f, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.25f)));
            var co = ps.colorOverLifetime; co.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.Lerp(Color.white, escuro, 0.75f), 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.85f, 0.18f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1) });
            co.color = g;
            var ts = ps.textureSheetAnimation; ts.enabled = _fogo; ts.numTilesX = 2; ts.numTilesY = 2; ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f); ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.VerticalBillboard; r.pivot = new Vector3(0, 0.36f, 0);
            // faíscas
            var fa = new GameObject("Faiscas"); fa.transform.SetParent(go.transform, false);
            var p2 = Novo(fa, _brilho);
            var m2 = p2.main; m2.maxParticles = 14; m2.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f); m2.startSpeed = new ParticleSystem.MinMaxCurve(0.7f * tam, 1.5f * tam); m2.startSize = new ParticleSystem.MinMaxCurve(0.03f * tam, 0.07f * tam); m2.startColor = Color.Lerp(claro, Color.white, 0.25f);
            var e2 = p2.emission; e2.rateOverTime = 5f;
            var s2 = p2.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 16f; s2.radius = 0.14f * tam; s2.rotation = new Vector3(-90f, 0, 0);
            var no = p2.noise; no.enabled = true; no.strength = 0.35f * tam; no.frequency = 0.8f;
            var c2 = p2.colorOverLifetime; c2.enabled = true; var g2 = new Gradient(); g2.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(escuro, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1) }); c2.color = g2;
            return ps;
        }

        static ParticleSystem Novo(GameObject go, Material mat)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = false; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }
    }

    /// <summary>
    /// Fogo de lareira, forja, acampamento ou caldeirão: partículas e uma luz que tremula. Só existe com o herói por
    /// perto (as salas ficam longe do mapa e não devem custar nada enquanto ninguém está nelas).
    /// </summary>
    public class FogoVivo : MonoBehaviour
    {
        public float tamanho = 1f, alcance = 7f, forca = 2.4f, distancia = 30f;
        public Color cor = new(1f, 0.6f, 0.3f);
        public Color claro = new(1f, 0.86f, 0.42f), escuro = new(1f, 0.32f, 0.08f);
        public bool chamas = true;

        ParticleSystem _ps; Light _luz; float _fase, _t; bool _perto;

        /// <summary>Fogo criado durante o jogo (acampamento, forja, farol).</summary>
        public static FogoVivo Novo(Transform pai, Vector3 mundo, float tamanho, float alcance = 10f, float forca = 2.6f, float distancia = 90f)
        {
            var go = new GameObject("Fogo"); if (pai) go.transform.SetParent(pai, true); go.transform.position = mundo;
            var f = go.AddComponent<FogoVivo>(); f.tamanho = tamanho; f.alcance = alcance; f.forca = forca; f.distancia = distancia;
            return f;
        }

        void Start() { _fase = Random.value * 50f; }

        void OnDisable() { _perto = false; if (_luz) _luz.enabled = false; if (_ps) _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }

        void Update()
        {
            _t -= Time.unscaledDeltaTime;
            if (_t <= 0f)
            {
                _t = 0.4f;
                var d = Dario.Atual;
                bool perto = d && (d.transform.position - transform.position).sqrMagnitude < distancia * distancia;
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
            if (chamas) _ps = Chamas.Criar(transform, Vector3.zero, tamanho, claro, escuro);
        }
    }
}
