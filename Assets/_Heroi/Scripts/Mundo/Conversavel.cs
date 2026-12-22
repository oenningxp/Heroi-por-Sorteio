using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Personagem com quem o Dario conversa (aperte E perto dele). Vira para o herói e respira.</summary>
    public class Conversavel : MonoBehaviour
    {
        public string nome = "Celestina";
        public string acao = "Falar";
        public float raio = 2.6f;
        public List<Fala> falas = new();
        public string[] respostas;
        public List<Fala> depoisResposta0 = new(), depoisResposta1 = new(), depoisResposta2 = new();
        public Animator anim;
        public bool girar = true;   // companheiras giram pelo próprio script
        /// <summary>Se definido (história), roda isto no lugar das falas.</summary>
        public System.Action acaoCustom;

        const int CURA = 30;   // preço da cura da Celestina
        static Conversavel _perto;
        float _dist;
        Quaternion _rotInicial;

        void Start() { _rotInicial = transform.rotation; _doGrupo = GetComponent<Companheira>(); }
        bool _doGrupo; float _tParado;

        void Update()
        {
            var d = Dario.Atual;
            if (d == null || Dialogo.Atual == null) return;
            float dist = Vector3.Distance(d.transform.position, transform.position);
            bool pertoAgora = dist < raio && !Jogo.EmDialogo && !Jogo.EmCena && (acaoCustom != null || (falas != null && falas.Count > 0));

            if (_doGrupo)
            {
                _tParado = d.VelocidadeAtual < 0.2f && dist < 2f && !Jogo.EmCombateAgora ? _tParado + Time.deltaTime : 0f;
                pertoAgora &= _tParado > 1.2f;
            }
            // dois por perto: fala com o mais próximo, e quem tem assunto de missão ganha um passo de vantagem
            _dist = dist - (acaoCustom != null ? 0.9f : 0f);
            if (pertoAgora && (_perto == null || _perto == this || _dist < _perto._dist - 0.15f)) { _perto = this; Hud.Atual?.Interacao(acao + " com " + nome); }
            else if (_perto == this) { _perto = null; Hud.Atual?.Interacao(null); }

            // olha para o herói quando ele chega perto
            Quaternion alvo = _rotInicial;
            if (dist < raio * 2f)
            {
                Vector3 v = d.transform.position - transform.position; v.y = 0;
                if (v.sqrMagnitude > 0.01f) alvo = Quaternion.LookRotation(v);
            }
            if (girar) transform.rotation = Quaternion.Slerp(transform.rotation, alvo, 1f - Mathf.Exp(-4f * Time.deltaTime));

            if (_perto == this && Controles.Interagir.WasPressedThisFrame())
            {
                if (acaoCustom != null) { _perto = null; Hud.Atual?.Interacao(null); acaoCustom(); }
                else if (falas != null && falas.Count > 0) Dialogo.Atual.Abrir(falas, respostas, Responder);
            }
        }

        void Responder(int i)
        {
            var lista = i == 0 ? depoisResposta0 : i == 1 ? depoisResposta1 : depoisResposta2;
            if (i == 0 && Dario.Atual && nome == "Celestina")
            {
                if (Jogo.Moedas < CURA) { Dialogo.Atual.Abrir(new[] { new Fala(nome, $"São {CURA} moedas. Você tem {Jogo.Moedas}. Fé eu aceito fiado. Cura, não.") }); return; }
                Dario.Atual.Curar(9999f); Jogo.GastarMoedas(CURA);
            }
            if (lista != null && lista.Count > 0) Dialogo.Atual.Abrir(lista);
        }
    }
}
