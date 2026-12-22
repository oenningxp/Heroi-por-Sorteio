using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>
    /// Espelho da praça: aperte E perto dele para personalizar o Dario (cabelo, olhos, pele, casaco, calça).
    /// O painel segue o estilo do menu (pílulas creme, Cinzel) e a câmera continua mostrando o Dario.
    /// </summary>
    public class Espelho : MonoBehaviour
    {
        public float raio = 2.6f;
        VisualElement _painel;
        readonly Label[] _valores = new Label[5];
        bool _perto, _aberto;

        void Update()
        {
            var d = Dario.Atual;
            if (d == null || Hud.Atual == null) return;
            bool pertoAgora = !_aberto && !Jogo.EmDialogo && Vector3.Distance(d.transform.position, transform.position) < raio;
            if (pertoAgora != _perto) { _perto = pertoAgora; Hud.Atual.Interacao(_perto ? "Mudar o visual" : null); }
            if (_perto && Controles.Interagir.WasPressedThisFrame()) Abrir();
            if (_aberto && Controles.Pausar.WasPressedThisFrame()) Fechar();
        }

        void Abrir()
        {
            var ap = Dario.Atual.GetComponentInChildren<Aparencia>();
            if (ap == null) return;
            if (_painel == null) Montar(ap);
            for (int i = 0; i < 5; i++) _valores[i].text = ap.NomeEscolha((Aparencia.Parte)i);
            _painel.style.display = DisplayStyle.Flex;
            _aberto = true; _perto = false;
            Jogo.EmDialogo = true;
            Hud.Atual.Interacao(null);
            UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true;
            Som.Tocar("ui_abre", 0.6f);
            Hud.Atual.TelaExtra(_painel, Fechar);
        }

        void Fechar()
        {
            _painel.style.display = DisplayStyle.None;
            Hud.Atual?.TelaExtra(null, null);
            _aberto = false;
            Jogo.EmDialogo = false;
            UnityEngine.Cursor.lockState = CursorLockMode.Locked; UnityEngine.Cursor.visible = false;
            Som.Tocar("ui_fecha", 0.6f);
        }

        void Montar(Aparencia ap)
        {
            var hud = Hud.Atual;
            var raiz = hud.GetComponent<UIDocument>().rootVisualElement;
            _painel = new VisualElement();
            _painel.style.position = Position.Absolute; _painel.style.right = 90; _painel.style.top = 150; _painel.style.width = 620;
            _painel.style.paddingLeft = 36; _painel.style.paddingRight = 36; _painel.style.paddingTop = 30; _painel.style.paddingBottom = 30;
            Arred(_painel, 30); _painel.style.backgroundColor = new Color(0.08f, 0.1f, 0.17f, 0.86f);
            Borda(_painel, 2, Hud.Ouro);

            var titulo = new Label("Aparência do Dario");
            Fonte(titulo, hud.cinzel, 36, Hud.OuroClaro); titulo.style.marginBottom = 6;
            _painel.Add(titulo);
            var sub = new Label("O espelho é honesto. A Celestina cobraria pela consulta.");
            Fonte(sub, hud.nunito, 19, new Color(1, 1, 1, 0.75f)); sub.style.marginBottom = 18; sub.style.whiteSpace = WhiteSpace.Normal;
            _painel.Add(sub);

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var linha = new VisualElement();
                linha.style.flexDirection = FlexDirection.Row; linha.style.alignItems = Align.Center;
                linha.style.height = 64; linha.style.marginBottom = 12; linha.style.paddingLeft = 24; linha.style.paddingRight = 10;
                Arred(linha, 32); linha.style.backgroundColor = Hud.Creme;
                var nome = new Label(Aparencia.NOMES_PARTE[i]); Fonte(nome, hud.nunito, 24, Hud.Ardosia); nome.style.width = 150;
                linha.Add(nome);
                linha.Add(Seta(hud, "◀", () => { ap.Mudar((Aparencia.Parte)idx, -1); _valores[idx].text = ap.NomeEscolha((Aparencia.Parte)idx); Som.Tocar("ui_seleciona", 0.5f); }));
                _valores[i] = new Label(); Fonte(_valores[i], hud.nunito, 24, Hud.Ardosia);
                _valores[i].style.flexGrow = 1; _valores[i].style.unityTextAlign = TextAnchor.MiddleCenter;
                linha.Add(_valores[i]);
                linha.Add(Seta(hud, "▶", () => { ap.Mudar((Aparencia.Parte)idx, 1); _valores[idx].text = ap.NomeEscolha((Aparencia.Parte)idx); Som.Tocar("ui_seleciona", 0.5f); }));
                _painel.Add(linha);
            }
            var pronto = new Button(Fechar) { text = "Pronto", focusable = false };
            pronto.style.height = 66; pronto.style.marginTop = 10; Arred(pronto, 33);
            pronto.style.backgroundColor = Hud.Ardosia; Fonte(pronto, hud.nunito, 24, Hud.Creme);
            Borda(pronto, 0, Color.clear);
            _painel.Add(pronto);
            _painel.style.display = DisplayStyle.None;
            raiz.Add(_painel);
        }

        static Button Seta(Hud hud, string t, System.Action a)
        {
            var b = new Button(a) { text = t, focusable = false };
            b.style.width = 48; b.style.height = 48; Arred(b, 24);
            b.style.backgroundColor = Hud.Ardosia; Fonte(b, hud.nunito, 20, Hud.Creme);
            Borda(b, 0, Color.clear);
            return b;
        }

        static void Fonte(VisualElement l, Font f, float tam, Color cor)
        {
            l.style.fontSize = tam; l.style.color = cor; l.style.unityFontStyleAndWeight = FontStyle.Bold;
            if (f) l.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
        }

        static void Arred(VisualElement e, float r) { e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r; e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r; }

        static void Borda(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }
    }
}
