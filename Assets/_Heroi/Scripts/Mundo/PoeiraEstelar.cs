using UnityEngine;

namespace Heroi
{
    /// <summary>Brilho flutuante que só aparece de noite: F colhe e dá Fragmento Estelar (às vezes um Cristal).</summary>
    public class PoeiraEstelar : MonoBehaviour, Coleta.IColetavel
    {
        Vector3 _base; bool _pega;
        public Vector3 Posicao => transform.position;
        public float Raio => 2.4f;
        public bool Disponivel => !_pega;
        public string Acao => "Colher Poeira Estelar";

        void Start()
        {
            _base = transform.position;
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.startLifetime = 1.2f; m.startSpeed = 0.25f; m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), new Color(0.7f, 0.8f, 1f)); m.maxParticles = 60;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 22f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var r = GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mats/Particula"); if (mat) r.sharedMaterial = mat;
            ps.Play();
            var l = gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.8f, 0.85f, 1f); l.range = 5f; l.intensity = 2f; l.shadows = LightShadows.None;
            Coleta.Registrar(this);
        }

        void OnDestroy() { Coleta.Remover(this); }

        void Update()
        {
            transform.position = _base + new Vector3(Mathf.Sin(Time.time * 0.7f) * 0.4f, Mathf.Sin(Time.time * 1.6f) * 0.25f, Mathf.Cos(Time.time * 0.5f) * 0.4f);
        }

        public void Coletar()
        {
            if (_pega) return;
            _pega = true;
            Mochila.Dar("fragmento_estelar", 1, transform.position);
            if (Random.value < 0.12f) Mochila.Dar("cristal_estelar", 1, transform.position + Vector3.up * 0.4f);
            Efeitos.Brilho(transform.position, new Color(0.9f, 0.9f, 1f));
            Som.Tocar("ui_seleciona", 0.6f, transform.position);
            Coleta.Remover(this);
            Destroy(gameObject, 0.05f);
        }
    }
}
