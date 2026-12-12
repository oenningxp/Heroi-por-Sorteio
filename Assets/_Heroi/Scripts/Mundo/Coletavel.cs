using UnityEngine;

namespace Heroi
{
    /// <summary>A bolsa que a Celestina perde: gira, brilha, e quando o Dario passa perto vira moedas.</summary>
    public class Coletavel : MonoBehaviour
    {
        public int moedasMin = 5, moedasMax = 15;
        public float raio = 1.4f;
        float _t;

        void Update()
        {
            _t += Time.deltaTime;
            transform.Rotate(0, 90f * Time.deltaTime, 0);
            transform.GetChild(0).localPosition = new Vector3(0, 0.35f + Mathf.Sin(_t * 3f) * 0.08f, 0);
            var d = Dario.Atual;
            if (d && Vector3.Distance(d.transform.position, transform.position) < raio)
            {
                int q = Random.Range(moedasMin, moedasMax + 1);
                Jogo.GanharMoedas(q);
                Som.Tocar("moedas", 0.8f);
                Hud.Atual?.Numero(transform.position + Vector3.up, "+" + q + " moedas", new Color(1f, 0.86f, 0.4f), true);
                Grupo.Atual?.Falar("Celestina", "Minha bolsa! ...Peraí, tá faltando moeda aqui. Dario?");
                Destroy(gameObject);
            }
        }
    }
}
