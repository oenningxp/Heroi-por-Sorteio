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
            var r = Terreno.RegiaoPorId("pedraluz");
            var rng = new System.Random(77);
            Vector3? p = null;
            for (int t = 0; t < 400 && p == null; t++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = r.raio + 30f + (float)rng.NextDouble() * 60f;
                float x = r.centro.x + Mathf.Cos(a) * d, z = r.centro.z + Mathf.Sin(a) * d;
                if (!Desafios.Livre(x, z, RAIO + 4f)) continue;
                bool perto = false;
                foreach (var b in Bau.Todos) if (b && new Vector2(b.transform.position.x - x, b.transform.position.z - z).magnitude < RAIO + 25f) { perto = true; break; }
                if (perto) continue;
                p = new Vector3(x, Terreno.Altura(x, z), z);
            }
            if (p == null) { Debug.LogWarning("[Heroi] Arena sem lugar livre"); yield break; }
            _centro = p.Value;
            // monstros de todos os ninhos
            var lista = new List<GameObject>();
            foreach (var n in FindObjectsByType<Ninho>(FindObjectsSortMode.None))
                if (n && n.tipos != null) foreach (var t in n.tipos) if (t && !lista.Contains(t) && t.GetComponent<Inimigo>()) lista.Add(t);
            _tipos = lista.ToArray();
            Montar();
            _pronta = true;
        }

        void Montar()
        {
            var raiz = new GameObject("Arena de Pedraluz").transform;
            raiz.position = _centro;
            var pedra = Resources.Load<Material>("Mats/Pedra");
            // anel de colunas baixas e um piso de pedra
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = "Coluna"; c.transform.SetParent(raiz, false);
                float x = _centro.x + Mathf.Cos(a) * (RAIO + 1.5f), z = _centro.z + Mathf.Sin(a) * (RAIO + 1.5f);
                float alt = i % 4 == 0 ? 2.6f : 1.2f;
                c.transform.position = new Vector3(x, Terreno.Altura(x, z) + alt * 0.5f, z);
                c.transform.localScale = new Vector3(0.9f, alt * 0.5f, 0.9f);
                if (pedra) c.GetComponent<Renderer>().sharedMaterial = pedra;
                if (i % 4 == 0)
                {
                    var luz = new GameObject("Tocha").AddComponent<Light>();
                    luz.transform.position = c.transform.position + Vector3.up * (alt * 0.5f + 0.4f);
                    luz.transform.SetParent(raiz, true);
                    luz.type = LightType.Point; luz.range = 9f; luz.intensity = 2.2f; luz.color = new Color(1f, 0.65f, 0.3f);
                }
            }
            var piso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piso.name = "Piso"; piso.transform.SetParent(raiz, false);
            piso.transform.position = _centro + Vector3.up * 0.02f; piso.transform.localScale = new Vector3(RAIO * 2f, 0.05f, RAIO * 2f);
            Destroy(piso.GetComponent<Collider>());
            if (pedra) piso.GetComponent<Renderer>().sharedMaterial = pedra;

            // o mestre da arena
            Vector3 pm = _centro + (Terreno.PRACA - _centro).normalized * (RAIO + 4f);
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
                    var go = Instantiate(pf, new Vector3(x, Terreno.Altura(x, z) + 0.4f, z), Quaternion.LookRotation(_centro - new Vector3(x, _centro.y, z)));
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
