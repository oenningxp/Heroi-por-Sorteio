using System.Reflection;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Só para testes (o Claude liga pelo MCP): joga sozinho a história. Avança diálogos, escolhe a primeira resposta,
    /// teleporta o Dario até o objetivo, fala com quem a missão pede, pega os coletáveis e derrota inimigos e chefes.
    /// Não existe em nenhuma cena; só entra quando adicionado em Play.
    /// </summary>
    public class Autopiloto : MonoBehaviour
    {
        public float passo = 0.6f;
        public bool secundaria;   // segue a secundária acompanhada em vez da principal
        float _t;
        static readonly MethodInfo _proxima = typeof(Dialogo).GetMethod("Proxima", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo _escolher = typeof(Dialogo).GetMethod("Escolher", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo _respostas = typeof(Dialogo).GetField("_respostas", BindingFlags.NonPublic | BindingFlags.Instance);
        string _ultimo = "";
        float _parado;

        void Awake()
        {
            // nunca com o save de quem joga: o teste muda etapa, moedas e posição
            if (Progresso.NomeDoSave == "save0.json") { Debug.LogError("[Auto] Desligado: use um save de teste."); enabled = false; }
        }

        void Update()
        {
            _t -= Time.unscaledDeltaTime;
            if (_t > 0f) return;
            _t = passo;
            var d = Dario.Atual;
            if (d == null) return;
            if (Dario.Atual.vida < Dario.Atual.vidaMax * 0.5f) Dario.Atual.Curar(9999f);

            var dl = Dialogo.Atual;
            if (dl != null && dl.Aberto)
            {
                var r = _respostas?.GetValue(dl) as string[];
                if (r != null && r.Length > 0) _escolher?.Invoke(dl, new object[] { 0 });
                else { _proxima?.Invoke(dl, null); _proxima?.Invoke(dl, null); }
                return;
            }
            if (Jogo.EmCena) return;

            string obj = Progresso.ObjetivoTexto;
            if (obj != _ultimo) { _ultimo = obj; Debug.Log("[Auto] Objetivo: " + obj); }

            // inimigos e chefes por perto: derrota
            bool lutou = false;
            foreach (var a in Combate.Alvos.ToArray())
            {
                if (a == null || !a.Vivo) continue;
                if (Vector3.Distance(a.transform.position, d.transform.position) > 60f) continue;
                if (a is Chefe ch && ch.Vida01 > 0.06f) { a.ReceberDano(ch.vidaMax * 0.25f / (ch.multFora > 0 ? ch.multFora : 1f), true, Vector3.zero, true); lutou = true; continue; }
                a.ReceberDano(99999f, true, Vector3.zero, true);
                lutou = true;
            }
            if (lutou) return;

            var alvo = Progresso.ObjetivoPos;
            if (secundaria && Progresso.SecundariaAtual != null) alvo = Progresso.SecundariaAtual.temAlvo ? Progresso.SecundariaAtual.alvo : (Vector3?)null;
            if (!alvo.HasValue)
            {
                // sem posição: inimigos longe?
                foreach (var a in Combate.Alvos) if (a != null && a.Vivo) { d.Teleportar(a.transform.position + Vector3.up + Vector3.back * 3f); return; }
                return;
            }
            var p = alvo.Value;
            // dentro de uma sala com o objetivo lá fora: fala com quem a missão pede ou sai pela porta
            if (Terreno.EhInterior(d.transform.position) && !Terreno.EhInterior(p))
            {
                foreach (var c in FindObjectsByType<Conversavel>())
                    if (c.acaoCustom != null && Vector3.Distance(c.transform.position, d.transform.position) < 40f) { d.Teleportar(c.transform.position + c.transform.forward * 1.6f + Vector3.up * 0.2f); Debug.Log("[Auto] Falar com " + c.nome); c.acaoCustom.Invoke(); return; }
                _parado += passo;
                if (_parado > 2.5f)
                {
                    _parado = 0f; Portal saida = null; float ms = 60f;
                    foreach (var q in FindObjectsByType<Portal>()) { float x = Vector3.Distance(q.transform.position, d.transform.position); if (x < ms) { ms = x; saida = q; } }
                    if (saida) { Debug.Log("[Auto] Sair: " + saida.name); saida.Usar(); }
                }
                return;
            }
            float dist = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(d.transform.position.x, 0, d.transform.position.z));
            // quem a missão pede: fala com ele
            Conversavel quem = null; float mc = 2.5f;
            foreach (var c in FindObjectsByType<Conversavel>())
                if (c.acaoCustom != null) { float x = Vector3.Distance(c.transform.position, p); if (x < mc) { mc = x; quem = c; } }
            if (quem && dist < 4f) { Debug.Log("[Auto] Falar com " + quem.nome); quem.acaoCustom.Invoke(); return; }
            // coletáveis da missão em volta do objetivo
            foreach (var g in FindObjectsByType<Pegavel>())
                if (Vector3.Distance(g.transform.position, p) < 30f && dist < 30f) { d.Teleportar(g.transform.position + Vector3.up * 0.3f); return; }
            // chegou e nada aconteceu: a missão quer que ele passe pela porta
            _parado = dist < 4f ? _parado + passo : 0f;
            if (_parado > 3f)
            {
                _parado = 0f; Portal porta = null; float md = 5f;
                foreach (var q in FindObjectsByType<Portal>()) { float x = Vector3.Distance(q.transform.position, d.transform.position); if (x < md) { md = x; porta = q; } }
                if (porta) { Debug.Log("[Auto] Porta: " + porta.name); porta.Usar(); return; }
            }
            if (dist > 2f)
            {
                // chega como um jogador chegaria: a um passo e meio do alvo, não em cima dele
                var vem = d.transform.position - p; vem.y = 0f; vem = vem.sqrMagnitude > 0.01f ? vem.normalized : Vector3.back;
                var q = p + vem * 1.6f + Vector3.up * 0.5f;
                if (!Terreno.EhInterior(q)) q.y = Mathf.Max(q.y, Terreno.Altura(q.x, q.z) + 0.5f);
                d.Teleportar(q + (Vector3)(Random.insideUnitCircle * 0.3f));
            }
        }
    }
}
