using UnityEngine;

namespace Heroi
{
    /// <summary>Objeto brilhando no chão que o Dario pega ao passar por cima (ervas, carimbos, bolsas da história).</summary>
    public class Pegavel : MonoBehaviour
    {
        public string nome = "item";
        public float raio = 1.8f;
        public System.Action aoPegar;
        float _t;

        public static Pegavel Criar(string nome, Vector3 pos, Color cor, System.Action aoPegar)
        {
            var go = new GameObject("Pegavel_" + nome);
            pos.y = Terreno.Altura(pos.x, pos.z);
            pos = Espaco.Vago(pos, 0.5f, Espaco.DoHeroi);   // nunca dentro de uma casa, pedra ou na água
            go.transform.position = pos;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = Vector3.up * 0.7f; vis.transform.localScale = Vector3.one * 0.38f;
            vis.GetComponent<Renderer>().sharedMaterial = Efeitos.MaterialBrilho(cor);
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up * 0.9f;
            luz.type = LightType.Point; luz.range = 4f; luz.intensity = 1.6f; luz.color = cor; luz.shadows = LightShadows.None;
            var p = go.AddComponent<Pegavel>();
            p.nome = nome; p.aoPegar = aoPegar;
            return p;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (transform.childCount > 0)
            {
                var v = transform.GetChild(0);
                v.localPosition = Vector3.up * (0.7f + Mathf.Sin(_t * 2.5f) * 0.12f);
                v.Rotate(0, 90f * Time.deltaTime, 0);
            }
            var d = Dario.Atual;
            if (d == null || Jogo.EmDialogo) return;
            if (Vector3.Distance(d.transform.position, transform.position) < raio)
            {
                Som.Tocar("moeda", 0.8f, transform.position);
                Efeitos.Brilho(transform.position + Vector3.up * 0.7f, new Color(1f, 0.95f, 0.6f));
                Hud.Atual?.Numero(transform.position + Vector3.up * 1.5f, nome, new Color(1f, 0.9f, 0.5f), false);
                aoPegar?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
