using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// O herói. Porte do jogador.gd: máquina de estados (livre, golpe, recuperar, carregar, rolar, dano, morto),
    /// combo de 3 golpes leves, golpe carregado, estocada correndo, rolamento com invulnerabilidade,
    /// esquiva perfeita (câmera lenta + próximo golpe crítico), mira automática e trava de alvo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Dario : MonoBehaviour, IAliado
    {
        public static Dario Atual { get; private set; }

        [Header("Ligações")]
        public Animator anim;
        public CameraHeroi cam;
        public Transform modelo;          // o VRM (gira sozinho para onde o herói olha)
        public Transform espada;

        [Header("Movimento")]
        public float velocidade = 5.0f;
        public float velocidadeCorrer = 8.5f;
        public float forcaPulo = 7.2f;
        public float gravidade = 22.5f;

        [Header("Vida e sorte")]
        public float vidaMax = 200f;
        public float vida = 148f;
        public int nivel = 4;
        public float chanceCritico = 0.2f;

        [Header("Grupo jogável (Troca.cs ajusta conforme quem está no controle)")]
        public float multDano = 1f;
        public float fatorDanoRecebido = 1f;
        public bool usaRastro = true;

        class Golpe
        {
            public string anim, rec, prox; public float fim, impacto, vel, dano, alcance, cone, empurrao, avanco, hitstop, tremor; public bool pesado;
        }

        // mesmos números do jogador.gd (tempos em segundos da animação; o jogo divide por "vel")
        static readonly Dictionary<string, Golpe> GOLPES = new()
        {
            ["leve_a"] = new Golpe { anim = "Sword_Light_A", rec = "Sword_Light_A_Rec", fim = 0.37f, impacto = 0.20f, vel = 1.15f, dano = 10f, alcance = 2.5f, cone = 0f, empurrao = 0.6f, avanco = 4.5f, hitstop = 0.045f, tremor = 0.06f, prox = "leve_b" },
            ["leve_b"] = new Golpe { anim = "Sword_Light_B", rec = "Sword_Light_B_Rec", fim = 0.43f, impacto = 0.25f, vel = 1.15f, dano = 12f, alcance = 2.5f, cone = 0f, empurrao = 0.8f, avanco = 4.5f, hitstop = 0.05f, tremor = 0.07f, prox = "leve_c" },
            ["leve_c"] = new Golpe { anim = "Sword_Light_C", rec = "Sword_Light_C_Rec", fim = 0.87f, impacto = 0.47f, vel = 1.2f, dano = 20f, alcance = 2.9f, cone = -0.35f, empurrao = 5f, avanco = 6f, hitstop = 0.09f, tremor = 0.22f, prox = "", pesado = true },
            ["pesado"] = new Golpe { anim = "Sword_Heavy_A", rec = "Sword_Heavy_A_Rec", fim = 0.73f, impacto = 0.38f, vel = 1.0f, dano = 28f, alcance = 3.0f, cone = -0.3f, empurrao = 11f, avanco = 5f, hitstop = 0.12f, tremor = 0.4f, prox = "", pesado = true },
            ["estocada"] = new Golpe { anim = "Sword_Dash", rec = "", fim = 0.78f, impacto = 0.33f, vel = 1.25f, dano = 22f, alcance = 2.7f, cone = 0.25f, empurrao = 9f, avanco = 13f, hitstop = 0.08f, tremor = 0.2f, prox = "", pesado = true },
        };
        const float POSE_CARGA = 0.22f, TEMPO_CARGA = 0.85f, SEGURAR_PARA_CARREGAR = 0.3f;
        const float ROLAR_VEL = 1.8f, ROLAR_DUR = 1.47f / 1.8f;

        /// <summary>Em água funda: boia e nada (sem golpe, pulo, rolamento nem habilidade).</summary>
        public bool Nadando { get; private set; }
        /// <summary>Com os pés no chão e fora da água: lugar bom para o jogo guardar e voltar.</summary>
        public bool NoSeco => _noChao && !Nadando;
        const float NADAR = 3.4f, NADAR_RAPIDO = 5f;
        string _animNado = ""; float _tMarola, _alturaNado, _tMargem, _ladeira;

        enum Estado { Livre, Golpe, Recuperar, Carregar, Rolar, Dano, Morto, Habilidade }
        Estado _estado = Estado.Livre;
        float _t, _dur;
        string _golpe = "";
        bool _acertou;
        float _bufferAtaque, _bufferEsquiva;
        bool _segurando; float _tSegurando;
        float _carga; bool _cargaCheia; float _multDano = 1f;
        Vector3 _dirGolpe = Vector3.forward;
        float _velAvanco;
        Vector3 _dirRolar;
        bool _esquivaPerfeitaUsada, _criticoGarantido;
        float _invulneravel;
        float _tSemLutar = 99f;
        float _tRegen;

        CharacterController _cc;
        Vector3 _vel;            // velocidade horizontal atual
        float _vy;               // velocidade vertical
        float _coyote;
        bool _noChao = true;
        Vector3 _inicio;
        float _yawModelo;

        public IAlvo AlvoTravado { get; private set; }
        public bool Morto => _estado == Estado.Morto;
        public bool Vivo => !Morto;
        public float VelocidadeAtual => new Vector3(_vel.x, 0, _vel.z).magnitude;
        public string EstadoTexto => _estado.ToString();
        public float Carga => _carga;

        public event System.Action<float, float> VidaMudou;
        public event System.Action EsquivaPerfeita;
        public event System.Action Caiu;

        static readonly int HashVel = Animator.StringToHash("Vel");
        static readonly int HashNoChao = Animator.StringToHash("NoChao");

        void Awake()
        {
            Atual = this;
            _cc = GetComponent<CharacterController>();
            _inicio = transform.position;
            _yawModelo = transform.eulerAngles.y;
        }

        void Start()
        {
            Controles.Garantir();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            VidaMudou?.Invoke(vida, vidaMax);
        }

        // ---------------------------------------------------------------- entrada e laço principal

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _t += dt;
            _bufferAtaque -= dt;
            _bufferEsquiva -= dt;
            _invulneravel -= dt;
            _tSemLutar += dt;

            bool podeControlar = !Jogo.EmDialogo && !Jogo.Pausado && !Jogo.EmCena;
            Vector2 m = podeControlar ? Controles.Mover.ReadValue<Vector2>() : Vector2.zero;
            Vector3 dir = Vector3.ClampMagnitude(cam.DireitaChao * m.x + cam.FrenteChao * m.y, 1f);

            if (podeControlar)
            {
                if (Controles.Atacar.WasPressedThisFrame() && !Jogo.MouseSolto && !Habilidades.BloqueiaCliques && !Controles.ModificadorSkill) { _bufferAtaque = 0.25f; _segurando = true; _tSegurando = 0f; }
                if (!Controles.Atacar.IsPressed()) _segurando = false;   // soltar com o menu aberto também conta
                if (Controles.Esquivar.WasPressedThisFrame() && !Habilidades.BloqueiaCliques && !Controles.ModificadorSkill) _bufferEsquiva = 0.2f;
                if (Controles.Travar.WasPressedThisFrame()) AlternarTrava();
            }
            else _segurando = false;
            if (_segurando) _tSegurando += dt;

            VerificarTrava();

            bool tratado = _estado switch
            {
                Estado.Golpe => EstadoGolpe(dt, dir),
                Estado.Recuperar => EstadoRecuperar(dt, dir),
                Estado.Carregar => EstadoCarregar(dt, dir),
                Estado.Rolar => EstadoRolar(dt, dir),
                Estado.Dano => EstadoDano(dt),
                Estado.Morto => EstadoMorto(dt),
                Estado.Habilidade => EstadoHabilidade(dt, dir),
                _ => false,
            };
            if (!tratado) EstadoLivre(dt, dir, podeControlar);

            // gravidade e movimento
            _noChao = _cc.isGrounded;
            if (_noChao) { _coyote = 0.12f; if (_vy < 0f) _vy = -2f; }
            else { _coyote -= dt; _vy -= gravidade * (_vy < 0 ? 1.35f : 1f) * dt; }
            Nadar(dt);
            _cc.Move(new Vector3(_vel.x, _vy, _vel.z) * dt);

            // o modelo gira suave para a direção desejada
            modelo.rotation = Quaternion.Slerp(modelo.rotation, Quaternion.Euler(0, _yawModelo, 0), 1f - Mathf.Exp(-14f * dt));

            if (anim)
            {
                anim.SetFloat(HashVel, _estado == Estado.Livre ? VelocidadeAtual : 0f, 0.08f, dt);
                anim.SetBool(HashNoChao, _noChao || Nadando);
                string nado = !Nadando || _estado != Estado.Livre ? "" : VelocidadeAtual > 0.6f ? "Swim_Fwd_Loop" : "Swim_Idle_Loop";
                if (nado != _animNado) { _animNado = nado; if (nado != "") Tocar(nado, 1f, 0.25f); else if (_estado == Estado.Livre) Tocar("Locomocao", 1f, 0.2f); }
            }
            Regenerar(dt);
            if (transform.position.y < -30f) Teleportar(_inicio);
        }

        /// <summary>Rio, lago e mar: quando não dá mais pé o corpo boia com o peito na linha d'água, e a cada braçada abre uma marola.</summary>
        void Nadar(float dt)
        {
            bool agora = Terreno.Boia(transform.position, out float falta);
            if (agora != Nadando)
            {
                Nadando = agora;
                if (espada) espada.gameObject.SetActive(!agora);   // a espada vai nas costas (e não na mão que dá a braçada)
                if (agora) { if (_vy < -3f) { Efeitos.Respingo(transform.position); Som.Tocar("pocao", 0.7f); } SoltarTrava(); _segurando = false; }
            }
            // na beira d'água o barranco às vezes é íngreme demais para andar: ali o herói sobe escalando (senão ficava preso no rio)
            _tMargem -= dt;
            if (_tMargem <= 0f)
            {
                _tMargem = 0.2f; if (_ladeira <= 0f) _ladeira = _cc.slopeLimit;
                var p = transform.position; _cc.slopeLimit = !Terreno.EhInterior(p) && p.y < Terreno.AGUA + 5f && Terreno.DistAgua(p.x, p.z) < 9f ? 80f : _ladeira;
            }
            // o clipe de nado tem o corpo deitado na altura do chão: o modelo sobe até a superfície (o corpo da física fica onde está)
            float altura = agora && _estado == Estado.Livre ? Terreno.BOIA + 0.08f : 0f;
            if (modelo && (_alturaNado != altura || altura > 0f)) { _alturaNado = Mathf.MoveTowards(_alturaNado, altura, 5f * dt); modelo.localPosition = new Vector3(0, _alturaNado, 0); }
            if (!agora) return;
            _noChao = false; _coyote = 0f;
            float balanco = Mathf.Sin(Time.time * 2.1f) * 0.05f;
            _vy = Mathf.Clamp((falta + balanco) * 7f, -2f, 3.5f);
            _tMarola -= dt * (VelocidadeAtual > 0.6f ? 1f : 0.35f);
            if (_tMarola <= 0f) { _tMarola = 0.5f; Efeitos.Marola(transform.position + Frente() * 0.35f, 1.5f); if (VelocidadeAtual > 0.6f) Som.Tocar("rolar", 0.12f); }
        }

        void EstadoLivre(float dt, Vector3 dir, bool podeControlar)
        {
            bool correndo = podeControlar && Controles.Correr.IsPressed() && dir.sqrMagnitude > 0.1f;
            float vAlvo = (Nadando ? (correndo ? NADAR_RAPIDO : NADAR) : correndo ? velocidadeCorrer : velocidade) * dir.magnitude;
            Vector3 alvo = dir.sqrMagnitude > 0.001f ? dir.normalized * vAlvo : Vector3.zero;
            float acel = Nadando ? 9f : alvo.sqrMagnitude > _vel.sqrMagnitude ? 40f : 30f;
            _vel = Vector3.MoveTowards(_vel, alvo, acel * dt);
            if (dir.sqrMagnitude > 0.01f) _yawModelo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

            if (!podeControlar) return;
            if (Nadando) { _bufferAtaque = 0f; _bufferEsquiva = 0f; return; }
            if (Controles.Pular.WasPressedThisFrame() && _coyote > 0f && !Controles.ModificadorSkill)
            {
                _vy = forcaPulo; _coyote = 0f;
                Tocar("Jump_Start", 1f, 0.05f);
            }
            if (_bufferEsquiva > 0f && _noChao) { Rolar(dir); return; }
            if (_bufferAtaque > 0f && _noChao)
            {
                bool rapido = VelocidadeAtual > velocidade + 1.5f;
                IniciarGolpe(rapido ? "estocada" : "leve_a", dir);
            }
        }

        // ---------------------------------------------------------------- golpes

        void IniciarGolpe(string nome, Vector3 dir, float inicioAnim = 0f)
        {
            var g = GOLPES[nome];
            Som.Tocar("golpe", nome.StartsWith("leve") ? 0.6f : 0.9f);
            _estado = Estado.Golpe;
            _golpe = nome; _t = 0f; _acertou = false; _bufferAtaque = 0f; _tSemLutar = 0f;
            if (nome != "pesado") _multDano = 1f;
            _dur = (g.fim - inicioAnim) / g.vel;
            Tocar(g.anim, g.vel, 0.05f, inicioAnim);

            // mira automática: vira para o melhor alvo; sem alvo, para onde o jogador aponta
            Vector3 pref = dir.sqrMagnitude > 0.01f ? dir : Frente();
            IAlvo a = EscolherAlvo(pref);
            float tImpacto = Mathf.Max((g.impacto - inicioAnim) / g.vel, 0.06f);
            _velAvanco = g.avanco;
            if (a != null)
            {
                Vector3 v = a.transform.position - transform.position; v.y = 0;
                _dirGolpe = v.normalized;
                float falta = Mathf.Clamp(v.magnitude - 1.4f, 0f, 2.5f);
                _velAvanco = Mathf.Max(_velAvanco, 2f * falta / tImpacto);
            }
            else _dirGolpe = pref.normalized;
            if (nome == "estocada") _velAvanco = Mathf.Max(_velAvanco, VelocidadeAtual * 1.4f);
            _yawModelo = Mathf.Atan2(_dirGolpe.x, _dirGolpe.z) * Mathf.Rad2Deg;
            modelo.rotation = Quaternion.Euler(0, _yawModelo, 0);
        }

        bool EstadoGolpe(float dt, Vector3 dir)
        {
            var g = GOLPES[_golpe];
            float tImpacto = Mathf.Max(g.impacto / g.vel - (g.fim / g.vel - _dur), 0.06f);
            float k = Mathf.Clamp01(1f - _t / (tImpacto + 0.05f));
            _vel = _dirGolpe * _velAvanco * k;
            if (Rastro.Atual) Rastro.Atual.ativo = usaRastro && _t > tImpacto - 0.13f && _t < tImpacto + 0.07f;
            if (!_acertou && _t >= tImpacto) { _acertou = true; Acertar(g); }

            if (_segurando && _tSegurando >= SEGURAR_PARA_CARREGAR && _golpe.StartsWith("leve")) { IniciarCarga(); return true; }
            if (_bufferEsquiva > 0f && _t > 0.08f) { Rolar(dir); return true; }
            if (_t >= _dur)
            {
                if (_bufferAtaque > 0f && g.prox != "") IniciarGolpe(g.prox, dir);
                else if (!string.IsNullOrEmpty(g.rec)) { _estado = Estado.Recuperar; _t = 0f; _dur = 0.45f; Tocar(g.rec, 1.1f, 0.04f); }
                else IrLivre();
            }
            return true;
        }

        bool EstadoRecuperar(float dt, Vector3 dir)
        {
            _vel = Vector3.MoveTowards(_vel, Vector3.zero, 30f * dt);
            if (_bufferEsquiva > 0f) { Rolar(dir); return true; }
            if (_bufferAtaque > 0f) { IniciarGolpe(VelocidadeAtual > velocidade + 1.5f ? "estocada" : "leve_a", dir); return true; }
            if (_t > 0.12f && dir.sqrMagnitude > 0.2f) { IrLivre(); return false; }
            if (_t >= _dur) IrLivre();
            return true;
        }

        void IniciarCarga()
        {
            _estado = Estado.Carregar; _t = 0f; _carga = 0f; _cargaCheia = false;
            Tocar("Sword_Heavy_A", 1f, 0.08f, 0f);
            Som.Tocar("espada_saca", 0.7f);
        }

        bool EstadoCarregar(float dt, Vector3 dir)
        {
            _vel = Vector3.MoveTowards(_vel, Vector3.zero, 30f * dt);
            // a animação sobe até a pose de espada erguida e fica parada lá
            if (anim) anim.speed = _t < POSE_CARGA ? 1f : 0f;
            if (dir.sqrMagnitude > 0.05f) _yawModelo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (_bufferEsquiva > 0f) { _segurando = false; Rolar(dir); return true; }   // carregando também dá para esquivar
            _carga = Mathf.Clamp01(_t / TEMPO_CARGA);
            if (_carga >= 1f && !_cargaCheia) { _cargaCheia = true; Som.Tocar("critico", 0.5f); cam.KickFov(3f); Efeitos.Brilho(espada ? espada.position : transform.position + Vector3.up, new Color(1f, 0.85f, 0.4f)); }
            if (!_segurando)
            {
                _multDano = 1f + _carga;
                if (anim) anim.speed = 1f;
                IniciarGolpe("pesado", modelo.forward, POSE_CARGA);
            }
            return true;
        }

        void Acertar(Golpe g)
        {
            Vector3 frente = _dirGolpe;
            bool acertouAlguem = false;
            foreach (var a in Combate.Alvos.ToArray())
            {
                if (a == null || !a.Vivo) continue;
                Vector3 d = a.transform.position - transform.position; d.y = 0;
                float dist = d.magnitude;
                if (dist > g.alcance + 0.6f) continue;
                if (dist > 0.3f && Vector3.Dot(frente, d / dist) < g.cone) continue;
                bool critico = _criticoGarantido || Random.value < chanceCritico + Equipamento.CriticoExtra;
                float dano = g.dano * _multDano * multDano * Habilidades.BonusDano * (critico ? 1.8f : 1f) * Random.Range(0.92f, 1.08f);
                a.ReceberDano(dano, critico, (d.sqrMagnitude > 0.01f ? d.normalized : frente) * g.empurrao, g.pesado);
                Efeitos.Faisca(a.transform.position + Vector3.up * a.AlturaMira, critico);
                acertouAlguem = true;
                if (critico) _criticoGarantido = false;
            }
            if (acertouAlguem)
            {
                Combate.Hitstop(this, g.hitstop);
                cam.Tremer(g.tremor);
                Som.Tocar("acerto", g.pesado ? 1f : 0.8f);
            }
        }

        // ---------------------------------------------------------------- rolamento e esquiva perfeita

        void Rolar(Vector3 dir)
        {
            _estado = Estado.Rolar; _t = 0f; _bufferEsquiva = 0f; _esquivaPerfeitaUsada = false;
            _dirRolar = dir.sqrMagnitude > 0.05f ? dir.normalized : -Frente();
            if (dir.sqrMagnitude <= 0.05f) _dirRolar = Frente(); // parado: rola para a frente
            _yawModelo = Mathf.Atan2(_dirRolar.x, _dirRolar.z) * Mathf.Rad2Deg;
            modelo.rotation = Quaternion.Euler(0, _yawModelo, 0);
            _invulneravel = 0.42f;
            if (anim) anim.speed = 1f;
            Tocar("Roll", ROLAR_VEL, 0.04f);
            Som.Tocar("rolar", 0.7f);
            if (Rastro.Atual) Rastro.Atual.ativo = false;
        }

        bool EstadoRolar(float dt, Vector3 dir)
        {
            float k = Mathf.Clamp01(1f - _t / ROLAR_DUR);
            _vel = _dirRolar * Mathf.Lerp(2.5f, 10.5f, k * k);
            if (_t > ROLAR_DUR * 0.7f && _bufferAtaque > 0f) { IniciarGolpe("leve_a", dir); return true; }
            if (_t >= ROLAR_DUR) IrLivre();
            return true;
        }

        bool EstadoDano(float dt)
        {
            _vel = Vector3.MoveTowards(_vel, Vector3.zero, 18f * dt);
            if (_t >= _dur) IrLivre();
            return true;
        }

        bool EstadoMorto(float dt)
        {
            _vel = Vector3.zero;
            // com grupo, quem levanta o Dario é a Celestina (Grupo.Reviver); sem grupo, ou se demorar demais, volta ao início
            if ((Grupo.Atual == null && _t > 3.2f) || _t > 12f)
            {
                vida = vidaMax;
                VidaMudou?.Invoke(vida, vidaMax);
                Teleportar(_inicio);
                IrLivre();
                Jogo.Aviso("Você levantou com um galo na cabeça.");
            }
            return true;
        }

        void IrLivre()
        {
            _estado = Estado.Livre; _t = 0f; _golpe = "";
            if (anim) anim.speed = 1f;
            if (Rastro.Atual) Rastro.Atual.ativo = false;
            Tocar("Locomocao", 1f, 0.15f);
        }

        // ---------------------------------------------------------------- dano recebido

        public void ReceberDano(float qtd, Transform origem)
        {
            if (_estado == Estado.Morto) return;
            if (_estado == Estado.Rolar || _invulneravel > 0f)
            {
                // esquiva perfeita: o golpe chegou bem no comecinho do rolamento
                if (_estado == Estado.Rolar && _t < 0.3f && !_esquivaPerfeitaUsada)
                {
                    _esquivaPerfeitaUsada = true;
                    _criticoGarantido = true;
                    Combate.CameraLenta(0.3f, 1.1f);
                    cam.KickFov(6f);
                    Som.Tocar("critico", 0.8f);
                    Jogo.Aviso("Esquiva perfeita!");
                    EsquivaPerfeita?.Invoke();
                }
                return;
            }
            qtd *= fatorDanoRecebido * Habilidades.FatorDanoRecebido * Equipamento.FatorDefesa(Troca.Ativo);
            vida = Mathf.Max(0f, vida - qtd);
            _tSemLutar = 0f;
            VidaMudou?.Invoke(vida, vidaMax);
            cam.Tremer(0.35f);
            Som.Tocar("acerto", 1f);
            Hud.Atual?.Numero(transform.position + Vector3.up * 1.9f, Mathf.RoundToInt(qtd).ToString(), new Color(1f, 0.45f, 0.4f), false);
            if (vida <= 0f)
            {
                _estado = Estado.Morto; _t = 0f;
                Tocar("Death01", 1f, 0.1f);
                Caiu?.Invoke();
                return;
            }
            Vector3 emp = origem ? (transform.position - origem.position) : -Frente();
            emp.y = 0;
            _vel = emp.normalized * 6f;
            _estado = Estado.Dano; _t = 0f; _dur = qtd >= 12f ? 0.55f : 0.35f;
            _invulneravel = _dur + 0.25f;
            Tocar(qtd >= 12f ? "Hit_Knockback" : "Hit_Chest", 1.2f, 0.05f);
        }

        readonly Pisada _pisada = new();
        /// <summary>Depois da animação, para ler os pés onde eles estão neste quadro.</summary>
        void LateUpdate()
        {
            if (Time.deltaTime <= 0f || !modelo) return;
            _pisada.Atualizar(anim, transform, modelo, _estado == Estado.Livre ? VelocidadeAtual : 0f, _noChao || Nadando || _coyote > 0f, Nadando ? 0f : 1f, false);
        }

        void Regenerar(float dt)
        {
            if (_tSemLutar < 6f || vida >= vidaMax || _estado == Estado.Morto) return;
            _tRegen += dt;
            if (_tRegen >= 0.5f) { _tRegen = 0f; vida = Mathf.Min(vidaMax, vida + 2f); VidaMudou?.Invoke(vida, vidaMax); }
        }

        // ---------------------------------------------------------------- alvos e trava

        public Vector3 Frente() => Quaternion.Euler(0, _yawModelo, 0) * Vector3.forward;

        IAlvo EscolherAlvo(Vector3 pref, float raio = 5f)
        {
            if (AlvoTravado != null && AlvoTravado.Vivo &&
                Vector3.Distance(AlvoTravado.transform.position, transform.position) < raio + 2f) return AlvoTravado;
            IAlvo melhor = null; float nota = float.MaxValue;
            foreach (var a in Combate.Alvos)
            {
                if (a == null || !a.Vivo) continue;
                Vector3 d = a.transform.position - transform.position; d.y = 0;
                float dist = d.magnitude;
                if (dist > raio) continue;
                float ang = dist > 0.1f ? 1f - Vector3.Dot(pref.normalized, d / dist) : 0f;
                float n = dist + ang * 3f;
                if (n < nota) { nota = n; melhor = a; }
            }
            return melhor;
        }

        void AlternarTrava()
        {
            if (AlvoTravado != null) { SoltarTrava(); return; }
            IAlvo melhor = null; float nota = float.MaxValue;
            Vector3 fc = cam.FrenteChao;
            foreach (var a in Combate.Alvos)
            {
                if (a == null || !a.Vivo) continue;
                Vector3 d = a.transform.position - transform.position; d.y = 0;
                float dist = d.magnitude;
                if (dist > 20f) continue;
                float n = dist * (2f - Vector3.Dot(fc, d.normalized));
                if (n < nota) { nota = n; melhor = a; }
            }
            AlvoTravado = melhor;
            cam.AlvoTravado = melhor?.transform;
            if (melhor != null) Som.Tocar("ui_seleciona", 0.6f);
        }

        void VerificarTrava()
        {
            if (AlvoTravado == null) return;
            if (!AlvoTravado.Vivo || Vector3.Distance(AlvoTravado.transform.position, transform.position) > 26f) SoltarTrava();
        }

        public void SoltarTrava() { AlvoTravado = null; if (cam) cam.AlvoTravado = null; }

        // ---------------------------------------------------------------- utilidades

        void Tocar(string estado, float velAnim, float fade, float inicio = 0f)
        {
            if (!anim) return;
            if (!anim.HasState(0, Animator.StringToHash(estado))) return;
            anim.speed = velAnim;
            if (estado == "Locomocao") anim.speed = 1f;
            anim.CrossFadeInFixedTime(estado, fade, 0, inicio);
        }

        /// <summary>Teleporta e vira o herói (e a câmera) para o lado pedido.</summary>
        public void Teleportar(Vector3 pos, float yaw)
        {
            Teleportar(pos);
            _yawModelo = yaw;
            if (modelo) modelo.rotation = Quaternion.Euler(0, yaw, 0);
            if (cam) cam.Olhar(yaw);
        }

        /// <summary>Ponto onde o herói volta se cair sem a Celestina.</summary>
        public void DefinirPontoSeguro(Vector3 p) => _inicio = p;

        public void Teleportar(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            _vel = Vector3.zero; _vy = 0f;
            Progresso.GuardarLugar(pos);
        }

        /// <summary>Levanta o Dario (a Celestina reviveu). voltarInicio: sem curandeira, volta ao ponto seguro.</summary>
        public void Reviver(bool voltarInicio)
        {
            vida = vidaMax * (voltarInicio ? 1f : 0.5f);
            VidaMudou?.Invoke(vida, vidaMax);
            if (voltarInicio) Teleportar(_inicio);
            _invulneravel = 2f;
            IrLivre();
        }

        public void Curar(float qtd) { vida = Mathf.Min(vidaMax, vida + qtd); VidaMudou?.Invoke(vida, vidaMax); }

        // ---------------------------------------------------------------- grupo jogável (Tab) e habilidades (E/Q)

        /// <summary>Pode começar uma habilidade agora? (não no meio de golpe pesado, rolamento, dano ou caído)</summary>
        public bool PodeUsarHabilidade => !Nadando && PodeAgirNoChao;
        bool PodeAgirNoChao => _estado == Estado.Livre || _estado == Estado.Recuperar || _estado == Estado.Golpe;
        /// <summary>A suprema também corta o tranco de um golpe recebido (senão, cercado, ela nunca saía).</summary>
        public bool PodeUsarSuprema => PodeUsarHabilidade || (_estado == Estado.Dano && !Nadando);

        /// <summary>Vira o corpo para um ponto (conversas).</summary>
        public void OlharPara(Vector3 p)
        {
            Vector3 v = p - transform.position; v.y = 0f;
            if (_estado == Estado.Livre && v.sqrMagnitude > 0.04f) _yawModelo = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        }

        /// <summary>O Tab trocou de personagem: este corpo recebe outro modelo (e a vida dela).</summary>
        public void AssumirCorpo(Animator novoAnim, Transform novoModelo, Transform novaEspada, float novaVidaMax, float novaVida)
        {
            if (espada) espada.gameObject.SetActive(true);
            anim = novoAnim; modelo = novoModelo; espada = novaEspada;
            if (espada) espada.gameObject.SetActive(!Nadando);
            _animNado = "";
            vidaMax = novaVidaMax; vida = Mathf.Clamp(novaVida, 1f, vidaMax);
            if (Rastro.Atual) Rastro.Atual.ativo = false;
            _segurando = false; _bufferAtaque = 0f; _bufferEsquiva = 0f; _carga = 0f;
            _invulneravel = 0.4f;
            _estado = Estado.Livre; _t = 0f; _golpe = "";
            if (anim) { anim.speed = 1f; anim.Play("Locomocao", 0, 0f); }
            modelo.rotation = Quaternion.Euler(0, _yawModelo, 0);
            VidaMudou?.Invoke(vida, vidaMax);
        }

        float _habGiro;
        bool _habMover;

        /// <summary>Habilidade (E/Q): segura o herói numa animação por um tempo. giro: graus por segundo; mover: pode andar devagar.</summary>
        public void UsarHabilidade(string animacao, float duracao, float velAnim = 1f, float giro = 0f, bool mover = false, float invulneravel = 0f)
        {
            _estado = Estado.Habilidade; _t = 0f; _dur = duracao;
            _habGiro = giro; _habMover = mover;
            _bufferAtaque = 0f; _segurando = false;
            if (invulneravel > 0f) _invulneravel = Mathf.Max(_invulneravel, invulneravel);
            if (Rastro.Atual) Rastro.Atual.ativo = usaRastro && giro != 0f;
            Tocar(animacao, velAnim, 0.06f);
        }

        /// <summary>Vira o herói para um ponto (mira das habilidades).</summary>
        public void VirarPara(Vector3 p)
        {
            Vector3 v = p - transform.position; v.y = 0;
            if (v.sqrMagnitude < 0.01f) return;
            _yawModelo = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            modelo.rotation = Quaternion.Euler(0, _yawModelo, 0);
        }

        /// <summary>Melhor inimigo à frente para mirar uma habilidade (ou null).</summary>
        public IAlvo AlvoHabilidade(float raio) => EscolherAlvo(Frente(), raio);

        /// <summary>Interrompe a habilidade em andamento (troca de personagem, cena...).</summary>
        public void EncerrarHabilidade() { if (_estado == Estado.Habilidade) IrLivre(); }

        Vector3 _arranque; float _arranqueAte;
        /// <summary>Investida ou salto de uma skill: anda nessa velocidade por um tempo (a física continua valendo).</summary>
        public void Arrancar(Vector3 velocidadeChao, float dur) { velocidadeChao.y = 0; _arranque = velocidadeChao; _arranqueAte = Time.time + dur; _vel = velocidadeChao; }

        bool EstadoHabilidade(float dt, Vector3 dir)
        {
            if (Time.time < _arranqueAte) _vel = _arranque;
            else if (_habMover && dir.sqrMagnitude > 0.01f) _vel = Vector3.MoveTowards(_vel, dir.normalized * velocidade * 0.45f, 20f * dt);
            else _vel = Vector3.MoveTowards(_vel, Vector3.zero, 25f * dt);
            if (_habGiro != 0f) { _yawModelo += _habGiro * dt; modelo.rotation = Quaternion.Euler(0, _yawModelo, 0); }
            if (_t >= _dur) IrLivre();
            return true;
        }
    }
}
