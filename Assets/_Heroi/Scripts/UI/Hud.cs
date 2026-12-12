using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>
    /// HUD do mockup aprovado (12/12): minimapa redondo, missão, ícones do menu, nome do lugar, grupo em retratos
    /// redondos com anel de vida, retrato grande do Dario, botões de ação, barra de vida, alvo travado,
    /// números de dano, avisos, aviso de interação e o menu de pausa (aba Grupo).
    /// Tudo montado em código sobre um UIDocument.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public static Hud Atual { get; private set; }

        [Header("Fontes")]
        public Font nunito, cinzel;
        [Header("Retratos")]
        public Texture2D retratoDario, retratoCelestina, retratoLira, retratoHilda;
        [Header("Minimapa")]
        public RenderTexture texturaMapa;
        public Camera cameraMapa;
        [Header("Missão")]
        public string missaoTitulo = "Javalis no campo";
        public string missaoTexto = "Derrote os javalis que estão comendo a plantação";

        public static readonly Color Creme = new(0.925f, 0.898f, 0.847f);
        public static readonly Color Ardosia = new(0.231f, 0.259f, 0.333f);
        public static readonly Color Ouro = new(0.827f, 0.737f, 0.557f);
        public static readonly Color OuroClaro = new(0.925f, 0.851f, 0.659f);
        public static readonly Color VerdeVida = new(0.61f, 0.88f, 0.35f);

        readonly List<VisualElement> _itensHud = new();
        VisualElement _raiz, _seta, _lugar, _aviso, _interacao, _alvoBox, _alvoBarra, _alvoAnel, _numeros, _menu;
        Label _missaoT, _missaoD, _lugarT, _avisoT, _vidaT, _moedasT, _interacaoT, _alvoNome, _nivelT;
        VisualElement _vidaBarra;
        AnelVida _anelDario, _anelCarga;
        readonly List<Label> _statusMembro = new();
        readonly List<AnelVida> _anelMembro = new();
        Label _moedasMenu;
        VisualElement _chefeBox, _chefeBarra, _discursoBox, _discursoBarra, _faixaCima, _faixaBaixo, _cartao;
        Label _chefeNome, _discursoTexto, _cartaoNome, _cartaoApelido; float _tCartao;
        VisualElement _legenda, _clarao; Label _legendaNome, _legendaTexto; float _tLegenda, _tClarao, _durClarao;
        float _tLugar = 0f, _tAviso;
        Label _fps; float _fpsAcum; int _fpsQuadros; bool _mostrarFps;
        Camera _cam;

        class NumeroVivo { public Label l; public Vector3 pos; public float t; public bool grande; }
        readonly List<NumeroVivo> _nums = new();

        void Awake() { Atual = this; }

        void OnEnable()
        {
            _cam = Camera.main;
            var doc = GetComponent<UIDocument>();
            _raiz = doc.rootVisualElement;
            _raiz.Clear();
            _raiz.pickingMode = PickingMode.Ignore;
            _raiz.style.flexGrow = 1;
            Fonte(_raiz, nunito);
            _raiz.style.color = Color.white;
            Montar();
        }

        void Start()
        {
            if (Dario.Atual) Dario.Atual.VidaMudou += AtualizarVida;
            if (Dario.Atual) AtualizarVida(Dario.Atual.vida, Dario.Atual.vidaMax);
            Jogo.MoedasMudaram += AtualizarMoedas;
            AtualizarMoedas(Jogo.Moedas);
            MostrarLugar("Praça de Pedraluz");
        }

        // ------------------------------------------------------------------ montagem

        void Montar()
        {
            // sombreado no topo (legibilidade dos ícones brancos)
            var topo = Caixa(_raiz, 0, 0, null, null, -1, 170);
            topo.style.right = 0;
            topo.style.backgroundImage = Degrade(new Color(0.04f, 0.08f, 0.16f, 0.32f), new Color(0, 0, 0, 0));

            // minimapa
            var mapa = Caixa(_raiz, 54, 24, null, null, 210, 210);
            Redondo(mapa, 105);
            Borda(mapa, 4, Creme);
            mapa.style.overflow = Overflow.Hidden;
            mapa.style.backgroundColor = new Color(0.55f, 0.68f, 0.45f);
            if (texturaMapa) mapa.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(texturaMapa));
            var norte = Rotulo(mapa, "N", 17, Ardosia, cinzel, true);
            norte.style.position = Position.Absolute; norte.style.top = 4; norte.style.left = 0; norte.style.right = 0;
            norte.style.unityTextAlign = TextAnchor.UpperCenter;
            _seta = new Icone(Icone.Tipo.Seta, 26, new Color(0.22f, 0.71f, 0.95f));
            _seta.style.position = Position.Absolute; _seta.style.left = 92; _seta.style.top = 92;
            mapa.Add(_seta);

            // ícone de alvo + moedas
            var linha = Caixa(_raiz, 282, 38, null, null, -1, -1);
            Linha(linha, 14);
            linha.Add(SombraIcone(new Icone(Icone.Tipo.Alvo, 42)));
            var moedas = new VisualElement(); Linha(moedas, 8);
            moedas.Add(new Icone(Icone.Tipo.Moeda, 32));
            _moedasT = Rotulo(moedas, "1.250", 24, Color.white, nunito, true); Sombra(_moedasT);
            linha.Add(moedas);

            // missão (abaixo do minimapa)
            var missao = Caixa(_raiz, 54, 258, null, null, 440, -1);
            Linha(missao, 14); missao.style.alignItems = Align.FlexStart;
            var marca = new Icone(Icone.Tipo.Losango, 22, Creme) { cheio = true };
            marca.style.marginTop = 4;
            missao.Add(marca);
            var mt = new VisualElement();
            _missaoT = Rotulo(mt, missaoTitulo, 23, Color.white, nunito, true); Sombra(_missaoT);
            _missaoD = Rotulo(mt, missaoTexto, 19, new Color(1, 1, 1, 0.92f), nunito, false); Sombra(_missaoD);
            _missaoD.style.whiteSpace = WhiteSpace.Normal;
            missao.Add(mt);

            // ícones do menu (canto de cima, direita)
            var menuIcones = Caixa(_raiz, null, 27, 45, null, -1, -1);
            Linha(menuIcones, 27);
            foreach (var t in new[] { Icone.Tipo.Mapa, Icone.Tipo.Missoes, Icone.Tipo.Estrela, Icone.Tipo.Bolsa, Icone.Tipo.Grupo })
                menuIcones.Add(SombraIcone(new Icone(t, 45)));

            // nome do lugar
            _lugar = Caixa(_raiz, 0, 138, 0, null, -1, -1);
            _lugar.style.alignItems = Align.Center;
            _lugarT = Rotulo(_lugar, "", 42, Color.white, cinzel, true); Sombra(_lugarT);
            var filete = new VisualElement(); Linha(filete, 12); filete.style.marginTop = 6;
            filete.Add(Traco(135, false)); filete.Add(new Icone(Icone.Tipo.Losango, 11, OuroClaro) { cheio = true }); filete.Add(Traco(135, true));
            _lugar.Add(filete);
            _lugar.style.opacity = 0;

            // grupo (retratos à direita)
            var grupo = Caixa(_raiz, null, 370, 45, null, -1, -1);
            grupo.style.alignItems = Align.FlexEnd;
            Membro(grupo, retratoCelestina, new Color(0.95f, 0.76f, 0.84f), 0.82f, "30", new Color(0.16f, 0.16f, 0.24f, 0.45f), Icone.Tipo.Moeda);
            Membro(grupo, retratoLira, new Color(0.8f, 0.74f, 0.97f), 1f, "Pronto", new Color(0.43f, 0.31f, 0.78f, 0.6f), Icone.Tipo.Estrela);
            Membro(grupo, retratoHilda, new Color(0.66f, 0.86f, 0.81f), 0.64f, "zZz", new Color(0.16f, 0.16f, 0.24f, 0.45f), null);

            // retrato grande do Dario
            var dario = Caixa(_raiz, null, null, 45, 33, 165, 165);
            _anelDario = new AnelVida { espessura = 9 };
            _anelDario.style.position = Position.Absolute; _anelDario.style.left = 0; _anelDario.style.top = 0; _anelDario.style.width = 165; _anelDario.style.height = 165;
            var fotoD = Retrato(retratoDario, 132, new Color(1f, 0.85f, 0.64f));
            fotoD.style.position = Position.Absolute; fotoD.style.left = 16.5f; fotoD.style.top = 16.5f;
            dario.Add(fotoD); dario.Add(_anelDario);

            // botões de ação
            var acoes = Caixa(_raiz, null, null, 225, 51, -1, -1);
            Linha(acoes, 21); acoes.style.alignItems = Align.FlexEnd;
            acoes.Add(Acao(Icone.Tipo.Rolar, 69, new Color(0.16f, 0.24f, 0.43f, 0.75f), "Botão direito", false));
            var ataque = Acao(Icone.Tipo.Espada, 90, new Color(0.84f, 0.6f, 0.25f), "Segurar: carregar", true);
            acoes.Add(ataque);

            // barra de vida
            var barra = Caixa(_raiz, 660, null, null, 39, 780, -1);
            Linha(barra, 15);
            _nivelT = Rotulo(barra, "Nv 4", 21, Color.white, nunito, true); Sombra(_nivelT);
            var trilho = new VisualElement();
            trilho.style.flexGrow = 1; trilho.style.height = 15; Redondo(trilho, 8);
            trilho.style.backgroundColor = new Color(0, 0, 0, 0.35f);
            _vidaBarra = new VisualElement();
            _vidaBarra.style.height = 15; Redondo(_vidaBarra, 8);
            _vidaBarra.style.backgroundColor = new Color(0.56f, 0.88f, 0.31f);
            trilho.Add(_vidaBarra);
            _vidaT = Rotulo(trilho, "148 / 200", 18, Color.white, nunito, true); Sombra(_vidaT);
            _vidaT.style.position = Position.Absolute; _vidaT.style.left = 0; _vidaT.style.right = 0; _vidaT.style.top = -5;
            _vidaT.style.unityTextAlign = TextAnchor.MiddleCenter;
            barra.Add(trilho);

            // alvo travado / inimigo com vida
            _alvoBox = Caixa(_raiz, 0, 0, null, null, 190, -1);
            _alvoBox.style.alignItems = Align.Center;
            _alvoNome = Rotulo(_alvoBox, "Javali Teimoso", 18, Color.white, nunito, true); Sombra(_alvoNome);
            var tb = new VisualElement(); tb.style.width = 150; tb.style.height = 6; Redondo(tb, 3); tb.style.backgroundColor = new Color(0, 0, 0, 0.35f); tb.style.marginTop = 4;
            _alvoBarra = new VisualElement(); _alvoBarra.style.height = 6; Redondo(_alvoBarra, 3); _alvoBarra.style.backgroundColor = new Color(0.94f, 0.42f, 0.32f);
            tb.Add(_alvoBarra); _alvoBox.Add(tb);
            _alvoAnel = new VisualElement(); _alvoAnel.style.width = 64; _alvoAnel.style.height = 64; Redondo(_alvoAnel, 32); Borda(_alvoAnel, 3, Color.white);
            _alvoAnel.style.position = Position.Absolute;
            _raiz.Add(_alvoAnel);
            _alvoBox.style.display = DisplayStyle.None; _alvoAnel.style.display = DisplayStyle.None;

            // camada dos números de dano
            _numeros = new VisualElement(); _numeros.pickingMode = PickingMode.Ignore;
            _numeros.style.position = Position.Absolute; _numeros.style.left = 0; _numeros.style.top = 0; _numeros.style.right = 0; _numeros.style.bottom = 0;
            _raiz.Add(_numeros);

            // aviso no meio da tela
            _aviso = Caixa(_raiz, 0, 330, 0, null, -1, -1);
            _aviso.style.alignItems = Align.Center;
            _avisoT = Rotulo(_aviso, "", 46, OuroClaro, cinzel, true); Sombra(_avisoT);
            _avisoT.style.unityTextOutlineColor = new Color(0.18f, 0.12f, 0.08f, 0.85f); _avisoT.style.unityTextOutlineWidth = 1.5f;
            _aviso.style.opacity = 0;

            // interação ("E  Falar")
            _interacao = Caixa(_raiz, 1130, 560, null, null, -1, -1);
            Linha(_interacao, 12);
            var tecla = Rotulo(_interacao, "E", 21, Ardosia, nunito, true);
            tecla.style.width = 38; tecla.style.height = 38; Redondo(tecla, 8); tecla.style.backgroundColor = Creme; tecla.style.unityTextAlign = TextAnchor.MiddleCenter;
            _interacaoT = Rotulo(_interacao, "Falar", 22, Color.white, nunito, true);
            _interacao.style.paddingLeft = 8; _interacao.style.paddingRight = 22; _interacao.style.paddingTop = 6; _interacao.style.paddingBottom = 6;
            Redondo(_interacao, 26); _interacao.style.backgroundColor = new Color(0.08f, 0.1f, 0.18f, 0.55f);
            _interacao.style.display = DisplayStyle.None;

            // barra do chefe (topo) e barra do discurso do Sir Protocolo
            _chefeBox = Caixa(_raiz, 0, 100, 0, null, -1, -1); _chefeBox.style.alignItems = Align.Center;
            _chefeNome = Rotulo(_chefeBox, "", 26, Color.white, cinzel, true); Sombra(_chefeNome);
            var cb = new VisualElement(); cb.style.width = 720; cb.style.height = 14; Redondo(cb, 7); cb.style.backgroundColor = new Color(0, 0, 0, 0.45f); cb.style.marginTop = 6;
            Borda(cb, 2, new Color(Ouro.r, Ouro.g, Ouro.b, 0.8f));
            _chefeBarra = new VisualElement(); _chefeBarra.style.height = 10; Redondo(_chefeBarra, 5); _chefeBarra.style.backgroundColor = new Color(0.9f, 0.35f, 0.45f);
            cb.Add(_chefeBarra); _chefeBox.Add(cb);
            _chefeBox.style.display = DisplayStyle.None;
            _discursoBox = Caixa(_raiz, 0, 175, 0, null, -1, -1); _discursoBox.style.alignItems = Align.Center;
            _discursoTexto = Rotulo(_discursoBox, "", 20, new Color(1f, 0.85f, 0.8f), nunito, true); Sombra(_discursoTexto);
            var db = new VisualElement(); db.style.width = 520; db.style.height = 10; Redondo(db, 5); db.style.backgroundColor = new Color(0, 0, 0, 0.4f); db.style.marginTop = 4;
            _discursoBarra = new VisualElement(); _discursoBarra.style.height = 10; Redondo(_discursoBarra, 5); _discursoBarra.style.backgroundColor = new Color(0.9f, 0.3f, 0.3f);
            db.Add(_discursoBarra); _discursoBox.Add(db);
            _discursoBox.style.display = DisplayStyle.None;
            // faixas de cinema e cartão de entrada do chefe
            _faixaCima = Caixa(_raiz, 0, 0, 0, null, -1, 0); _faixaCima.style.backgroundColor = Color.black;
            _faixaBaixo = Caixa(_raiz, 0, null, 0, 0, -1, 0); _faixaBaixo.style.backgroundColor = Color.black;
            _cartao = Caixa(_raiz, 120, 640, null, null, -1, -1);
            _cartaoNome = Rotulo(_cartao, "", 64, Color.white, cinzel, true); Sombra(_cartaoNome);
            _cartaoApelido = Rotulo(_cartao, "", 26, OuroClaro, nunito, true); Sombra(_cartaoApelido);
            _cartao.style.opacity = 0;
            // legenda das falas rápidas (embaixo, à esquerda da barra de vida)
            _legenda = Caixa(_raiz, 54, null, null, 150, 760, -1);
            _legendaNome = Rotulo(_legenda, "", 22, OuroClaro, cinzel, true); Sombra(_legendaNome);
            _legendaTexto = Rotulo(_legenda, "", 24, Color.white, nunito, true); Sombra(_legendaTexto);
            _legendaTexto.style.whiteSpace = WhiteSpace.Normal;
            _legenda.style.opacity = 0;
            _clarao = new VisualElement(); _clarao.pickingMode = PickingMode.Ignore;
            _clarao.style.position = Position.Absolute; _clarao.style.left = 0; _clarao.style.top = 0; _clarao.style.right = 0; _clarao.style.bottom = 0;
            _clarao.style.opacity = 0; _raiz.Add(_clarao);
            _fps = Rotulo(_raiz, "", 18, Color.white, nunito, true); Sombra(_fps);
            _fps.style.position = Position.Absolute; _fps.style.left = 8; _fps.style.top = 4; _fps.style.display = DisplayStyle.None;
            foreach (var c in _raiz.Children()) if (c != _fps && c != _faixaCima && c != _faixaBaixo && c != _cartao && c != _chefeBox && c != _discursoBox && c != _clarao && c != _legenda && c != _numeros && c != _aviso && c != _alvoAnel) _itensHud.Add(c);
            MontarMenu();
        }

        void Membro(VisualElement pai, Texture2D foto, Color fundo, float vida, string status, Color corStatus, Icone.Tipo? icone)
        {
            var l = new VisualElement(); Linha(l, 15); l.style.marginBottom = 21;
            var pill = new VisualElement(); Linha(pill, 6);
            pill.style.height = 45; pill.style.paddingLeft = 15; pill.style.paddingRight = 15; Redondo(pill, 23);
            pill.style.backgroundColor = corStatus;
            if (icone.HasValue) pill.Add(new Icone(icone.Value, 21) { cheio = true });
            var st = Rotulo(pill, status, 19, Color.white, nunito, true); Sombra(st);
            _statusMembro.Add(st);
            l.Add(pill);
            var bloco = new VisualElement(); bloco.style.width = 99; bloco.style.height = 99;
            var f = Retrato(foto, 78, fundo); f.style.position = Position.Absolute; f.style.left = 10.5f; f.style.top = 10.5f;
            var anel = new AnelVida { espessura = 6 }; anel.Definir(vida);
            _anelMembro.Add(anel);
            anel.style.position = Position.Absolute; anel.style.left = 0; anel.style.top = 0; anel.style.width = 99; anel.style.height = 99;
            bloco.Add(f); bloco.Add(anel);
            l.Add(bloco);
            pai.Add(l);
        }

        VisualElement Acao(Icone.Tipo t, float tam, Color fundo, string legenda, bool brilho)
        {
            var col = new VisualElement(); col.style.alignItems = Align.Center;
            var b = new VisualElement(); b.style.width = tam; b.style.height = tam; Redondo(b, tam / 2);
            b.style.backgroundColor = fundo; Borda(b, 3, new Color(1, 1, 1, 0.85f));
            b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
            b.Add(new Icone(t, tam * 0.5f) { traco = 2.4f });
            if (brilho)
            {
                _anelCarga = new AnelVida { espessura = 5, cor = new Color(1f, 0.92f, 0.6f), fundo = new Color(0, 0, 0, 0) };
                _anelCarga.style.position = Position.Absolute; _anelCarga.style.left = -6; _anelCarga.style.top = -6; _anelCarga.style.width = tam + 12; _anelCarga.style.height = tam + 12;
                _anelCarga.Definir(0);
                b.Add(_anelCarga);
            }
            col.Add(b);
            var l = Rotulo(col, legenda, 16, Color.white, nunito, true); Sombra(l); l.style.marginTop = 6;
            return col;
        }

        // ------------------------------------------------------------------ menu de pausa (aba Grupo)

        void MontarMenu()
        {
            _menu = new VisualElement();
            _menu.style.position = Position.Absolute; _menu.style.left = 0; _menu.style.top = 0; _menu.style.right = 0; _menu.style.bottom = 0;
            _menu.style.backgroundColor = new Color(0.12f, 0.2f, 0.3f, 0.82f);
            _menu.pickingMode = PickingMode.Position;

            var barra = new VisualElement(); Linha(barra, 21);
            barra.style.height = 96; barra.style.paddingLeft = 42; barra.style.paddingRight = 42;
            barra.style.backgroundColor = new Color(0.08f, 0.1f, 0.17f, 0.92f);
            barra.Add(new Icone(Icone.Tipo.Grupo, 48, Ouro));
            Rotulo(barra, "Menu / Grupo", 30, new Color(0.91f, 0.85f, 0.71f), cinzel, true);
            var esp = new VisualElement(); esp.style.flexGrow = 1; barra.Add(esp);
            barra.Add(new Icone(Icone.Tipo.Moeda, 30));
            _moedasMenu = Rotulo(barra, "1.250", 24, Creme, nunito, true);
            var fechar = new Button(() => { Jogo.Pausado = false; Time.timeScale = 1f; UnityEngine.Cursor.lockState = CursorLockMode.Locked; UnityEngine.Cursor.visible = false; MostrarMenu(false); });
            fechar.text = ""; fechar.style.width = 66; fechar.style.height = 66; Redondo(fechar, 33);
            fechar.style.backgroundColor = Creme; Borda(fechar, 4, Ardosia); fechar.style.marginLeft = 27;
            fechar.style.alignItems = Align.Center; fechar.style.justifyContent = Justify.Center;
            fechar.Add(new Icone(Icone.Tipo.Fechar, 30, Ardosia) { traco = 3.5f });
            barra.Add(fechar);
            _menu.Add(barra);

            var corpo = new VisualElement(); corpo.style.flexDirection = FlexDirection.Row; corpo.style.flexGrow = 1;
            corpo.style.paddingLeft = 105; corpo.style.paddingTop = 60; corpo.style.paddingRight = 84;
            var abas = new VisualElement(); abas.style.width = 390;
            string[] nomes = { "Grupo", "Habilidades", "Itens", "Mapa", "Missões", "Opções" };
            for (int i = 0; i < nomes.Length; i++)
            {
                var a = new VisualElement(); Linha(a, 21); a.style.marginBottom = 39;
                a.Add(new Icone(Icone.Tipo.Losango, i == 0 ? 18 : 12, Creme) { cheio = i != 0 });
                var t = Rotulo(a, nomes[i], i == 0 ? 42 : 33, i == 0 ? Color.white : new Color(0.95f, 0.93f, 0.86f), cinzel, true);
                Sombra(t);
                abas.Add(a);
            }
            corpo.Add(abas);

            var cartoes = new VisualElement(); cartoes.style.flexDirection = FlexDirection.Row; cartoes.style.flexGrow = 1;
            Cartao(cartoes, retratoDario, "Dario", "Nv 4", "Herói por sorteio · você", 0.74f, "Espada, esquiva perfeita e muita sorte.", true);
            Cartao(cartoes, retratoCelestina, "Celestina", "Nv 5", "Curandeira · autônoma", 0.82f, "Cura e revive. Cobra cada uma.", false);
            Cartao(cartoes, retratoLira, "Lira", "Nv 6", "Maga · autônoma", 1f, "Cataclisma Estelar 1x por dia. Depois, só mímica.", false);
            Cartao(cartoes, retratoHilda, "Hilda", "Nv 5", "Tanque · autônoma", 0.64f, "O ronco puxa os inimigos para ela.", false);
            corpo.Add(cartoes);
            _menu.Add(corpo);
            _menu.style.display = DisplayStyle.None;
            _raiz.Add(_menu);
        }

        void Cartao(VisualElement pai, Texture2D foto, string nome, string nivel, string papel, float vida, string texto, bool destaque)
        {
            var c = new VisualElement();
            c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.marginRight = 27; c.style.height = 650;
            Redondo(c, 27); c.style.backgroundColor = Creme; c.style.overflow = Overflow.Hidden;
            if (destaque) Borda(c, 5, Ouro);
            var img = new VisualElement(); img.style.height = 450;
            img.style.backgroundColor = new Color(0.98f, 0.9f, 0.78f);
            if (foto) { img.style.backgroundImage = new StyleBackground(foto); img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); }
            c.Add(img);
            var info = new VisualElement(); info.style.paddingLeft = 24; info.style.paddingRight = 24; info.style.paddingTop = 18;
            var l1 = new VisualElement(); l1.style.flexDirection = FlexDirection.Row; l1.style.justifyContent = Justify.SpaceBetween;
            Rotulo(l1, nome, 32, Ardosia, cinzel, true);
            Rotulo(l1, nivel, 21, new Color(0.6f, 0.48f, 0.23f), nunito, true);
            info.Add(l1);
            Rotulo(info, papel, 19, new Color(0.42f, 0.44f, 0.52f), nunito, true);
            var tb = new VisualElement(); tb.style.height = 9; Redondo(tb, 5); tb.style.backgroundColor = new Color(0.23f, 0.26f, 0.33f, 0.18f); tb.style.marginTop = 9; tb.style.marginBottom = 9;
            var vb = new VisualElement(); vb.style.height = 9; Redondo(vb, 5); vb.style.width = Length.Percent(vida * 100f); vb.style.backgroundColor = new Color(0.42f, 0.76f, 0.29f);
            tb.Add(vb); info.Add(tb);
            var tx = Rotulo(info, texto, 19, Ardosia, nunito, true); tx.style.whiteSpace = WhiteSpace.Normal;
            c.Add(info);
            pai.Add(c);
        }

        public void MostrarMenu(bool sim) => _menu.style.display = sim ? DisplayStyle.Flex : DisplayStyle.None;

        // ------------------------------------------------------------------ API para o jogo

        void OnDestroy() { Jogo.MoedasMudaram -= AtualizarMoedas; }

        void AtualizarMoedas(int m)
        {
            string t = m.ToString("#,0", new System.Globalization.CultureInfo("pt-BR"));
            if (_moedasT != null) _moedasT.text = t;
            if (_moedasMenu != null) _moedasMenu.text = t;
        }

        /// <summary>Fala curta de um personagem (legenda), sem parar o jogo.</summary>
        public void FalaRapida(string quem, string texto)
        {
            _legendaNome.text = quem; _legendaTexto.text = texto;
            _tLegenda = 2.2f + texto.Length * 0.045f;
        }

        bool _cinema;
        public void Cinema(bool sim) { _cinema = sim; }

        public void CartaoChefe(string nome, string apelido) { _cartaoNome.text = nome; _cartaoApelido.text = apelido; _tCartao = 2.8f; }

        public void BarraChefe(string nome, float v, bool mostrar)
        {
            _chefeBox.style.display = mostrar ? DisplayStyle.Flex : DisplayStyle.None;
            _chefeNome.text = nome;
            _chefeBarra.style.width = Length.Percent(Mathf.Clamp01(v) * 100f);
        }

        public void BarraDiscurso(string texto, float v)
        {
            _discursoBox.style.display = v < 0f ? DisplayStyle.None : DisplayStyle.Flex;
            if (texto != null) _discursoTexto.text = texto;
            if (v >= 0f) _discursoBarra.style.width = Length.Percent(Mathf.Clamp01(v) * 100f);
        }

        public void Clarao(Color cor, float dur) { _clarao.style.backgroundColor = cor; _tClarao = dur; _durClarao = dur; }

        public void StatusGrupo(string cel, float vCel, string lira, float vLira, string hilda, float vHilda)
        {
            if (_statusMembro.Count < 3) return;
            _statusMembro[0].text = cel; _statusMembro[1].text = lira; _statusMembro[2].text = hilda;
            _anelMembro[0].Definir(vCel); _anelMembro[1].Definir(vLira); _anelMembro[2].Definir(vHilda);
        }

        public void MostrarLugar(string nome) { _lugarT.text = nome; _tLugar = 4f; }

        public void Aviso(string texto) { _avisoT.text = texto; _tAviso = 2.2f; }

        public void Missao(string titulo, string texto) { _missaoT.text = titulo; _missaoD.text = texto; }

        public void Interacao(string texto)
        {
            _interacao.style.display = string.IsNullOrEmpty(texto) ? DisplayStyle.None : DisplayStyle.Flex;
            if (!string.IsNullOrEmpty(texto)) _interacaoT.text = texto;
        }

        public void Numero(Vector3 pos, string texto, Color cor, bool grande)
        {
            var l = new Label(texto);
            Fonte(l, nunito);
            l.style.fontSize = grande ? 40 : 30;
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.color = cor;
            l.style.position = Position.Absolute;
            l.style.unityTextOutlineColor = new Color(0.1f, 0.08f, 0.12f, 0.9f);
            l.style.unityTextOutlineWidth = 1.2f;
            l.pickingMode = PickingMode.Ignore;
            _numeros.Add(l);
            _nums.Add(new NumeroVivo { l = l, pos = pos + Random.insideUnitSphere * 0.25f, t = 0f, grande = grande });
        }

        void AtualizarVida(float v, float max)
        {
            float k = max > 0 ? v / max : 0;
            _vidaBarra.style.width = Length.Percent(k * 100f);
            _vidaT.text = $"{Mathf.CeilToInt(v)} / {Mathf.RoundToInt(max)}";
            _anelDario?.Definir(k);
            _vidaBarra.style.backgroundColor = k < 0.3f ? new Color(0.95f, 0.45f, 0.35f) : new Color(0.56f, 0.88f, 0.31f);
        }

        // ------------------------------------------------------------------ atualização

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_cam == null) _cam = Camera.main;
            var d = Dario.Atual;

            // seta do minimapa gira com o herói (o mapa fica com o norte para cima)
            if (d && _seta != null) _seta.style.rotate = new Rotate(new Angle(d.modelo.eulerAngles.y, AngleUnit.Degree));
            if (d && cameraMapa) cameraMapa.transform.position = new Vector3(d.transform.position.x, 80f, d.transform.position.z);

            float alvoOp = Jogo.EmDialogo || Jogo.Pausado ? 0f : 1f;
            foreach (var e in _itensHud)
            {
                float o = Mathf.MoveTowards(e.resolvedStyle.opacity, alvoOp, dt * 5f);
                if (e == _lugar) continue;
                e.style.opacity = o;
            }
            if (cameraMapa) cameraMapa.enabled = Time.frameCount % 3 == 0;
            var tec = UnityEngine.InputSystem.Keyboard.current;
            if (tec != null && tec.f3Key.wasPressedThisFrame) { _mostrarFps = !_mostrarFps; _fps.style.display = _mostrarFps ? DisplayStyle.Flex : DisplayStyle.None; }
            _fpsAcum += dt; _fpsQuadros++;
            if (_fpsAcum >= 0.5f) { _fps.text = $"{_fpsQuadros / _fpsAcum:0} FPS  ·  {_fpsAcum / _fpsQuadros * 1000f:0.0} ms"; _fpsAcum = 0; _fpsQuadros = 0; }
            _tLugar -= dt;
            _lugar.style.opacity = Mathf.Clamp01(Mathf.Min(_tLugar, 4f - _tLugar) * 2f);
            float alvoFaixa = _cinema ? 110f : 0f;
            _faixaCima.style.height = Mathf.MoveTowards(_faixaCima.resolvedStyle.height, alvoFaixa, dt * 500f);
            _faixaBaixo.style.height = Mathf.MoveTowards(_faixaBaixo.resolvedStyle.height, alvoFaixa, dt * 500f);
            _tCartao -= dt;
            _cartao.style.opacity = Mathf.Clamp01(Mathf.Min(_tCartao * 2f, (2.8f - _tCartao) * 3f));
            _tLegenda -= dt;
            _legenda.style.opacity = Mathf.Clamp01(_tLegenda * 3f) * (Jogo.EmDialogo ? 0f : 1f);
            _tClarao -= dt;
            _clarao.style.opacity = _durClarao > 0 ? Mathf.Clamp01(_tClarao / _durClarao) * 0.85f : 0f;
            _tAviso -= dt;
            _aviso.style.opacity = Mathf.Clamp01(_tAviso * 2f);

            if (_anelCarga != null && d) _anelCarga.Definir(d.EstadoTexto == "Carregar" ? d.Carga : 0f);

            AtualizarAlvo(d);
            AtualizarNumeros(dt);
        }

        void AtualizarAlvo(Dario d)
        {
            IAlvo a = d ? d.AlvoTravado : null;
            if (a == null && d)
            {
                // sem trava: mostra o inimigo ferido mais perto
                float best = 9f;
                foreach (var x in Combate.Alvos)
                {
                    if (x is Inimigo j && j.Vida01 < 0.999f)
                    {
                        float dist = Vector3.Distance(x.transform.position, d.transform.position);
                        if (dist < best) { best = dist; a = x; }
                    }
                }
            }
            if (a == null || !a.Vivo || _cam == null || _raiz.panel == null)
            {
                _alvoBox.style.display = DisplayStyle.None; _alvoAnel.style.display = DisplayStyle.None; return;
            }
            Vector3 w = a.transform.position + Vector3.up * (a.AlturaMira + 1.0f);
            Vector3 sp = _cam.WorldToScreenPoint(w);
            if (sp.z < 0) { _alvoBox.style.display = DisplayStyle.None; _alvoAnel.style.display = DisplayStyle.None; return; }
            Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(_raiz.panel, w, _cam);
            _alvoBox.style.display = DisplayStyle.Flex;
            _alvoBox.style.left = p.x - 95; _alvoBox.style.top = p.y - 40;
            _alvoBarra.style.width = Length.Percent((a is Inimigo jj ? jj.Vida01 : a is Chefe cc ? cc.Vida01 : 1f) * 100f);
            _alvoNome.text = a is Inimigo ii ? ii.nomeExibido : a is Chefe ch ? ch.nome : "";
            bool travado = d && d.AlvoTravado == a;
            _alvoAnel.style.display = travado ? DisplayStyle.Flex : DisplayStyle.None;
            if (travado)
            {
                Vector2 c = RuntimePanelUtils.CameraTransformWorldToPanel(_raiz.panel, a.transform.position + Vector3.up * a.AlturaMira, _cam);
                _alvoAnel.style.left = c.x - 32; _alvoAnel.style.top = c.y - 32;
            }
        }

        void AtualizarNumeros(float dt)
        {
            for (int i = _nums.Count - 1; i >= 0; i--)
            {
                var n = _nums[i];
                n.t += dt;
                if (n.t > 0.9f || _cam == null || _raiz.panel == null) { n.l.RemoveFromHierarchy(); _nums.RemoveAt(i); continue; }
                Vector3 w = n.pos + Vector3.up * (n.t * 1.2f);
                if (_cam.WorldToScreenPoint(w).z < 0) { n.l.style.display = DisplayStyle.None; continue; }
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(_raiz.panel, w, _cam);
                n.l.style.left = p.x - 40; n.l.style.top = p.y;
                float esc = n.t < 0.1f ? Mathf.Lerp(1.6f, 1f, n.t / 0.1f) : 1f;
                n.l.style.scale = new Scale(new Vector3(esc, esc, 1));
                n.l.style.opacity = Mathf.Clamp01((0.9f - n.t) * 4f);
            }
        }

        // ------------------------------------------------------------------ ajudantes de estilo

        static VisualElement Caixa(VisualElement pai, float? esq, float? topo, float? dir, float? baixo, float larg, float alt)
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            if (esq.HasValue) e.style.left = esq.Value;
            if (topo.HasValue) e.style.top = topo.Value;
            if (dir.HasValue) e.style.right = dir.Value;
            if (baixo.HasValue) e.style.bottom = baixo.Value;
            if (larg > 0) e.style.width = larg;
            if (alt > 0) e.style.height = alt;
            pai.Add(e);
            return e;
        }

        static void Linha(VisualElement e, float gap)
        {
            e.style.flexDirection = FlexDirection.Row;
            e.style.alignItems = Align.Center;
            // "gap" via margem dos filhos
            e.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                int i = 0;
                foreach (var c in e.Children()) { c.style.marginLeft = i++ == 0 ? 0 : gap; }
            });
        }

        static void Redondo(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        static void Borda(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        static void Fonte(VisualElement e, Font f)
        {
            if (f) e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
        }

        static Label Rotulo(VisualElement pai, string texto, float tam, Color cor, Font f, bool negrito)
        {
            var l = new Label(texto);
            l.pickingMode = PickingMode.Ignore;
            l.style.fontSize = tam;
            l.style.color = cor;
            l.style.marginLeft = 0; l.style.marginRight = 0; l.style.paddingLeft = 0; l.style.paddingRight = 0;
            if (negrito) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            Fonte(l, f);
            pai.Add(l);
            return l;
        }

        static void Sombra(Label l)
        {
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 4f, color = new Color(0, 0, 0, 0.7f) };
        }

        static VisualElement SombraIcone(Icone i)
        {
            // contorno escuro sutil por baixo do ícone branco
            var c = new VisualElement(); c.pickingMode = PickingMode.Ignore;
            var s = new Icone(i.tipo, i.resolvedStyle.width > 0 ? i.resolvedStyle.width : i.style.width.value.value, new Color(0, 0, 0, 0.35f)) { traco = i.traco + 1.6f };
            s.style.position = Position.Absolute; s.style.top = 1.5f; s.style.left = 0;
            c.Add(s); c.Add(i);
            return c;
        }

        VisualElement Retrato(Texture2D foto, float tam, Color fundo)
        {
            var r = new VisualElement();
            r.style.width = tam; r.style.height = tam; Redondo(r, tam / 2);
            r.style.backgroundColor = fundo;
            r.style.overflow = Overflow.Hidden;
            if (foto)
            {
                r.style.backgroundImage = new StyleBackground(foto);
                r.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            return r;
        }

        static VisualElement Traco(float larg, bool paraDireita)
        {
            var t = new VisualElement(); t.style.width = larg; t.style.height = 2;
            t.style.backgroundImage = DegradeHorizontal(paraDireita ? OuroClaro : new Color(1, 1, 1, 0), paraDireita ? new Color(1, 1, 1, 0) : OuroClaro);
            return t;
        }

        public static StyleBackground Degrade(Color cima, Color baixo)
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(baixo, cima, y / 63f));
            t.Apply();
            return new StyleBackground(t);
        }

        static StyleBackground DegradeHorizontal(Color esq, Color dir)
        {
            var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) t.SetPixel(x, 0, Color.Lerp(esq, dir, x / 63f));
            t.Apply();
            return new StyleBackground(t);
        }
    }
}
