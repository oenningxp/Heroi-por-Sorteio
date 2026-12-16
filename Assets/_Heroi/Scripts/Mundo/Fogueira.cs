using UnityEngine;

namespace Heroi
{
    /// <summary>Fogueira de acampamento ao lado de cada estátua de viagem: F abre a cozinha (Culinária).</summary>
    public class Fogueira : MonoBehaviour, Coleta.IColetavel
    {
        Light _luz;
        public Vector3 Posicao => transform.position;
        public float Raio => 2.6f;
        public bool Disponivel => true;
        public string Acao => "Cozinhar na fogueira";

        public static Fogueira Criar(Vector3 pos)
        {
            var go = new GameObject("Fogueira");
            go.transform.position = pos;
            return go.AddComponent<Fogueira>();
        }

        void Start()
        {
            var madeira = Resources.Load<Material>("Mats/Madeira");
            var pedra = Resources.Load<Material>("Mats/Pedra");
            for (int i = 0; i < 4; i++)
            {
                var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(t.GetComponent<Collider>());
                t.transform.SetParent(transform, false);
                t.transform.localScale = new Vector3(0.13f, 0.38f, 0.13f);
                t.transform.localRotation = Quaternion.Euler(72f, i * 90f + 20f, 0f);
                t.transform.localPosition = Quaternion.Euler(0, i * 90f + 20f, 0) * new Vector3(0, 0.12f, -0.12f);
                if (madeira) t.GetComponent<Renderer>().sharedMaterial = madeira;
            }
            for (int i = 0; i < 9; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(transform, false);
                float a = i / 9f * Mathf.PI * 2f;
                s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.62f, 0.05f, Mathf.Sin(a) * 0.62f);
                s.transform.localScale = new Vector3(0.28f, 0.18f, 0.24f);
                if (pedra) s.GetComponent<Renderer>().sharedMaterial = pedra;
            }
            var fogo = new GameObject("Fogo"); fogo.transform.SetParent(transform, false); fogo.transform.localPosition = new Vector3(0, 0.2f, 0);
            var ps = fogo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f); m.maxParticles = 80; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.1f));
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.18f; sh.rotation = new Vector3(-90, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0), new GradientColorKey(new Color(1f, 0.3f, 0.1f), 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var r = fogo.GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mats/Particula"); if (mat) r.sharedMaterial = mat;
            ps.Play();
            _luz = fogo.AddComponent<Light>(); _luz.type = LightType.Point; _luz.color = new Color(1f, 0.6f, 0.3f); _luz.range = 9f; _luz.intensity = 2.5f; _luz.shadows = LightShadows.None;
            Coleta.Registrar(this);
        }

        void OnDestroy() { Coleta.Remover(this); }

        void Update()
        {
            if (!_luz) return;
            var d = Dario.Atual;
            bool perto = d && (d.transform.position - transform.position).sqrMagnitude < 80f * 80f;
            _luz.enabled = perto;
            if (perto) _luz.intensity = (1.6f + Clima.Escuro * 2f) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0.3f));
        }

        public void Coletar() => Culinaria.AbrirCozinha("Fogueira");
    }
}
