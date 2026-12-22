using UnityEngine;
using UnityEngine.AI;

namespace Heroi
{
    /// <summary>Quem pode ser alvo dos inimigos (o Dario e a Hilda).</summary>
    public interface IAliado
    {
        Transform transform { get; }
        bool Vivo { get; }
        void ReceberDano(float qtd, Transform origem);
    }

    /// <summary>
    /// Uma companheira (porte do npc.gd): segue o Dario em formação pelo NavMesh, anda/corre com animação,
    /// e executa as ações que o Grupo decide (curar, cajadada, golpe, magia, dormir).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Companheira : MonoBehaviour, IAliado
    {
        public enum Papel { Curandeira, Maga, Tanque, Aventureiro }
        public Papel papel;
        /// <summary>Quem está neste corpo agora (o Tab troca os modelos entre o jogador e as companheiras).</summary>
        public Quem quem;
        public Quem quemOriginal;
        public string nome = "Celestina";
        public Animator anim;
        public Transform modelo;
        public Vector3 lado = new(-1.2f, 0, -1.2f);   // posição na formação, atrás do Dario
        public float vidaMax = 100f;
        public float vida = 100f;

        public bool Parado;          // magia, reza...
        public float Roncando;       // segundos de ronco restantes
        public float fatorRonco = 0.3f; // dano recebido roncando (nível da suprema)
        public Transform AlvoForcado; // tanque: inimigo para encarar
        const float CANSACO = 9f;
        public bool Vivo => true;    // ninguém do grupo morre (a Hilda fica com 1 de vida)

        NavMeshAgent _ag;
        float _cdAcao;
        static readonly int HashVel = Animator.StringToHash("Vel");

        public float Vida01 => Mathf.Clamp01(vida / vidaMax);
        public bool Pronta => _cdAcao <= 0f;

        void Awake()
        {
            _ag = GetComponent<NavMeshAgent>();
            _ag.speed = 9f; _ag.acceleration = 30f; _ag.angularSpeed = 720f;
            _ag.stoppingDistance = 0.3f; _ag.autoBraking = true;
            _ag.updateRotation = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _cdAcao -= dt;
            var d = Dario.Atual;
            if (d == null || !_ag.enabled || !_ag.isOnNavMesh) { NoNavMesh(transform.position, 6f); return; }

            if (Roncando > 0f)
            {
                Roncando -= dt;
                _ag.isStopped = true;
                if (Roncando <= 0f) { Acao("LayToIdle", 1f); Grupo.Atual?.HildaAcordou(this); }
                Animar(0f, dt);
                return;
            }
            if (Parado) { _ag.isStopped = true; if (_olhar && Jogo.EmDialogo && Roncando <= 0f) Virar(_olhar.position - transform.position, dt); Animar(0f, dt); return; }
            _ag.isStopped = false;

            Vector3 destino;
            float folga;
            if (AlvoForcado != null)
            {
                destino = AlvoForcado.position;
                folga = 1.6f;
            }
            else
            {
                // formação: atrás do Dario, do lado escolhido
                var frente = d.Frente();
                var direita = Vector3.Cross(Vector3.up, frente);
                destino = d.transform.position + direita * lado.x + frente * lado.z;
                folga = 0.6f;
            }
            float distDario = Vector3.Distance(transform.position, d.transform.position);
            if (distDario > 18f)
            {
                // ficou muito para trás: aparece ao lado do Dario (como no Godot)
                NoNavMesh(d.transform.position - d.Frente() * 2f + Random.insideUnitSphere, 4f);
                return;
            }
            float dist = Vector3.Distance(transform.position, destino);
            if (dist > folga) _ag.SetDestination(destino);
            else _ag.ResetPath();
            // mais rápida quanto mais longe (alcança o Dario correndo)
            _ag.speed = Mathf.Clamp(distDario * 1.6f, 3.5f, 10f);

            Boiar(dt);
            Vector3 v = _ag.velocity; v.y = 0;
            if (v.sqrMagnitude > 0.1f) Virar(v, dt);
            else if (_olhar && Jogo.EmDialogo) Virar(_olhar.position - transform.position, dt);   // presta atenção em quem fala
            else if (AlvoForcado) Virar(AlvoForcado.position - transform.position, dt);
            Animar(v.magnitude, dt);
        }

        readonly Pisada _pisada = new();
        void LateUpdate()
        {
            if (Time.deltaTime <= 0f || !modelo || !_ag.enabled) return;
            Vector3 v = _ag.velocity; v.y = 0;
            _pisada.Atualizar(anim, transform, modelo, v.magnitude, true, _boia > 0.05f ? 0f : 0.4f, true);
        }

        float _boia; string _animNado = "";
        /// <summary>O agente anda pelo fundo do rio; o modelo sobe até a linha d'água e nada.</summary>
        void Boiar(float dt)
        {
            float subir = Terreno.Boia(transform.position, out float falta) ? falta + Terreno.BOIA + 0.08f : 0f;   // o clipe de nado tem o corpo deitado na altura do pé
            if (subir <= 0f && _boia <= 0f && _animNado == "") return;
            _boia = Mathf.MoveTowards(_boia, subir, (subir > 0f ? 5f : 8f) * dt);
            if (modelo) modelo.localPosition = new Vector3(0, _boia + (subir > 0f ? Mathf.Sin(Time.time * 2f + lado.x) * 0.05f : 0f), 0);
            string nado = subir <= 0f ? "" : _ag.velocity.sqrMagnitude > 0.4f ? "Swim_Fwd_Loop" : "Swim_Idle_Loop";
            MostrarEspada(subir <= 0f);
            if (!anim) return;
            // dentro d'água a pose de nado volta sempre que outra coisa a tirou (troca de personagem, uma ação...)
            bool perdeu = nado != "" && !anim.IsInTransition(0) && !anim.GetCurrentAnimatorStateInfo(0).IsName(nado);
            if (nado == _animNado && !perdeu) return;
            _animNado = nado; anim.speed = 1f;
            if (nado == "") anim.CrossFadeInFixedTime("Locomocao", 0.25f);
            else if (anim.HasState(0, Animator.StringToHash(nado))) anim.CrossFadeInFixedTime(nado, 0.25f);
        }

        /// <summary>Põe a companheira no chão navegável mais perto. O agente vem desligado da cena (ela liga antes do NavMesh) e acorda aqui.</summary>
        void NoNavMesh(Vector3 p, float raio)
        {
            if (!NavMesh.SamplePosition(p, out var hit, raio, NavMesh.AllAreas)) return;
            if (!_ag.enabled) { transform.position = hit.position; _ag.enabled = true; }
            else _ag.Warp(hit.position);
        }

        void Virar(Vector3 dir, float dt)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.001f) return;
            modelo.rotation = Quaternion.Slerp(modelo.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * dt));
        }

        Renderer[] _malhas; bool _sumida;
        /// <summary>Some da imagem sem desligar nada (quando passaria na frente da câmera de uma conversa).</summary>
        public void Sumir(bool sim)
        {
            if (sim == _sumida) return;
            _sumida = sim; if (sim || _malhas == null) _malhas = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _malhas) if (r) r.forceRenderingOff = sim;
        }

        Transform _olhar;
        /// <summary>Durante o diálogo, vira devagar para quem está falando.</summary>
        public void PrestarAtencao(Transform quem) => _olhar = quem;

        public void OlharPara(Vector3 p)
        {
            var dir = p - transform.position; dir.y = 0;
            if (dir.sqrMagnitude > 0.001f) modelo.rotation = Quaternion.LookRotation(dir);
        }

        void Animar(float vel, float dt)
        {
            if (anim) anim.SetFloat(HashVel, vel, 0.1f, dt);
        }

        /// <summary>Toca uma animação de ação (golpe, magia...) e segura a companheira por um tempo.</summary>
        public void Acao(string estado, float vel = 1f, float esperar = 0f)
        {
            if (anim) { anim.speed = vel; anim.CrossFadeInFixedTime(estado, 0.1f); }
            if (esperar > 0f) _cdAcao = esperar;
        }

        Transform _espada, _espadaDe;
        /// <summary>A espada (só o Dario tem) some da mão que dá a braçada.</summary>
        void MostrarEspada(bool sim)
        {
            if (_espadaDe != modelo)
            {
                _espadaDe = modelo; _espada = null;
                if (modelo) foreach (var t in modelo.GetComponentsInChildren<Transform>(true)) if (t.name == "Espada") { _espada = t; break; }
            }
            if (_espada && _espada.gameObject.activeSelf != sim) _espada.gameObject.SetActive(sim);
        }

        public void VoltarLocomocao()
        {
            _animNado = "";   // o corpo ganhou outro modelo ou saiu de uma ação: o nado é decidido de novo
            if (anim) { anim.speed = 1f; anim.CrossFadeInFixedTime("Locomocao", 0.2f); }
        }

        public void Usou(float espera) => _cdAcao = espera;

        public void Teleportar(Vector3 p) => NoNavMesh(p, 4f);

        /// <summary>Só a Hilda apanha (tanque): 60% do dano, 30% roncando, nunca cai abaixo de 1.</summary>
        public void ReceberDano(float qtd, Transform origem)
        {
            if (papel != Papel.Tanque) return;
            float real = qtd * (Roncando > 0f ? fatorRonco : 0.6f) * Equipamento.FatorDefesa(quem);
            vida = Mathf.Max(vida - real, 1f);
            Hud.Atual?.Numero(transform.position + Vector3.up * 2f, "-" + Mathf.CeilToInt(real), new Color(1f, 0.6f, 0.4f), false);
            Troca.GanharEnergia(quem, qtd * 0.5f);
            // apanhou até o limite: deita e apaga por uns segundos (ninguém mira nela) e levanta com um pouco de vida
            if (vida > 1f || Roncando > 0f) return;
            vida = vidaMax * 0.3f; Roncando = CANSACO; AlvoForcado = null;
            Troca.Fichas[(int)quem].caida = CANSACO;
            Acao("IdleToLay", 1f);
            Grupo.Atual?.Falar("Hilda", "Zzz... cinco minutinhos...");
        }

        public void Curar(float qtd)
        {
            vida = Mathf.Min(vidaMax, vida + qtd);
            Efeitos.Cura(transform.position);
        }
    }
}
