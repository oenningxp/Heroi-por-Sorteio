using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Três braseiros que precisam ficar acesos juntos (25 s) para abrir o selo do baú do meio.</summary>
    public class GrupoBraseiros : MonoBehaviour
    {
        public string id;
        public Bau bau;
        public readonly List<Braseiro> braseiros = new();
        float _resta; bool _feito;

        public void Iniciar(bool feito)
        {
            _feito = feito;
            if (bau) { bau.trancado = !feito; bau.dica = "acenda os 3 braseiros em volta"; }
            foreach (var b in braseiros) b.Acender(feito, false);
        }

        public void Aceso(Braseiro b)
        {
            if (_feito) return;
            int n = 0; foreach (var x in braseiros) if (x.Aceso) n++;
            if (n == 1) _resta = 25f;
            if (n >= braseiros.Count)
            {
                _feito = true;
                Progresso.Flags.Add("desafio_" + id);
                if (bau) bau.trancado = false;
                Hud.Atual?.Titulo("O selo do baú se abriu!", new Color(1f, 0.8f, 0.4f), 36, 1.6f);
                Som.Tocar("nivel", 0.7f);
                if (bau) Efeitos.Brilho(bau.transform.position + Vector3.up, new Color(1f, 0.8f, 0.4f));
                Progresso.Salvar();
            }
            else Jogo.Aviso($"Braseiros acesos: {n}/{braseiros.Count} ({Mathf.CeilToInt(_resta)} s)");
        }

        void Update()
        {
            if (_feito || _resta <= 0f) return;
            _resta -= Time.deltaTime;
            if (_resta <= 0f)
            {
                foreach (var b in braseiros) b.Acender(false, false);
                Jogo.Aviso("As chamas se apagaram... acenda os três mais rápido!");
                Som.Tocar("ui_volta", 0.6f);
            }
        }
    }
}
