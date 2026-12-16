using UnityEngine;

namespace Heroi
{
    /// <summary>Planta colhível do mundo aberto: F colhe, some e rebrota depois de um tempo (com o herói longe).</summary>
    public class Planta : MonoBehaviour, Coleta.IColetavel
    {
        public string item = "erva_cura";
        public int quantidade = 1;
        public float tempoVolta = 600f;

        Renderer[] _rs;
        float _tVolta;
        bool _colhida;

        public Vector3 Posicao => transform.position;
        public float Raio => 2.2f;
        public bool Disponivel => !_colhida;
        public string Acao => "Colher " + Mochila.Nome(item);

        void OnEnable() { Coleta.Registrar(this); }
        void OnDisable() { Coleta.Remover(this); }
        void Awake() { _rs = GetComponentsInChildren<Renderer>(true); Grama.Clareira(transform.position, 0.55f); }

        public void Coletar()
        {
            if (_colhida) return;
            int n = quantidade + (Random.value < 0.2f ? 1 : 0);
            Mochila.Dar(item, n, transform.position);
            var info = Mochila.Info(item);
            Efeitos.Brilho(transform.position + Vector3.up * 0.4f, info != null ? info.cor : Color.white);
            Som.Tocar("ui_seleciona", 0.6f, transform.position);
            _colhida = true; _tVolta = tempoVolta;
            foreach (var r in _rs) if (r) r.enabled = false;
            Coleta.Remover(this);
            InvokeRepeating(nameof(Rebrotar), 5f, 5f);
        }

        void Rebrotar()
        {
            _tVolta -= 5f;
            if (_tVolta > 0f) return;
            var d = Dario.Atual;
            if (d && (d.transform.position - transform.position).sqrMagnitude < 30f * 30f) return;   // não brota na frente do jogador
            CancelInvoke(nameof(Rebrotar));
            _colhida = false;
            foreach (var r in _rs) if (r) r.enabled = true;
            Coleta.Registrar(this);
        }
    }
}
