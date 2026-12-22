using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>
    /// Menus sem mouse. Um realce anda entre tudo o que dá para clicar na tela aberta (tela inicial, menu de pausa e espelho):
    /// direcional, analógico ou setas andam; A ou Enter confirma; B ou Backspace volta; LB e RB trocam de aba;
    /// o analógico direito rola a lista ou arrasta o mapa e os gatilhos dão zoom nele.
    /// (O foco próprio do UI Toolkit fica desligado nessas telas, para os dois não andarem juntos.)
    /// </summary>
    public partial class Hud
    {
        const string CLICAVEL = "clicavel";
        static readonly string[] ORDEM_ABAS = { "Grupo", "Habilidades", "Equipamento", "Itens", "Mapa", "Missões", "Opções" };

        VisualElement _marcado, _realce, _telaExtra, _linhaPausa;
        System.Action _voltarExtra;
        Label _dicaMenu;
        Rect _ondeMarcado;
        bool _semMouse;            // o último a mexer no menu foi o controle ou o teclado
        float _tNavegar; bool _repetindo;
        readonly List<VisualElement> _candidatos = new();

        /// <summary>Uma janela de fora do Hud (o espelho) pede para ser navegada também. voltar: o que o B faz.</summary>
        public void TelaExtra(VisualElement tela, System.Action voltar)
        {
            _telaExtra = tela; _voltarExtra = voltar; Marcar(null);
        }

        VisualElement TelaAberta()
        {
            if (_telaIni != null && NaTelaInicial) return _telaIni;
            if (Jogo.Pausado && _menu != null && _menu.style.display == DisplayStyle.Flex) return _menu;
            return _telaExtra;
        }

        static string DicaMapa() => Controles.Atual == Controles.Dispositivo.Teclado
            ? "Roda do mouse ou + e −: zoom\nArraste, WASD ou setas: mover\nBotão direito: seu marcador (guia na tela)\nM abre e fecha"
            : "Direcional: escolher a estátua\nAnalógico direito: mover\nGatilhos: zoom";

        /// <summary>Marca um elemento (null apaga o realce).</summary>
        void Marcar(VisualElement e)
        {
            if (e != _marcado)
            {
                (_marcado?.userData as System.Action<bool>)?.Invoke(false);
                _marcado = e;
                (e?.userData as System.Action<bool>)?.Invoke(true);
            }
            if (e != null) _ondeMarcado = e.worldBound;
        }

        /// <summary>Ao trocar de aba, o realce cai no primeiro botão do painel (ou no nome da aba, se ele não tiver nenhum).</summary>
        void MarcarAba()
        {
            if (!_abas.TryGetValue(_abaAtual, out var aba)) return;
            Marcar(aba.texto.parent);
            _escolherNoPainel = true; _semMouse = Controles.Atual != Controles.Dispositivo.Teclado;
        }
        bool _escolherNoPainel; int _sumiu;

        void Navegar(float dt)
        {
            var tela = TelaAberta();
            if (tela == null) { if (_realce != null) _realce.style.display = DisplayStyle.None; return; }
            var pad = Gamepad.current; var tec = Keyboard.current; var mouse = Mouse.current;

            // quem está no comando: mexeu o mouse, o realce sai da frente
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 9f || mouse.leftButton.wasPressedThisFrame)) _semMouse = false;

            Vector2 v = Vector2.zero;
            if (pad != null) { v = pad.dpad.ReadValue(); if (v.sqrMagnitude < 0.25f) v = pad.leftStick.ReadValue(); }
            if (v.sqrMagnitude < 0.25f && tec != null)
                v = new Vector2((tec.rightArrowKey.isPressed ? 1 : 0) - (tec.leftArrowKey.isPressed ? 1 : 0), (tec.upArrowKey.isPressed ? 1 : 0) - (tec.downArrowKey.isPressed ? 1 : 0));
            bool confirma = (pad != null && pad.buttonSouth.wasPressedThisFrame) || (tec != null && (tec.enterKey.wasPressedThisFrame || tec.numpadEnterKey.wasPressedThisFrame));
            bool volta = (pad != null && pad.buttonEast.wasPressedThisFrame) || (tec != null && tec.backspaceKey.wasPressedThisFrame);
            int trocaAba = pad == null ? 0 : (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
            if (v.sqrMagnitude > 0.25f || confirma || volta || trocaAba != 0) _semMouse = true;

            if (tela == _menu && _dicaMenu != null)
            {
                string dica = Controles.Atual == Controles.Dispositivo.Teclado ? "" : $"{Controles.Rotulo("Trocar")} / {Controles.Rotulo("HabilidadeE")}: abas   ·   {Controles.Rotulo("Pular")}: escolher   ·   {Controles.Rotulo("Esquivar")}: voltar";
                if (_dicaMenu.text != dica) _dicaMenu.text = dica;
                if (trocaAba != 0)
                {
                    int k = System.Array.IndexOf(ORDEM_ABAS, _abaAtual);
                    MostrarAba(ORDEM_ABAS[(k + trocaAba + ORDEM_ABAS.Length) % ORDEM_ABAS.Length]); MarcarAba();
                    return;
                }
                if (pad != null) RolarComAnalogico(pad, dt);
            }
            if (volta) { Voltar(tela); return; }

            // o marcado sumiu (o painel foi refeito): fica com quem está no lugar dele
            Juntar(tela);
            if (_escolherNoPainel && _painel.TryGetValue(_abaAtual, out var painel) && painel.layout.width > 1f)
            {
                _escolherNoPainel = false;
                foreach (var c in _candidatos) if (painel.Contains(c)) { Marcar(c); break; }
            }
            if (_marcado == null || _marcado.panel == null || !_candidatos.Contains(_marcado))
            {
                if (_marcado != null && _sumiu++ < 3) return;   // os botões novos levam um quadro ou dois para ter tamanho
                Marcar(MaisPerto(_ondeMarcado.center));
            }
            _sumiu = 0;
            if (_marcado == null) return;

            bool primeira = _semMouse && (_realce == null || _realce.style.display == DisplayStyle.None) && !(_marcado.userData is System.Action<bool>);
            if (v.sqrMagnitude < 0.25f) { _tNavegar = 0f; _repetindo = false; }
            else if ((_tNavegar -= dt) <= 0f)
            {
                _tNavegar = _repetindo ? 0.11f : 0.34f; _repetindo = true;
                var dir = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0) : new Vector2(0, -Mathf.Sign(v.y));
                if (_marcado is Slider sl && dir.x != 0f) sl.value += dir.x * (sl.highValue - sl.lowValue) * 0.05f;
                else if (!primeira) Andar(dir);   // o primeiro toque só mostra onde o realce está
            }
            if (confirma && !primeira) { Acionar(_marcado); return; }
            Realcar();
        }

        void Voltar(VisualElement tela)
        {
            Som.Tocar("ui_fecha", 0.5f);
            if (tela == _telaIni) { if (_telaIniLado.childCount > 0) MenuInicial(); }
            else if (tela == _menu) Jogo.FecharMenu();
            else _voltarExtra?.Invoke();
        }

        /// <summary>Tudo o que dá para clicar e está à mostra.</summary>
        void Juntar(VisualElement raiz)
        {
            _candidatos.Clear();
            void Ver(VisualElement e)
            {
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden || e is Scroller) return;
                bool serve = e is Button || e is Slider || e.ClassListContains(CLICAVEL);
                if (serve && e.enabledInHierarchy && e.worldBound.width > 1f) _candidatos.Add(e);
                if (e is Slider) return;
                for (int i = 0; i < e.hierarchy.childCount; i++) Ver(e.hierarchy[i]);
            }
            Ver(raiz);
        }

        VisualElement MaisPerto(Vector2 p)
        {
            VisualElement melhor = null; float md = float.MaxValue;
            foreach (var c in _candidatos) { float d = (c.worldBound.center - p).sqrMagnitude; if (d < md) { md = d; melhor = c; } }
            return melhor;
        }

        /// <summary>Vai para o vizinho mais perto naquela direção (anda pelo desenho da tela, não por uma lista).</summary>
        void Andar(Vector2 dir)
        {
            var a = _marcado.worldBound; VisualElement melhor = null; float nota = float.MaxValue;
            foreach (var c in _candidatos)
            {
                if (c == _marcado) continue;
                var b = c.worldBound; var d = b.center - a.center;
                float frente = Vector2.Dot(d, dir); if (frente < 6f) continue;
                // distância de borda a borda para a frente, e o quanto está fora da linha
                float vao = dir.x != 0f ? (dir.x > 0 ? b.xMin - a.xMax : a.xMin - b.xMax) : (dir.y > 0 ? b.yMin - a.yMax : a.yMin - b.yMax);
                float lado = dir.x != 0f ? Mathf.Max(0f, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax)) : Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax));
                float torto = dir.x != 0f ? Mathf.Abs(d.y) : Mathf.Abs(d.x);
                float n = Mathf.Max(vao, 0f) + lado * 2.4f + torto * 0.25f;
                if (n < nota) { nota = n; melhor = c; }
            }
            if (melhor == null)
            {
                // não há botão para lá: rola a lista, se houver
                var sv = _abaAtual != "" && _painel.TryGetValue(_abaAtual, out var p) ? p.Q<ScrollView>() : null;
                if (sv != null && dir.y != 0f && TelaAberta() == _menu) sv.scrollOffset += new Vector2(0, dir.y * 140f);
                return;
            }
            Marcar(melhor); Som.Tocar("ui_seleciona", 0.35f);
            melhor.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(melhor);
        }

        void RolarComAnalogico(Gamepad pad, float dt)
        {
            Vector2 r = pad.rightStick.ReadValue(); float z = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if (_abaAtual == "Mapa" && _mapaJanela != null)
            {
                if (Mathf.Abs(z) > 0.2f)
                {
                    float velho = _mapaZoom; _mapaZoom = Mathf.Clamp(_mapaZoom * Mathf.Exp(z * 1.6f * dt), 1f, ZOOM_MAX);
                    var meio = new Vector2(_mapaJanela.resolvedStyle.width, _mapaJanela.resolvedStyle.height) / 2f;
                    _mapaPos = meio - (meio - _mapaPos) * (_mapaZoom / velho); AjustarMapa();
                }
                if (r.sqrMagnitude > 0.06f) { _mapaPos += new Vector2(-r.x, r.y) * 900f * dt; AjustarMapa(); }
                return;
            }
            var sv = _painel.TryGetValue(_abaAtual, out var p) ? p.Q<ScrollView>() : null;
            if (sv != null && Mathf.Abs(r.y) > 0.2f) sv.scrollOffset -= new Vector2(0, r.y * 1400f * dt);
        }

        void Acionar(VisualElement e)
        {
            _mapaMoveu = false;
            if (e is Slider) return;
            if (e is Button b) { using var ev = NavigationSubmitEvent.GetPooled(); ev.target = b; b.SendEvent(ev); }
            else { using var ev = ClickEvent.GetPooled(); ev.target = e; e.SendEvent(ev); }
        }

        /// <summary>Moldura dourada em volta do marcado (os itens da tela inicial acendem sozinhos).</summary>
        void Realcar()
        {
            if (_realce == null)
            {
                _realce = new VisualElement { pickingMode = PickingMode.Ignore }; _realce.style.position = Position.Absolute;
                Redondo(_realce, 18); Borda(_realce, 4, new Color(1f, 0.86f, 0.4f));
                _realce.style.backgroundColor = new Color(1f, 0.92f, 0.6f, 0.08f); _raiz.Add(_realce);
            }
            bool mostra = _semMouse && _marcado != null && !(_marcado.userData is System.Action<bool>);
            _realce.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (!mostra) return;
            var r = _raiz.WorldToLocal(_marcado.worldBound); const float F = 7f; _ondeMarcado = _marcado.worldBound;
            _realce.style.left = r.x - F; _realce.style.top = r.y - F; _realce.style.width = r.width + F * 2f; _realce.style.height = r.height + F * 2f;
            _realce.BringToFront();
        }
    }
}
