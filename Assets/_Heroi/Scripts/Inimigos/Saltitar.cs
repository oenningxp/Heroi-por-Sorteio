using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Animação procedural para os monstros do Tripo que não são humanoides (javali, lobo, caranguejo, morcego...):
    /// quica e balança ao andar, respira parado, bate asas se voa. Mexe só no "corpo" (filho visual).
    /// </summary>
    public class Saltitar : MonoBehaviour
    {
        public Transform corpo;
        public bool voa;
        public float altura = 1f;   // altura do bicho (para a amplitude)
        Vector3 _ultima, _escala0, _pos0;
        float _fase, _vel;

        void Start()
        {
            if (corpo == null) corpo = transform;
            _ultima = transform.position; _escala0 = corpo.localScale; _pos0 = corpo.localPosition;
            _fase = Random.value * 10f;
        }

        void LateUpdate()
        {
            var p = transform.position; var d = p - _ultima; d.y = 0; _ultima = p;
            float v = d.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _vel = Mathf.Lerp(_vel, v, 1f - Mathf.Exp(-8f * Time.deltaTime));
            float k = Mathf.Clamp01(_vel / 4f);
            _fase += Time.deltaTime * Mathf.Lerp(2.2f, 11f, k);
            float s = Mathf.Sin(_fase);
            float pulo = voa ? (0.18f + Mathf.Sin(_fase * 0.5f) * 0.12f) : Mathf.Abs(s) * 0.16f * k;
            corpo.localPosition = _pos0 + Vector3.up * pulo * altura;
            float estica = voa ? 0.05f * s : (k > 0.05f ? 0.07f * s * k : 0.025f * Mathf.Sin(_fase * 0.8f));
            corpo.localScale = new Vector3(_escala0.x * (1f - estica * 0.5f), _escala0.y * (1f + estica), _escala0.z * (1f - estica * 0.5f));
            corpo.localRotation = Quaternion.Euler(voa ? 4f * s : 3f * k * Mathf.Cos(_fase), 0, (voa ? 6f : 5f) * k * Mathf.Cos(_fase * 0.5f));
        }
    }
}
