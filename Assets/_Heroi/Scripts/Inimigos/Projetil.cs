using UnityEngine;

namespace Heroi
{
    /// <summary>Arremesso em arco: sai de quem atira e cai onde o alvo ESTAVA, com marca no chão (dá para sair da frente).</summary>
    public class Projetil : MonoBehaviour
    {
        Vector3 _ini, _meio, _fim; float _t, _dur, _dano; Color _cor; GameObject _marca;

        public static void Lancar(Vector3 de, Vector3 para, float dano, Color cor, float dur, float tamanho = 0.36f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * tamanho;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Efeitos.MaterialBrilho(cor);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var p = go.AddComponent<Projetil>();
            p._ini = de; p._fim = para + Vector3.up * 0.3f; p._meio = (de + p._fim) / 2f + Vector3.up * 2.2f;
            p._dur = dur; p._dano = dano; p._cor = cor;
            p._marca = Efeitos.AnelChao(new Vector3(para.x, para.y, para.z), 1.1f, new Color(1f, 0.4f, 0.3f));
            go.transform.position = de;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / _dur);
            transform.position = Vector3.Lerp(Vector3.Lerp(_ini, _meio, k), Vector3.Lerp(_meio, _fim, k), k);
            transform.Rotate(400f * Time.deltaTime, 300f * Time.deltaTime, 0);
            if (k < 1f) return;
            Efeitos.Faisca(transform.position, false);
            foreach (IAliado v in new IAliado[] { Dario.Atual, Grupo.Atual ? Grupo.Atual.HildaIA : null })
                if (v != null && v.Vivo && Vector3.Distance(v.transform.position + Vector3.up * 0.6f, transform.position) < 1.5f)
                    v.ReceberDano(_dano, transform);
            if (_marca) Destroy(_marca);
            Destroy(gameObject);
        }
    }
}
