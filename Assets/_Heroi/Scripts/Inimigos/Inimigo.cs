using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Inimigo comum (porte do inimigo.gd). Três IAs:
    ///   Investida (javali, golem, escorpião, sapo gigante): persegue, raspa o pé, corre em linha reta; bateu na parede = tonto.
    ///   Corpo (lobo, sapo, soldado, morcego…): corre até o alvo e morde/bate de perto.
    ///   Atirador (burocrata, pirata, espírito…): fica longe e arremessa em arco onde o alvo ESTAVA (dá para sair da frente).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Inimigo : MonoBehaviour, IAlvo
    {
        public enum IA { Investida, Corpo, Atirador }
        public string tipo = "javali";
        public string nomeExibido = "Javali Teimoso";
        public IA ia = IA.Investida;
        public Transform corpo;
        public Animation animacao;      // monstros glTF (clipes legados)
        public Animator animador;       // inimigos humanoides (VRM)
        public string animAndar = "", animCorrer = "", animDano = "", animMorrer = "", animParado = "", animAtaque = "";
        public float vidaMax = 30f, dano = 12f, velMult = 1f;
        public int xp = 12;
        public float alturaMira = 0.7f;
        public float raioVisao = 16f;
        public Color corProjetil = new(1f, 0.6f, 0.2f);
        public bool voador;

        float _vida;
        enum E { Parado, Perseguir, Preparar, Investida, Recuperar, Atordoado, Recuo }
        E _e = E.Parado;
        float _t, _tempo, _tempoRecuo = 0.25f, _cdAtaque, _cdTiro = 1.5f;
        Vector3 _vel, _dirInvestida;
        float _vy;
        CharacterController _cc;
        Vector3 _escala;
        float _piscar;
        Renderer[] _rends;
        MaterialPropertyBlock _mpb;
        GameObject _estrelas;
        bool _morto;

        public bool Vivo => !_morto;
        public float AlturaMira => alturaMira;
        public float Vida01 => Mathf.Clamp01(_vida / vidaMax);
        public string EstadoTexto => _e.ToString();
        public event System.Action<Inimigo> Morreu;
        public event System.Action Atordoou;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _vida = vidaMax;
            _escala = corpo ? corpo.localScale : Vector3.one;
            _rends = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _cdTiro = Random.Range(1f, 2.2f);
        }

        void OnEnable() => Combate.Registrar(this);
        void OnDisable() => Combate.Remover(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _tempo += dt; _t += dt; _cdAtaque -= dt;
            if (_morto) { MorrerAnim(dt); return; }
            if (Jogo.EmDialogo) { Anim(animParado); return; }

            IAliado alvo = EscolherAlvo();
            Vector3 d = alvo != null ? alvo.transform.position - transform.position : Vector3.zero;
            d.y = 0;
            float dist = d.magnitude;
            Vector3 dirn = dist > 0.01f ? d / dist : transform.forward;
            if (alvo == null || !alvo.Vivo) _e = E.Parado;
            if (_e != E.Parado) Jogo.EmCombate();

            Vector3 off = voador ? new Vector3(0, 1.2f + Mathf.Sin(_tempo * 3f) * 0.15f, 0) : Vector3.zero;
            if (_e == E.Recuo)
            {
                _vel = Vector3.MoveTowards(_vel, Vector3.zero, 26f * dt);
                if (_t > _tempoRecuo) { _e = E.Perseguir; _t = 0f; }
            }
            else if (_e == E.Atordoado)
            {
                _vel = Vector3.zero;
                if (_t > _duracaoTonto) { _e = E.Perseguir; _t = 0f; _duracaoTonto = 3.5f; }
            }
            else if (_e == E.Parado)
            {
                _vel = Vector3.MoveTowards(_vel, Vector3.zero, 20f * dt);
                Anim(animParado);
                if (alvo != null && alvo.Vivo && dist < raioVisao) { _e = E.Perseguir; _t = 0f; Jogo.EmCombate(); }
            }
            else switch (ia)
            {
                case IA.Investida: Investida(dt, alvo, dist, dirn, ref off); break;
                case IA.Corpo: Corpo(dt, alvo, dist, dirn, ref off); break;
                case IA.Atirador: Atirador(dt, alvo, dist, dirn); break;
            }
            if (_e != E.Parado && dist > raioVisao * 1.8f) { _e = E.Parado; _t = 0f; }

            // monstro não nada: para na margem (quem voa passa)
            if (!voador && _vel.x * _vel.x + _vel.z * _vel.z > 0.2f && Terreno.PassoNaAgua(transform.position, new Vector3(_vel.x, 0, _vel.z).normalized))
            {
                _vel = Vector3.zero;
                if (_e == E.Investida) { _e = E.Recuperar; _t = 0f; }
            }
            if (_tranco > 0f) { _tranco -= dt; if (_e == E.Perseguir) _vel *= 0.15f; }
            if (_cc.isGrounded && _vy < 0) _vy = -2f; else _vy -= 22f * dt;
            _cc.Move(new Vector3(_vel.x, _vy, _vel.z) * dt);

            if (corpo)
            {
                corpo.localPosition = Vector3.Lerp(corpo.localPosition, off, 1f - Mathf.Exp(-30f * dt));
                corpo.localScale = Vector3.Lerp(corpo.localScale, _escala, 1f - Mathf.Exp(-14f * dt));
            }
            if (_estrelas)
            {
                _estrelas.SetActive(_e == E.Atordoado);
                if (_e == E.Atordoado) _estrelas.transform.Rotate(0, 240f * dt, 0, Space.World);
            }
            Piscar(dt);
        }

        // ------------------------------------------------------------ IAs

        /// <summary>Distância em que o corpo já encosta no herói (as feras lendárias são 2,4x maiores: com um número fixo elas nunca "chegavam").</summary>
        float Toque => Mathf.Max(1.5f, _cc.radius * Mathf.Abs(transform.lossyScale.x) + 0.75f);

        /// <summary>Tem parede ou pedra grande entre o atirador e o alvo? O arremesso faz um arco, então só o que passa da altura da cabeça atrapalha.</summary>
        bool TiroLivre(Vector3 alvo) => !Physics.Linecast(transform.position + Vector3.up * 2.3f, alvo + Vector3.up * 2f, 1 << 0, QueryTriggerInteraction.Ignore);

        void Investida(float dt, IAliado alvo, float dist, Vector3 dirn, ref Vector3 off)
        {
            switch (_e)
            {
                case E.Perseguir:
                    Virar(dirn, dt, 10f);
                    _vel = dirn * 2.8f * velMult;
                    off.y += Mathf.Abs(Mathf.Sin(_tempo * 10f)) * 0.05f;
                    Anim(animAndar);
                    if (dist < Toque + 0.4f) _vel = Vector3.zero;   // encostou: para de empurrar e prepara a investida ali mesmo
                    if (_t > 1.6f && dist < 11f) { _e = E.Preparar; _t = 0f; Som.Tocar("monstro", 0.8f, transform.position); }
                    break;
                case E.Preparar:
                    _vel = Vector3.zero;
                    Virar(dirn, dt, 6f);
                    off.x = Mathf.Sin(_tempo * 60f) * 0.05f;
                    _dirInvestida = dirn;
                    if (_t > 0.9f) { _e = E.Investida; _t = 0f; }
                    break;
                case E.Investida:
                    _vel = _dirInvestida * 15f;
                    off.y += Mathf.Abs(Mathf.Sin(_tempo * 20f)) * 0.08f;
                    Anim(animCorrer != "" ? animCorrer : animAndar, 2f);
                    if (dist < Toque) { alvo.ReceberDano(dano, transform); _e = E.Recuperar; _t = 0f; }
                    else if ((_cc.collisionFlags & CollisionFlags.Sides) != 0 && _t > 0.08f) FicarTonto();
                    else if (_t > 1.3f) { _e = E.Recuperar; _t = 0f; }
                    break;
                case E.Recuperar:
                    _vel = Vector3.MoveTowards(_vel, Vector3.zero, 30f * dt);
                    if (_t > 1f) { _e = E.Perseguir; _t = 0f; }
                    break;
            }
        }

        void Corpo(float dt, IAliado alvo, float dist, Vector3 dirn, ref Vector3 off)
        {
            Virar(dirn, dt, 12f);
            if (dist > Toque)
            {
                _vel = dirn * 6.2f * velMult;
                off.y += Mathf.Abs(Mathf.Sin(_tempo * 14f)) * 0.08f;
                Anim(animCorrer != "" ? animCorrer : animAndar, 1.4f);
            }
            else
            {
                _vel = Vector3.zero;
                if (_cdAtaque <= 0f)
                {
                    _cdAtaque = 1.2f;
                    Anim(animAtaque, 1.2f, true);
                    if (corpo) corpo.localPosition += transform.InverseTransformDirection(dirn) * 0.3f;
                    var a = alvo;
                    StartCoroutine(Depois(0.25f, () => { if (!_morto && _e != E.Atordoado && a != null && Vector3.Distance(a.transform.position, transform.position) < Toque + 0.7f) a.ReceberDano(dano, transform); }));
                }
            }
        }

        void Atirador(float dt, IAliado alvo, float dist, Vector3 dirn)
        {
            Virar(dirn, dt, 8f);
            float quer = dist > 10f || _tapado ? 1f : dist < 6f ? -1f : 0f;
            _vel = dirn * 3.5f * quer * velMult;
            Anim(quer != 0f ? animAndar : animParado);
            _cdTiro -= dt;
            if (_cdTiro <= 0f && dist < 16f)
            {
                _tapado = !TiroLivre(alvo.transform.position);
                if (_tapado) { _cdTiro = 0.5f; return; }   // atrás do muro ninguém acerta: chega mais perto
                _cdTiro = Random.Range(2f, 2.8f);
                Anim(animAtaque, 1f, true);
                Projetil.Lancar(transform.position + Vector3.up * 1.2f, alvo.transform.position, dano, corProjetil, 0.95f);
            }
        }

        static System.Collections.IEnumerator Depois(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        IAliado EscolherAlvo()
        {
            if (Grupo.Isca != null) return Grupo.Isca;
            var heroi = Dario.Atual;
            IAliado melhor = heroi != null && heroi.Vivo ? heroi : null;
            var h = Grupo.Atual ? Grupo.Atual.HildaIA : null;
            if (h != null && (melhor == null || Vector3.Distance(h.transform.position, transform.position) + 1.5f < Vector3.Distance(melhor.transform.position, transform.position)))
                melhor = h;
            return melhor;
        }

        float _duracaoTonto = 3.5f, _tranco; bool _tapado;

        /// <summary>Habilidades do grupo (mímica da Lira, travesseirada...): deixa o inimigo tonto por um tempo.</summary>
        public void Atordoar(float segundos)
        {
            if (_morto) return;
            _duracaoTonto = segundos;
            FicarTonto();
        }

        void FicarTonto()
        {
            _e = E.Atordoado; _t = 0f; _vel = Vector3.zero;
            Atordoou?.Invoke();
            Hud.Atual?.Numero(transform.position + Vector3.up * 1.6f, "ATORDOADO!", new Color(1f, 0.9f, 0.3f), true);
            Som.Tocar("magia2", 0.7f, transform.position);
            if (_estrelas == null) _estrelas = Efeitos.Estrelinhas(transform, alturaMira + 0.9f);
        }

        void Virar(Vector3 dirn, float dt, float rapidez)
        {
            if (dirn.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirn, Vector3.up), Mathf.Clamp01(dt * rapidez));
        }

        /// <summary>Inimigos mais longe de Pedraluz são mais fortes.</summary>
        public void Fortalecer(int niveis)
        {
            if (niveis <= 0) return;
            float k = 1f + 0.25f * niveis;
            vidaMax *= k; _vida = vidaMax; dano *= 1f + 0.15f * niveis; xp = Mathf.RoundToInt(xp * k);
        }

        public void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (_morto) return;
            if (_e == E.Atordoado) qtd *= 2f;
            _vida -= qtd;
            _piscar = 0.12f;
            if (empurrao.sqrMagnitude > 0.0001f && _e != E.Atordoado)
            {
                if (_e == E.Investida) { if (pesado) { FicarTonto(); _vel = empurrao; } }
                else if (pesado) { _e = E.Recuo; _t = 0f; _tempoRecuo = 0.45f; _vel = empurrao; _vy = 3.5f; }
                else _tranco = 0.16f;   // golpe leve só segura o passo: antes cada tapinha recomeçava a contagem e quem investe nunca investia
            }
            if (_e == E.Parado) { _e = E.Perseguir; _t = 0f; }
            string texto = Mathf.RoundToInt(qtd).ToString();
            if (critico) texto = "CRÍTICO! " + texto;
            Hud.Atual?.Numero(transform.position + Vector3.up * (alturaMira + 0.8f), texto, critico ? new Color(1f, 0.85f, 0.35f) : Color.white, critico);
            if (corpo) corpo.localScale = new Vector3(_escala.x * 1.2f, _escala.y * 0.85f, _escala.z * 1.2f);
            Anim(animDano, 1f, true);
            if (_vida <= 0f) Morrer();
            else if (Random.value < 0.5f) Som.Tocar("monstro_dor", 0.6f, transform.position);
        }

        void Morrer()
        {
            _morto = true; _t = 0f;
            Combate.Remover(this);
            _cc.enabled = false;
            Som.Tocar("monstro_morre", 0.9f, transform.position);
            Anim(animMorrer, 1f, true);
            Efeitos.Poeira(transform.position + Vector3.up * 0.3f);
            Jogo.GanharXp(xp);
            if (Random.value < 0.35f)
            {
                int m = Random.Range(2, 8);
                Jogo.GanharMoedas(m);
                Hud.Atual?.Numero(transform.position + Vector3.up * 1.2f, "+" + m + " moedas", new Color(1f, 0.85f, 0.35f), false);
            }
            Morreu?.Invoke(this);
        }

        void MorrerAnim(float dt)
        {
            if (corpo && _t > 0.6f) corpo.localScale = Vector3.Lerp(corpo.localScale, Vector3.zero, dt * 6f);
            if (_t > 1.4f) Destroy(gameObject);
        }

        void Piscar(float dt)
        {
            if (_piscar <= 0f && !_aceso) return;
            _piscar -= dt;
            bool aceso = _piscar > 0f;
            if (aceso == _aceso) return;
            _aceso = aceso;
            if (aceso) { _mpb.SetColor(EMISSAO_COR, Color.white * 0.9f); _mpb.SetFloat(EMISSAO, 1f); }
            foreach (var r in _rends) if (r) r.SetPropertyBlock(aceso ? _mpb : null);
        }
        bool _aceso;
        static readonly int EMISSAO_COR = Shader.PropertyToID("_EmissaoCor"), EMISSAO = Shader.PropertyToID("_Emissao");

        string _animAtual = "";
        void Anim(string nome, float vel = 1f, bool forcar = false)
        {
            if (string.IsNullOrEmpty(nome)) return;
            if (!forcar && _animAtual == nome) return;
            _animAtual = nome;
            if (animador)
            {
                animador.speed = vel;
                animador.CrossFadeInFixedTime(nome, 0.12f);
                return;
            }
            if (animacao == null) return;
            var st = animacao[nome];
            if (st == null) return;
            st.speed = vel;
            animacao.CrossFade(nome, 0.12f);
        }
    }
}
