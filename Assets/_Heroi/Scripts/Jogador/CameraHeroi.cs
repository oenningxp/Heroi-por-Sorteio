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
        readonly CameraConversa _conversa = new();

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _dist = distancia;
            if (alvo) { Yaw = alvo.eulerAngles.y; _pivoSuave = alvo.position + Vector3.up * alturaPivo; }
        }

        // ------------------------------------------------------------ câmera de cinema (apresentação de chefes)
        Transform _foco; float _focoAltura, _focoT, _focoDur, _focoYaw0;

        /// <summary>Por "dur" segundos a câmera sai do herói e gira devagar em volta do alvo, de baixo para cima.</summary>
        public void Apresentar(Transform foco, float altura, float dur)
        {
            if (!foco) return;
            _foco = foco; _focoAltura = Mathf.Max(1.5f, altura); _focoT = 0f; _focoDur = dur;
            Vector3 d = transform.position - foco.position; d.y = 0;
            _focoYaw0 = d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : Yaw + 180f;
        }

        bool Cinema(float dt)
        {
            if (!_foco) return false;
            _focoT += dt;
            float k = Mathf.Clamp01(_focoT / _focoDur);
            if (k >= 1f) { _foco = null; return false; }
            float e = k * k * (3f - 2f * k);
            float yaw = _focoYaw0 - 35f + 70f * e;
            float dist = _focoAltura * 2.4f + 3f;
            Vector3 olho = _foco.position + Vector3.up * _focoAltura * 0.6f;
            Vector3 pos = _foco.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * dist + Vector3.up * Mathf.Lerp(0.6f, _focoAltura * 1.1f, e);
            // parede, barraca ou placa no meio do caminho: a câmera chega mais perto em vez de olhar para as costas dela
            if (Physics.SphereCast(olho, 0.3f, (pos - olho).normalized, out var tapa, (pos - olho).magnitude, colisao, QueryTriggerInteraction.Ignore) && !tapa.transform.IsChildOf(_foco))
                pos = olho + (pos - olho).normalized * Mathf.Max(2.2f, tapa.distance - 0.2f);
            float ch = Terreno.Altura(pos.x, pos.z) + 0.8f; if (pos.y < ch) pos.y = ch;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(olho - pos);
            return true;
        }

        public void Tremer(float forca) => _tremor = Mathf.Max(_tremor, forca);
        public void KickFov(float graus) => _fovKick = Mathf.Max(_fovKick, graus);

        /// <summary>Direção "para frente" da câmera no chão (para mover o personagem).</summary>
        public Vector3 FrenteChao => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        public Vector3 DireitaChao => Quaternion.Euler(0, Yaw, 0) * Vector3.right;

        /// <summary>Gira a câmera para trás do herói olhando na direção yaw.</summary>
        /// <summary>Áreas de onde a câmera não sai enquanto o herói estiver dentro (convés dos navios).</summary>
        public static readonly System.Collections.Generic.List<Bounds> Cercas = new();

        public void Olhar(float yaw)
        {
            Yaw = yaw;
        }

        void LateUpdate()
        {
            if (alvo == null) return;
            Controles.Garantir();
            float dt = Time.unscaledDeltaTime;
            if (Cinema(dt)) return;
            bool cursorLivre = Cursor.lockState != CursorLockMode.Locked;

            if (!cursorLivre && !Troca.RodaAberta)
            {
                Vector2 m = Controles.Olhar.ReadValue<Vector2>();
                Yaw += m.x * sensMouse;
                _pitch -= m.y * sensMouse;
            }
            Vector2 c = Jogo.Pausado || Jogo.EmDialogo ? Vector2.zero : Controles.OlharControle.ReadValue<Vector2>();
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
            // no convés a câmera fica do lado de dentro da amurada (de fora, o casco tapava um terço da tela)
            foreach (var cerca in Cercas)
                if (cerca.Contains(_pivoSuave))
                {
                    float sai = livre;
                    if (Mathf.Abs(atras.x) > 1e-4f) sai = Mathf.Min(sai, ((atras.x > 0 ? cerca.max.x : cerca.min.x) - _pivoSuave.x) / atras.x);
                    if (Mathf.Abs(atras.z) > 1e-4f) sai = Mathf.Min(sai, ((atras.z > 0 ? cerca.max.z : cerca.min.z) - _pivoSuave.z) / atras.z);
                    livre = Mathf.Max(1.6f, sai);
                }
            // encolhe na hora (não atravessa parede), volta devagar
            _dist = livre < _dist ? livre : Mathf.Lerp(_dist, livre, 1f - Mathf.Exp(-5f * dt));

            Vector3 pos = _pivoSuave + atras * _dist + rot * new Vector3(0.35f, 0, 0);
            if (_tremor > 0f)
            {
                pos += Random.insideUnitSphere * _tremor * 0.25f;
                _tremor = Mathf.MoveTowards(_tremor, 0f, dt * 2.2f);
            }
            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 25f);
            float fov = fovBase + _fovKick;
            _conversa.Aplicar(ref pos, ref rot, ref fov, dt, colisao);
            // a câmera não mergulha: por baixo a superfície da água não existe
            if (pos.y < Terreno.AGUA + 0.35f && !Terreno.EhInterior(pos) && Terreno.Altura(pos.x, pos.z) < Terreno.AGUA) pos.y = Terreno.AGUA + 0.35f;
            transform.SetPositionAndRotation(pos, rot);
            if (_cam) _cam.fieldOfView = fov;
        }
    }
}
