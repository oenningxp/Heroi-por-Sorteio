using UnityEngine;

namespace Heroi
{
    /// <summary>Braseiro de pedra do desafio: F acende (fica aceso até o tempo do grupo acabar).</summary>
    public class Braseiro : MonoBehaviour, Coleta.IColetavel
    {
        public GrupoBraseiros grupo;
        public bool Aceso { get; private set; }
        ParticleSystem _fogo; Light _luz;

        public Vector3 Posicao => transform.position;
        public float Raio => 2.4f;
        public bool Disponivel => !Aceso;
        public string Acao => "Acender braseiro";

        void Awake()
        {
            var pedra = Resources.Load<Material>("Mats/Pedra");
            var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.transform.SetParent(transform, false); col.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f); col.transform.localPosition = new Vector3(0, 0.5f, 0);
            var tig = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(tig.GetComponent<Collider>());
            tig.transform.SetParent(transform, false); tig.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f); tig.transform.localPosition = new Vector3(0, 1.05f, 0);
            if (pedra) { col.GetComponent<Renderer>().sharedMaterial = pedra; tig.GetComponent<Renderer>().sharedMaterial = pedra; }
            var f = new GameObject("Fogo"); f.transform.SetParent(transform, false); f.transform.localPosition = new Vector3(0, 1.15f, 0);
            _fogo = f.AddComponent<ParticleSystem>();
            _fogo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = _fogo.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.85f, 1f), new Color(0.3f, 0.5f, 1f));
            var em = _fogo.emission; em.rateOverTime = 30f;
            var sh = _fogo.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.2f; sh.rotation = new Vector3(-90, 0, 0);
            var co = _fogo.colorOverLifetime; co.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
            co.color = g;
            var r = f.GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mats/Particula"); if (mat) r.sharedMaterial = mat;
            _luz = f.AddComponent<Light>(); _luz.type = LightType.Point; _luz.color = new Color(0.5f, 0.8f, 1f); _luz.range = 6f; _luz.intensity = 2f; _luz.shadows = LightShadows.None; _luz.enabled = false;
        }

        void Start() { Grama.Clareira(transform.position, 1.2f); }
        void OnEnable() { Coleta.Registrar(this); }
        void OnDisable() { Coleta.Remover(this); }

        public void Acender(bool sim, bool avisar)
        {
            Aceso = sim;
            if (sim) _fogo.Play(); else _fogo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _luz.enabled = sim;
            if (avisar) grupo?.Aceso(this);
        }

        public void Coletar()
        {
            if (Aceso) return;
            Acender(true, false);
            Som.Tocar("magia2", 0.6f, transform.position);
            Efeitos.Brilho(transform.position + Vector3.up * 1.2f, new Color(0.5f, 0.8f, 1f));
            grupo?.Aceso(this);
        }
    }
}
