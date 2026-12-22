using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Ninho de inimigos do mundo aberto: quando o Dario chega perto, nasce um bando; derrotado, volta depois de um tempo
    /// (só quando o Dario está longe). Fica desligado até a história liberar (etapaMinima).
    /// </summary>
    public class Ninho : MonoBehaviour
    {
        public GameObject[] tipos;
        public int quantidade = 3;
        public float raio = 6f;
        public float distanciaAcordar = 60f;
        public float tempoVolta = 120f;
        public int etapaMinima = 10;
        public int nivelExtra = 0;

        readonly List<Inimigo> _vivos = new();
        float _tVolta;
        bool _bandoAtivo;
        int _porNascer, _leva;

        void Update()
        {
            var d = Dario.Atual;
            if (d == null || tipos == null || tipos.Length == 0) return;
            if (Progresso.Fase < etapaMinima) return;
            _vivos.RemoveAll(e => e == null || !e.Vivo);
            float dist = Vector3.Distance(d.transform.position, transform.position);
            if (_bandoAtivo && _vivos.Count == 0 && _porNascer == 0) { _bandoAtivo = false; _tVolta = tempoVolta; }
            if (_tVolta > 0f) { if (dist > distanciaAcordar) _tVolta -= Time.deltaTime; return; }
            if (!_bandoAtivo && dist < distanciaAcordar && dist > 18f) Nascer();
            // bando longe demais do Dario por muito tempo: some (economiza)
            if (_bandoAtivo && dist > distanciaAcordar * 2.2f)
            {
                foreach (var e in _vivos) { var some = e; AosPoucos.Fazer(() => { if (some) Destroy(some.gameObject); }); }
                _vivos.Clear(); _bandoAtivo = false; _porNascer = 0; _leva++;
            }
        }

        void Nascer()
        {
            _bandoAtivo = true;
            _porNascer = quantidade;
            int leva = _leva;
            for (int i = 0; i < quantidade; i++)
            {
                var pf = tipos[i % tipos.Length];
                // um monstro por vez, quando houver folga no quadro (todos juntos davam um tranco)
                AosPoucos.Fazer(() =>
                {
                    if (!this || leva != _leva) return;
                    _porNascer--;
                    if (!pf) return;
                    Vector2 r = Random.insideUnitCircle * raio;
                    float x = transform.position.x + r.x, z = transform.position.z + r.y;
                    var go = Instantiate(pf, Espaco.Vago(new Vector3(x, Terreno.Altura(x, z), z), 0.6f) + Vector3.up * 0.4f, Quaternion.Euler(0, Random.value * 360f, 0));
                    go.SetActive(true);
                    var e = go.GetComponent<Inimigo>();
                    if (e) { e.Fortalecer(nivelExtra); _vivos.Add(e); }
                });
            }
        }
    }
}
