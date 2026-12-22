using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Teclas 1–4, a mira no chão, o que cada skill faz e o uso automático por quem está na IA.</summary>
    public partial class Habilidades
    {
        /// <summary>Uma skill sendo lançada.</summary>
        class Lance
        {
            public Quem q; public int slot; public Skill s; public Mod mod; public bool jogador; public Transform corpo;
            public Vector3 alvo, dir;
            public float forca, area;     // multiplicadores de dano/cura e de raio
            public float Raio => s.raio * area;
            public float Tempo(float t) => mod == Mod.Duracao ? t * 1.5f : t;
        }

        void Awake() { Atual = this; _protecaoAte = 0f; _mirando = -1; }
        void OnDisable() => Cancelar();

        // ============================================================ teclas e mira

        static int _mirando = -1;
        static int _bloqueiaAte;
        /// <summary>Enquanto mira (e no quadro em que confirma ou cancela) o clique não ataca nem esquiva.</summary>
        public static bool BloqueiaCliques => _mirando >= 0 || Time.frameCount <= _bloqueiaAte;
        public static int Mirando => _mirando;
        float _espera; int _esperaSlot; Vector3? _esperaAlvo;
        GameObject _marca, _alcanceFx; LineRenderer _linha; Vector3 _ponto;

        void Update()
        {
            if (Jogo.EmDialogo || Jogo.Pausado || Jogo.EmCena) { Cancelar(); _espera = 0f; return; }
            var d = Dario.Atual;
            if (d == null || d.Morto) { Cancelar(); _espera = 0f; return; }
            Controles.Garantir();
            if (!Troca.RodaAberta)
                for (int slot = 0; slot < 4; slot++)
                    if (Controles.SkillApertada(slot)) Apertou(slot);

            if (_mirando >= 0) Mirar(d);

            if (_espera > 0f)
            {
                _espera -= Time.deltaTime;
                if (Tentar(Troca.Ativo, _esperaSlot, true, _esperaAlvo, true)) _espera = 0f;
            }
        }

        void Apertou(int slot)
        {
            var q = Troca.Ativo;
            if (_mirando == slot) { _bloqueiaAte = Time.frameCount + 1; Cancelar(); return; }
            Cancelar();
            if (!PodeLancar(q, slot, true)) return;
            var s = Skills.De(q, slot);
            if (s.mira == Apontar.Nenhum) { Guardar(slot, null); return; }
            _mirando = slot;
            CriarMarca(q, s, slot);
        }

        /// <summary>Guarda o pedido por um instante: apertou no meio de um golpe ou de um tranco, a skill sai assim que der.</summary>
        void Guardar(int slot, Vector3? alvo) { _esperaSlot = slot; _esperaAlvo = alvo; _espera = 0.7f; }

        void Mirar(Dario d)
        {
            var q = Troca.Ativo; var s = Skills.De(q, _mirando);
            float area = ModDe(q, _mirando) == Mod.Area ? 1.35f : 1f;
            _ponto = PontoDaMira(d, s.alcance);
            Vector3 pe = d.transform.position;
            Vector3 dir = _ponto - pe; dir.y = 0; dir = dir.sqrMagnitude > 0.04f ? dir.normalized : d.Frente();
            if (s.mira == Apontar.Ponto)
            {
                if (_marca) { _marca.transform.position = _ponto + Vector3.up * 0.1f; _marca.transform.Rotate(0, 90f * Time.unscaledDeltaTime, 0); }
            }
            else if (_linha)
            {
                Vector3 fim = pe + dir * s.alcance;
                for (int i = 0; i < _linha.positionCount; i++)
                {
                    var p = Vector3.Lerp(pe + dir * 0.8f, fim, i / (float)(_linha.positionCount - 1));
                    p.y = Chao_(p, pe.y) + 0.12f;
                    _linha.SetPosition(i, p);
                }
                _linha.widthMultiplier = s.raio * area * 0.9f;
            }
            if (_alcanceFx) _alcanceFx.transform.position = pe + Vector3.up * 0.08f;

            if (Controles.Atacar.WasPressedThisFrame() && !Jogo.MouseSolto)
            {
                int slot = _mirando; _bloqueiaAte = Time.frameCount + 1; Cancelar();
                Guardar(slot, s.mira == Apontar.Linha ? pe + dir * s.alcance : _ponto);
            }
            else if (Controles.Esquivar.WasPressedThisFrame()) { _bloqueiaAte = Time.frameCount + 1; Cancelar(); }
        }

        void CriarMarca(Quem q, Skill s, int slot)
        {
            var cor = Troca.CorDe(q);
            float area = ModDe(q, slot) == Mod.Area ? 1.35f : 1f;
            if (s.mira == Apontar.Ponto)
            {
                _marca = Efeitos.AnelChao(Dario.Atual.transform.position, s.raio * area, cor);
                _alcanceFx = Efeitos.AnelChao(Dario.Atual.transform.position, s.alcance, new Color(1f, 1f, 1f, 0.25f));
                var l = _alcanceFx.GetComponent<LineRenderer>(); l.widthMultiplier = 0.08f; l.startColor = l.endColor = new Color(1f, 1f, 1f, 0.35f);
                var runas = _alcanceFx.transform.Find("Runas"); if (runas) Destroy(runas.gameObject);
            }
            else
            {
                var go = new GameObject("MiraLinha");
                _linha = go.AddComponent<LineRenderer>();
                _linha.positionCount = 12; _linha.alignment = LineAlignment.TransformZ; go.transform.rotation = Quaternion.Euler(90, 0, 0);
                _linha.sharedMaterial = Espetaculo.Luz();
                _linha.startColor = new Color(cor.r, cor.g, cor.b, 0.12f); _linha.endColor = new Color(cor.r, cor.g, cor.b, 0.55f);
                _linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _marca = go;
            }
        }

        public void Cancelar()
        {
            _mirando = -1;
            if (_marca) Destroy(_marca);
            if (_alcanceFx) Destroy(_alcanceFx);
            _marca = null; _alcanceFx = null; _linha = null;
        }

        static readonly RaycastHit[] _batidas = new RaycastHit[24];

        /// <summary>Onde o centro da tela encosta no cenário, sem passar do alcance. Gruda num inimigo que esteja ali perto.</summary>
        static Vector3 PontoDaMira(Dario d, float alcance)
        {
            var cam = d.cam ? d.cam.GetComponent<Camera>() : Camera.main;
            Vector3 pe = d.transform.position;
            var raio = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            Vector3 p = raio.origin + raio.direction * 80f;
            int n = Physics.RaycastNonAlloc(raio, _batidas, 80f, ~0, QueryTriggerInteraction.Ignore);
            float perto = float.MaxValue;
            float minimo = Vector3.Distance(raio.origin, pe + Vector3.up) - 1f;   // nada entre a câmera e o herói
            for (int i = 0; i < n; i++)
            {
                var h = _batidas[i];
                if (h.distance < minimo || h.distance >= perto || h.collider is CharacterController || h.collider.transform.IsChildOf(d.transform)) continue;
                perto = h.distance; p = h.point;
            }
            Vector3 plano = p - pe; plano.y = 0;
            if (plano.magnitude > alcance) p = pe + plano.normalized * alcance;
            p.y = Chao_(p, pe.y);
            IAlvo grudado = null; float md = 2.2f;
            foreach (var a in Combate.Alvos)
            {
                if (a == null || !a.Vivo) continue;
                Vector3 v = a.transform.position - p; v.y = 0;
                if (v.magnitude < md) { md = v.magnitude; grudado = a; }
            }
            return grudado != null ? grudado.transform.position : p;
        }

        /// <summary>A altura do chão num ponto, perto da altura de quem mira (funciona em pontes e dentro das casas).</summary>
        static float Chao_(Vector3 p, float referencia)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, referencia + 6f, p.z), Vector3.down, _batidas, 30f, 1 << 0, QueryTriggerInteraction.Ignore);
            float perto = float.MaxValue, y = referencia;
            for (int i = 0; i < n; i++)
                if (_batidas[i].distance < perto && !(_batidas[i].collider is CharacterController)) { perto = _batidas[i].distance; y = _batidas[i].point.y; }
            return Terreno.EhInterior(p) ? y : Mathf.Max(y, Terreno.AGUA);
        }

        // ============================================================ usar

        static bool PodeLancar(Quem q, int slot, bool aviso)
        {
            if (!Desbloqueada(q, slot)) { if (aviso) Jogo.Aviso($"{Nome(q, slot)}: desbloqueie na aba Habilidades (nível {NivelPedido(slot)})"); return false; }
            var f = Troca.Fichas[(int)q];
            if (q == Quem.Lira && slot == 3)
            {
                var g = Grupo.Atual;
                if (g == null) return false;
                if (g.guardarCataclisma) { if (aviso) Jogo.Aviso("(a Lira aperta o cajado: está guardando a magia para o golpe final)"); return false; }
                if (g.magia == Grupo.Magia.Usada && f.recarga[3] > 0f) { if (aviso) Jogo.Aviso($"Cataclisma Estelar: {TempoTexto(f.recarga[3])}"); return false; }
                if (g.magia == Grupo.Magia.Carregando || g.magia == Grupo.Magia.Aguardando) { if (aviso) Jogo.Aviso("Já está carregando!"); return false; }
                return true;
            }
            if (f.recarga[slot] > 0f) { if (aviso) Jogo.Aviso($"{Nome(q, slot)}: {TempoTexto(f.recarga[slot])}"); return false; }
            return true;
        }

        /// <summary>Lança uma skill de alguém. alvo: ponto escolhido (null = o sistema escolhe). True se saiu.</summary>
        public static bool Tentar(Quem q, int slot, bool jogador, Vector3? alvo = null, bool silencioso = false)
        {
            if (Atual == null || !PodeLancar(q, slot, !silencioso)) return false;
            var corpo = Troca.CorpoDe(q);
            if (corpo == null) return false;
            if (jogador && (slot == 3 ? !Dario.Atual.PodeUsarSuprema : !Dario.Atual.PodeUsarHabilidade)) return false;
            if (!jogador && slot == 3) return false;   // suprema só de quem o jogador controla

            var s = Skills.De(q, slot);
            var mod = ModDe(q, slot);
            var l = new Lance
            {
                q = q, slot = slot, s = s, mod = mod, jogador = jogador, corpo = corpo,
                forca = (1f + 0.25f * (Nivel(q, slot) - 1)) * (mod == Mod.Dano ? 1.35f : 1f),
                area = mod == Mod.Area ? 1.35f : 1f,
            };
            l.alvo = alvo ?? (s.mira == Apontar.Nenhum ? corpo.position : MiraFrente(corpo, jogador, s.alcance));
            Vector3 dir = l.alvo - corpo.position; dir.y = 0;
            l.dir = dir.sqrMagnitude > 0.04f ? dir.normalized : Quaternion.Euler(0, Rumo(corpo, jogador), 0) * Vector3.forward;

            if (!(q == Quem.Lira && slot == 3)) Troca.Fichas[(int)q].recarga[slot] = RecargaTotal(q, slot);
            _atacante = q;
            Atual.StartCoroutine(Atual.Executar(l));
            return true;
        }

        IEnumerator Executar(Lance l)
        {
            if (l.slot == 3) Hud.Atual?.Clarao(Troca.CorDe(l.q), 0.35f);
            if (l.s.mira != Apontar.Nenhum) Olhar(l.corpo, l.alvo, l.jogador);
            yield return StartCoroutine(Preparar(l));
            if (!l.corpo) yield break;
            Acertar(l, 1f);
            var onde = l.s.mira == Apontar.Ponto ? l.alvo : l.corpo.position;
            if (l.mod == Mod.Cura) CurarGrupo(l.corpo.position, 14f, 0.08f);
            if (l.mod == Mod.Chao) StartCoroutine(Zona(l, onde));
            if (l.mod == Mod.Repetir) { yield return new WaitForSeconds(0.55f); if (l.corpo) Acertar(l, 0.5f); }
        }

        /// <summary>Um pedaço de chão que continua fazendo efeito por 4 segundos (fogo ou luz que cura).</summary>
        IEnumerator Zona(Lance l, Vector3 centro)
        {
            bool cura = l.s.id is "bencao" or "clerigo";
            float raio = cura ? 5f : Mathf.Max(2.5f, l.Raio * 0.8f);
            var anel = Efeitos.AnelChao(centro, raio, cura ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.45f, 0.15f));
            Fx(cura ? "circulo_cura" : "circulo_fogo", centro + Vector3.up * 0.05f, raio / 3f, 4f, 5f);
            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForSeconds(0.5f);
                if (cura) CurarGrupo(centro, raio, 0.02f * l.forca);
                else
                {
                    _atacante = l.q;
                    foreach (var a in Perto(centro, raio)) Bater(a, centro, 3f * l.forca * DanoBase, false, 0.5f, false);
                    Efeitos.Estouro(centro + Vector3.up * 0.3f, new Color(1f, 0.5f, 0.15f) * 2f, 14, 3f, 0.3f, 0.6f, -0.3f);
                }
            }
            if (anel) Destroy(anel);
        }

        static GameObject Fx(string nome, Vector3 pos, float escala = 1f, float emitir = 0.3f, float vida = 2.5f, Transform pai = null)
            => BibliotecaEfeitos.Tocar(nome, pos, escala, emitir, vida, pai);

        void Gesto(Lance l, string animJogador, float dur, float vel, string animIA = "Spell_Simple_Shoot", float invulneravel = 0f)
        {
            if (l.jogador) Dario.Atual.UsarHabilidade(animJogador, dur, vel, 0f, false, invulneravel);
            else AnimIA(l.corpo, animIA, vel, dur + 0.2f);
        }

        /// <summary>Animação e preparação até o instante do impacto.</summary>
        IEnumerator Preparar(Lance l)
        {
            var d = Dario.Atual; var corpo = l.corpo; var peito = Vector3.up * 1.2f;
            switch (l.s.id)
            {
                case "espadachim":
                {
                    if (l.jogador) { d.UsarHabilidade("Sword_Light_C", 0.75f, 1.3f, 720f, false, 0.5f); StartCoroutine(Espetaculo.Salto(d, 0.7f, 0.5f)); } else AnimIA(corpo, "Sword_Regular_A", 1.3f, 0.8f);
                    Som.Tocar("golpe", 1f);
                    var aco = new Color(0.55f, 0.85f, 1f); float giro = Rumo(corpo, l.jogador);
                    Espetaculo.Corte(corpo.position + peito, giro, l.Raio * 0.9f, aco, 340f, 8f);
                    yield return new WaitForSeconds(0.15f);
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.8f, giro + 180f, l.Raio, aco, 340f, -10f);
                    Som.Tocar("golpe", 0.9f);
                    yield return new WaitForSeconds(0.15f);
                    break;
                }
                case "arqueiro":
                    if (l.jogador) { d.UsarHabilidade(d.anim && d.anim.HasState(0, Animator.StringToHash("Bow_Shoot")) ? "Bow_Shoot" : "OverhandThrow", 0.6f, 1.6f); ArcoDeLuz(d.anim, 0.6f); }
                    else AnimIA(corpo, "Sword_Regular_A", 1.2f, 0.7f);
                    Som.Tocar("golpe", 0.8f);
                    yield return new WaitForSeconds(0.25f);
                    break;
                case "mago":
                case "fogo":
                {
                    Gesto(l, "Spell_Simple_Shoot", 0.65f, 1.3f);
                    if (l.s.id == "mago") Falar(Quem.Lira, "Ei! Isso é plágio!");
                    var fogo = new Color(1f, 0.45f, 0.12f); var mao = Mao(corpo, l.jogador);
                    Espetaculo.Carga(mao, corpo.position + peito, fogo, 0.55f, 0.2f);
                    yield return new WaitForSeconds(0.2f);
                    Espetaculo.Disparo(mao ? mao.position : corpo.position + peito, l.alvo + Vector3.up * 0.6f, fogo, 0.65f, 0.2f);
                    yield return new WaitForSeconds(0.2f);
                    break;
                }
                case "clerigo":
                case "bencao":
                    Gesto(l, "Spell_Simple_Shoot", 0.7f, 1.2f);
                    Fx("circulo_cura", corpo.position + Vector3.up * 0.05f, 1.1f, 0.6f, 2f, corpo);
                    yield return new WaitForSeconds(0.35f);
                    break;
                case "guardiao":
                    Gesto(l, "Sword_Heavy_A", 0.6f, 1.1f, "Sword_Regular_A");
                    yield return new WaitForSeconds(0.15f);
                    break;
                case "investida":
                case "carga":
                {
                    bool carga = l.s.id == "carga";
                    Vector3 de = corpo.position;
                    float dist = Vector3.Distance(new Vector3(l.alvo.x, de.y, l.alvo.z), de);
                    dist = Mathf.Clamp(dist, 3f, l.s.alcance);
                    Som.Tocar("golpe", 1f);
                    var cor = carga ? new Color(1f, 0.94f, 0.7f) : new Color(0.55f, 0.85f, 1f);
                    if (l.jogador)
                    {
                        d.UsarHabilidade(carga ? "Sword_Heavy_A" : "Sword_Light_C", 0.45f, 1.5f, 0f, false, 0.55f);
                        d.Arrancar(l.dir * (dist / 0.25f), 0.25f);
                        d.cam.KickFov(7f);
                    }
                    else AnimIA(corpo, "Sword_Regular_A", 1.4f, 0.6f);
                    l.alvo = de + l.dir * dist;
                    Espetaculo.Disparo(de + peito, l.alvo + peito, cor, carga ? 0.9f : 0.5f, 0.25f, !carga);
                    if (carga) Espetaculo.Escudo(corpo, cor, 0.6f);
                    Efeitos.Poeira(de);
                    yield return new WaitForSeconds(0.22f);
                    if (!l.jogador && corpo) { var c = corpo.GetComponent<Companheira>(); if (c) c.Teleportar(l.alvo); }
                    l.alvo = de;   // o impacto varre o caminho a partir daqui
                    break;
                }
                case "moeda":
                {
                    Gesto(l, "OverhandThrow", 0.6f, 1.6f, "Sword_Regular_A");
                    yield return new WaitForSeconds(0.2f);
                    var ouro = new Color(1f, 0.8f, 0.25f);
                    Espetaculo.Disparo(corpo.position + Vector3.up * 1.5f, l.alvo + Vector3.up * 0.4f, ouro, 0.4f, 0.3f);
                    Som.Tocar("ui_seleciona", 0.7f);
                    yield return new WaitForSeconds(0.3f);
                    break;
                }
                case "golpe": yield return StartCoroutine(GolpeDaSorte(l)); break;
                case "escudo":
                    Gesto(l, "Spell_Double_Shoot_Loop", 0.7f, 1.3f);
                    yield return new WaitForSeconds(0.3f);
                    break;
                case "raio":
                {
                    Gesto(l, "Spell_Simple_Shoot", 0.7f, 1.2f);
                    var aviso = Efeitos.AnelChao(l.alvo, l.Raio, new Color(1f, 0.85f, 0.45f));
                    yield return new WaitForSeconds(0.45f);
                    Destroy(aviso);
                    break;
                }
                case "milagre":
                    Jogo.Aviso("MILAGRE COM TAXA!");
                    Gesto(l, "Spell_Double_Shoot_Loop", 1.1f, 1f, "Spell_Double_Shoot_Loop", 1.2f);
                    Som.Tocar("cura", 1f);
                    Fx("circulo_cura", corpo.position + Vector3.up * 0.05f, 2.2f, 1.2f, 3f);
                    yield return new WaitForSeconds(0.5f);
                    break;
                case "mimica":
                {
                    Gesto(l, "Spell_Double_Shoot_Loop", 0.9f, 1.4f, "Spell_Double_Shoot_Loop");
                    string[] mm = { "(Lira imita uma galinha botando um meteoro)", "(Lira dança e aponta para o céu, muito séria)", "(Lira faz uma mímica de... uma ponte? Um sapo?)", "(Lira desenha um mapa no ar, de cabeça para baixo)" };
                    Hud.Atual?.FalaRapida("Lira", mm[UnityEngine.Random.Range(0, mm.Length)]);
                    yield return new WaitForSeconds(0.4f);
                    break;
                }
                case "gelo":
                {
                    Gesto(l, "Spell_Double_Shoot_Loop", 0.8f, 1.3f);
                    Fx("circulo_gelo", l.alvo + Vector3.up * 0.05f, l.Raio / 3f, 1.2f, 2.5f);
                    var aviso = Efeitos.AnelChao(l.alvo, l.Raio, new Color(0.6f, 0.85f, 1f));
                    yield return new WaitForSeconds(0.45f);
                    Destroy(aviso);
                    break;
                }
                case "cataclisma": yield return StartCoroutine(CataclismaJogador(l.alvo)); break;
                case "travesseirada":
                    Gesto(l, "Sword_Heavy_A", 0.6f, 1.25f, "Sword_Regular_A");
                    yield return new WaitForSeconds(0.14f);
                    Espetaculo.Travesseiro(corpo.position, Rumo(corpo, l.jogador));
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.9f, Rumo(corpo, l.jogador), l.Raio * 0.9f, new Color(1f, 0.94f, 0.78f), 230f, -8f);
                    yield return new WaitForSeconds(0.14f);
                    break;
                case "salto":
                {
                    Vector3 v = l.alvo - corpo.position; v.y = 0;
                    Efeitos.Poeira(corpo.position);
                    var aviso = Efeitos.AnelChao(l.alvo, l.Raio, new Color(1f, 0.75f, 0.35f));
                    if (l.jogador)
                    {
                        d.UsarHabilidade("Sword_GroundPound", 0.8f, 1.4f, 0f, false, 0.8f);
                        d.Arrancar(v / 0.45f, 0.45f);
                        yield return StartCoroutine(Espetaculo.Salto(d, 2.4f, 0.45f));
                        d.cam.Tremer(0.55f);
                    }
                    else
                    {
                        AnimIA(corpo, "Sword_Regular_A", 1f, 0.8f);
                        yield return new WaitForSeconds(0.45f);
                        var c = corpo ? corpo.GetComponent<Companheira>() : null; if (c) c.Teleportar(l.alvo);
                    }
                    Destroy(aviso);
                    break;
                }
                case "ronco": break;
            }
        }

        static int Varrer(Lance l, Vector3 centro, float raio, float dano, float empurrao, float atordoa, float chanceCritico, bool pesado = true)
        {
            _atacante = l.q;
            int n = 0;
            foreach (var a in Perto(centro, raio)) n += Acerto(l, a, centro, dano, empurrao, atordoa, chanceCritico, pesado);
            return n;
        }

        static int Acerto(Lance l, IAlvo a, Vector3 origem, float dano, float empurrao, float atordoa, float chanceCritico, bool pesado)
        {
            Bater(a, origem, dano, UnityEngine.Random.value < chanceCritico, empurrao, pesado);
            if (l.mod == Mod.Atordoar) atordoa = atordoa > 0f ? atordoa * 2f : 1.5f;
            if (atordoa > 0f && a is Inimigo ini && ini.Vivo) ini.Atordoar(atordoa);
            if (l.mod == Mod.Moedas) { Jogo.GanharMoedas(1); Espetaculo.Moedas(a.transform.position + Vector3.up * a.AlturaMira, 2); }
            return 1;
        }

        /// <summary>O impacto em si. p: força (1 no golpe principal, 0,5 na repetição).</summary>
        void Acertar(Lance l, float p)
        {
            var d = Dario.Atual; var corpo = l.corpo; var q = l.q;
            float dano = l.forca * DanoBase * p;
            float crit = l.jogador ? d.chanceCritico : 0.15f;
            void Tremer(float f) { if (l.jogador) d.cam.Tremer(f); }
            switch (l.s.id)
            {
                case "espadachim":
                    Efeitos.Impacto(corpo.position, l.Raio);
                    Fx("corte_area", corpo.position + Vector3.up * 0.9f, l.Raio / 4f, 0.2f, 1.5f);
                    Efeitos.Poeira(corpo.position);
                    if (Varrer(l, corpo.position, l.Raio, 18f * dano, 7f, 0f, crit) > 0) { Som.Tocar("acerto", 1f); Tremer(0.25f); }
                    break;
                case "arqueiro":
                {
                    Vector3 o = corpo.position + Vector3.up * 1.2f; var luz = new Color(1f, 0.85f, 0.4f);
                    Espetaculo.Disparo(o, o + l.dir * l.s.alcance, luz, 0.3f, 0.14f, true);
                    Espetaculo.Corte(o + l.dir * 0.4f, Mathf.Atan2(l.dir.x, l.dir.z) * Mathf.Rad2Deg, 1.2f, luz, 120f, 90f);
                    if (l.jogador) d.cam.KickFov(5f);
                    Tremer(0.2f);
                    _atacante = q;
                    foreach (var a in Combate.Alvos.ToArray())
                    {
                        if (a == null || !a.Vivo) continue;
                        Vector3 v = a.transform.position - corpo.position; v.y = 0;
                        float ao = Vector3.Dot(v, l.dir);
                        if (ao < 0f || ao > l.s.alcance || (v - l.dir * ao).magnitude > l.Raio) continue;
                        Acerto(l, a, corpo.position, 22f * dano, 5f, 0f, 0.45f, false);
                    }
                    break;
                }
                case "mago":
                case "fogo":
                    Efeitos.Explosao(l.alvo, l.Raio);
                    Fx("explosao_fogo", l.alvo, l.Raio / 4f, 0.3f, 2.5f);
                    Espetaculo.Coluna(l.alvo, new Color(1f, 0.45f, 0.12f), l.Raio * 0.6f, 5f);
                    Tremer(0.35f); Som.Tocar("magia_fogo", 0.7f);
                    Varrer(l, l.alvo, l.Raio, (l.s.id == "mago" ? 26f : 24f) * dano, 7f, 0f, 0.2f);
                    break;
                case "clerigo":
                    CurarGrupo(corpo.position, l.Raio, 0.15f * l.forca * p);
                    LuzNoGrupo(corpo.position, l.Raio, new Color(0.45f, 1f, 0.55f));
                    Som.Tocar("cura", 0.8f);
                    Falar(Quem.Celestina, "De GRAÇA?! Isso é concorrência desleal!");
                    break;
                case "bencao":
                    CurarGrupo(corpo.position, l.Raio, 0.2f * l.forca * p);
                    LuzNoGrupo(corpo.position, l.Raio, new Color(1f, 0.7f, 0.82f));
                    Espetaculo.Moedas(corpo.position + Vector3.up * 1.6f, 3);
                    Jogo.GastarMoedas(3);
                    Som.Tocar("cura", 0.8f);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "-3 moedas", new Color(1f, 0.85f, 0.35f), false);
                    if (UnityEngine.Random.value < 0.5f) Falar(q, UnityEngine.Random.value < 0.5f ? "Luz sagrada! ...Três moedas, por favor." : "Bênção coletiva. Tarifa coletiva!");
                    break;
                case "guardiao":
                {
                    float dur = l.Tempo(5f);
                    Efeitos.Ondas(corpo.position);
                    Espetaculo.Escudo(corpo, new Color(0.45f, 0.7f, 1f), dur);
                    Espetaculo.Coluna(corpo.position, new Color(0.45f, 0.7f, 1f), 1.6f, 4f, 0.7f);
                    Tremer(0.3f); Som.Tocar("acerto", 0.6f);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "MURALHA!", new Color(0.8f, 0.9f, 1f), true);
                    if (l.mod == Mod.Atordoar) Varrer(l, corpo.position, l.Raio, 4f * dano, 3f, 0f, 0f);
                    if (l.jogador) { Proteger(dur, 0.4f / l.forca); Grupo.Isca = d; StartCoroutine(Depois(dur, () => { if (Grupo.Isca == (IAliado)d) Grupo.Isca = null; })); }
                    break;
                }
                case "investida":
                case "carga":
                {
                    bool carga = l.s.id == "carga";
                    Vector3 de = l.alvo;   // começo do caminho (ver Preparar)
                    float comp = Mathf.Max(3f, Vector3.Distance(de, corpo.position));
                    _atacante = q;
                    foreach (var a in Combate.Alvos.ToArray())
                    {
                        if (a == null || !a.Vivo) continue;
                        Vector3 v = a.transform.position - de; v.y = 0;
                        float ao = Mathf.Clamp(Vector3.Dot(v, l.dir), 0f, comp);
                        if ((v - l.dir * ao).magnitude > l.Raio) continue;
                        Acerto(l, a, de, (carga ? 16f : 22f) * dano, carga ? 12f : 5f, carga ? 1f : 0f, crit, true);
                    }
                    for (float t = 1f; t < comp; t += 2.2f)
                        Espetaculo.Corte(de + l.dir * t + Vector3.up, Mathf.Atan2(l.dir.x, l.dir.z) * Mathf.Rad2Deg, 2f, carga ? new Color(1f, 0.94f, 0.7f) : new Color(0.55f, 0.85f, 1f), 160f, carga ? 0f : 35f * (t % 4.4f < 2.2f ? 1f : -1f));
                    Efeitos.Impacto(corpo.position, 2.6f);
                    Som.Tocar("acerto", 0.9f); Tremer(0.3f);
                    break;
                }
                case "moeda":
                    Fx("acerto_estrela", l.alvo + Vector3.up * 0.5f, l.Raio / 2.5f, 0.3f, 2f);
                    Efeitos.Explosao(l.alvo, l.Raio * 0.8f);
                    Espetaculo.Coluna(l.alvo, new Color(1f, 0.8f, 0.25f), l.Raio * 0.5f, 5f);
                    Espetaculo.Moedas(l.alvo + Vector3.up, 8);
                    Som.Tocar("critico", 0.8f); Tremer(0.3f);
                    Varrer(l, l.alvo, l.Raio, 20f * dano, 5f, 2f, 0.6f);
                    break;
                case "golpe": break;   // o dano sai golpe a golpe, na preparação
                case "escudo":
                {
                    float dur = l.Tempo(6f);
                    for (int i = 0; i < 4; i++)
                    {
                        var m = (Quem)i;
                        var t = Troca.NoGrupo(m) ? Troca.CorpoDe(m) : null;
                        if (!t || Vector3.Distance(t.position, corpo.position) > l.Raio) continue;
                        Espetaculo.Escudo(t, new Color(1f, 0.82f, 0.4f), dur);
                        Espetaculo.Coluna(t.position, new Color(1f, 0.85f, 0.45f), 0.8f, 3.5f);
                    }
                    Proteger(dur, 0.55f / l.forca);
                    Som.Tocar("magia2", 0.7f);
                    break;
                }
                case "raio":
                {
                    var ouro = new Color(1f, 0.85f, 0.45f);
                    Espetaculo.Coluna(l.alvo, ouro, l.Raio * 0.55f, 18f, 0.8f);
                    Espetaculo.Coluna(l.alvo, Color.white, l.Raio * 0.2f, 18f, 0.5f);
                    Fx("acerto_sagrado", l.alvo + Vector3.up * 0.3f, l.Raio / 2f, 0.3f, 2f);
                    Efeitos.Impacto(l.alvo, l.Raio);
                    Som.Tocar("magia_fogo", 0.6f); Tremer(0.35f);
                    Varrer(l, l.alvo, l.Raio, 26f * dano, 4f, 0f, 0.25f);
                    break;
                }
                case "milagre":
                {
                    CurarGrupo(corpo.position, l.Raio, 1f);
                    for (int i = 0; i < 4; i++) Troca.Fichas[i].caida = 0f;
                    if (d.Morto) d.Reviver(false);
                    Proteger(l.Tempo(3f), 0f);
                    var graca = new Color(1f, 0.85f, 0.5f);
                    Espetaculo.Coluna(corpo.position, graca, 3.5f, 14f, 1.6f);
                    LuzNoGrupo(corpo.position, l.Raio, graca);
                    Espetaculo.Moedas(corpo.position + Vector3.up * 3f, 20);
                    Efeitos.Ondas(corpo.position);
                    if (l.jogador) d.cam.KickFov(8f);
                    int taxa = 20 - 3 * (Nivel(q, 3) - 1);
                    Jogo.GastarMoedas(taxa);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.4f, $"-{taxa} moedas", new Color(1f, 0.85f, 0.35f), true);
                    Falar(q, Nivel(q, 3) >= 3 ? "Milagre em promoção! Só hoje!" : "Milagre realizado. A nota fiscal sai depois.");
                    break;
                }
                case "mimica":
                {
                    float dur = l.Tempo(2.5f + 0.4f * (Nivel(q, l.slot) - 1));
                    foreach (var a in Perto(corpo.position, l.Raio))
                    {
                        if (a is Inimigo ini) { ini.Atordoar(dur); Destroy(Efeitos.Estrelinhas(a.transform, a.AlturaMira + 0.8f), dur); }
                        Hud.Atual?.Numero(a.transform.position + Vector3.up * (a.AlturaMira + 1f), "???", new Color(0.85f, 0.8f, 1f), false);
                    }
                    var roxo = new Color(0.7f, 0.55f, 1f);
                    Efeitos.Ondas(corpo.position);
                    Espetaculo.Coluna(corpo.position, roxo, 1.4f, 4.5f);
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.6f, 0f, l.Raio, roxo, 360f, 0f, 1f, 0.5f);
                    Som.Tocar("magia2", 0.7f);
                    break;
                }
                case "gelo":
                {
                    var gelo = new Color(0.6f, 0.85f, 1f);
                    Fx("gelo_area", l.alvo, l.Raio / 4f, 0.5f, 3f);
                    Fx("acerto_neve", l.alvo + Vector3.up * 0.5f, l.Raio / 2.5f, 0.3f, 2f);
                    Espetaculo.Coluna(l.alvo, gelo, l.Raio * 0.9f, 2.5f, 1.2f);
                    Efeitos.Estouro(l.alvo + Vector3.up, gelo * 1.6f, 50, 6f, 0.25f, 0.9f, 0.8f);
                    Som.Tocar("magia2", 0.9f); Tremer(0.3f);
                    Varrer(l, l.alvo, l.Raio, 12f * dano, 0f, l.Tempo(3f), 0.1f, false);
                    break;
                }
                case "cataclisma": break;   // a explosão é do Grupo.LancarEm
                case "travesseirada":
                {
                    Efeitos.Impacto(corpo.position, l.Raio);
                    Efeitos.Estouro(corpo.position + Vector3.up * 1.2f, Color.white, 40, 5f, 0.16f, 1.1f, 0.5f);   // penas
                    Som.Tocar("acerto", 0.9f); Tremer(0.4f);
                    Hud.Atual?.Numero(corpo.position + Vector3.up * 2.2f, "FOFT!", new Color(1f, 0.94f, 0.78f), true);
                    Varrer(l, corpo.position, l.Raio, 14f * dano, 11f, 1.5f, 0f);
                    // provoca por 3 s
                    IAliado quem = l.jogador ? (IAliado)d : corpo.GetComponent<Companheira>();
                    if (quem != null && (Grupo.Isca == null || Grupo.Isca == quem)) { Grupo.Isca = quem; StartCoroutine(Depois(3f, () => { if (Grupo.Isca == quem) Grupo.Isca = null; })); }
                    break;
                }
                case "salto":
                    Efeitos.Impacto(corpo.position, l.Raio);
                    Fx("aoe_chao", corpo.position, l.Raio / 4f, 0.3f, 2.5f);
                    Fx("acerto_pedra", corpo.position + Vector3.up * 0.3f, l.Raio / 2.5f, 0.3f, 2f);
                    Espetaculo.Corte(corpo.position + Vector3.up * 0.3f, 0f, l.Raio, new Color(1f, 0.8f, 0.45f), 360f, 0f, 1f, 0.45f);
                    Efeitos.Poeira(corpo.position);
                    Som.Tocar("critico", 0.8f);
                    Varrer(l, corpo.position, l.Raio, 26f * dano, 9f, 1f, crit);
                    break;
                case "ronco": StartCoroutine(Ronco(l)); break;
            }
        }

        IEnumerator GolpeDaSorte(Lance l)
        {
            var d = Dario.Atual; var corpo = l.corpo;
            Jogo.Aviso("GOLPE DA SORTE!");
            int nv = Nivel(Quem.Dario, 3), golpes = 6 + 2 * (nv - 1);
            float chance = 0.5f + 0.08f * (nv - 1), mult = l.mod == Mod.Dano ? 1.35f : 1f;
            var sorte = new Color(1f, 0.8f, 0.25f);
            if (l.jogador)
            {
                Combate.CameraLenta(0.35f, 0.5f); d.cam.KickFov(9f);
                d.UsarHabilidade("Sword_Light_C", 0.15f * golpes + 0.3f, 1.6f, 900f, false, 0.15f * golpes + 1.3f);
            }
            Espetaculo.Coluna(corpo.position, sorte, 1.8f, 6f);
            Efeitos.Ondas(corpo.position);
            for (int i = 0; i < golpes && corpo; i++)
            {
                var alvos = Perto(corpo.position, 6f);
                if (alvos.Count > 0)
                {
                    var a = alvos[UnityEngine.Random.Range(0, alvos.Count)];
                    bool crit = UnityEngine.Random.value < chance;
                    _atacante = Quem.Dario;
                    Bater(a, corpo.position, 16f * DanoBase * mult, crit, 4f, crit);
                    Espetaculo.Corte(a.transform.position + Vector3.up * a.AlturaMira, UnityEngine.Random.Range(0f, 360f), 1.6f, crit ? sorte : Color.white, 200f, UnityEngine.Random.Range(-70f, 70f), i % 2 == 0 ? 1f : -1f);
                    if (crit) { Espetaculo.Moedas(a.transform.position + Vector3.up * a.AlturaMira, 2); Jogo.GanharMoedas(1); Hud.Atual?.Numero(a.transform.position + Vector3.up * 1.4f, "+1 moeda", new Color(1f, 0.85f, 0.35f), false); }
                    Som.Tocar("acerto", crit ? 1f : 0.7f);
                    if (l.jogador) d.cam.Tremer(crit ? 0.2f : 0.1f);
                }
                Espetaculo.Corte(corpo.position + Vector3.up * (0.7f + 0.25f * (i % 3)), i * 137f, 2.8f, sorte, 260f, (i % 3 - 1) * 14f);
                yield return new WaitForSeconds(0.15f);
            }
            // fecho: salto e pancada no chão (só o espetáculo: o dano já foi nos golpes)
            if (l.jogador && corpo && !d.Morto && Troca.Ativo == Quem.Dario)
            {
                d.UsarHabilidade("Sword_GroundPound", 0.75f, 1.5f, 0f, false, 0.9f);
                yield return Espetaculo.Salto(d, 1.7f, 0.45f);
                Efeitos.Impacto(corpo.position, 6f);
                Fx("aoe_chao", corpo.position, 1.4f, 0.3f, 2.5f);
                Espetaculo.Coluna(corpo.position, sorte, 3f, 8f);
                Espetaculo.Corte(corpo.position + Vector3.up * 0.3f, 0f, 6f, sorte, 360f, 0f, 1f, 0.45f);
                Espetaculo.Moedas(corpo.position + Vector3.up * 1.2f, 10);
                Som.Tocar("critico", 1f);
                d.cam.Tremer(0.6f); d.cam.KickFov(7f);
            }
        }

        IEnumerator Ronco(Lance l)
        {
            var d = Dario.Atual;
            int nv = Nivel(Quem.Hilda, 3);
            float dur = l.Tempo(8f + 2f * (nv - 1));
            // sonâmbula: o jogador continua lutando dormindo, puxando todo mundo
            Jogo.Aviso("RONCO SUPREMO!");
            Grupo.Isca = d;
            Proteger(dur, 0.35f - 0.06f * (nv - 1));
            Efeitos.Ondas(l.corpo.position);
            Hud.Atual?.Numero(l.corpo.position + Vector3.up * 2.2f, "RRROOONC!", new Color(1f, 0.94f, 0.78f), true);
            Voz.Tocar("HIL_P_020");
            Falar(Quem.Hilda, "Zzz... eu luto melhor dormindo... zzz...");
            for (float t = 0; t < dur; t += 0.7f)
            {
                if (Troca.Ativo != Quem.Hilda) break;
                Hud.Atual?.Numero(d.transform.position + Vector3.up * 1.9f + UnityEngine.Random.insideUnitSphere * 0.3f, "Z", new Color(0.85f, 0.9f, 1f), false);
                d.Curar(d.vidaMax * 0.014f);
                Espetaculo.Corte(d.transform.position + Vector3.up * 0.4f, t * 90f, 3.5f, new Color(0.6f, 0.75f, 1f), 360f, 0f, 1f, 0.65f);
                if (l.mod == Mod.Atordoar) { _atacante = Quem.Hilda; foreach (var a in Perto(d.transform.position, 4f)) if (a is Inimigo ini) ini.Atordoar(0.9f); }
                yield return new WaitForSeconds(0.7f);
            }
            if (Grupo.Isca == (IAliado)d) Grupo.Isca = null;
        }

        // ============================================================ Cataclisma com o jogador

        bool _cataclismaJogador;
        GameObject _circulo, _anel;

        IEnumerator CataclismaJogador(Vector3 alvo)
        {
            var g = Grupo.Atual; var d = Dario.Atual;
            int nv = Nivel(Quem.Lira, 3);
            float carga = Mathf.Max(1f, 4f - 0.6f * (nv - 1));
            g.magia = Grupo.Magia.Carregando;
            _cataclismaJogador = true;
            d.UsarHabilidade("Spell_Double_Idle_Loop", carga + 1.4f, 1f, 0f, false, carga + 1.5f);   // protegida enquanto carrega
            _circulo = Efeitos.CirculoMagico(d.transform, new Color(0.75f, 0.6f, 1f));
            float raio = Grupo.RaioDoCataclisma;
            _anel = Efeitos.AnelChao(alvo, raio, new Color(1f, 0.35f, 0.3f));
            g.Falar("Lira", "Ó forças primordiais, rasguem o céu e ouçam o meu chamado!", "LIR_P_005");
            for (float t = 0; t < carga; t += Time.deltaTime)
            {
                if (!_cataclismaJogador) yield break;
                if (_circulo) { _circulo.transform.Rotate(0, 120f * Time.deltaTime, 0); _circulo.transform.localScale = Vector3.one * (1f + 0.3f * t / carga); }
                yield return null;
            }
            d.VirarPara(alvo);
            g.Falar("Lira", "Pronta! Saiam da frente!", "LIR_P_007");
            yield return new WaitForSeconds(1.0f);
            if (!_cataclismaJogador) yield break;
            if (_circulo) Destroy(_circulo);
            if (_anel) Destroy(_anel);
            _cataclismaJogador = false;
            Combate.CameraLenta(0.3f, 0.6f);
            d.cam.KickFov(10f); d.cam.Tremer(0.6f);
            Espetaculo.Coluna(alvo, new Color(0.75f, 0.6f, 1f), 6f, 22f, 1.4f);
            g.LancarEm(alvo, raio);
        }

        void CancelarCataclismaJogador()
        {
            _cataclismaJogador = false;
            if (_circulo) Destroy(_circulo);
            if (_anel) Destroy(_anel);
            var g = Grupo.Atual;
            if (g != null && g.magia == Grupo.Magia.Carregando) g.magia = Grupo.Magia.Pronta;
        }

        /// <summary>Troca de personagem: cancela o que o jogador estava conjurando ou mirando.</summary>
        public static void AoTrocar(Quem velho, Quem novo)
        {
            if (Atual == null) return;
            Atual.Cancelar(); Atual._espera = 0f;
            if (Atual._cataclismaJogador) Atual.CancelarCataclismaJogador();
            Dario.Atual?.EncerrarHabilidade();
            var g = Grupo.Atual;
            if (g != null && (novo == Quem.Lira) && (g.magia == Grupo.Magia.Carregando || g.magia == Grupo.Magia.Aguardando)) g.CancelarMagia();
            if (Grupo.Isca == (IAliado)Dario.Atual) Grupo.Isca = null;
            _protecaoAte = 0f;
        }

        // ============================================================ quem está na IA

        static readonly float[] _proximoUso = new float[4];

        /// <summary>Quem não está com o jogador usa a melhor das skills 1–3 que fizer sentido agora.</summary>
        public static bool IA(Quem q)
        {
            if (Atual == null || Time.time < _proximoUso[(int)q]) return false;
            var corpo = Troca.CorpoDe(q);
            var c = corpo ? corpo.GetComponent<Companheira>() : null;
            var d = Dario.Atual;
            if (c == null || c.Parado || c.Roncando > 0f || d == null || d.Morto) return false;

            bool alguemMal = d.vida < d.vidaMax * 0.6f;
            IAlvo perto = null; float md = 20f;
            foreach (var a in Combate.Alvos)
            {
                if (a == null || !a.Vivo || a.SoDoJogador) continue;
                float dist = Vector3.Distance(a.transform.position, corpo.position);
                if (dist < md) { md = dist; perto = a; }
            }
            for (int slot = 2; slot >= 0; slot--)
            {
                if (!Desbloqueada(q, slot) || Troca.Fichas[(int)q].recarga[slot] > 0f) continue;
                var s = Skills.De(q, slot);
                Vector3? alvo = null; bool vale;
                switch (s.id)
                {
                    case "bencao":
                    case "clerigo":
                        vale = alguemMal;
                        if (vale && Vector3.Distance(d.transform.position, corpo.position) > 11f) c.Teleportar(d.transform.position - d.Frente() * 2.5f);
                        break;
                    case "escudo": vale = perto != null && alguemMal && Vector3.Distance(d.transform.position, corpo.position) < s.raio; break;
                    default:
                        if (perto == null) { vale = false; break; }
                        if (s.mira == Apontar.Nenhum) vale = md < s.raio * 0.85f;
                        else { vale = md <= s.alcance * 0.9f; alvo = perto.transform.position; }
                        break;
                }
                if (!vale || !Tentar(q, slot, false, alvo, true)) continue;
                _proximoUso[(int)q] = Time.time + 3f;
                if (s.id == "bencao" && UnityEngine.Random.value < 0.4f) Falar(q, "Luz sagrada, cure este pobre coitado! ...São duas moedas.");
                return true;
            }
            return false;
        }

        // ============================================================ utilidades

        static List<IAlvo> Perto(Vector3 p, float raio)
        {
            var l = new List<IAlvo>();
            foreach (var a in Combate.Alvos.ToArray())
                if (a != null && a.Vivo && Vector3.Distance(a.transform.position, p) < raio) l.Add(a);
            return l;
        }

        static void Bater(IAlvo a, Vector3 origem, float dano, bool critico, float empurrao, bool pesado)
        {
            if (a == null || !a.Vivo) return;
            Vector3 dir = a.transform.position - origem; dir.y = 0;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            Combate.DaIA = _atacante != Troca.Ativo;
            try { a.ReceberDano(dano * (critico ? 1.8f : 1f) * Equipamento.MultDano(_atacante), critico, dir * empurrao, pesado); } finally { Combate.DaIA = false; }
            Efeitos.Faisca(a.transform.position + Vector3.up * a.AlturaMira, critico);
        }

        static Quem _atacante;   // quem está usando a habilidade agora (para o bônus da arma)
        static float DanoBase => 1f + 0.08f * (Jogo.Nivel - 4);

        static void AnimIA(Transform corpo, string estado, float vel = 1f, float voltar = 1f)
        {
            var c = corpo ? corpo.GetComponent<Companheira>() : null;
            if (c == null) return;
            c.Acao(estado, vel);
            Atual.StartCoroutine(Depois(voltar, () => { if (c && c.Roncando <= 0f && !c.Parado) c.VoltarLocomocao(); }));
        }

        /// <summary>Para onde o corpo está virado, em graus.</summary>
        static float Rumo(Transform corpo, bool jogador)
        {
            var f = jogador ? Dario.Atual.Frente() : corpo.TryGetComponent<Companheira>(out var c) && c.modelo ? c.modelo.forward : corpo.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        static Transform Mao(Transform corpo, bool jogador)
        {
            var a = jogador ? Dario.Atual.anim : corpo.TryGetComponent<Companheira>(out var c) ? c.anim : null;
            return a && a.isHuman ? a.GetBoneTransform(HumanBodyBones.RightHand) : null;
        }

        /// <summary>Coluna de luz em cada um do grupo que estiver no alcance.</summary>
        static void LuzNoGrupo(Vector3 centro, float raio, Color cor)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                if (!Troca.NoGrupo(q)) continue;
                var t = Troca.CorpoDe(q);
                if (t && Vector3.Distance(t.position, centro) <= raio) Espetaculo.Coluna(t.position, cor, 0.7f, 3.2f);
            }
        }

        static void Olhar(Transform corpo, Vector3 p, bool jogador)
        {
            if (jogador) Dario.Atual.VirarPara(p);
            else { var c = corpo.GetComponent<Companheira>(); if (c) c.OlharPara(p); }
        }

        /// <summary>Arco feito de luz na mão esquerda durante o tiro do Arqueiro (o Dario não carrega um arco de verdade).</summary>
        static void ArcoDeLuz(Animator a, float dur)
        {
            if (!a || !a.isHuman) return;
            var mao = a.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!mao) return;
            var arco = new GameObject("ArcoDeLuz");
            arco.transform.SetParent(mao, false);
            arco.transform.localPosition = Vector3.zero;
            var lr = arco.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.positionCount = 13; lr.widthMultiplier = 0.035f;
            // x = para onde mira (o meio do arco fica na mão, as pontas voltam para o arqueiro), y = para cima
            float Xp(float ang) => Mathf.Cos(ang) * 0.32f - 0.32f;
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, ang = Mathf.Lerp(-1.1f, 1.1f, t);
                lr.SetPosition(i, new Vector3(Xp(ang), Mathf.Sin(ang) * 0.55f, 0f));
            }
            lr.SetPosition(11, new Vector3(Xp(1.1f), -Mathf.Sin(1.1f) * 0.55f, 0f));   // corda
            lr.SetPosition(12, new Vector3(Xp(1.1f), Mathf.Sin(1.1f) * 0.55f, 0f));
            lr.sharedMaterial = Efeitos.MaterialBrilho(new Color(1f, 0.88f, 0.5f));
            arco.transform.SetParent(null, true);
            var mira = arco.AddComponent<ArcoMira>();
            mira.mao = mao;
            mira.peito = a.GetBoneTransform(HumanBodyBones.UpperChest);
            if (!mira.peito) mira.peito = a.GetBoneTransform(HumanBodyBones.Chest);
            UnityEngine.Object.Destroy(arco, dur);
        }

        static Vector3 MiraFrente(Transform corpo, bool jogador, float raio)
        {
            IAlvo a = jogador ? Dario.Atual.AlvoHabilidade(raio) : null;
            if (a == null)
            {
                float md = raio;
                foreach (var e in Combate.Alvos) if (e != null && e.Vivo) { float dd = Vector3.Distance(e.transform.position, corpo.position); if (dd < md) { md = dd; a = e; } }
            }
            if (a != null) return a.transform.position;
            Vector3 fr = jogador ? Dario.Atual.Frente() : corpo.forward;
            var c = corpo.GetComponent<Companheira>(); if (c && c.modelo) fr = c.modelo.forward;
            return corpo.position + fr * 8f;
        }

        static IEnumerator Depois(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        static void Falar(Quem q, string texto) => Grupo.Atual?.Falar(Troca.NOMES[(int)q], texto);

        /// <summary>Cura todo mundo do grupo num raio (porcentagem da vida máxima de cada um).</summary>
        static void CurarGrupo(Vector3 centro, float raio, float fracao)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                if (!Troca.NoGrupo(q)) continue;
                var t = Troca.CorpoDe(q);
                if (t == null || Vector3.Distance(t.position, centro) > raio) continue;
                if (q == Troca.Ativo) { var d = Dario.Atual; if (!d.Morto) d.Curar(d.vidaMax * fracao); }
                else { var c = Troca.CorpoIA(q); if (c) c.Curar(c.vidaMax * fracao); }
                Efeitos.Cura(t.position);
            }
        }
    }
}
