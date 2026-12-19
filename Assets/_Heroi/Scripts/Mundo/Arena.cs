using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Arena de Pedraluz: o Mestre Rodízio organiza 5 ondas de monstros de todo o reino num círculo
    /// de pedra fora da cidade. Cada onda vencida paga; vencer as 5 pela primeira vez dá um prêmio grande.
    /// Sair do círculo ou cair encerra a tentativa.
    /// </summary>
    public class Arena : MonoBehaviour
    {
        public static Arena Atual { get; private set; }
        const int ONDAS = 5;
        const float RAIO = 16f;

        Vector3 _centro;
        bool _pronta, _rodando;
        readonly List<Inimigo> _vivos = new();
        GameObject[] _tipos;

        void Awake() { Atual = this; }

        IEnumerator Start()
        {
            yield return null;                    // espera o resto do mundo montar
            _centro = new Vector3(Terreno.ARENA.x, Terreno.Altura(Terreno.ARENA.x, Terreno.ARENA.z), Terreno.ARENA.z);
            // monstros de todos os ninhos
            var lista = new List<GameObject>();
            foreach (var n in FindObjectsByType<Ninho>(FindObjectsSortMode.None))
                if (n && n.tipos != null) foreach (var t in n.tipos) if (t && !lista.Contains(t) && t.GetComponent<Inimigo>()) lista.Add(t);
            _tipos = lista.ToArray();
            Montar();
            _pronta = true;
        }

        /// <summary>Altura mínima e máxima do chão dentro do círculo.</summary>
        static void Faixa(float x, float z, out float mn, out float mx)
        {
            mn = float.MaxValue; mx = float.MinValue;
            for (int i = 0; i < 24; i++)
                for (int k = 0; k <= 3; k++)
                {
                    float a = i * Mathf.PI / 12f, rr = (RAIO + 2f) * k / 3f;
                    float h = Terreno.Altura(x + Mathf.Cos(a) * rr, z + Mathf.Sin(a) * rr);
                    if (h < mn) mn = h; if (h > mx) mx = h;
                }
        }

        float _topo;

        void Montar()
        {
            var raiz = new GameObject("Arena de Pedraluz").transform;
            raiz.position = _centro;
            var pedra = Resources.Load<Material>("Mats/Pedra");
            Faixa(_centro.x, _centro.z, out float mn, out float mx);
            _topo = mx + 0.3f;                        // palco de pedra
            float fundo = mn - 1f;
            var sh = Shader.Find("Heroi/Toon") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mPiso = new Material(sh);
            mPiso.SetColor("_BaseColor", new Color(0.74f, 0.73f, 0.72f));
            mPiso.SetTexture("_BaseMap", Capitulo.Tijolos());
            mPiso.SetTextureScale("_BaseMap", new Vector2(14f, 14f));
            var mBorda = new Material(mPiso); mBorda.SetColor("_BaseColor", new Color(0.6f, 0.59f, 0.6f)); mBorda.SetTextureScale("_BaseMap", new Vector2(22f, 1f));
            // palco: cilindro largo (a parte de baixo fica enterrada)
            var piso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piso.name = "Palco"; piso.transform.SetParent(raiz, true);
            float alt = _topo - fundo;
            piso.transform.position = new Vector3(_centro.x, fundo + alt * 0.5f, _centro.z);
            piso.transform.localScale = new Vector3(RAIO * 2f + 2f, alt * 0.5f, RAIO * 2f + 2f);
            piso.GetComponent<Renderer>().sharedMaterial = mPiso;
            Destroy(piso.GetComponent<Collider>());
            var col = piso.AddComponent<MeshCollider>(); col.convex = false;
            // mureta baixa
            var anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            anel.name = "Mureta"; anel.transform.SetParent(raiz, true);
            anel.transform.position = new Vector3(_centro.x, fundo + (alt + 0.2f) * 0.5f, _centro.z);
            anel.transform.localScale = new Vector3(RAIO * 2f + 3.2f, (alt + 0.2f) * 0.5f, RAIO * 2f + 3.2f);
            anel.GetComponent<Renderer>().sharedMaterial = mBorda;
            Destroy(anel.GetComponent<Collider>());
            // degraus nos quatro lados
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0, 45f + i * 90f, 0) * Vector3.forward;
                for (int k = 0; k < 3; k++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.name = "Degrau"; g.transform.SetParent(raiz, true);
                    Vector3 pp = _centro + dir * (RAIO + 2.2f + k * 0.7f);
                    float chao = Terreno.Altura(pp.x, pp.z);
                    float h = Mathf.Max(0.15f, _topo - chao - (k + 1) * (_topo - chao) / 4f + 0.1f);
                    g.transform.position = new Vector3(pp.x, chao + h * 0.5f - 0.3f, pp.z);
                    g.transform.localScale = new Vector3(3.2f, h + 0.6f, 0.8f);
                    g.transform.rotation = Quaternion.LookRotation(dir);
                    g.GetComponent<Renderer>().sharedMaterial = mBorda;
                }
            }
            // colunas antigas com braseiro
            var coluna = Resources.Load<GameObject>("Cenarios/ColunaAntiga");
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 8f;
                var pc = new Vector3(_centro.x + Mathf.Cos(a) * (RAIO + 0.2f), _topo, _centro.z + Mathf.Sin(a) * (RAIO + 0.2f));
                GameObject c;
                if (coluna) { c = Instantiate(coluna, pc, Quaternion.Euler(0, i * 45f, 0), raiz); c.transform.localScale = Vector3.one * 0.6f; }
                else
                {
                    c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.transform.SetParent(raiz, true);
                    c.transform.position = pc + Vector3.up * 1.8f; c.transform.localScale = new Vector3(0.8f, 1.8f, 0.8f);
                    if (pedra) c.GetComponent<Renderer>().sharedMaterial = pedra;
                }
                c.name = "Coluna";
                if (i % 2 == 0)
                {
                    var luz = new GameObject("Braseiro").AddComponent<Light>();
                    luz.transform.SetParent(raiz, true);
                    luz.transform.position = pc + Vector3.up * 4.2f;
                    luz.type = LightType.Point; luz.range = 12f; luz.intensity = 2.4f; luz.color = new Color(1f, 0.65f, 0.3f);
                    var fogo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    fogo.name = "Chama"; fogo.transform.SetParent(raiz, true);
                    fogo.transform.position = pc + Vector3.up * 4.0f; fogo.transform.localScale = Vector3.one * 0.5f;
                    Destroy(fogo.GetComponent<Collider>());
                    fogo.GetComponent<Renderer>().sharedMaterial = Efeitos.MaterialBrilho(new Color(1f, 0.55f, 0.2f));
                }
            }
            NomeArena(raiz);

            // o mestre da arena
            Vector3 dirPraca = Terreno.PRACA - _centro; dirPraca.y = 0; dirPraca.Normalize();
            Vector3 pm = _centro + Quaternion.Euler(0, 20f, 0) * dirPraca * (RAIO + 5f);
            pm.y = Terreno.Altura(pm.x, pm.z);
            var go = Povo.Avulso(pm, Quaternion.LookRotation(_centro - pm).eulerAngles.y, 4242, "Idle_Loop", raiz);
            if (!go) return;
            go.name = "Mestre da Arena";
            var fig = go.GetComponent<Figurante>(); if (fig) Destroy(fig);
            var conv = go.AddComponent<Conversavel>();
            conv.nome = "Mestre Rodízio"; conv.acao = "Arena"; conv.raio = 3f; conv.girar = true;
            conv.anim = go.GetComponentInChildren<Animator>();
            conv.acaoCustom = Conversar;
        }

        void NomeArena(Transform raiz)
        {
            // placa simples de madeira ao lado do mestre
            var mad = Resources.Load<Material>("Mats/Madeira");
            Vector3 dir = Terreno.PRACA - _centro; dir.y = 0; dir.Normalize();
            Vector3 p = _centro + Quaternion.Euler(0, -20f, 0) * dir * (RAIO + 5f);
            p.y = Terreno.Altura(p.x, p.z);
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cube); poste.transform.SetParent(raiz, true);
            poste.transform.position = p + Vector3.up * 1f; poste.transform.localScale = new Vector3(0.2f, 2f, 0.2f);
            var placa = GameObject.CreatePrimitive(PrimitiveType.Cube); placa.transform.SetParent(raiz, true);
            placa.transform.position = p + Vector3.up * 1.9f; placa.transform.localScale = new Vector3(1.8f, 0.7f, 0.12f);
            placa.transform.rotation = Quaternion.LookRotation(-dir);
            if (mad) { poste.GetComponent<Renderer>().sharedMaterial = mad; placa.GetComponent<Renderer>().sharedMaterial = mad; }
        }

        int Recorde { get { for (int i = ONDAS; i > 0; i--) if (Progresso.Flags.Contains("arena_" + i)) return i; return 0; } }

        void Conversar()
        {
            if (_rodando) return;
            if (Progresso.Etapa < 20)
            {
                Dialogo.Atual?.Abrir(new[] { new Fala("Mestre Rodízio", "Arena fechada para heróis de primeira viagem. Volte depois de salvar pelo menos uma ponte.") });
                return;
            }
            int rec = Recorde;
            string txt = rec == 0 ? "Cinco ondas de monstros de todos os reinos. Quanto mais longe você for, mais eu pago. Sair do círculo é desistir."
                                  : $"Seu recorde: onda {rec} de {ONDAS}. " + (rec >= ONDAS ? "Já é campeão, mas a bolsa de cada onda continua valendo." : "Volta para tentar de novo?");
            Dialogo.Atual?.Abrir(new[] { new Fala("Mestre Rodízio", txt) }, new[] { "Começar a luta", "Agora não" }, i =>
            {
                if (i == 0) StartCoroutine(Desafio());
            });
        }

        IEnumerator Desafio()
        {
            if (!_pronta || _tipos == null || _tipos.Length == 0) yield break;
            _rodando = true;
            Hud.Atual?.Titulo("ARENA DE PEDRALUZ", new Color(1f, 0.86f, 0.45f), 56, 1.4f);
            yield return new WaitForSeconds(1.6f);
            int venceu = 0;
            for (int onda = 1; onda <= ONDAS; onda++)
            {
                Hud.Atual?.Titulo($"Onda {onda}", Color.white, 64, 1f);
                Som.Tocar("critico", 0.6f);
                yield return new WaitForSeconds(1.2f);
                int qtd = 2 + onda * 2;
                for (int k = 0; k < qtd; k++)
                {
                    float a = k * Mathf.PI * 2f / qtd + Random.Range(-0.2f, 0.2f);
                    float x = _centro.x + Mathf.Cos(a) * (RAIO - 3f), z = _centro.z + Mathf.Sin(a) * (RAIO - 3f);
                    var pf = _tipos[Random.Range(0, _tipos.Length)];
                    var go = Instantiate(pf, new Vector3(x, _topo + 0.3f, z), Quaternion.LookRotation(_centro - new Vector3(x, _centro.y, z)));
                    go.SetActive(true); go.name = "Arena_" + pf.name;
                    var e = go.GetComponent<Inimigo>();
                    if (!e) { Destroy(go); continue; }
                    e.Fortalecer(Mathf.Max(0, Jogo.Nivel / 3 - 1) + onda);
                    e.raioVisao = RAIO * 2.5f;
                    _vivos.Add(e);
                    Efeitos.Brilho(go.transform.position + Vector3.up, new Color(1f, 0.5f, 0.3f));
                }
                // luta até acabar a onda, sair do círculo ou cair
                bool desistiu = false;
                while (true)
                {
                    _vivos.RemoveAll(v => v == null || !v.Vivo);
                    if (_vivos.Count == 0) break;
                    var d = Dario.Atual;
                    if (!d || d.vida <= 0f) { desistiu = true; break; }
                    var dp = d.transform.position; dp.y = _centro.y;
                    if (Vector3.Distance(dp, _centro) > RAIO + 6f) { desistiu = true; break; }
                    yield return null;
                }
                if (desistiu) break;
                venceu = onda;
                int moedas = 40 * onda + 10 * Jogo.Nivel;
                Jogo.GanharMoedas(moedas);
                var pd = Dario.Atual ? Dario.Atual.transform.position : _centro;
                Hud.Atual?.Numero(pd + Vector3.up * 2f, $"+{moedas} moedas", new Color(1f, 0.86f, 0.4f), true);
                Progresso.Flags.Add("arena_" + onda);
                yield return new WaitForSeconds(1.5f);
            }
            foreach (var v in _vivos) if (v) Destroy(v.gameObject);
            _vivos.Clear();
            if (venceu >= ONDAS)
            {
                Hud.Atual?.Titulo("CAMPEÃO DA ARENA!", new Color(1f, 0.86f, 0.45f), 64, 2f);
                if (!Progresso.Flags.Contains("arena_premio"))
                {
                    Progresso.Flags.Add("arena_premio");
                    Mochila.Dar("pedra_ascensao", 1, _centro);
                    Mochila.Dar("cristal_estelar", 3, _centro);
                }
                else Mochila.Dar("fragmento_estelar", 3, _centro);
            }
            else Jogo.Aviso(venceu == 0 ? "A arena venceu dessa vez." : $"Fim da tentativa: {venceu} onda(s) vencida(s).");
            Progresso.Salvar();
            _rodando = false;
        }
    }
}
