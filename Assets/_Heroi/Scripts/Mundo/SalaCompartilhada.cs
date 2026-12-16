using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Sala compartilhada (casa por dentro): toda porta de casa leva para cá. Ao entrar, aparece um morador diferente
    /// (modelo, cor e fala sorteados pela porta) — parece que cada casa tem sua família.
    /// </summary>
    public class SalaCompartilhada : MonoBehaviour
    {
        public string tipo = "casa";
        public Vector3 lugarMorador;
        public float yawMorador;
        public List<Fala> falas = new();
        GameObject _morador;

        void OnEnable() => Portal.AoEntrarEmCasa += Entrou;
        void OnDisable() => Portal.AoEntrarEmCasa -= Entrou;

        void Entrou(Portal p)
        {
            if (p.tipoInterior != tipo) return;
            if (_morador) Destroy(_morador);
            int semente = Mathf.RoundToInt(p.transform.position.x * 13f + p.transform.position.z * 7f);
            _morador = Povo.Avulso(lugarMorador, yawMorador, semente, "", transform);
            if (_morador == null) return;
            var conv = _morador.GetComponent<Conversavel>();
            if (conv && falas.Count > 0)
            {
                var f = falas[Mathf.Abs(semente) % falas.Count];
                conv.nome = f.quem; conv.falas = new List<Fala> { f };
            }
        }
    }
}
