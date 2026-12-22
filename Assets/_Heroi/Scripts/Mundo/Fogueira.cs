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
            var pf = Resources.Load<GameObject>("Cenarios/FogueiraBase");   // pedras, toras e brasas (Blender)
            if (pf) Instantiate(pf, transform.position, Quaternion.Euler(0, Mathf.Abs(transform.position.x * 37f) % 360f, 0), transform);
            var fogo = Chamas.Criar(transform, new Vector3(0, 0.16f, 0), 0.95f, new Color(1f, 0.86f, 0.42f), new Color(1f, 0.32f, 0.08f), 0.34f, 0.34f);
            fogo.Play();
            _luz = fogo.gameObject.AddComponent<Light>(); _luz.type = LightType.Point; _luz.color = new Color(1f, 0.6f, 0.3f); _luz.range = 9f; _luz.intensity = 2.5f; _luz.shadows = LightShadows.None;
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
