using UnityEngine;

namespace Heroi
{
    /// <summary>Rastro da lâmina: um TrailRenderer na ponta da espada que só emite na hora do golpe.</summary>
    [RequireComponent(typeof(TrailRenderer))]
    public class Rastro : MonoBehaviour
    {
        public static Rastro Atual { get; private set; }
        public bool ativo;
        TrailRenderer _tr;

        void Awake()
        {
            Atual = this;
            _tr = GetComponent<TrailRenderer>();
            _tr.emitting = false;
        }

        void LateUpdate() => _tr.emitting = ativo;
    }
}
