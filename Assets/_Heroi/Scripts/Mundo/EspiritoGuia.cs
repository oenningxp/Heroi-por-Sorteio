using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Luzinha do mundo: F para seguir; ela vai de ponto em ponto esperando o herói e, no fim, revela um baú.</summary>
    public class EspiritoGuia : MonoBehaviour, Coleta.IColetavel
    {
        public string id;
        public List<Vector3> caminho = new();
        public Bau bau;
        int _alvo = -1; bool _fim;
        Light _luz;

        public Vector3 Posicao => transform.position;
        public float Raio => 3f;
        public bool Disponivel => _alvo < 0;
        public string Acao => "Seguir o espírito";

        void Start()
        {
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.startLifetime = 1.4f; m.startSpeed = 0.15f; m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); m.maxParticles = 120;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 1f, 0.7f), new Color(0.9f, 1f, 0.6f)); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            var co = ps.colorOverLifetime; co.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
            co.color = g;
            var r = GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mats/Particula"); if (mat) r.sharedMaterial = mat;
            ps.Play();
            _luz = gameObject.AddComponent<Light>(); _luz.type = LightType.Point; _luz.color = new Color(0.6f, 1f, 0.7f); _luz.range = 7f; _luz.intensity = 2.2f; _luz.shadows = LightShadows.None;
            Coleta.Registrar(this);
        }

        void OnDestroy() { Coleta.Remover(this); }

        public void Coletar()
        {
            if (_alvo >= 0) return;
            _alvo = 1;
            Coleta.Remover(this);
            Jogo.Aviso("O espírito quer te mostrar alguma coisa. Siga a luz!");
            Som.Tocar("magia2", 0.5f, transform.position);
        }

        void Update()
        {
            var d = Dario.Atual; if (!d) return;
            float t = Time.time;
            _luz.enabled = (d.transform.position - transform.position).sqrMagnitude < 90f * 90f;
            if (_alvo < 0 || _fim) { transform.position += new Vector3(0, Mathf.Sin(t * 2f) * 0.002f, 0); return; }
            Vector3 alvo = caminho[_alvo] + Vector3.up * 1.4f;
            float distHeroi = Vector3.Distance(d.transform.position, transform.position);
            if (distHeroi < 9f) transform.position = Vector3.MoveTowards(transform.position, alvo, Time.deltaTime * 5.5f);
            transform.position += new Vector3(Mathf.Sin(t * 3f) * 0.01f, Mathf.Sin(t * 4f) * 0.01f, 0);
            if (Vector3.Distance(transform.position, alvo) < 0.4f)
            {
                if (_alvo < caminho.Count - 1) _alvo++;
                else
                {
                    _fim = true;
                    if (bau) { bau.gameObject.SetActive(true); Efeitos.Brilho(bau.transform.position + Vector3.up, new Color(0.6f, 1f, 0.7f)); }
                    Progresso.Flags.Add("desafio_" + id);
                    Hud.Atual?.Titulo("O espírito revelou um baú escondido!", new Color(0.7f, 1f, 0.75f), 34, 1.6f);
                    Som.Tocar("nivel", 0.7f);
                    Progresso.Salvar();
                    Destroy(gameObject, 1.5f);
                }
            }
        }
    }
}
