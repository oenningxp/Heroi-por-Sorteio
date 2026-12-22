using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Base de um capítulo (porte do capitulo.gd). Cada capítulo usa as coordenadas do Godot (o reino dele
    /// em volta da origem); G() converte para o mundo aberto da Unity (centro do reino + deslocamento),
    /// com a altura do terreno. Ajudantes com os mesmos nomes do Godot: Falar, FalarCom, IrAte, Bando,
    /// Derrotar, Coletar, Escolta, MinigameTempo, Corrida, LutarChefe, Secundaria, FimCapitulo...
    /// </summary>
    public abstract class Capitulo
    {
        public int cap;
        public string regiaoId;
        public string titulo;
        /// <summary>Ponto do Godot que vira o centro do reino na Unity (a "VILA" do capítulo).</summary>
        protected Vector3 origem;
        protected Capitulos host;
        protected Terreno.Regiao R;
        protected Transform raiz;
        bool _montado;

        public Terreno.Regiao Regiao => R;
        public bool Feito => Progresso.Flags.Contains($"cap{cap}_feito");
        protected Dario D => Dario.Atual;
        protected Grupo Gr => Grupo.Atual;

        public void Preparar(Capitulos h)
        {
            host = h;
            R = Terreno.RegiaoPorId(regiaoId);
        }

        /// <summary>Monta o cenário e os moradores do capítulo (uma vez por sessão).</summary>
        public void GarantirMontado()
        {
            if (_montado || R == null) return;
            _montado = true;
            raiz = new GameObject($"Capitulo {cap}").transform;
            raiz.position = R.centro;
            Montar();
            if (Feito) PosCapitulo();
        }

        protected virtual void Montar() { }
        public abstract IEnumerator Historia();
        public virtual void PosCapitulo() { }

        /// <summary>Até que distância da borda do reino o capítulo começa (ou recomeça ao abrir o save).</summary>
        public virtual float Folga => 60f;

        // ------------------------------------------------------------ marcos: fechar o jogo no meio não repete o capítulo inteiro

        string IdMarco(string m) => $"cap{cap}_m_{m}";
        /// <summary>O trecho ainda não foi feito. Uso: if (Falta("vila")) { ...; Marcar("vila"); }</summary>
        protected bool Falta(string marco) => !Progresso.Flags.Contains(IdMarco(marco));
        protected void Marcar(string marco) { Progresso.Flags.Add(IdMarco(marco)); Progresso.Salvar(); }
        protected void EsquecerMarcos() => Progresso.Flags.RemoveWhere(f => f.StartsWith($"cap{cap}_m_"));

        // ------------------------------------------------------------ coordenadas

        /// <summary>Ponto do Godot (em volta da vila do capítulo) para o mundo da Unity, no chão.</summary>
        protected Vector3 G(Vector3 g)
        {
            float x = R.centro.x + (g.x - origem.x), z = R.centro.z + (g.z - origem.z);
            return new Vector3(x, Terreno.Altura(x, z) + g.y, z);
        }

        protected Vector3 G(float x, float z) => G(new Vector3(x, 0, z));
        protected static Vector3 V(float x, float z) => new(x, 0, z);
        protected static Vector3 V(float x, float y, float z) => new(x, y, z);
        protected static float Graus(float radGodot) => radGodot * Mathf.Rad2Deg + 180f;

        // ------------------------------------------------------------ falas

        protected static Fala L(string quem, string texto, string id = "") => new(quem, texto, id);

        protected IEnumerator Falar(params Fala[] falas)
        {
            while (Jogo.EmDialogo) yield return null;
            bool fim = false;
            Dialogo.Atual.Abrir(falas, null, null, () => fim = true);
            while (!fim) yield return null;
        }

        protected void Rapida(string quem, string texto, string id = "") => Gr?.Falar(quem, texto, id);
        protected IEnumerator Espera(float s) { yield return new WaitForSeconds(s); }
        protected void Aviso(string t) => Jogo.Aviso(t);

        protected IEnumerator TituloCapitulo()
        {
            Jogo.EmCena = true;
            Hud.Atual?.Titulo($"CAPÍTULO {cap}", new Color(1f, 0.86f, 0.45f), 72, 1.4f);
            yield return Espera(2.0f);
            Hud.Atual?.Titulo(titulo, Color.white, 44, 1.6f);
            yield return Espera(1.8f);
            Jogo.EmCena = false;
        }

        // ------------------------------------------------------------ missão principal

        string IdPrincipal => $"cap{cap}";

        protected void Principal(string texto, Vector3? gAlvo = null)
        {
            var titulo2 = $"Capítulo {cap}: {titulo}";
            Vector3? alvo = gAlvo.HasValue ? G(gAlvo.Value) : (Vector3?)null;
            if (!Progresso.Missoes.Exists(m => m.id == IdPrincipal && !m.feita)) Progresso.NovaMissao(IdPrincipal, titulo2, texto, true, alvo);
            else Progresso.Objetivo(titulo2, texto, alvo);
            _textoAtual = texto;
        }

        string _textoAtual = "";
        protected void Objetivo(string texto, Vector3? gAlvo = null) => Principal(texto, gAlvo);
        protected void ObjetivoMundo(string texto, Vector3? alvoMundo)
        {
            // dentro de uma secundária o texto e a estrela são dela; a missão principal continua como estava
            if (_secundaria != null) { Progresso.Acompanhar(_secundaria, texto, alvoMundo); return; }
            Progresso.Objetivo($"Capítulo {cap}: {titulo}", texto, alvoMundo); _textoAtual = texto;
        }

        static string _secundaria;   // id da secundária cuja rotina está rodando agora
        public static void Zerar() => _secundaria = null;

        /// <summary>Roda a rotina de uma secundária passo a passo, marcando cada passo como dela (ver ObjetivoMundo).</summary>
        static IEnumerator ComoSecundaria(IEnumerator rotina, string id)
        {
            var pilha = new Stack<IEnumerator>(); pilha.Push(rotina);
            while (pilha.Count > 0)
            {
                bool anda; object atual = null; var topo = pilha.Peek(); var antes = _secundaria; _secundaria = id;
                try { anda = topo.MoveNext(); if (anda) atual = topo.Current; }
                finally { _secundaria = antes; }
                if (!anda) { pilha.Pop(); continue; }
                if (atual is IEnumerator dentro) { pilha.Push(dentro); continue; }
                yield return atual;
            }
        }

        protected IEnumerator FimCapitulo()
        {
            Progresso.Concluir(IdPrincipal);
            Progresso.Flags.Add($"cap{cap}_feito"); EsquecerMarcos();
            Progresso.GanharXp(150 + cap * 30);
            Jogo.GanharMoedas(40 + cap * 15);
            Hud.Atual?.Titulo($"FIM DO CAPÍTULO {cap}", new Color(1f, 0.86f, 0.45f), 72, 3f);
            Progresso.Salvar();
            yield return Espera(3.5f);
            PosCapitulo();
            host.CapituloTerminou(this);
        }

        // ------------------------------------------------------------ andar e falar

        protected IEnumerator IrAte(Vector3 g, string texto, float raio = 4f)
        {
            var p = G(g);
            if (!string.IsNullOrEmpty(texto)) ObjetivoMundo(texto, p);
            else if (_secundaria == null) Progresso.ObjetivoPos = p;
            while (D == null || Plano(D.transform.position - p).magnitude > raio) yield return null;
        }

        protected IEnumerator IrAteMundo(Vector3 p, string texto, float raio = 4f)
        {
            if (!string.IsNullOrEmpty(texto)) ObjetivoMundo(texto, p);
            while (D == null || Plano(D.transform.position - p).magnitude > raio) yield return null;
        }

        protected static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

        /// <summary>Morador com nome (modelo de figurante, com conversa). escala &lt; 1 para anões.</summary>
        protected Conversavel Npc(string nome, Vector3 g, float yawGodot = 0f, float escala = 1f, params Fala[] falas)
        {
            var p = G(g);
            var go = Povo.Avulso(p, Graus(yawGodot), nome.GetHashCode(), "Idle_Loop", raiz);
            if (go == null) { go = new GameObject(nome); go.transform.SetParent(raiz); go.transform.position = p; }
            go.name = nome;
            var fig = go.GetComponent<Figurante>(); if (fig) Object.Destroy(fig);
            if (escala != 1f) go.transform.localScale *= escala;
            var conv = go.GetComponent<Conversavel>(); if (!conv) conv = go.AddComponent<Conversavel>();   // a base do figurante já vem com um
            conv.nome = nome; conv.raio = 2.6f; conv.girar = true;
            conv.anim = go.GetComponentInChildren<Animator>();
            conv.falas = new List<Fala>(falas.Length > 0 ? falas : new[] { L(nome, "Boa sorte, Herói!") });
            return conv;
        }

        /// <summary>Um general ou o Rei como morador (modelo do montador, sem a IA de chefe), com conversa.</summary>
        protected Conversavel Personagem(string chave, string nome, Vector3 posMundo, float yawUnity, params Fala[] falas)
        {
            var pf = host.PrefabGeneral(chave);
            var go = pf ? Object.Instantiate(pf, posMundo, Quaternion.Euler(0, yawUnity, 0), raiz) : new GameObject(nome);
            go.transform.position = posMundo;
            go.name = nome;
            go.SetActive(true);
            var conv = go.GetComponent<Conversavel>(); if (!conv) conv = go.AddComponent<Conversavel>();
            conv.nome = nome; conv.raio = 3f; conv.anim = go.GetComponentInChildren<Animator>();
            conv.falas = new List<Fala>(falas.Length > 0 ? falas : new[] { L(nome, "...") });
            return conv;
        }

        protected IEnumerator FalarCom(Conversavel n, string texto)
        {
            if (n == null) yield break;
            if (!string.IsNullOrEmpty(texto)) ObjetivoMundo(texto, n.transform.position);
            bool falou = false;
            var antes = n.acaoCustom;
            n.acaoCustom = () => falou = true;
            while (!falou) yield return null;
            n.acaoCustom = antes;
        }

        // ------------------------------------------------------------ inimigos

        protected int NivelInimigo => Mathf.Max(0, cap - 1);

        protected Inimigo Inimigo(string tipo, Vector3 g)
        {
            var pf = host.PrefabInimigo(tipo);
            if (pf == null) { Debug.LogWarning("[Heroi] Inimigo sem prefab: " + tipo); return null; }
            return InimigoMundo(pf, Espaco.Vago(G(g), 0.6f, Espaco.DoHeroi) + Vector3.up * 0.4f);
        }

        protected Inimigo InimigoMundo(GameObject pf, Vector3 p)
        {
            var go = Object.Instantiate(pf, p, Quaternion.Euler(0, Random.value * 360f, 0));
            go.SetActive(true);
            var e = go.GetComponent<Inimigo>();
            if (e) e.Fortalecer(NivelInimigo);
            return e;
        }

        protected List<Inimigo> Bando(string[] tipos, int n, Vector3 gCentro, float raio = 6f)
        {
            var l = new List<Inimigo>();
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n + Random.Range(-0.3f, 0.3f);
                var e = Inimigo(tipos[i % tipos.Length], gCentro + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(raio * 0.5f, raio));
                if (e) l.Add(e);
            }
            return l;
        }

        protected IEnumerator Derrotar(List<Inimigo> l, string texto = "")
        {
            while (l.Exists(e => e != null && e.Vivo))
            {
                if (!string.IsNullOrEmpty(texto))
                {
                    // a estrela segue o inimigo vivo mais perto
                    Vector3? c = null; float md = 1e9f;
                    foreach (var e in l) if (e != null && e.Vivo) { float d = Vector3.Distance(e.transform.position, D.transform.position); if (d < md) { md = d; c = e.transform.position; } }
                    ObjetivoMundo(texto, c);
                }
                yield return new WaitForSeconds(0.3f);
            }
        }

        protected T General<T>(string chave, Vector3 g, float yawGodot = 0f) where T : Chefe
        {
            var pf = host.PrefabGeneral(chave);
            var p = G(g) + Vector3.up * 0.3f;
            GameObject go = pf ? Object.Instantiate(pf, p, Quaternion.Euler(0, Graus(yawGodot), 0)) : new GameObject(chave, typeof(CharacterController));
            go.transform.position = p;
            go.SetActive(true);
            var ch = go.AddComponent<T>();
            ch.anim = go.GetComponentInChildren<Animator>();
            var m = go.transform.Find("Modelo"); ch.modelo = m ? m : go.transform;
            return ch;
        }

        protected IEnumerator LutarChefe(Chefe ch, string texto)
        {
            bool venceu = false;
            ch.Derrotado += () => venceu = true;
            yield return ch.Entrada();
            ObjetivoMundo(texto, null);
            while (!venceu) yield return null;
            yield return Espera(1.6f);
        }

        // ------------------------------------------------------------ coletar, escolta, minigames

        protected IEnumerator Coletar(Vector3[] gPos, string rotulo, string texto = "", Color? cor = null)
        {
            int faltam = gPos.Length, total = gPos.Length;
            var lista = new List<Pegavel>();
            foreach (var g in gPos) lista.Add(Pegavel.Criar(rotulo, G(g), cor ?? new Color(1f, 0.9f, 0.4f), () => faltam--));
            while (faltam > 0)
            {
                if (!string.IsNullOrEmpty(texto))
                {
                    Vector3? perto = null; float md = 1e9f;
                    foreach (var pg in lista) if (pg) { float dd = Vector3.Distance(pg.transform.position, D.transform.position); if (dd < md) { md = dd; perto = pg.transform.position; } }
                    ObjetivoMundo($"{texto} ({total - faltam}/{total})", perto);
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        /// <summary>Pergunta com respostas (resultado em Escolhido).</summary>
        protected int Escolhido;
        protected IEnumerator Escolha(string quem, string pergunta, params string[] opcoes)
        {
            while (Jogo.EmDialogo) yield return null;
            bool fim = false; Escolhido = 0;
            Dialogo.Atual.Abrir(new[] { L(quem, pergunta) }, opcoes, i => Escolhido = i, () => fim = true);
            while (!fim) yield return null;
        }

        /// <summary>Resultado do último minigame (MinigameTempo, Corrida).</summary>
        protected bool Ganhou;

        protected IEnumerator MinigameTempo(string tituloJogo, int rodadas, int precisa, float janela = 0.7f)
        {
            Jogo.EmCena = true;
            Hud.Atual?.Titulo(tituloJogo, new Color(1f, 0.9f, 0.5f), 52, 1.2f);
            yield return Espera(1.4f);
            int acertos = 0;
            for (int i = 0; i < rodadas && acertos < precisa; i++)
            {
                Hud.Atual?.Interacao($"Prepare-se... ({acertos}/{precisa})");
                yield return Espera(Random.Range(1.0f, 2.4f));
                Hud.Atual?.Interacao("AGORA!");
                Hud.Atual?.Titulo($"AGORA! ({Controles.Rotulo("Interagir")})", new Color(1f, 0.95f, 0.6f), 64, janela);
                bool ok = false;
                for (float t = 0; t < janela && !ok; t += Time.deltaTime)
                {
                    if (Controles.Interagir.WasPressedThisFrame() || Controles.Atacar.WasPressedThisFrame()) ok = true;
                    yield return null;
                }
                if (ok) { acertos++; Aviso($"Acertou! ({acertos}/{precisa})"); Som.Tocar("ui_seleciona", 0.8f); }
                else Aviso("Errou o tempo!");
                yield return Espera(0.6f);
            }
            Hud.Atual?.Interacao(null);
            Jogo.EmCena = false;
            Ganhou = acertos >= precisa;
        }

        protected IEnumerator Corrida(Vector3[] gPontos, float tempo, string tituloJogo)
        {
            Hud.Atual?.Titulo(tituloJogo, new Color(1f, 0.9f, 0.5f), 52, 1.0f);
            float inicio = Time.time;
            for (int i = 0; i < gPontos.Length; i++)
            {
                var p = G(gPontos[i]);
                var anel = Efeitos.AnelChao(p, 3f, new Color(1f, 0.85f, 0.3f));
                while (Plano(D.transform.position - p).magnitude > 4f)
                {
                    float resta = tempo - (Time.time - inicio);
                    ObjetivoMundo($"{tituloJogo}: ponto {i + 1}/{gPontos.Length} · {Mathf.CeilToInt(resta)} s", p);
                    if (resta <= 0f) { if (anel) Object.Destroy(anel); Hud.Atual?.Titulo("Tempo esgotado!", new Color(1f, 0.5f, 0.4f), 48, 1.2f); Ganhou = false; yield break; }
                    yield return new WaitForSeconds(0.1f);
                }
                if (anel) Object.Destroy(anel);
                Som.Tocar("ui_seleciona", 0.7f);
            }
            Ganhou = true;
        }

        /// <summary>Algo para escoltar (carrinho, carroça): caixas coloridas com rodas.</summary>
        protected Transform Veiculo(Vector3 g, Color cor, Vector3? tamanho = null, string modelo = "Carroca")
        {
            var tam = tamanho ?? new Vector3(1.6f, 1f, 2.4f);
            var n = new GameObject("Veiculo").transform; n.SetParent(raiz); n.position = G(g);
            Peca(PrimitiveType.Cube, n, new Vector3(0, 0.6f + tam.y / 2f, 0), tam, cor);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
                {
                    var r = Peca(PrimitiveType.Cylinder, n, new Vector3(x * (tam.x / 2f + 0.05f), 0.35f, z * tam.z * 0.32f), new Vector3(0.7f, 0.075f, 0.7f), new Color(0.35f, 0.25f, 0.15f));
                    r.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                }
            // corpo sólido: o herói não atravessa a carroça, e o grupo desvia dela
            var caixa = n.gameObject.AddComponent<BoxCollider>();
            caixa.size = new Vector3(tam.x + 0.2f, tam.y + 0.7f, tam.z); caixa.center = new Vector3(0, (tam.y + 0.7f) / 2f + 0.15f, 0);
            var rb = n.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true;
            var obst = n.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obst.shape = UnityEngine.AI.NavMeshObstacleShape.Box; obst.size = caixa.size; obst.center = caixa.center; obst.carving = false;
            // modelo do Blender (carroça), se existir, no lugar das caixas simples
            var pf = Resources.Load<GameObject>("Cenarios/" + modelo);
            if (pf)
            {
                var m = Object.Instantiate(pf, n);
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                m.transform.localScale = Vector3.one * (tam.z / 2.4f);
                foreach (var r in n.GetComponentsInChildren<Renderer>())
                    if (!r.transform.IsChildOf(m.transform)) r.enabled = false;
                // pinta a lona com a cor do capítulo
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                    if (r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor") && r.name.Contains("Lona")) { var mt = new Material(r.sharedMaterial); mt.SetColor("_BaseColor", cor); r.sharedMaterial = mt; }
            }
            return n;
        }

        protected IEnumerator Escolta(Transform alvo, Vector3[] gCaminho, float vel = 3f, float perto = 9f)
        {
            foreach (var g in gCaminho)
            {
                // caminho de verdade até o próximo ponto: contorna casas, muros e pedras em vez de ir em linha reta
                // (se o ponto cair dentro de uma casa, vale o vago mais perto)
                var rota = Rota(alvo.position, Espaco.Vago(G(g), 1.3f, alvo.position));
                for (int i = 0; i < rota.Count; i++)
                {
                    var p = rota[i];
                    float chegou = i == rota.Count - 1 ? 0.6f : 1.4f;
                    float melhor = float.MaxValue, preso = 0f;
                    while (alvo && Plano(alvo.position - p).magnitude > chegou)
                    {
                        var d = Plano(p - alvo.position);
                        bool junto = D && Vector3.Distance(D.transform.position, alvo.position) < perto;
                        if (junto)
                        {
                            // rede de segurança: se não chega mais perto por 5 s (alguém no caminho), segue reto até o ponto
                            if (d.magnitude < melhor - 0.05f) { melhor = d.magnitude; preso = 0f; } else preso += Time.deltaTime;
                            var dir = preso > 5f ? d.normalized : Desviar(alvo, d.normalized, 1.5f);
                            var novo = alvo.position + dir * Mathf.Min(vel * Time.deltaTime, d.magnitude);
                            novo.y = Terreno.Altura(novo.x, novo.z);
                            alvo.position = novo;
                            if (dir.sqrMagnitude > 0.01f) alvo.rotation = Quaternion.Slerp(alvo.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-4f * Time.deltaTime));
                        }
                        ObjetivoMundo(junto ? "Escolte até o destino (fique perto)" : "Fique perto para ele andar!", alvo.position);
                        yield return null;
                    }
                }
            }
        }

        /// <summary>Pontos do caminho pelo NavMesh, com folga das paredes para uma carroça passar. Sem caminho: linha reta.</summary>
        static List<Vector3> Rota(Vector3 de, Vector3 ate)
        {
            const float FOLGA = 1.9f;
            var l = new List<Vector3>();
            var todas = UnityEngine.AI.NavMesh.AllAreas;
            if (UnityEngine.AI.NavMesh.SamplePosition(de, out var a, 8f, todas) && UnityEngine.AI.NavMesh.SamplePosition(ate, out var b, 8f, todas))
            {
                var caminho = new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, todas, caminho) && caminho.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                {
                    // um ponto a cada 2,5 m, empurrado para longe da borda mais perto: o caminho do NavMesh raspa nas quinas
                    var cs = caminho.corners;
                    for (int i = 1; i < cs.Length; i++)
                    {
                        int n = Mathf.Max(1, Mathf.CeilToInt(Plano(cs[i] - cs[i - 1]).magnitude / 2.5f));
                        for (int k = 1; k <= n; k++)
                        {
                            if (i == cs.Length - 1 && k == n) break;   // o último é o destino
                            var p = Vector3.Lerp(cs[i - 1], cs[i], (float)k / n);
                            for (int v = 0; v < 2; v++)
                                if (UnityEngine.AI.NavMesh.FindClosestEdge(p, out var borda, todas) && borda.distance < FOLGA)
                                {
                                    var fora = Plano(p - borda.position); if (fora.sqrMagnitude < 0.01f) fora = Plano(borda.normal);
                                    var alvo = p + fora.normalized * (FOLGA - borda.distance);
                                    p = UnityEngine.AI.NavMesh.Raycast(p, alvo, out var bate, todas) ? Vector3.Lerp(p, bate.position, 0.5f) : alvo;
                                }
                            l.Add(p);
                        }
                    }
                }
            }
            l.Add(ate);
            return l;
        }

        /// <summary>
        /// Desvio simples para o que é escoltado: se a frente está bloqueada (casa, muro, pedra), testa ângulos para os lados
        /// e segue pelo primeiro livre. Ignora o chão, pessoas, monstros e o próprio veículo.
        /// </summary>
        static Vector3 Desviar(Transform alvo, Vector3 dir, float raio)
        {
            float[] angs = { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f };
            Vector3 o = alvo.position + Vector3.up * 1.1f;
            foreach (var a in angs)
            {
                var v = Quaternion.Euler(0, a, 0) * dir;
                bool livre = true;
                foreach (var h in Physics.SphereCastAll(o, raio * 0.8f, v, 3.2f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!h.collider || h.collider.transform.IsChildOf(alvo)) continue;
                    if (h.normal.y > 0.6f) continue;                              // chão e rampas
                    if (h.collider is CharacterController || h.collider is TerrainCollider) continue;
                    if (h.collider.GetComponentInParent<Inimigo>() || h.collider.GetComponentInParent<Companheira>() || h.collider.GetComponentInParent<Dario>()) continue;
                    if (h.collider.name.StartsWith("Chao")) continue;
                    livre = false; break;
                }
                if (livre) return v;
            }
            return dir;
        }

        // ------------------------------------------------------------ secundárias

        /// <summary>Missão de um morador: começa ao falar com ele e roda sozinha.</summary>
        protected void Secundaria(Conversavel n, string id, string tituloMissao, string texto, Fala[] inicio, System.Func<IEnumerator> tarefa)
        {
            if (n == null) return;
            string mid = $"cap{cap}_{id}";
            bool rodando = false;
            n.acaoCustom = () =>
            {
                if (Progresso.Flags.Contains(mid + "_feita")) { Dialogo.Atual.Abrir(new[] { L(n.nome, "Obrigado de novo, Herói!") }); return; }
                if (rodando) { Dialogo.Atual.Abrir(new[] { L(n.nome, "E aí? " + texto) }); return; }
                rodando = true;
                host.StartCoroutine(ComoSecundaria(Rodar(), mid));
            };
            // save carregado no meio: a tarefa recomeça com quem pediu
            var guardada = Progresso.Missoes.Find(m => m.id == mid && !m.feita);
            if (guardada != null) { guardada.texto = $"Fale de novo com {n.nome} para continuar"; guardada.temAlvo = true; guardada.alvo = n.transform.position; }
            IEnumerator Rodar()
            {
                yield return Falar(inicio);
                Progresso.NovaMissao(mid, tituloMissao, texto, false);
                yield return tarefa();
                rodando = false;
            }
        }

        protected void ConcluirSecundaria(string id, int xp, int moedas)
        {
            string mid = $"cap{cap}_{id}";
            Progresso.Flags.Add(mid + "_feita");
            Progresso.Concluir(mid);
            Progresso.GanharXp(xp);
            Jogo.GanharMoedas(moedas);
        }

        protected void DesistirSecundaria(string id)
        {
            string mid = $"cap{cap}_{id}";
            Progresso.Missoes.RemoveAll(m => m.id == mid);
        }

        protected void DarItem(string nome, string flag)
        {
            Progresso.Flags.Add("item_" + flag); Equipamento.Reler();
            string efeito = ""; foreach (var r in Equipamento.RELIQUIAS) if (r.id == flag) efeito = " (" + r.efeito + ")";
            Hud.Atual?.Titulo("Ganhou: " + nome + efeito, new Color(1f, 0.86f, 0.45f), 40, 2.4f);
            Som.Tocar("nivel", 0.6f);
        }

        protected void Pista(int n) => Progresso.Flags.Add($"pista_{n}");

        // ------------------------------------------------------------ cena

        protected IEnumerator Escurecer(float dur = 0.5f) { if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, dur); }
        protected IEnumerator Clarear(float dur = 0.5f) { if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, dur); }

        /// <summary>Leva o Dario e o grupo para um ponto (as companheiras em volta).</summary>
        protected void Levar(Vector3 g, float yawGodot = 0f) => Viajar.Levar(G(g) + Vector3.up * 0.3f, Graus(yawGodot));
        protected void LevarMundo(Vector3 p, float yawUnity) => Viajar.Levar(p + Vector3.up * 0.3f, yawUnity);

        // ------------------------------------------------------------ construção (peças simples com material toon)

        static readonly Dictionary<int, Material> _mats = new();

        public static Material Mat(Color c)
        {
            int k = ((int)(c.r * 255) << 16) | ((int)(c.g * 255) << 8) | (int)(c.b * 255) | ((int)(c.a * 15) << 24);
            if (_mats.TryGetValue(k, out var m) && m) return m;
            var sh = Shader.Find("Heroi/Toon") ?? Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh);
            m.SetColor("_BaseColor", c);
            // caixa lisa não: tom de madeira ganha tábuas e tom de pedra ganha blocos, na medida da peça
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (h > 0.03f && h < 0.13f && s > 0.28f && v < 0.72f) Texturar(m, c * 1.12f, "tabuas", 2.2f);
            else if (s <= 0.28f && v < 0.88f) Texturar(m, c * 1.2f, "blocos", 3.2f);
            _mats[k] = m;
            return m;
        }

        /// <summary>Cor lisa, sem textura (cinza, neve, areia).</summary>
        public static Material Liso(Color c)
        {
            string k = "liso" + c;
            if (_texturados.TryGetValue(k, out var m) && m) return m;
            m = new Material(Shader.Find("Heroi/Toon") ?? Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c);
            _texturados[k] = m; return m;
        }

        static readonly Dictionary<string, Texture2D> _texturas = new();
        static readonly Dictionary<string, Material> _texturados = new();

        /// <summary>Textura própria do jogo (Resources/Mats/Texturas): tabuas, blocos, lava, papel, xadrez.</summary>
        public static Texture2D Textura(string nome)
        {
            if (!_texturas.TryGetValue(nome, out var t) || !t) _texturas[nome] = t = Resources.Load<Texture2D>("Mats/Texturas/" + nome);
            return t;
        }

        static void Texturar(Material m, Color c, string textura, float metros)
        {
            var t = Textura(textura); if (!t) return;
            c.a = 1f; m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", t); m.SetFloat("_Caixa", 1f); m.SetFloat("_CaixaMetros", metros);
        }

        /// <summary>Material com uma textura do jogo repetida a cada tantos metros, no tom pedido.</summary>
        public static Material Texturado(Color c, string textura, float metros, float contorno = 1f)
        {
            string k = textura + metros + c + contorno;
            if (_texturados.TryGetValue(k, out var m) && m) return m;
            m = new Material(Shader.Find("Heroi/Toon") ?? Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_OutlineWidth", contorno);
            Texturar(m, c, textura, metros);
            _texturados[k] = m;
            return m;
        }

        static Material _lava;
        /// <summary>Lava endurecida: crosta escura com rachaduras que brilham.</summary>
        public static Material Lava()
        {
            if (_lava) return _lava;
            _lava = new Material(Texturado(Color.white, "lava", 9f, 0f)) { name = "Lava" };
            _lava.SetFloat("_Emissao", 1f); _lava.SetFloat("_EmissaoTex", 1f); _lava.SetColor("_EmissaoCor", new Color(1.7f, 1.25f, 1f)); _lava.SetFloat("_RimForca", 0f);
            return _lava;
        }

        // ------------------------------------------------------------ pedra das muralhas e modelos tingidos

        /// <summary>Troca o material da caixa por blocos grandes de pedra, na escala do mundo.</summary>
        protected static void Pedrificar(GameObject caixa, Color cor)
        {
            if (caixa) caixa.GetComponent<Renderer>().sharedMaterial = Texturado(cor, "blocos", 5.6f);
        }

        static readonly Dictionary<(Material, Color), Material> _tingidos = new();

        /// <summary>Pinta um modelo neutro (rochedo, lona) com a cor do lugar.</summary>
        protected static void Tingir(GameObject modelo, Color cor)
        {
            if (!modelo) return;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
            {
                var b = r.sharedMaterial; if (!b) continue;
                if (!_tingidos.TryGetValue((b, cor), out var m) || !m) { m = new Material(b); m.SetColor("_BaseColor", cor); _tingidos[(b, cor)] = m; }
                r.sharedMaterial = m;
            }
        }

        int _nRochedo;
        /// <summary>Paredão de pedra de verdade no lugar da caixa (que fica só para a colisão).</summary>
        protected GameObject Rochedo(GameObject caixa, Color cor)
        {
            var t = caixa.transform; var tam = t.localScale; int i = _nRochedo++;
            var m = Modelo(i % 2 == 0 ? "RochedoA" : "RochedoB", t.position - Vector3.up * (tam.y / 2f + 0.25f), t.eulerAngles.y + (i % 3 == 1 ? 180f : 0f) + (i * 47 % 30 - 15), new Vector3(tam.x / 5.6f, tam.y / 5f, tam.z / 3.6f), caixa);
            Tingir(m, new Color(Mathf.Min(1f, cor.r / 0.66f), Mathf.Min(1f, cor.g / 0.66f), Mathf.Min(1f, cor.b / 0.66f)));
            return m;
        }

        /// <summary>Fogueira de acampamento completa: pedras, toras, chama e luz.</summary>
        protected void FogueiraEm(Vector3 g)
        {
            var p = Chao(g);
            var b = Modelo("FogueiraBase", p, 0f, Vector3.one * 1.25f); Solido(b, 0.75f, 0.6f);
            FogoVivo.Novo(raiz, p + Vector3.up * 0.18f, 1.35f, 12f, 3f);
        }

        static readonly Dictionary<Material, Material> _acesos = new();
        /// <summary>Vitral com o dia batendo por trás: brilha com as próprias cores.</summary>
        protected static void Aceso(GameObject modelo)
        {
            if (!modelo) return;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
            {
                var b = r.sharedMaterial; if (!b) continue;
                if (!_acesos.TryGetValue(b, out var m) || !m) { m = new Material(b); m.SetFloat("_Emissao", 1f); m.SetFloat("_EmissaoTex", 1f); m.SetColor("_EmissaoCor", new Color(0.8f, 0.8f, 0.8f)); _acesos[b] = m; }
                r.sharedMaterial = m;
            }
        }

        /// <summary>Corpo sólido simples para um modelo que não tinha colisão.</summary>
        protected static void Solido(GameObject modelo, float raio, float altura)
        {
            if (!modelo) return;
            var s = modelo.transform.lossyScale; var c = modelo.AddComponent<CapsuleCollider>();
            c.radius = raio / Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z))); c.height = Mathf.Max(altura / Mathf.Max(0.01f, Mathf.Abs(s.y)), c.radius * 2f); c.center = new Vector3(0, c.height / 2f, 0);
        }

        protected GameObject Peca(PrimitiveType tipo, Transform pai, Vector3 local, Vector3 escala, Color cor, bool colisor = false)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = local; go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = Mat(cor);
            if (!colisor) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Caixa sólida no mundo (posição do Godot; y é a altura do centro acima do chão).</summary>
        protected GameObject Caixa(Vector3 tamanho, Vector3 g, Color cor, float yawGraus = 0f)
        {
            var p = G(new Vector3(g.x, 0, g.z));
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(raiz, true);
            go.transform.position = p + Vector3.up * g.y;
            go.transform.rotation = Quaternion.Euler(0, yawGraus, 0);
            go.transform.localScale = tamanho;
            go.GetComponent<Renderer>().sharedMaterial = Mat(cor);
            if (tamanho.y > 1.1f && Mathf.Max(tamanho.x, tamanho.z) > 0.8f) Barrar(go);
            return go;
        }

        protected GameObject Cilindro(float raio, float altura, Vector3 g, Color cor, bool colisor = true)
        {
            var p = G(new Vector3(g.x, 0, g.z));
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(raiz, true);
            go.transform.position = p + Vector3.up * g.y;
            go.transform.localScale = new Vector3(raio * 2f, altura / 2f, raio * 2f);
            go.GetComponent<Renderer>().sharedMaterial = Mat(cor);
            if (!colisor) Object.Destroy(go.GetComponent<Collider>());
            else if (altura > 1.1f && raio > 0.4f) Barrar(go);
            return go;
        }

        /// <summary>Parede, torre ou rochedo novo no mapa: o grupo contorna em vez de atravessar.</summary>
        static void Barrar(GameObject go)
        {
            var o = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            o.shape = UnityEngine.AI.NavMeshObstacleShape.Box; o.center = Vector3.zero; o.size = go.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            o.carving = true; o.carveOnlyStationary = true;
        }

        protected Light Luz(Vector3 g, Color cor, float intensidade = 3f, float alcance = 16f)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(raiz, true);
            l.transform.position = G(new Vector3(g.x, 0, g.z)) + Vector3.up * g.y;
            l.type = LightType.Point; l.color = cor; l.intensity = intensidade; l.range = alcance;
            return l;
        }

        protected void NomeLugar(string nome, Vector3 g, float raio = 12f)
        {
            var go = new GameObject("Lugar " + nome);
            go.transform.SetParent(raiz, true);
            go.transform.position = G(g);
            var l = go.AddComponent<Lugar>(); l.nome = nome; l.raio = raio;
        }

        /// <summary>Some com uma peça descendo pelo chão.</summary>
        protected IEnumerator Afundar(GameObject go, float dur = 1f)
        {
            if (go == null) yield break;
            Vector3 a = go.transform.position, b = a + Vector3.down * 6f;
            for (float t = 0; t < dur && go; t += Time.deltaTime) { go.transform.position = Vector3.Lerp(a, b, t / dur); yield return null; }
            if (go) Object.Destroy(go);
        }

        /// <summary>Plataforma andável fora do terreno (convés, ponte): gera navmesh para o grupo seguir.</summary>
        /// <summary>
        /// Põe um modelo do Blender (Resources/Cenarios/nome) no mundo e esconde as peças simples que ele substitui
        /// (as peças continuam lá para colisão e NavMesh).
        /// </summary>
        protected GameObject Modelo(string nome, Vector3 mundo, float yaw, Vector3 escala, params GameObject[] esconder)
        {
            var pf = Resources.Load<GameObject>("Cenarios/" + nome);
            if (!pf) return null;
            var go = Object.Instantiate(pf, mundo, Quaternion.Euler(0, yaw, 0), raiz);
            go.name = nome;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, escala);
            foreach (var e in esconder) if (e) foreach (var r in e.GetComponentsInChildren<Renderer>()) r.enabled = false;
            return go;
        }
        protected GameObject Modelo(string nome, Vector3 mundo, float yaw = 0f, params GameObject[] esconder) => Modelo(nome, mundo, yaw, Vector3.one, esconder);
        /// <summary>Ponto no chão a partir de uma posição do Godot (ignora o y).</summary>
        protected Vector3 Chao(Vector3 g) => G(new Vector3(g.x, 0, g.z));

        protected Transform Plataforma(string nome, Vector3 posMundo, Vector3 tamanho, Color cor)
        {
            var t = new GameObject(nome).transform; t.SetParent(raiz); t.position = posMundo;
            var piso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piso.transform.SetParent(t, false);
            piso.transform.localPosition = new Vector3(0, -0.25f, 0); piso.transform.localScale = new Vector3(tamanho.x, 0.5f, tamanho.z);
            piso.GetComponent<Renderer>().sharedMaterial = Mat(cor);
            return t;
        }

        protected void Navegavel(Transform t)
        {
            var s = t.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
            s.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
            s.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            s.BuildNavMesh();
        }

        // ------------------------------------------------------------ grupo

        protected Companheira Corpo(string nome) => Gr ? Gr.Referencia(nome) : null;
    }
}
