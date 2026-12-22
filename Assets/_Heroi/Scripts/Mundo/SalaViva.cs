using UnityEngine;

namespace Heroi
{
    /// <summary>Uma sala por dentro: as luzes só ficam acesas quando o herói está nela.</summary>
    public class SalaViva : MonoBehaviour
    {
        public GameObject luzes;
        public float raio = 26f;
        float _t;

        void Start() { if (luzes) luzes.SetActive(false); }

        void Update()
        {
            _t -= Time.unscaledDeltaTime;
            if (_t > 0f || !luzes) return;
            _t = 0.25f;
            var d = Dario.Atual;
            bool dentro = d && (d.transform.position - transform.position).sqrMagnitude < raio * raio;
            if (luzes.activeSelf != dentro) luzes.SetActive(dentro);
        }
    }
}
