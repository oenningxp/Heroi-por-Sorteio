using UnityEngine;

namespace Heroi
{
    /// <summary>O porco fugido do prólogo: foge do Dario pela praça; pega quando encosta nele.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Porco : MonoBehaviour
    {
        public Animation anim;
        public string animCorrer = "", animParado = "";
        public Vector3 centro;
        public float raioPraca = 15f;
        public event System.Action Pego;
        public bool fugindoDeVez;
        public Vector3 destinoFuga;

        CharacterController _cc;
        float _vy, _tGiro;
        Vector3 _dirVaga;
        bool _pego;
        float _cansaco;
        public bool FoiPego => _pego;

        void Awake() { _cc = GetComponent<CharacterController>(); _dirVaga = Random.insideUnitSphere; _dirVaga.y = 0; }

        void Update()
        {
            float dt = Time.deltaTime;
            var d = Dario.Atual;
            if (d == null) return;
            Vector3 v;
            if (fugindoDeVez)
            {
                v = destinoFuga - transform.position; v.y = 0;
                if (v.magnitude < 2f) { Destroy(gameObject); return; }
                v = v.normalized * 9f;
            }
            else
            {
                Vector3 longe = transform.position - d.transform.position; longe.y = 0;
                float dist = longe.magnitude;
                if (dist < 1.7f && !_pego && !Jogo.EmDialogo) { _pego = true; Pego?.Invoke(); }
                if (dist < 9f) _cansaco += dt;   // depois de ~20 s de perseguição ele cansa
                if (dist < 9f)
                {
                    // foge, mas sem sair da praça (desvia para o lado quando chega na borda)
                    Vector3 dir = longe.normalized;
                    Vector3 paraCentro = centro - transform.position; paraCentro.y = 0;
                    if (paraCentro.magnitude > raioPraca * 0.75f) dir = (dir + paraCentro.normalized * 1.6f).normalized;
                    _tGiro -= dt;
                    if (_tGiro <= 0f) { _tGiro = Random.Range(0.6f, 1.4f); _dirVaga = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * dir; }
                    float cansado = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((_cansaco - 12f) / 12f));
                    v = Vector3.Lerp(dir, _dirVaga, 0.35f).normalized * (dist < 3f ? 5.2f : 4.4f) * cansado;
                }
                else v = Vector3.zero;
            }
            if (_cc.isGrounded && _vy < 0f) _vy = -2f; else _vy -= 20f * dt;
            _cc.Move(new Vector3(v.x, _vy, v.z) * dt);
            if (v.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(v.x, 0, v.z)), dt * 10f);
            if (anim)
            {
                string n = v.sqrMagnitude > 0.1f ? animCorrer : animParado;
                if (!string.IsNullOrEmpty(n) && !anim.IsPlaying(n)) anim.CrossFade(n, 0.15f);
            }
        }
    }
}
