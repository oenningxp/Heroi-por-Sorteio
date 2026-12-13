using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Câmera de terceira pessoa: órbita com mouse/controle, braço que encolhe ao bater em parede,
    /// enquadramento do alvo travado, tremor e "kick" de FOV.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraHeroi : MonoBehaviour
    {
        public Transform alvo;
        public float distancia = 4.6f;
        public float alturaPivo = 1.45f;
        public float sensMouse = 0.11f;
        public float sensControle = 160f;
        public float pitchMin = -35f, pitchMax = 65f;
        public float fovBase = 58f;
        public LayerMask colisao = ~0;

        public float Yaw { get; private set; }
        float _pitch = 12f;
        float _dist;
        float _tremor;
        float _fovKick;
        Camera _cam;
        Vector3 _pivoSuave;

        public Transform AlvoTravado { get; set; }

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _dist = distancia;
            if (alvo) { Yaw = alvo.eulerAngles.y; _pivoSuave = alvo.position + Vector3.up * alturaPivo; }
        }

        public void Tremer(float forca) => _tremor = Mathf.Max(_tremor, forca);
        public void KickFov(float graus) => _fovKick = Mathf.Max(_fovKick, graus);

        /// <summary>Direção "para frente" da câmera no chão (para mover o personagem).</summary>
        public Vector3 FrenteChao => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        public Vector3 DireitaChao => Quaternion.Euler(0, Yaw, 0) * Vector3.right;

        /// <summary>Gira a câmera para trás do herói olhando na direção yaw.</summary>
        public void Olhar(float yaw)
        {
            Yaw = yaw;
        }

        void LateUpdate()
        {
            if (alvo == null) return;
            Controles.Garantir();
            float dt = Time.unscaledDeltaTime;
            bool cursorLivre = Cursor.lockState != CursorLockMode.Locked;

            if (!cursorLivre)
            {
                Vector2 m = Controles.Olhar.ReadValue<Vector2>();
                Yaw += m.x * sensMouse;
                _pitch -= m.y * sensMouse;
            }
            Vector2 c = Controles.OlharControle.ReadValue<Vector2>();
            Yaw += c.x * sensControle * dt;
            _pitch -= c.y * sensControle * 0.7f * dt;

            // alvo travado: a câmera gira sozinha para enquadrar o herói e o alvo
            if (AlvoTravado != null)
            {
                Vector3 d = AlvoTravado.position - alvo.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f)
                {
                    float yawAlvo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    Yaw = Mathf.LerpAngle(Yaw, yawAlvo, 1f - Mathf.Exp(-6f * dt));
                    _pitch = Mathf.Lerp(_pitch, 14f, 1f - Mathf.Exp(-3f * dt));
                }
            }
            _pitch = Mathf.Clamp(_pitch, pitchMin, pitchMax);

            Vector3 pivo = alvo.position + Vector3.up * alturaPivo;
            _pivoSuave = Vector3.Lerp(_pivoSuave, pivo, 1f - Mathf.Exp(-18f * dt));
            Quaternion rot = Quaternion.Euler(_pitch, Yaw, 0);
            Vector3 atras = rot * Vector3.back;

            float desejada = distancia * (AlvoTravado ? 1.12f : 1f);
            float livre = desejada;
            if (Physics.SphereCast(_pivoSuave, 0.25f, atras, out var hit, desejada, colisao, QueryTriggerInteraction.Ignore))
                livre = Mathf.Max(0.6f, hit.distance - 0.1f);
            // encolhe na hora (não atravessa parede), volta devagar
            _dist = livre < _dist ? livre : Mathf.Lerp(_dist, livre, 1f - Mathf.Exp(-5f * dt));

            Vector3 pos = _pivoSuave + atras * _dist + rot * new Vector3(0.35f, 0, 0);
            if (_tremor > 0f)
            {
                pos += Random.insideUnitSphere * _tremor * 0.25f;
                _tremor = Mathf.MoveTowards(_tremor, 0f, dt * 2.2f);
            }
            transform.SetPositionAndRotation(pos, rot);

            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 25f);
            if (_cam) _cam.fieldOfView = fovBase + _fovKick;
        }
    }
}
