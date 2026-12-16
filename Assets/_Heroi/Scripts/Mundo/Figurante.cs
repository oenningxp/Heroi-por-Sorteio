using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Morador figurante (dá vida às vilas): anda pela rua em volta da praça, para, conversa com quem está perto,
    /// olha para o Dario quando ele chega e diz uma fala curta se o jogador apertar E.
    /// Criado pelo Povo com uma das variações de cor (cabelo, pele e roupa) do modelo base.
    /// </summary>
    public class Figurante : MonoBehaviour
    {
        public Animator anim;
        public Renderer[] corpo;
        public Vector3 centro;
        public float raioRua = 30f;      // anel da rua em volta da praça
        public float raioPraca = 12f;    // praça (círculo do meio)
        public float vel = 1.25f;
        public bool parado;              // fica no lugar (fila, balcão, multidão)
        public string clipeParado = "";  // "" = respira; "Idle_Talking_Loop" etc.

        enum Estado { Esperando, AnelAndando, PracaAndando }
        Estado _estado;
        float _t, _angAlvo, _ang, _r, _rAlvo;
        Vector3 _alvoPraca;
        static readonly int VEL = Animator.StringToHash("Vel"), CONVERSA = Animator.StringToHash("Conversa");

        void Start()
        {
            if (anim) anim.cullingMode = AnimatorCullingMode.CullCompletely;
            var p = transform.position - centro; p.y = 0;
            _ang = Mathf.Atan2(p.z, p.x); _r = p.magnitude;
            if (parado)
            {
                if (anim && clipeParado == "Idle_Talking_Loop") anim.SetBool(CONVERSA, true);
                return;
            }
            _t = Random.Range(0.5f, 6f);
            _estado = Estado.Esperando;
        }

        void Update()
        {
            if (parado) return;
            var d = Dario.Atual;
            // o Dario chegou perto: para e olha
            if (d)
            {
                Vector3 v = d.transform.position - transform.position; v.y = 0;
                if (v.sqrMagnitude < 6.5f || (Jogo.EmDialogo && v.sqrMagnitude < 16f))
                {
                    if (anim) anim.SetFloat(VEL, 0f, 0.15f, Time.deltaTime);
                    if (v.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 1f - Mathf.Exp(-5f * Time.deltaTime));
                    return;
                }
            }
            _t -= Time.deltaTime;
            switch (_estado)
            {
                case Estado.Esperando:
                    if (anim) anim.SetFloat(VEL, 0f, 0.2f, Time.deltaTime);
                    if (_t <= 0f) Decidir();
                    break;
                case Estado.AnelAndando:
                {
                    float passo = vel / Mathf.Max(_r, 1f) * Time.deltaTime;
                    float dif = Mathf.DeltaAngle(_ang * Mathf.Rad2Deg, _angAlvo * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    _r = Mathf.MoveTowards(_r, _rAlvo, 0.4f * Time.deltaTime);
                    if (Mathf.Abs(dif) < passo || _t <= 0f) { Parar(); break; }
                    _ang += Mathf.Sign(dif) * passo;
                    MoverPara(centro + new Vector3(Mathf.Cos(_ang), 0, Mathf.Sin(_ang)) * _r);
                    break;
                }
                case Estado.PracaAndando:
                {
                    var p = transform.position; var dir = _alvoPraca - p; dir.y = 0;
                    if (dir.magnitude < 0.3f || _t <= 0f) { Parar(); break; }
                    MoverPara(p + dir.normalized * Mathf.Min(dir.magnitude, vel * Time.deltaTime));
                    break;
                }
            }
        }

        void Decidir()
        {
            float sorte = Random.value;
            if (sorte < 0.62f)
            {
                // anda um pedaço da rua
                _estado = Estado.AnelAndando;
                var p = transform.position - centro; p.y = 0;
                _ang = Mathf.Atan2(p.z, p.x); _r = p.magnitude;
                _rAlvo = raioRua + Random.Range(-1.4f, 1.4f);
                _angAlvo = _ang + Random.Range(0.4f, 1.4f) * (Random.value < 0.5f ? -1f : 1f);
                _t = 40f;
            }
            else if (sorte < 0.82f && raioPraca > 3f)
            {
                // atravessa a praça
                _estado = Estado.PracaAndando;
                var a = Random.Range(0f, Mathf.PI * 2f);
                _alvoPraca = centro + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(4.5f, raioPraca);
                _t = 30f;
            }
            else { _estado = Estado.Esperando; _t = Random.Range(3f, 8f); }
        }

        void Parar()
        {
            _estado = Estado.Esperando;
            _t = Random.Range(2.5f, 9f);
        }

        void MoverPara(Vector3 p)
        {
            p.y = Terreno.Altura(p.x, p.z);
            var dir = p - transform.position; dir.y = 0;
            if (dir.sqrMagnitude > 0.00001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-6f * Time.deltaTime));
            float v = dir.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            transform.position = p;
            if (anim) anim.SetFloat(VEL, v, 0.15f, Time.deltaTime);
        }

        /// <summary>Troca a roupa/cabelo/pele (material da variação).</summary>
        public void Vestir(Material m)
        {
            if (m == null || corpo == null) return;
            foreach (var r in corpo) if (r) r.sharedMaterial = m;
        }
    }
}
