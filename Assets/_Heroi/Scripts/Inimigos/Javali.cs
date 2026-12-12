using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Javali. Porte da IA "javali" do inimigo.gd: persegue, para e raspa o pé (aviso), faz investida em linha reta,
    /// se bater na parede fica tonto (e leva dano dobrado). Na investida só para com golpe pesado.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Javali : MonoBehaviour, IAlvo
    {
        public Transform corpo;                 // o modelo (balança, pisca, encolhe)
        public Animation animacao;              // clipes legados do glTF (pode ser nulo)
        public string animAndar = "", animCorrer = "", animDano = "", animMorrer = "", animParado = "";
        public float vidaMax = 30f;
        public float dano = 12f;
        public int xp = 12;
        public float alturaMira = 0.7f;
        public float raioVisao = 16f;

        float _vida;
        enum E { Parado, Perseguir, Preparar, Investida, Recuperar, Atordoado, Recuo }
        E _e = E.Parado;
        float _t, _tempo, _tempoRecuo = 0.25f;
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
        public bool Atordoado => _e == E.Atordoado;
        public string EstadoTexto => _e.ToString();

        public event System.Action<Javali> Morreu;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _vida = vidaMax;
            _escala = corpo ? corpo.localScale : Vector3.one;
            _rends = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        void OnEnable() => Combate.Registrar(this);
        void OnDisable() => Combate.Remover(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _tempo += dt; _t += dt;
            if (_morto) { MorrerAnim(dt); return; }

            var heroi = Dario.Atual;
            IAliado alvo = EscolherAlvo(heroi);
            Vector3 d = alvo != null ? alvo.transform.position - transform.position : Vector3.zero;
            d.y = 0;
            float dist = d.magnitude;
            Vector3 dirn = dist > 0.01f ? d / dist : transform.forward;
            if (alvo == null || !alvo.Vivo) { _e = E.Parado; }

            if (_e != E.Parado) Jogo.EmCombate();   // luta acontecendo: segura a música e as decisões do grupo
            Vector3 offCorpo = Vector3.zero;
            switch (_e)
            {
                case E.Parado:
                    _vel = Vector3.MoveTowards(_vel, Vector3.zero, 20f * dt);
                    if (alvo != null && alvo.Vivo && dist < raioVisao) { _e = E.Perseguir; _t = 0f; Jogo.EmCombate(); }
                    Anim(animParado);
                    break;
                case E.Perseguir:
                    Virar(dirn, dt, 10f);
                    _vel = dirn * 2.8f;
                    offCorpo.y = Mathf.Abs(Mathf.Sin(_tempo * 10f)) * 0.05f;
                    Anim(animAndar);
                    if (_t > 1.6f && dist < 11f && dist > 2.5f) { _e = E.Preparar; _t = 0f; Som.Tocar("monstro", 0.8f, transform.position); }
                    if (dist > raioVisao * 1.6f) { _e = E.Parado; _t = 0f; }
                    break;
                case E.Preparar:
                    _vel = Vector3.zero;
                    Virar(dirn, dt, 6f);
                    offCorpo.x = Mathf.Sin(_tempo * 60f) * 0.05f;     // raspa o pé: treme antes de correr
                    _dirInvestida = dirn;
                    if (_t > 0.9f) { _e = E.Investida; _t = 0f; }
                    break;
                case E.Investida:
                    _vel = _dirInvestida * 15f;
                    offCorpo.y = Mathf.Abs(Mathf.Sin(_tempo * 20f)) * 0.08f;
                    Anim(animCorrer != "" ? animCorrer : animAndar, 2f);
                    Jogo.EmCombate();
                    if (dist < 1.5f)
                    {
                        alvo.ReceberDano(dano, transform);
                        _e = E.Recuperar; _t = 0f;
                    }
                    else if ((_cc.collisionFlags & CollisionFlags.Sides) != 0 && _t > 0.08f)
                    {
                        FicarTonto();
                    }
                    else if (_t > 1.3f) { _e = E.Recuperar; _t = 0f; }
                    break;
                case E.Recuperar:
                    _vel = Vector3.MoveTowards(_vel, Vector3.zero, 30f * dt);
                    if (_t > 1f) { _e = E.Perseguir; _t = 0f; }
                    break;
                case E.Atordoado:
                    _vel = Vector3.zero;
                    if (_t > 3.5f) { _e = E.Perseguir; _t = 0f; }
                    break;
                case E.Recuo:
                    _vel = Vector3.MoveTowards(_vel, Vector3.zero, 26f * dt);
                    if (_t > _tempoRecuo) { _e = E.Perseguir; _t = 0f; }
                    break;
            }

            if (_cc.isGrounded && _vy < 0) _vy = -2f; else _vy -= 22f * dt;
            _cc.Move(new Vector3(_vel.x, _vy, _vel.z) * dt);

            if (corpo)
            {
                corpo.localPosition = Vector3.Lerp(corpo.localPosition, offCorpo, 1f - Mathf.Exp(-30f * dt));
                corpo.localScale = Vector3.Lerp(corpo.localScale, _escala, 1f - Mathf.Exp(-14f * dt));
            }
            if (_estrelas)
            {
                _estrelas.SetActive(_e == E.Atordoado);
                if (_e == E.Atordoado) _estrelas.transform.Rotate(0, 240f * dt, 0, Space.World);
            }
            Piscar(dt);
        }

        IAliado EscolherAlvo(Dario heroi)
        {
            if (Grupo.Isca != null) return Grupo.Isca;
            IAliado melhor = heroi != null && heroi.Vivo ? heroi : null;
            var h = Grupo.Atual ? Grupo.Atual.hilda : null;
            if (h != null && (melhor == null || Vector3.Distance(h.transform.position, transform.position) + 1.5f < Vector3.Distance(melhor.transform.position, transform.position)))
                melhor = h;
            return melhor;
        }

        void FicarTonto()
        {
            _e = E.Atordoado; _t = 0f;
            _vel = Vector3.zero;
            Hud.Atual?.Numero(transform.position + Vector3.up * 1.6f, "ATORDOADO!", new Color(1f, 0.9f, 0.3f), true);
            Som.Tocar("magia2", 0.7f, transform.position);
            if (_estrelas == null) _estrelas = Efeitos.Estrelinhas(transform, alturaMira + 0.9f);
        }

        void Virar(Vector3 dirn, float dt, float rapidez)
        {
            Quaternion alvo = Quaternion.LookRotation(dirn, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, alvo, Mathf.Clamp01(dt * rapidez));
        }

        public void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado)
        {
            if (_morto) return;
            if (_e == E.Atordoado) qtd *= 2f;
            _vida -= qtd;
            _piscar = 0.12f;
            if (empurrao.sqrMagnitude > 0.0001f && _e != E.Atordoado)
            {
                if (_e == E.Investida)
                {
                    if (pesado) { FicarTonto(); _vel = empurrao; }
                }
                else
                {
                    _e = E.Recuo; _t = 0f;
                    _tempoRecuo = pesado ? 0.45f : 0.22f;
                    _vel = empurrao;
                    _vy = pesado ? 3.5f : 1.2f;
                }
            }
            if (_e == E.Parado) { _e = E.Perseguir; _t = 0f; }
            string texto = Mathf.RoundToInt(qtd).ToString();
            if (critico) texto = "CRÍTICO! " + texto;
            Hud.Atual?.Numero(transform.position + Vector3.up * 1.4f, texto, critico ? new Color(1f, 0.85f, 0.35f) : Color.white, critico);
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
            Morreu?.Invoke(this);
        }

        void MorrerAnim(float dt)
        {
            if (corpo && _t > 0.6f) corpo.localScale = Vector3.Lerp(corpo.localScale, Vector3.zero, dt * 6f);
            if (_t > 1.4f) Destroy(gameObject);
        }

        void Piscar(float dt)
        {
            if (_rends == null) return;
            _piscar -= dt;
            float k = _piscar > 0f ? 1f : 0f;
            foreach (var r in _rends)
            {
                if (!r) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissaoCor", new Color(1f, 1f, 1f) * k * 0.9f);
                _mpb.SetFloat("_Emissao", k);
                r.SetPropertyBlock(_mpb);
            }
        }

        string _animAtual = "";
        void Anim(string nome, float vel = 1f, bool forcar = false)
        {
            if (animacao == null || string.IsNullOrEmpty(nome)) return;
            if (!forcar && _animAtual == nome && animacao.isPlaying) return;
            var st = animacao[nome];
            if (st == null) return;
            st.speed = vel;
            animacao.CrossFade(nome, 0.12f);
            _animAtual = nome;
        }
    }
}
