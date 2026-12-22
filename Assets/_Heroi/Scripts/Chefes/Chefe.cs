using System.Collections;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Base dos chefes (porte do chefe.gd): vida com 3 fases (66% e 33%), dano reduzido (30%) fora da janela
    /// e aumentado (160%) quando o defeito do general aparece; ataques em área avisados no chão e arremessos;
    /// barra de vida no topo da HUD, entrada com faixas de cinema e cartão de nome; morte em câmera lenta.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public abstract class Chefe : MonoBehaviour, IAlvo
    {
        public string nome = "General";
        public string apelido = "";
        public float vidaMax = 600f, danoBase = 14f;
        public float multFora = 0.3f, multDentro = 1.6f;
        public Animator anim;
        public Transform modelo;
        public float alturaMira = 1.6f;

        protected float vida;
        protected int fase = 1;
        protected bool vulneravel, morto, parado = true;
        protected float t, cd = 2f;
        protected CharacterController cc;
        float _vy;
        GameObject _anel;

        public bool Vivo => !morto;
        public float AlturaMira => alturaMira;
        public float Vida01 => Mathf.Clamp01(vida / vidaMax);
        public event System.Action Derrotado;

        protected virtual void Awake()
        {
            cc = GetComponent<CharacterController>();
            vida = vidaMax;
        }

        void OnEnable() => Combate.Registrar(this);
        void OnDisable() => Combate.Remover(this);

        /// <summary>Entrada: faixas de cinema, cartão com nome e apelido, e só então a luta começa.</summary>
        public IEnumerator Entrada()
        {
            parado = true; _entrando = true;   // ninguém bate no chefe enquanto ele se apresenta
            Hud.Atual?.Cinema(true);
            Hud.Atual?.CartaoChefe(nome, apelido);
            Som.Tocar("rugido", 0.9f);
            var cam = Dario.Atual ? Dario.Atual.cam : null;
            if (cam) cam.Apresentar(transform, alturaMira * 1.6f, 2.8f);
            yield return new WaitForSeconds(2.8f);
            Hud.Atual?.Cinema(false);
            Hud.Atual?.BarraChefe(nome, 1f, true); _barra = true;
            parado = false; _entrando = false;
        }
        bool _entrando, _barra, _longe;

        /// <summary>Começa a agir sem a cena de entrada (cópias, ajudantes).</summary>
        public void Ativar() => parado = false;

        protected IAliado Alvo()
        {
            if (Grupo.Isca != null) return Grupo.Isca;
            return Dario.Atual;
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (cc.isGrounded && _vy < 0) _vy = -2f; else _vy -= 22f * dt;
            if (morto || parado || Jogo.EmDialogo) { cc.Move(new Vector3(0, _vy, 0) * dt); Animar(0f); return; }
            t += dt; cd -= dt;
            // o herói foi embora da luta: o chefe espera (os golpes em área seguiam ele pelo mundo inteiro)
            var alvoAgora = Alvo();
            bool longe = alvoAgora == null || Vector3.Distance(alvoAgora.transform.position, transform.position) > 55f;
            if (longe != _longe) { _longe = longe; if (_barra) Hud.Atual?.BarraChefe(nome, Vida01, !longe); }   // a barra só fica na tela de quem está na luta
            if (longe) { cd = Mathf.Max(cd, 1.5f); cc.Move(new Vector3(0, _vy, 0) * dt); Animar(0f); return; }
            Jogo.EmCombate();
            Vector3 v = IA(dt);
            cc.Move(new Vector3(v.x, _vy, v.z) * dt);
            Animar(new Vector3(v.x, 0, v.z).magnitude);
            if (_anel) _anel.transform.Rotate(0, 90f * dt, 0);
        }

        /// <summary>A IA do chefe: devolve a velocidade horizontal desejada.</summary>
        protected abstract Vector3 IA(float dt);

        protected void Olhar(Vector3 p, float dt, float rapidez = 8f)
        {
            var d = p - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Mathf.Clamp01(dt * rapidez));
        }

        protected Vector3 AndarAte(Vector3 p, float vel, float dt, float perto = 2f)
        {
            Olhar(p, dt);
            var d = p - transform.position; d.y = 0;
            return d.magnitude < perto ? Vector3.zero : d.normalized * vel;
        }

        void Animar(float vel)
        {
            if (anim) anim.SetFloat("Vel", vel, 0.1f, Time.deltaTime);
        }

        protected void Acao(string estado, float vel = 1f)
        {
            if (anim) { anim.speed = vel; anim.CrossFadeInFixedTime(estado, 0.1f); }
        }

        // ------------------------------------------------------------ dano

        public virtual void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (morto || _entrando) return;
            float real = qtd * (vulneravel ? multDentro : multFora);
            if (qtd >= 900f) real = vidaMax * 0.3f;   // o Cataclisma dói, mas não mata um general de uma vez
            vida -= real;
            Hud.Atual?.Numero(transform.position + Vector3.up * (alturaMira + 0.8f), (critico ? "CRÍTICO! " : "") + Mathf.RoundToInt(real), vulneravel ? new Color(1f, 0.95f, 0.5f) : new Color(0.78f, 0.78f, 0.85f), vulneravel);
            if (!vulneravel && !critico && Random.value < 0.25f)
                Hud.Atual?.Numero(transform.position + Vector3.up * (alturaMira + 1.5f), "Quase nada!", new Color(0.8f, 0.8f, 0.9f), false);
            Hud.Atual?.BarraChefe(nome, Vida01, true);
            AoApanhar(real, pesado);
            int nova = vida < vidaMax * 0.33f ? 3 : vida < vidaMax * 0.66f ? 2 : 1;
            if (nova != fase) { fase = nova; FaseMudou(fase); }
            if (vida <= 0f) Morrer();
        }

        protected virtual void AoApanhar(float qtd, bool pesado) { }
        protected virtual void FaseMudou(int f) { Jogo.Aviso($"{nome} se irritou!"); }

        void Morrer()
        {
            morto = true; vulneravel = false;
            Combate.Remover(this);
            if (_anel) Destroy(_anel);
            Hud.Atual?.BarraChefe(nome, 0f, false);
            Hud.Atual?.BarraDiscurso(null, -1f);
            Combate.CameraLenta(0.35f, 1.2f);
            Efeitos.Explosao(transform.position, 4f);
            Dario.Atual?.cam.Tremer(0.6f);
            Acao("Death01");
            Som.Tocar("nivel", 1f);
            bool ela = nome.StartsWith("Madame") || nome.StartsWith("Condessa") || nome == "Mirabel";
            Jogo.Aviso($"{nome} foi derrotad{(ela ? "a" : "o")}!");
            Jogo.GanharXp(200);
            Derrotado?.Invoke();
        }

        /// <summary>Janela de dano: o defeito do general aparece.</summary>
        protected void AbrirJanela(float segundos, string texto = "")
        {
            // já estava aberta: só estica (antes a primeira contagem fechava a segunda no meio)
            _fimJanela = Mathf.Max(vulneravel ? _fimJanela : 0f, Time.time + segundos);
            bool nova = !vulneravel; vulneravel = true;
            if (texto != "") Hud.Atual?.Numero(transform.position + Vector3.up * (alturaMira + 1.4f), texto, new Color(1f, 0.85f, 0.3f), true);
            if (_anel == null) { _anel = Efeitos.AnelChao(transform.position, 1.3f, new Color(1f, 0.85f, 0.3f)); _anel.transform.SetParent(transform, true); }
            _anel.SetActive(true);
            if (nova) StartCoroutine(Janela());
        }
        float _fimJanela;

        IEnumerator Janela()
        {
            while (!morto && vulneravel && Time.time < _fimJanela) yield return null;
            vulneravel = false; if (_anel) _anel.SetActive(false);
        }

        // ------------------------------------------------------------ ataques

        /// <summary>Círculo no chão que explode depois de "atraso" segundos (dá tempo de sair ou rolar).</summary>
        protected void Area(Vector3 pos, float raio, float atraso, float dano, Color cor) => StartCoroutine(AreaCo(pos, raio, atraso, dano, cor));

        IEnumerator AreaCo(Vector3 pos, float raio, float atraso, float dano, Color cor)
        {
            var anel = Efeitos.AnelChao(pos, raio, cor);
            var dentro = Efeitos.AnelChao(pos, 0.1f, cor);
            for (float k = 0; k < atraso; k += Time.deltaTime)
            {
                if (dentro) dentro.transform.localScale = new Vector3(raio * 10f * k / atraso, 1, raio * 10f * k / atraso);
                yield return null;
            }
            Destroy(anel); Destroy(dentro);
            Efeitos.Impacto(pos, raio);
            Som.Tocar("acerto", 0.9f, pos);
            foreach (var v in Combate.Aliados())
                if (v != null && v.Vivo)
                {
                    var p = v.transform.position; p.y = pos.y;
                    if (Vector3.Distance(p, pos) < raio) v.ReceberDano(dano, transform);
                }
        }

        protected void Arremesso(Vector3 destino, float dano, Color cor, float tempo = 1f)
            => Projetil.Lancar(transform.position + Vector3.up * 1.8f, destino, dano, cor, tempo, 0.5f);
    }
}
