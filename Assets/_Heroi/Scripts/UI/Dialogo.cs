using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>Uma fala com ID de dublagem (o mesmo do docs/falas_para_dublar.md): toca audio/falas/ID se existir.</summary>
    [Serializable]
    public class Fala
    {
        public string quem;
        [TextArea] public string texto;
        public string id;
        public Fala(string quem, string texto, string id = "") { this.quem = quem; this.texto = texto; this.id = id; }
    }

    /// <summary>
    /// Caixa de diálogo do mockup: sem caixa, escurecido embaixo, nome dourado centralizado entre filetes,
    /// texto branco aparecendo letra a letra e respostas em pílulas creme à direita.
    /// </summary>
    public class Dialogo : MonoBehaviour
    {
        public static Dialogo Atual { get; private set; }
        public Hud hud;
        public float letrasPorSegundo = 48f;

        VisualElement _camada, _opcoes;
        Label _nome, _texto;
        VisualElement _seta;
        readonly Queue<Fala> _fila = new();
        string[] _respostas;
        Action<int> _aoEscolher;
        Action _aoFim;
        string _alvoTexto = "";
        float _letras;
        bool _escolhendo;
        float _tAbriu;

        void Awake() => Atual = this;

        void Start()
        {
            var raiz = hud.GetComponent<UIDocument>().rootVisualElement;
            _camada = new VisualElement();
            _camada.style.position = Position.Absolute;
            _camada.style.left = 0; _camada.style.right = 0; _camada.style.top = 0; _camada.style.bottom = 0;
            _camada.pickingMode = PickingMode.Ignore;

            var sombra = new VisualElement();
            sombra.style.position = Position.Absolute; sombra.style.left = 0; sombra.style.right = 0; sombra.style.bottom = 0; sombra.style.height = 420;
            sombra.style.backgroundImage = Hud.Degrade(new Color(0.04f, 0.055f, 0.11f, 0f), new Color(0.04f, 0.055f, 0.11f, 0.88f));
            sombra.pickingMode = PickingMode.Ignore;
            _camada.Add(sombra);

            var bloco = new VisualElement();
            bloco.style.position = Position.Absolute; bloco.style.left = 330; bloco.style.right = 330; bloco.style.bottom = 54;
            bloco.style.alignItems = Align.Center;
            var linhaNome = new VisualElement(); linhaNome.style.flexDirection = FlexDirection.Row; linhaNome.style.alignItems = Align.Center;
            linhaNome.Add(Filete(105, true));
            _nome = new Label("") { pickingMode = PickingMode.Ignore };
            Estilo(_nome, 33, Hud.OuroClaro, hud.cinzel);
            _nome.style.marginLeft = 18; _nome.style.marginRight = 18;
            linhaNome.Add(_nome);
            linhaNome.Add(Filete(105, false));
            bloco.Add(linhaNome);
            _texto = new Label("") { pickingMode = PickingMode.Ignore };
            Estilo(_texto, 31, Color.white, hud.nunito);
            _texto.style.whiteSpace = WhiteSpace.Normal;
            _texto.style.unityTextAlign = TextAnchor.UpperCenter;
            _texto.style.marginTop = 16;
            _texto.style.minHeight = 96;
            bloco.Add(_texto);
            _seta = new Icone(Icone.Tipo.Losango, 18, Hud.OuroClaro) { cheio = true };
            _seta.style.marginTop = 8;
            bloco.Add(_seta);
            _camada.Add(bloco);

            _opcoes = new VisualElement();
            _opcoes.style.position = Position.Absolute; _opcoes.style.right = 135; _opcoes.style.top = 375; _opcoes.style.width = 540;
            _camada.Add(_opcoes);

            _camada.style.display = DisplayStyle.None;
            raiz.Add(_camada);
        }

        static VisualElement Filete(float larg, bool paraEsquerda)
        {
            var t = new VisualElement(); t.style.width = larg; t.style.height = 2;
            var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) tex.SetPixel(x, 0, new Color(0.925f, 0.851f, 0.659f, paraEsquerda ? x / 63f : 1f - x / 63f));
            tex.Apply();
            t.style.backgroundImage = new StyleBackground(tex);
            return t;
        }

        static void Estilo(Label l, float tam, Color cor, Font f)
        {
            l.style.fontSize = tam; l.style.color = cor; l.style.unityFontStyleAndWeight = FontStyle.Bold;
            if (f) l.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 5f, color = new Color(0, 0, 0, 0.75f) };
        }

        /// <summary>A fala que está na tela (a câmera das conversas enquadra quem fala).</summary>
        public Fala FalaAtual { get; private set; }

        public bool Aberto => _camada != null && _camada.style.display == DisplayStyle.Flex;

        /// <summary>Abre uma conversa. As respostas aparecem depois da última fala.</summary>
        public void Abrir(IEnumerable<Fala> falas, string[] respostas = null, Action<int> aoEscolher = null, Action aoFim = null)
        {
            _fila.Clear();
            foreach (var f in falas) _fila.Enqueue(f);
            _respostas = respostas; _aoEscolher = aoEscolher; _aoFim = aoFim;
            _camada.style.display = DisplayStyle.Flex;
            Jogo.EmDialogo = true;
            _tAbriu = Time.unscaledTime;
            hud.Interacao(null);
            Proxima();
        }

        void Proxima()
        {
            _opcoes.Clear();
            _escolhendo = false;
            if (_fila.Count == 0)
            {
                if (_respostas != null && _respostas.Length > 0) { MostrarRespostas(); return; }
                Fechar();
                return;
            }
            var f = _fila.Dequeue(); FalaAtual = f;
            _nome.text = f.quem;
            _alvoTexto = f.texto;
            _letras = 0f;
            _texto.text = "";
            // dublagem (provisória): toca a fala pelo ID; sem clipe, só o "bip" do diálogo
            if (!Voz.Tocar(f.id)) { Voz.Parar(); Som.Tocar("dialogo", 0.4f); }
        }

        void MostrarRespostas()
        {
            _escolhendo = true;
            UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true;
            for (int i = 0; i < _respostas.Length; i++)
            {
                int idx = i;
                var b = new Button(() => Escolher(idx)) { text = _respostas[i] };
                b.style.height = 66; b.style.marginBottom = 15; b.style.paddingLeft = 30; b.style.paddingRight = 30;
                b.style.borderTopLeftRadius = 33; b.style.borderTopRightRadius = 33; b.style.borderBottomLeftRadius = 33; b.style.borderBottomRightRadius = 33;
                b.style.backgroundColor = new Color(Hud.Creme.r, Hud.Creme.g, Hud.Creme.b, 0.95f);
                b.style.color = Hud.Ardosia; b.style.fontSize = 24; b.style.unityFontStyleAndWeight = FontStyle.Bold;
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.borderTopWidth = 0; b.style.borderBottomWidth = 0; b.style.borderLeftWidth = 0; b.style.borderRightWidth = 0;
                if (hud.nunito) b.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(hud.nunito));
                b.focusable = false;   // a escolha é marcada aqui mesmo (Marcar), para teclado, controle e mouse andarem juntos
                b.RegisterCallback<MouseEnterEvent>(_ => Marcar(idx));
                _opcoes.Add(b);
            }
            Marcar(0); _tOpcoes = Time.unscaledTime;
        }

        int _marcada; float _tNav, _tOpcoes;
        void Marcar(int k)
        {
            _marcada = Mathf.Clamp(k, 0, _opcoes.childCount - 1);
            for (int i = 0; i < _opcoes.childCount; i++)
            {
                var b = _opcoes[i]; bool sim = i == _marcada; float w = sim ? 3f : 0f;
                b.style.borderTopWidth = w; b.style.borderBottomWidth = w; b.style.borderLeftWidth = w; b.style.borderRightWidth = w;
                b.style.borderTopColor = Hud.Ouro; b.style.borderBottomColor = Hud.Ouro; b.style.borderLeftColor = Hud.Ouro; b.style.borderRightColor = Hud.Ouro;
                b.style.backgroundColor = sim ? Color.white : new Color(Hud.Creme.r, Hud.Creme.g, Hud.Creme.b, 0.95f);
            }
        }

        /// <summary>Escolhe a resposta sem o mouse: setas, W/S ou direcional para andar; F, espaço ou A para confirmar; 1, 2 e 3 direto.</summary>
        void NavegarRespostas(float dt)
        {
            _tNav -= dt;
            float y = Controles.Mover.ReadValue<Vector2>().y;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && Mathf.Abs(y) < 0.5f) y = pad.dpad.ReadValue().y;
            if (Mathf.Abs(y) < 0.4f) _tNav = 0f;
            else if (_tNav <= 0f) { _tNav = 0.28f; int n = _opcoes.childCount; Marcar((_marcada + (y > 0 ? n - 1 : 1)) % n); Som.Tocar("dialogo", 0.3f); }
            var num = new[] { Controles.Membro1, Controles.Membro2, Controles.Membro3 };
            for (int i = 0; i < num.Length && i < _opcoes.childCount; i++) if (num[i].WasPressedThisFrame()) { Escolher(i); return; }
            // quem vinha apertando rápido para passar as falas não escolhe sem querer
            if (Time.unscaledTime - _tOpcoes > 0.4f && (Controles.Interagir.WasPressedThisFrame() || Controles.Pular.WasPressedThisFrame())) Escolher(_marcada);
        }

        void Escolher(int i)
        {
            Som.Tocar("ui_confirma", 0.6f);
            var cb = _aoEscolher;
            _respostas = null;
            Fechar();
            cb?.Invoke(i);
        }

        void Fechar()
        {
            _camada.style.display = DisplayStyle.None;
            _opcoes.Clear();
            Voz.Parar();
            Jogo.EmDialogo = false;
            UnityEngine.Cursor.lockState = CursorLockMode.Locked; UnityEngine.Cursor.visible = false;
            var fim = _aoFim; _aoFim = null;
            fim?.Invoke();
        }

        void Update()
        {
            if (!Aberto) return;
            float dt = Time.unscaledDeltaTime;
            if (_letras < _alvoTexto.Length)
            {
                _letras += dt * letrasPorSegundo;
                _texto.text = _alvoTexto.Substring(0, Mathf.Min(_alvoTexto.Length, Mathf.FloorToInt(_letras)));
            }
            _seta.style.opacity = _letras >= _alvoTexto.Length && !_escolhendo ? 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            if (_escolhendo) { NavegarRespostas(dt); return; }
            if (Time.unscaledTime - _tAbriu < 0.2f) return;
            bool avancar = Controles.Interagir.WasPressedThisFrame() || Controles.Atacar.WasPressedThisFrame() || Controles.Pular.WasPressedThisFrame();
            if (!avancar) return;
            if (_letras < _alvoTexto.Length) { _letras = _alvoTexto.Length; _texto.text = _alvoTexto; }
            else Proxima();
        }
    }
}
