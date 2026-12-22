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
    public partial class Hud : MonoBehaviour
    {
        public static Hud Atual { get; private set; }

        [Header("Fontes")]
        public Font nunito, cinzel;
        [Header("Retratos")]
        public Texture2D retratoDario, retratoCelestina, retratoLira, retratoHilda;
        [Header("Minimapa")]
        public RenderTexture texturaMapa;
        public Camera cameraMapa;
        [Header("Mapa do mundo")]
        public Texture2D mapaMundo;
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
        VisualElement _secBox, _estrela2; Label _secT, _secD, _estrela2Dist;
        static readonly Color AzulSec = new(0.62f, 0.86f, 1f);
        Label _missaoT, _missaoD, _lugarT, _avisoT, _vidaT, _moedasT, _interacaoT, _alvoNome, _nivelT;
        VisualElement _vidaBarra;
        AnelVida _anelDario, _anelCarga;
        readonly List<Label> _statusMembro = new();
        readonly List<AnelVida> _anelMembro = new();
        Label _moedasMenu;
        VisualElement _preto, _quadro, _quadroLinhas, _estrela, _estrelaMapa, _mapaEl;
        Label _tituloT, _quadroT, _estrelaDist, _pocoesT, _tituloMenu;
        float _tTitulo, _durTitulo;
        readonly List<VisualElement> _blocoMembro = new();
        readonly List<VisualElement> _fotoMembro = new();
        readonly List<Label> _teclaMembro = new();
        readonly Quem[] _slotQuem = { Quem.Celestina, Quem.Lira, Quem.Hilda };
        VisualElement _fotoPrincipal, _botaoE, _botaoQ;
        AnelVida _anelE, _anelQ;
        Label _nomeE, _nomeQ, _teclaQ, _teclaE, _teclaInteracao, _legendaEsquiva, _legendaAtaque;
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
            Troca.Trocou += RefazerGrupo;
            RefazerGrupo();
            Controles.Mudou += AtualizarRotulos;
            AtualizarRotulos();
            MostrarLugar("Praça de Pedraluz");
            TalvezTelaInicial();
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
            _mapaEl = mapa;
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
            _horaT = Rotulo(linha, "09:00", 20, new Color(1f, 0.95f, 0.82f), nunito, true); Sombra(_horaT);

            // missão (abaixo do minimapa)
            var missao = Caixa(_raiz, 38, 248, null, null, 480, -1); _rastreador = missao;
            Linha(missao, 14); missao.style.alignItems = Align.FlexStart;
            // sombreado atrás do texto: na neve e no palácio claro as letras brancas sumiam
            missao.style.paddingLeft = 16; missao.style.paddingRight = 24; missao.style.paddingTop = 10; missao.style.paddingBottom = 14; Redondo(missao, 16);
            missao.style.backgroundImage = DegradeHorizontal(new Color(0.04f, 0.07f, 0.14f, 0.7f), new Color(0.04f, 0.07f, 0.14f, 0.34f));
            var marca = new Icone(Icone.Tipo.Losango, 22, Creme) { cheio = true };
            marca.style.marginTop = 4;
            missao.Add(marca);
            var mt = new VisualElement();
            _missaoT = Rotulo(mt, missaoTitulo, 23, Color.white, nunito, true); Sombra(_missaoT);
            _missaoD = Rotulo(mt, missaoTexto, 19, new Color(1, 1, 1, 0.92f), nunito, false); Sombra(_missaoD);
            _missaoD.style.whiteSpace = WhiteSpace.Normal;
            missao.Add(mt);
            // secundária acompanhada (embaixo da principal, em azul)
            _secBox = new VisualElement(); Linha(_secBox, 14); _secBox.style.alignItems = Align.FlexStart; _secBox.style.marginTop = 16; _secBox.style.display = DisplayStyle.None;
            var marca2 = new Icone(Icone.Tipo.Losango, 18, AzulSec) { cheio = true }; marca2.style.marginTop = 4; marca2.style.marginLeft = 2; marca2.style.marginRight = 2; _secBox.Add(marca2);
            var st = new VisualElement(); st.style.maxWidth = 400;
            _secT = Rotulo(st, "", 20, AzulSec, nunito, true); Sombra(_secT);
            _secD = Rotulo(st, "", 18, new Color(1, 1, 1, 0.88f), nunito, false); Sombra(_secD); _secD.style.whiteSpace = WhiteSpace.Normal;
            _secBox.Add(st); mt.Add(_secBox);

            // ícones do menu (canto de cima, direita)
            var menuIcones = Caixa(_raiz, null, 27, 45, null, -1, -1);
            Linha(menuIcones, 27);
            menuIcones.pickingMode = PickingMode.Position;
            var abaDoIcone = new Dictionary<Icone.Tipo, string> { { Icone.Tipo.Mapa, "Mapa" }, { Icone.Tipo.Missoes, "Missões" }, { Icone.Tipo.Estrela, "Habilidades" }, { Icone.Tipo.Bolsa, "Itens" }, { Icone.Tipo.Grupo, "Grupo" } };
            foreach (var t in new[] { Icone.Tipo.Mapa, Icone.Tipo.Missoes, Icone.Tipo.Estrela, Icone.Tipo.Bolsa, Icone.Tipo.Grupo })
            {
                var ic = SombraIcone(new Icone(t, 45));
                Clicavel(ic, () => Jogo.AbrirMenu(abaDoIcone[t]));
                menuIcones.Add(ic);
            }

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
            _fotoPrincipal = fotoD;

            // habilidades: E (classe) e Q (suprema), acima dos botões de ação
            var hab = Caixa(_raiz, null, null, 225, 190, -1, -1);
            Linha(hab, 27); hab.style.alignItems = Align.FlexEnd;
            _botaoE = BotaoHabilidade(hab, "E", 74, new Color(0.2f, 0.33f, 0.52f, 0.8f), out _anelE, out _nomeE, out _teclaE);
            _botaoQ = BotaoHabilidade(hab, "Q", 86, new Color(0.45f, 0.3f, 0.62f, 0.8f), out _anelQ, out _nomeQ, out _teclaQ);

            // botões de ação
            var acoes = Caixa(_raiz, null, null, 225, 51, -1, -1);
            Linha(acoes, 21); acoes.style.alignItems = Align.FlexEnd;
            var esquiva = Acao(Icone.Tipo.Rolar, 69, new Color(0.16f, 0.24f, 0.43f, 0.75f), "Botão direito", false);
            _legendaEsquiva = esquiva.Q<Label>();
            acoes.Add(esquiva);
            var ataque = Acao(Icone.Tipo.Espada, 90, new Color(0.84f, 0.6f, 0.25f), "Segurar: carregar", true);
            _legendaAtaque = ataque.Q<Label>();
            acoes.Add(ataque);

            // barra de vida
            var barra = Caixa(_raiz, 585, null, null, 39, 750, -1);   // centro da tela; acaba antes dos botões de ação
            Linha(barra, 15);
            _nivelT = Rotulo(barra, "Nv 4", 21, Color.white, nunito, true); Sombra(_nivelT);
            var trilho = new VisualElement();
            trilho.style.flexGrow = 1; trilho.style.height = 18; Redondo(trilho, 9);
            trilho.style.backgroundColor = new Color(0, 0, 0, 0.35f);
            _vidaBarra = new VisualElement();
            _vidaBarra.style.height = 18; Redondo(_vidaBarra, 9);
            _vidaBarra.style.backgroundColor = new Color(0.56f, 0.88f, 0.31f);
            trilho.Add(_vidaBarra);
            _vidaT = Rotulo(trilho, "148 / 200", 14, Color.white, nunito, true); Sombra(_vidaT);
            // ocupa a barra inteira e centraliza (antes ficava deslocado com a fonte nova)
            _vidaT.style.position = Position.Absolute; _vidaT.style.left = 0; _vidaT.style.right = 0; _vidaT.style.top = 0; _vidaT.style.bottom = 0;
            _vidaT.style.marginTop = 0; _vidaT.style.marginBottom = 0; _vidaT.style.paddingTop = 0; _vidaT.style.paddingBottom = 0;
            _vidaT.style.unityTextAlign = TextAnchor.MiddleCenter;
            barra.Add(trilho);
            _pocoesT = Rotulo(barra, "R  ·  0 poções", 19, new Color(0.75f, 1f, 0.75f), nunito, true); Sombra(_pocoesT);
            _pocoesT.style.minWidth = 112; _pocoesT.style.unityTextAlign = TextAnchor.MiddleLeft;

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
            _aviso = Caixa(_raiz, 0, 256, 0, null, -1, -1);   // entre o nome do lugar e os títulos
            _aviso.style.alignItems = Align.Center;
            _avisoT = Rotulo(_aviso, "", 40, OuroClaro, cinzel, true); Sombra(_avisoT);
            _avisoT.style.maxWidth = 860; _avisoT.style.whiteSpace = WhiteSpace.Normal; _avisoT.style.unityTextAlign = TextAnchor.UpperCenter;   // não passa por cima da missão, à esquerda
            _avisoT.style.unityTextOutlineColor = new Color(0.18f, 0.12f, 0.08f, 0.85f); _avisoT.style.unityTextOutlineWidth = 1.5f;
            _aviso.style.opacity = 0;

            // interação ("E  Falar")
            _interacao = Caixa(_raiz, 1130, 560, null, null, -1, -1);
            Linha(_interacao, 12);
            var tecla = Rotulo(_interacao, "F", 21, Ardosia, nunito, true);
            _teclaInteracao = tecla;
            tecla.style.minWidth = 38; tecla.style.paddingLeft = 6; tecla.style.paddingRight = 6;
            tecla.style.width = StyleKeyword.Auto; tecla.style.height = 38; Redondo(tecla, 8); tecla.style.backgroundColor = Creme; tecla.style.unityTextAlign = TextAnchor.MiddleCenter;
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
            _cartao = Caixa(_raiz, 84, 630, null, null, -1, -1);
            _cartao.style.paddingLeft = 36; _cartao.style.paddingRight = 160; _cartao.style.paddingTop = 12; _cartao.style.paddingBottom = 18; Redondo(_cartao, 18);
            _cartao.style.backgroundImage = DegradeHorizontal(new Color(0.03f, 0.05f, 0.1f, 0.62f), new Color(0.03f, 0.05f, 0.1f, 0f));
            _cartaoNome = Rotulo(_cartao, "", 64, Color.white, cinzel, true); Sombra(_cartaoNome);
            _cartaoApelido = Rotulo(_cartao, "", 26, OuroClaro, nunito, true); Sombra(_cartaoApelido);
            _cartao.style.opacity = 0;
            // título grande no meio (PRÓLOGO, Nível 5!...)
            _tituloT = Rotulo(_raiz, "", 72, Color.white, cinzel, true); Sombra(_tituloT);
            _tituloT.style.position = Position.Absolute; _tituloT.style.left = 0; _tituloT.style.right = 0; _tituloT.style.top = 340;
            _tituloT.style.paddingLeft = 470; _tituloT.style.paddingRight = 470; _tituloT.style.whiteSpace = WhiteSpace.Normal;
            _tituloT.style.unityTextAlign = TextAnchor.UpperCenter; _tituloT.style.opacity = 0; _tituloT.pickingMode = PickingMode.Ignore;
            // quadro de pergaminho (edital, tabela, carta)
            _quadro = new VisualElement(); _quadro.pickingMode = PickingMode.Ignore;
            _quadro.style.position = Position.Absolute; _quadro.style.left = 64; _quadro.style.top = 220; _quadro.style.width = 620; _quadro.style.rotate = new Rotate(new Angle(-1.6f, AngleUnit.Degree));   // à esquerda: quem fala fica à direita (CameraConversa)
            _quadro.style.backgroundColor = new Color(0.97f, 0.92f, 0.8f, 0.97f); Redondo(_quadro, 18); Borda(_quadro, 5, Ouro);
            _quadro.style.paddingLeft = 40; _quadro.style.paddingRight = 40; _quadro.style.paddingTop = 30; _quadro.style.paddingBottom = 36;
            _quadroT = Rotulo(_quadro, "", 34, new Color(0.35f, 0.24f, 0.16f), cinzel, true); _quadroT.style.unityTextAlign = TextAnchor.MiddleCenter; _quadroT.style.marginBottom = 14;
            _quadroLinhas = new VisualElement(); _quadro.Add(_quadroLinhas);
            _quadro.style.display = DisplayStyle.None; _raiz.Add(_quadro);
            // estrela do objetivo na tela
            _estrela = new VisualElement(); _estrela.pickingMode = PickingMode.Ignore; _estrela.style.position = Position.Absolute; _estrela.style.alignItems = Align.Center;
            _estrela.Add(SombraIcone(new Icone(Icone.Tipo.Estrela, 40, new Color(1f, 0.86f, 0.4f))));
            _estrelaDist = Rotulo(_estrela, "", 18, Color.white, nunito, true); Sombra(_estrelaDist);
            _raiz.Add(_estrela);
            _estrela2 = new VisualElement(); _estrela2.pickingMode = PickingMode.Ignore; _estrela2.style.position = Position.Absolute; _estrela2.style.alignItems = Align.Center; _estrela2.style.display = DisplayStyle.None;
            _estrela2.Add(SombraIcone(new Icone(Icone.Tipo.Losango, 30, AzulSec) { cheio = true }));
            _estrela2Dist = Rotulo(_estrela2, "", 16, Color.white, nunito, true); Sombra(_estrela2Dist);
            _raiz.Add(_estrela2);
            _estrelaMapa = new Icone(Icone.Tipo.Estrela, 22, new Color(1f, 0.86f, 0.4f));
            _estrelaMapa.style.position = Position.Absolute; _mapaEl?.Add(_estrelaMapa);
            // tela preta (portas, viagem, noite)
            _preto = new VisualElement(); _preto.pickingMode = PickingMode.Ignore;
            _preto.style.position = Position.Absolute; _preto.style.left = 0; _preto.style.top = 0; _preto.style.right = 0; _preto.style.bottom = 0;
            _preto.style.backgroundColor = Color.black; _preto.style.opacity = 0;
            // legenda das falas rápidas (embaixo, à esquerda da barra de vida)
            _legenda = Caixa(_raiz, 38, null, null, 146, -1, -1); _legenda.style.maxWidth = 780;
            _legenda.style.backgroundColor = new Color(0.04f, 0.06f, 0.12f, 0.5f); Redondo(_legenda, 16);
            _legenda.style.paddingLeft = 18; _legenda.style.paddingRight = 20; _legenda.style.paddingTop = 8; _legenda.style.paddingBottom = 10;
            _legendaNome = Rotulo(_legenda, "", 22, OuroClaro, cinzel, true); Sombra(_legendaNome);
            _legendaTexto = Rotulo(_legenda, "", 24, Color.white, nunito, true); Sombra(_legendaTexto);
            _legendaTexto.style.whiteSpace = WhiteSpace.Normal;
            _legenda.style.opacity = 0;
            _clarao = new VisualElement(); _clarao.pickingMode = PickingMode.Ignore;
            _clarao.style.position = Position.Absolute; _clarao.style.left = 0; _clarao.style.top = 0; _clarao.style.right = 0; _clarao.style.bottom = 0;
            _clarao.style.opacity = 0; _raiz.Add(_clarao);
            _fps = Rotulo(_raiz, "", 18, Color.white, nunito, true); Sombra(_fps);
            _fps.style.position = Position.Absolute; _fps.style.left = 8; _fps.style.top = 4; _fps.style.display = DisplayStyle.None;
            _raiz.Add(_preto);
            foreach (var c in _raiz.Children()) if (c != _fps && c != _preto && c != _quadro && c != _tituloT && c != _estrela && c != _estrela2 && c != _faixaCima && c != _faixaBaixo && c != _cartao && c != _chefeBox && c != _discursoBox && c != _clarao && c != _legenda && c != _numeros && c != _aviso && c != _alvoAnel && c != _interacao) _itensHud.Add(c);   // a dica de tecla fica: os minigames usam ela dentro da cena
            MontarMenu();
        }

        void Membro(VisualElement pai, Texture2D foto, Color fundo, float vida, string status, Color corStatus, Icone.Tipo? icone)
        {
            var l = new VisualElement(); Linha(l, 15); l.style.marginBottom = 21;
            l.pickingMode = PickingMode.Position;
            int slot = _blocoMembro.Count;
            Clicavel(l, () => { if (Troca.Atual && !Jogo.Pausado) Troca.Atual.TrocarPara(_slotQuem[slot]); });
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
            var num = Rotulo(bloco, "", 17, Ardosia, nunito, true);
            num.style.position = Position.Absolute; num.style.right = -2; num.style.bottom = -2;
            num.style.width = 30; num.style.height = 30; Redondo(num, 15); num.style.backgroundColor = Creme;
            num.style.unityTextAlign = TextAnchor.MiddleCenter;
            _teclaMembro.Add(num);
            _fotoMembro.Add(f);
            l.Add(bloco);
            pai.Add(l);
            _blocoMembro.Add(l);
        }

        VisualElement BotaoHabilidade(VisualElement pai, string tecla, float tam, Color fundo, out AnelVida anel, out Label nome, out Label letra)
        {
            var col = new VisualElement(); col.style.alignItems = Align.Center;
            var b = new VisualElement(); b.style.width = tam; b.style.height = tam; Redondo(b, tam / 2);
            b.style.backgroundColor = fundo; Borda(b, 3, new Color(1, 1, 1, 0.85f));
            b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
            letra = Rotulo(b, tecla, tam * 0.42f, Color.white, cinzel, true); Sombra(letra);
            anel = new AnelVida { espessura = 6, cor = new Color(1f, 0.9f, 0.55f), fundo = new Color(0, 0, 0, 0.3f) };
            anel.style.position = Position.Absolute; anel.style.left = -7; anel.style.top = -7; anel.style.width = tam + 14; anel.style.height = tam + 14;
            anel.Definir(1f);
            b.Add(anel);
            col.Add(b);
            nome = Rotulo(col, "", 16, Color.white, nunito, true); Sombra(nome); nome.style.marginTop = 8;
            pai.Add(col);
            return b;
        }

        /// <summary>Tab trocou de personagem: retrato grande, retratos do lado e botões E/Q.</summary>
        public void RefazerGrupo()
        {
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            var ativo = Troca.Ativo;
            if (_fotoPrincipal != null)
            {
                var f = fotos[(int)ativo];
                if (f) _fotoPrincipal.style.backgroundImage = new StyleBackground(f);
                _fotoPrincipal.style.backgroundColor = Troca.CorDe(ativo);
            }
            int k = 0;
            for (int i = 0; i < 4 && k < 3; i++)
            {
                if ((Quem)i == ativo) continue;
                _slotQuem[k] = (Quem)i;
                if (k < _fotoMembro.Count)
                {
                    var f = fotos[i];
                    if (f) _fotoMembro[k].style.backgroundImage = new StyleBackground(f);
                    _fotoMembro[k].style.backgroundColor = Troca.CorDe((Quem)i);
                    _teclaMembro[k].text = (i + 1).ToString();
                    _blocoMembro[k].style.display = Troca.NoGrupo((Quem)i) ? DisplayStyle.Flex : DisplayStyle.None;
                }
                k++;
            }
        }

        public void StatusMembro(Quem q, string status, float vida)
        {
            for (int k = 0; k < 3 && k < _statusMembro.Count; k++)
                if (_slotQuem[k] == q) { _statusMembro[k].text = status; _anelMembro[k].Definir(vida); }
        }

        void AtualizarHabilidades()
        {
            if (_botaoE == null) return;
            var q = Troca.Ativo;
            float pe = Habilidades.ProntidaoE(q), pq = Habilidades.ProntidaoQ(q);
            _anelE.Definir(pe); _anelQ.Definir(pq);
            _botaoE.style.opacity = pe >= 1f ? 1f : 0.55f;
            _botaoQ.style.opacity = pq >= 1f ? 1f : 0.55f;
            float pulso = pq >= 1f ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
            _botaoQ.style.scale = new Scale(new Vector3(pulso, pulso, 1));
            _anelQ.cor = pq >= 1f ? new Color(1f, 0.82f, 0.35f) : Troca.CorDe(q);
            var f = Troca.Fichas[(int)q];
            int segundos = f.recargaE > 0f ? Mathf.CeilToInt(f.recargaE) : 0; string nomeE = Habilidades.NomeE(q);
            if (_mudouE.Mudou(segundos * 8 + (int)q) || _nomeEAntes != nomeE) { _nomeEAntes = nomeE; _nomeE.text = segundos > 0 ? $"{nomeE} · {segundos}s" : nomeE; }
            if (_mudouQ.Mudou((q == Quem.Lira ? (pq >= 1f ? 1 : 0) : Mathf.FloorToInt(f.energia)) * 8 + (int)q))
                _nomeQ.text = q == Quem.Lira ? (pq >= 1f ? "Cataclisma · 1x/dia" : "Muda até descansar") : $"{Habilidades.NOME_Q[(int)q]} · {Mathf.FloorToInt(f.energia)}%";
        }

        /// <summary>Lembra o último número mostrado: a tela passa aqui 100 vezes por segundo e só vale montar o texto de novo quando ele muda.</summary>
        struct Visto { int _n; bool _tem; public bool Mudou(int n) { if (_tem && n == _n) return false; _n = n; _tem = true; return true; } }
        Visto _mudouE, _mudouQ, _mudouPocoes, _mudouNivel, _mudouEstrela, _mudouEstrela2; string _nomeEAntes;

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
            l.style.unityTextOutlineColor = new Color(0.05f, 0.06f, 0.1f, 0.85f); l.style.unityTextOutlineWidth = 0.9f;   // legível também na neve e no trigo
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
            barra.style.height = 96; barra.style.flexShrink = 0; barra.style.paddingLeft = 42; barra.style.paddingRight = 42;
            barra.style.backgroundColor = new Color(0.08f, 0.1f, 0.17f, 0.92f);
            barra.Add(new Icone(Icone.Tipo.Grupo, 48, Ouro));
            _tituloMenu = Rotulo(barra, "Menu / Grupo", 30, new Color(0.91f, 0.85f, 0.71f), cinzel, true);
            var esp = new VisualElement(); esp.style.flexGrow = 1; barra.Add(esp);
            barra.Add(new Icone(Icone.Tipo.Moeda, 30));
            _moedasMenu = Rotulo(barra, "1.250", 24, Creme, nunito, true);
            var fechar = new Button(() => Jogo.FecharMenu()) { focusable = false };
            fechar.text = ""; fechar.style.width = 66; fechar.style.height = 66; Redondo(fechar, 33);
            fechar.style.backgroundColor = Creme; Borda(fechar, 4, Ardosia); fechar.style.marginLeft = 27;
            fechar.style.alignItems = Align.Center; fechar.style.justifyContent = Justify.Center;
            fechar.Add(new Icone(Icone.Tipo.Fechar, 30, Ardosia) { traco = 3.5f });
            barra.Add(fechar);
            _menu.Add(barra);

            var corpo = new VisualElement(); corpo.style.flexDirection = FlexDirection.Row; corpo.style.flexGrow = 1;
            corpo.style.paddingLeft = 105; corpo.style.paddingTop = 60; corpo.style.paddingRight = 84; corpo.style.minHeight = 0;
            var abas = new VisualElement(); abas.style.width = 390;
            string[] nomes = { "Grupo", "Habilidades", "Equipamento", "Itens", "Mapa", "Missões", "Opções" };
            _paineis = new VisualElement(); _paineis.style.flexGrow = 1;
            for (int i = 0; i < nomes.Length; i++)
            {
                string nome = nomes[i];
                var a = new VisualElement(); Linha(a, 21); a.style.marginBottom = 30;
                var marca = new Icone(Icone.Tipo.Losango, 12, Creme) { cheio = true };
                a.Add(marca);
                var t = Rotulo(a, nome, 33, new Color(0.95f, 0.93f, 0.86f), cinzel, true);
                Sombra(t);
                Clicavel(a, () => MostrarAba(nome));
                a.RegisterCallback<PointerEnterEvent>(_ => { if (_abaAtual != nome) t.style.color = OuroClaro; });
                a.RegisterCallback<PointerLeaveEvent>(_ => { if (_abaAtual != nome) t.style.color = new Color(0.95f, 0.93f, 0.86f); });
                _abas[nome] = (t, marca);
                abas.Add(a);
            }
            corpo.Add(abas);

            var cartoes = new VisualElement(); cartoes.style.flexDirection = FlexDirection.Row; cartoes.style.flexGrow = 1;
            _painel["Grupo"] = cartoes;
            _painel["Habilidades"] = new VisualElement();
            _painel["Itens"] = new VisualElement();
            _painel["Equipamento"] = new VisualElement();
            _painel["Mapa"] = PainelMapa();
            _painel["Missões"] = new VisualElement();
            _painel["Opções"] = PainelOpcoes();
            foreach (var p in _painel.Values) { p.style.display = DisplayStyle.None; _paineis.Add(p); }
            corpo.Add(_paineis);
            _menu.Add(corpo);
            _dicaMenu = Rotulo(_menu, "", 18, OuroClaro, nunito, true); Sombra(_dicaMenu);
            _dicaMenu.style.position = Position.Absolute; _dicaMenu.style.left = 105; _dicaMenu.style.bottom = 26; _dicaMenu.pickingMode = PickingMode.Ignore;
            _menu.style.display = DisplayStyle.None;
            _raiz.Add(_menu);
        }

        static readonly string[] SOBRE = { "Espada, esquiva perfeita e muita sorte. Aprende as classes.", "Cura e revive. Cobra cada uma.", "Cataclisma Estelar 1x por dia. Depois, só mímica.", "O ronco puxa os inimigos para ela." };

        /// <summary>Quem está no grupo, com nível, vida, suprema e habilidades de agora.</summary>
        void PreencherGrupo()
        {
            var p = _painel["Grupo"]; p.Clear();
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            string[] papel = { Habilidades.ClasseAtual.nome, "Curandeira", "Maga", "Tanque" };
            for (int i = 0; i < 4; i++) Cartao(p, (Quem)i, fotos[i], papel[i] + (Controles.Atual == Controles.Dispositivo.Teclado ? " · tecla " + (i + 1) : ""));
        }

        void Cartao(VisualElement pai, Quem q, Texture2D foto, string papel)
        {
            int i = (int)q; bool noGrupo = Troca.NoGrupo(q), destaque = q == Troca.Ativo;
            string nome = noGrupo ? Troca.NOMES[i] : "???", nivel = noGrupo ? "Nv " + Jogo.Nivel : "";
            float vida = noGrupo ? Mathf.Clamp01(Troca.Vida01(q)) : 0f, vidaMax = Troca.VidaMaxDe(q);
            var c = new VisualElement();
            c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.marginRight = 27; c.style.height = 730;
            Redondo(c, 27); c.style.backgroundColor = Creme; c.style.overflow = Overflow.Hidden;
            if (destaque) Borda(c, 5, Ouro);
            if (!noGrupo) c.style.opacity = 0.45f;
            var img = new VisualElement(); img.style.height = 390; img.style.flexShrink = 0;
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
            if (!noGrupo) Rotulo(info, "Ainda não entrou no grupo", 18, Ardosia, nunito, true);
            else
            {
                var cinza = new Color(0.36f, 0.38f, 0.46f); var ci = new System.Globalization.CultureInfo("pt-BR");
                void Linha2(string a, string b)
                {
                    var l = new VisualElement(); l.style.flexDirection = FlexDirection.Row; l.style.justifyContent = Justify.SpaceBetween; l.style.marginTop = 2;
                    Rotulo(l, a, 17, cinza, nunito, true); Rotulo(l, b, 17, Ardosia, nunito, true); info.Add(l);
                }
                Linha2("Vida", $"{(vida * vidaMax).ToString("0", ci)} / {vidaMax.ToString("0", ci)}");
                float pq = Habilidades.ProntidaoQ(q);
                Linha2("Suprema", q == Quem.Lira ? (pq >= 1f ? "pronta (1x por dia)" : "só depois de descansar") : pq >= 1f ? "pronta" : $"{Mathf.FloorToInt(pq * 100f)}%");
                Linha2("E · " + Habilidades.NomeE(q), "Nv " + Habilidades.NivelE(q));
                Linha2("Q · " + Habilidades.NOME_Q[i], "Nv " + Habilidades.NivelQ(q));
                var tx = Rotulo(info, SOBRE[i], 17, cinza, nunito, false); tx.style.whiteSpace = WhiteSpace.Normal; tx.style.marginTop = 10;
            }
            c.Add(info);
            pai.Add(c);
        }

        readonly Dictionary<string, VisualElement> _painel = new();
        readonly Dictionary<string, (Label texto, Icone marca)> _abas = new();
        VisualElement _paineis;
        string _abaAtual = "";
        public string AbaAtual => _menu != null && _menu.style.display == DisplayStyle.Flex ? _abaAtual : "";

        public void MostrarMenu(bool sim, string aba = null)
        {
            _menu.style.display = sim ? DisplayStyle.Flex : DisplayStyle.None;
            if (sim) { MostrarAba(aba ?? (_abaAtual == "" ? "Grupo" : _abaAtual)); MarcarAba(); } else Marcar(null);
        }

        public void MostrarAba(string nome)
        {
            if (!_painel.ContainsKey(nome)) return;
            _abaAtual = nome;
            if (_tituloMenu != null) _tituloMenu.text = "Menu / " + nome;
            if (nome == "Grupo") PreencherGrupo();
            if (nome == "Missões") PreencherMissoes();
            if (nome == "Itens") PreencherItens();
            if (nome == "Habilidades") PreencherHabilidades();
            if (nome == "Mapa") PreencherMapa(true);
            if (nome == "Equipamento") PreencherEquipamento();
            if (nome == "Opções" && _linhaPausa != null) BotoesDaPausa(_linhaPausa);
            foreach (var kv in _painel) kv.Value.style.display = kv.Key == nome ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var kv in _abas)
            {
                bool sel = kv.Key == nome;
                kv.Value.texto.style.fontSize = sel ? 42 : 33;
                kv.Value.texto.style.color = sel ? Color.white : new Color(0.95f, 0.93f, 0.86f);
                kv.Value.marca.cheio = !sel;
                kv.Value.marca.style.width = kv.Value.marca.style.height = sel ? 18 : 12;
                kv.Value.marca.MarkDirtyRepaint();
            }

            Som.Tocar("clique", 0.6f);
        }

        /// <summary>Faz um elemento responder ao clique do mouse (com mãozinha de hover).</summary>
        static void Clicavel(VisualElement e, System.Action acao)
        {
            e.pickingMode = PickingMode.Position; e.AddToClassList(CLICAVEL);
            e.RegisterCallback<ClickEvent>(ev => { acao(); ev.StopPropagation(); });
            e.RegisterCallback<PointerEnterEvent>(_ => e.style.scale = new Scale(new Vector3(1.06f, 1.06f, 1)));
            e.RegisterCallback<PointerLeaveEvent>(_ => e.style.scale = new Scale(Vector3.one));
        }

        VisualElement PainelOpcoes()
        {
            var c = new VisualElement();
            c.style.flexGrow = 1; c.style.paddingLeft = 40; c.style.paddingTop = 10; c.style.maxWidth = 1000;
            var t = Rotulo(c, "Opções", 40, Color.white, cinzel, true); Sombra(t);
            var cam = Dario.Atual ? Dario.Atual.cam : null;
            Deslizar(c, "Sensibilidade do mouse", 0.02f, 0.3f, PlayerPrefs.GetFloat("Heroi.Sens", cam ? cam.sensMouse : 0.11f), v =>
            { if (Dario.Atual && Dario.Atual.cam) Dario.Atual.cam.sensMouse = v; PlayerPrefs.SetFloat("Heroi.Sens", v); });
            Deslizar(c, "Volume da música", 0f, 1f, PlayerPrefs.GetFloat("Heroi.Musica", Musica.Atual ? Musica.Atual.volume : 0.45f), v =>
            { if (Musica.Atual) Musica.Atual.volume = v; PlayerPrefs.SetFloat("Heroi.Musica", v); });
            Deslizar(c, "Volume dos efeitos", 0f, 1f, PlayerPrefs.GetFloat("Heroi.Efeitos", Som.Atual ? Som.Atual.volume : 0.8f), v =>
            { if (Som.Atual) Som.Atual.volume = v; PlayerPrefs.SetFloat("Heroi.Efeitos", v); });
            Deslizar(c, "Volume das vozes", 0f, 1f, PlayerPrefs.GetFloat("Heroi.Vozes", Voz.Atual ? Voz.Atual.volume : 1f), v =>
            { if (Voz.Atual) Voz.Atual.volume = v; PlayerPrefs.SetFloat("Heroi.Vozes", v); });
            // suprema do grupo: por padrão só o jogador usa
            var linhaQ = new VisualElement(); linhaQ.style.flexDirection = FlexDirection.Row; linhaQ.style.alignItems = Align.Center; linhaQ.style.marginTop = 14;
            var rq = Rotulo(linhaQ, "Grupo usa a suprema sozinho", 22, new Color(0.95f, 0.93f, 0.86f), nunito, true); rq.style.width = 360;
            VisualElement bq = null;
            bq = BotaoTexto(Grupo.SupremaAutomatica ? "Ligado" : "Desligado", Grupo.SupremaAutomatica ? Ouro : new Color(Creme.r, Creme.g, Creme.b, 0.6f), () =>
            {
                Grupo.SupremaAutomatica = !Grupo.SupremaAutomatica;
                if (bq is TextElement te) te.text = Grupo.SupremaAutomatica ? "Ligado" : "Desligado";
                bq.style.backgroundColor = Grupo.SupremaAutomatica ? Ouro : new Color(Creme.r, Creme.g, Creme.b, 0.6f);
            });
            bq.style.height = 44;
            linhaQ.Add(bq);
            c.Add(linhaQ);
            var lg = Rotulo(c, "Gráficos", 24, new Color(0.95f, 0.93f, 0.86f), nunito, true); lg.style.marginTop = 26;
            var linhaG = new VisualElement(); linhaG.style.flexDirection = FlexDirection.Row; linhaG.style.marginTop = 8;
            var botoesG = new List<VisualElement>();
            for (int i = 0; i < Graficos.NOMES.Length; i++)
            {
                int k = i;
                var b = BotaoTexto(Graficos.NOMES[i], Creme, () => { Graficos.Atual?.Aplicar(k); MarcarG(); });
                b.style.height = 48; botoesG.Add(b); linhaG.Add(b);
            }
            void MarcarG() { for (int i = 0; i < botoesG.Count; i++) botoesG[i].style.backgroundColor = i == Graficos.Nivel ? Ouro : new Color(Creme.r, Creme.g, Creme.b, 0.6f); }
            MarcarG();
            c.Add(linhaG);
            // tela cheia / janela e limite de quadros
            var linhaT = new VisualElement(); linhaT.style.flexDirection = FlexDirection.Row; linhaT.style.alignItems = Align.Center; linhaT.style.marginTop = 18;
            var bt = BotaoTexto(Graficos.TelaCheia ? "Tela cheia" : "Janela", Creme, null);
            ((Button)bt).clicked += () => { bool cheia = !Graficos.TelaCheia; Graficos.TelaCheia = cheia; ((Button)bt).text = cheia ? "Tela cheia" : "Janela"; };
            bt.style.height = 48; linhaT.Add(bt);
            var bf = BotaoTexto(Graficos.LIMITES[Graficos.Limite], Creme, null);
            ((Button)bf).clicked += () => { Graficos.Limite = (Graficos.Limite + 1) % Graficos.LIMITES.Length; ((Button)bf).text = Graficos.LIMITES[Graficos.Limite]; };
            bf.style.height = 48; linhaT.Add(bf);
            c.Add(linhaT);
            var dica = Rotulo(c, "Dica: segure Alt durante o jogo para soltar o mouse e clicar nos ícones da tela. R bebe uma poção, M abre o mapa e F3 mostra o FPS. Com controle: ↑ poção, Y/△ interagir, LB/L1 troca de herói.", 20, OuroClaro, nunito, false);
            dica.style.marginTop = 18; dica.style.whiteSpace = WhiteSpace.Normal;
            var linha = new VisualElement(); linha.style.flexDirection = FlexDirection.Row; linha.style.marginTop = 24;
            linha.style.alignItems = Align.Center;
            if (NaTelaInicial) linha.Add(BotaoTexto("Voltar", Ouro, MenuInicial));
            else { _linhaPausa = linha; BotoesDaPausa(linha); }
            c.Add(linha);
            return c;
        }

        void BotoesDaPausa(VisualElement linha)
        {
            linha.Clear();
            linha.Add(BotaoTexto("Voltar ao jogo", Ouro, () => Jogo.FecharMenu()));
            linha.Add(BotaoTexto("Recomeçar história", new Color(0.75f, 0.7f, 0.85f), () =>
            {
                linha.Clear();
                var p = Rotulo(linha, "Apagar todo o progresso e começar do zero?", 24, Color.white, nunito, true); Sombra(p); p.style.marginRight = 24;
                linha.Add(BotaoTexto("Não, voltar", Ouro, () => BotoesDaPausa(linha)));
                linha.Add(BotaoTexto("Sim, apagar", new Color(0.85f, 0.45f, 0.4f), ComecarDoZero));
            }));
            linha.Add(BotaoTexto("Sair do jogo", new Color(0.75f, 0.35f, 0.35f), SairDoJogo));
        }

        static void ComecarDoZero()
        {
            Progresso.ApagarSave();
            TituloPassou = true; NaTelaInicial = false;
            Time.timeScale = 1f; Jogo.Pausado = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        static void SairDoJogo()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Deslizar(VisualElement pai, string nome, float min, float max, float valor, System.Action<float> mudou)
        {
            var l = Rotulo(pai, nome, 24, new Color(0.95f, 0.93f, 0.86f), nunito, true); l.style.marginTop = 16;
            var sl = new Slider(min, max) { value = valor, focusable = false };
            sl.style.marginTop = 2; sl.style.height = 30;
            sl.RegisterValueChangedCallback(ev => mudou(ev.newValue));
            mudou(valor);
            pai.Add(sl);
        }

        /// <summary>Barra de rolagem fina e dourada no lugar da cinza padrão.</summary>
        static void EstiloRolagem(ScrollView sv)
        {
            var b = sv.verticalScroller; b.style.width = 12; b.style.minWidth = 12; b.style.borderLeftWidth = 0; b.style.marginLeft = 8; b.style.backgroundColor = Color.clear;
            b.lowButton.style.display = DisplayStyle.None; b.highButton.style.display = DisplayStyle.None;
            var s = b.slider; s.style.marginTop = 0; s.style.marginBottom = 0; s.style.width = 12; s.style.minWidth = 12;
            var trilho = s.Q(className: "unity-base-slider__tracker"); if (trilho != null) { trilho.style.backgroundColor = new Color(0f, 0f, 0f, 0.28f); Borda(trilho, 0, Color.clear); Redondo(trilho, 6); trilho.style.width = 10; }
            var pega = s.Q(className: "unity-base-slider__dragger"); if (pega != null) { pega.style.backgroundColor = Ouro; Borda(pega, 0, Color.clear); Redondo(pega, 5); pega.style.width = 10; pega.style.left = 0; }
            var beira = s.Q(className: "unity-base-slider__dragger-border"); if (beira != null) beira.style.display = DisplayStyle.None;
        }

        VisualElement BotaoTexto(string texto, Color cor, System.Action acao)
        {
            var b = new Button(acao) { text = texto, focusable = false };
            b.style.height = 60; b.style.paddingLeft = 36; b.style.paddingRight = 36; b.style.marginRight = 24;
            Redondo(b, 30); b.style.backgroundColor = cor; Borda(b, 3, Creme);
            b.style.color = Ardosia; b.style.fontSize = 24; b.style.unityFontStyleAndWeight = FontStyle.Bold;
            if (nunito) b.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(nunito));
            return b;
        }

        /// <summary>O ponteiro está em cima de algo clicável da interface?</summary>
        public bool SobreInterface(Vector2 telaPx)
        {
            var doc = GetComponent<UIDocument>();
            if (doc == null || doc.rootVisualElement?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(doc.rootVisualElement.panel, new Vector2(telaPx.x, Screen.height - telaPx.y));
            var e = doc.rootVisualElement.panel.Pick(p);
            return e != null && e != doc.rootVisualElement && e != _raiz;
        }

        // ------------------------------------------------------------------ API para o jogo

        void OnDestroy() { Jogo.MoedasMudaram -= AtualizarMoedas; Troca.Trocou -= RefazerGrupo; Controles.Mudou -= AtualizarRotulos; }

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

        // ------------------------------------------------------------------ cenas de história

        public void Titulo(string texto, Color cor, float tam, float dur)
        {
            _tituloT.text = texto; _tituloT.style.color = cor; _tituloT.style.fontSize = tam;
            _tTitulo = dur + 0.6f; _durTitulo = dur + 0.6f;
        }

        public void Quadro(string titulo, params string[] linhas)
        {
            _quadroT.text = titulo; _quadroT.style.display = string.IsNullOrEmpty(titulo) ? DisplayStyle.None : DisplayStyle.Flex;
            _quadroLinhas.Clear();
            foreach (var l in linhas)
            {
                var t = Rotulo(_quadroLinhas, l, 26, new Color(0.3f, 0.22f, 0.15f), nunito, true);
                t.style.whiteSpace = WhiteSpace.Normal; t.style.marginBottom = 6;
            }
            _quadro.style.display = DisplayStyle.Flex;
        }

        public void FecharQuadro() => _quadro.style.display = DisplayStyle.None;

        /// <summary>Escurece (1) ou clareia (0) a tela em "dur" segundos.</summary>
        public System.Collections.IEnumerator Escurecer(float alvo, float dur)
        {
            // clareando depois de uma viagem (porta, estátua ou cena): espera o lugar novo ficar pronto
            if (alvo <= 0f && Viajar.Viajou) yield return Viajar.EsperarEstabilizar();
            float ini = _preto.resolvedStyle.opacity;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { _preto.style.opacity = Mathf.Lerp(ini, alvo, t / dur); yield return null; }
            _preto.style.opacity = alvo;
        }

        public void MembroVisivel(int i, bool sim) => RefazerGrupo();

        void PreencherMissoes()
        {
            var painel = _painel["Missões"]; var antes = painel.Q<ScrollView>(); var onde = antes != null ? antes.scrollOffset : Vector2.zero; painel.Clear();
            painel.style.flexGrow = 1; painel.style.paddingLeft = 40; painel.style.paddingTop = 10;
            var t = Rotulo(painel, "Diário de missões", 40, Color.white, cinzel, true); Sombra(t);
            var c = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; c.style.flexGrow = 1; c.style.maxWidth = 1060; EstiloRolagem(c); painel.Add(c);
            c.schedule.Execute(() => c.scrollOffset = onde).ExecuteLater(20);
            if (Progresso.Missoes.Count == 0) Rotulo(c, "Nenhuma missão ainda.", 24, Creme, nunito, false);
            var lista = new List<Progresso.Missao>(Progresso.Missoes);
            lista.Sort((a, b) => (a.feita ? 1 : 0).CompareTo(b.feita ? 1 : 0) * 10 + (b.principal ? 1 : 0).CompareTo(a.principal ? 1 : 0));
            foreach (var m in lista)
            {
                var b = new VisualElement(); b.style.marginTop = 18; b.style.paddingLeft = 22; b.style.paddingTop = 12; b.style.paddingBottom = 12; b.style.paddingRight = 22;
                Redondo(b, 16); b.style.backgroundColor = new Color(0.08f, 0.1f, 0.17f, m.feita ? 0.35f : 0.7f); b.style.maxWidth = 1000;
                if (m.principal && !m.feita) Borda(b, 3, Ouro);
                var tt = Rotulo(b, (m.principal ? "★ " : "• ") + m.titulo + (m.feita ? "  (concluída)" : ""), 26, m.feita ? new Color(0.7f, 0.7f, 0.7f) : Color.white, nunito, true);
                var dd = Rotulo(b, m.texto, 21, m.feita ? new Color(0.6f, 0.6f, 0.6f) : Creme, nunito, false); dd.style.whiteSpace = WhiteSpace.Normal;
                if (!m.principal && !m.feita)
                {
                    // clicar numa secundária faz a tela acompanhar ela
                    bool segue = Progresso.SecundariaId == m.id; string id = m.id;
                    if (segue) Borda(b, 3, AzulSec);
                    var ac = Rotulo(b, segue ? "Acompanhando na tela" : "Clique para acompanhar na tela", 17, segue ? AzulSec : new Color(1, 1, 1, 0.55f), nunito, true); ac.style.marginTop = 6;
                    b.pickingMode = PickingMode.Position; var fundo = b.style.backgroundColor;
                    b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = new Color(0.16f, 0.2f, 0.3f, 0.85f)); b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = fundo);
                    b.RegisterCallback<ClickEvent>(ev => { Progresso.SecundariaId = segue ? "" : id; Som.Tocar("clique", 0.6f); ev.StopPropagation(); PreencherMissoes(); });
                }
                c.Add(b);
            }
        }

        // ------------------------------------------------------------------ aba Habilidades (árvore de cada um)

        void PreencherHabilidades()
        {
            var p = _painel["Habilidades"];
            p.Clear();
            p.style.flexGrow = 1;
            var topo = new VisualElement(); Linha(topo, 18); topo.style.marginBottom = 18;
            var t = Rotulo(topo, "Habilidades", 40, Color.white, cinzel, true); Sombra(t);
            var pts = Rotulo(topo, $"{Habilidades.Pontos} pontos", 24, new Color(0.24f, 0.18f, 0.1f), nunito, true);
            pts.style.backgroundColor = OuroClaro; pts.style.paddingLeft = 16; pts.style.paddingRight = 16; pts.style.paddingTop = 4; pts.style.paddingBottom = 4; Redondo(pts, 16);
            var dica = Rotulo(topo, "Tab troca  ·  E habilidade  ·  Q suprema  ·  2 pontos por nível + materiais da mochila", 19, new Color(0.95f, 0.93f, 0.86f), nunito, false);
            dica.style.marginLeft = 12;
            p.Add(topo);

            var cols = new VisualElement(); cols.style.flexDirection = FlexDirection.Row; cols.style.flexGrow = 1;
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                var c = new VisualElement();
                c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.marginRight = 21; Redondo(c, 24);
                c.style.backgroundColor = Creme; c.style.paddingLeft = 18; c.style.paddingRight = 18; c.style.paddingTop = 14; c.style.paddingBottom = 14;
                if (q == Troca.Ativo) Borda(c, 4, Ouro);
                if (!Troca.NoGrupo(q)) c.style.opacity = 0.45f;
                var cab = new VisualElement(); Linha(cab, 12);
                cab.Add(Retrato(fotos[i], 58, Troca.CorDe(q)));
                Rotulo(cab, Troca.NOMES[i], 30, Ardosia, cinzel, true);
                c.Add(cab);

                LinhaHab(c, q, "E", Habilidades.NomeE(q), Habilidades.TEXTO_E[i], Habilidades.NivelE(q), () => { Habilidades.Melhorar(q, "E"); PreencherHabilidades(); });
                LinhaHab(c, q, "Q", Habilidades.NOME_Q[i], Habilidades.TEXTO_Q[i], Habilidades.NivelQ(q), () => { Habilidades.Melhorar(q, "Q"); PreencherHabilidades(); });
                if (!Habilidades.Ascendido(q))
                {
                    bool tem = Mochila.Tem("pedra_ascensao", 1);
                    var asc = Rotulo(c, tem ? "Ascender (1 Pedra de Ascensão) · libera Nv 4 e 5" : "Ascensão: precisa de Pedra de Ascensão (baús esplêndidos)", 14, tem ? Color.white : new Color(0.45f, 0.42f, 0.4f), nunito, true);
                    asc.style.whiteSpace = WhiteSpace.Normal; asc.style.marginTop = 10; asc.style.alignSelf = Align.FlexStart;
                    if (tem) { asc.style.paddingLeft = 12; asc.style.paddingRight = 12; asc.style.paddingTop = 3; asc.style.paddingBottom = 3; Redondo(asc, 12); asc.style.backgroundColor = new Color(0.85f, 0.6f, 0.2f); Clicavel(asc, () => { Habilidades.Ascender(q); PreencherHabilidades(); }); }
                }

                if (q == Quem.Dario)
                {
                    var tc = Rotulo(c, "Classes (a E do Dario)", 19, new Color(0.6f, 0.48f, 0.23f), nunito, true); tc.style.marginTop = 10;
                    foreach (var cl in Habilidades.CLASSES)
                    {
                        var l = new VisualElement(); Linha(l, 8); l.style.marginTop = 5;
                        var nm = Rotulo(l, $"{cl.nome}: {cl.habilidade}", 15, Ardosia, nunito, true); nm.style.flexGrow = 1; nm.style.flexShrink = 1; nm.style.whiteSpace = WhiteSpace.Normal;
                        string id = cl.id;
                        bool lib = Habilidades.ClasseLiberada(id), eq = Habilidades.ClasseEquipada == id;
                        var b = Rotulo(l, eq ? "Equipada" : lib ? "Equipar" : "Liberar (1)", 14, eq ? Ardosia : Color.white, nunito, true); b.style.flexShrink = 0;
                        b.style.paddingLeft = 10; b.style.paddingRight = 10; b.style.paddingTop = 3; b.style.paddingBottom = 3; Redondo(b, 12);
                        b.style.backgroundColor = eq ? OuroClaro : lib ? new Color(0.3f, 0.45f, 0.62f) : new Color(0.45f, 0.3f, 0.62f);
                        b.tooltip = cl.texto;
                        if (!eq) Clicavel(b, () => { if (Habilidades.ClasseLiberada(id)) Habilidades.EquiparClasse(id); else Habilidades.LiberarClasse(id); Som.Tocar("clique", 0.6f); PreencherHabilidades(); });
                        c.Add(l);
                    }
                }
                cols.Add(c);
            }
            p.Add(cols);
        }

        void LinhaHab(VisualElement pai, Quem quem, string tecla, string nome, string texto, int nivel, System.Action melhorar)
        {
            var bloco = new VisualElement(); bloco.style.marginTop = 14;
            var l = new VisualElement(); Linha(l, 10);
            var k = Rotulo(l, tecla, 18, Color.white, cinzel, true);
            k.style.width = 32; k.style.height = 32; Redondo(k, 16); k.style.unityTextAlign = TextAnchor.MiddleCenter;
            k.style.backgroundColor = tecla == "E" ? new Color(0.2f, 0.33f, 0.52f) : new Color(0.45f, 0.3f, 0.62f);
            var n = Rotulo(l, nome, 19, Ardosia, nunito, true); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.whiteSpace = WhiteSpace.Normal;
            int max = Habilidades.NivelMax(quem);
            Rotulo(l, $"Nv {nivel}/{max}", 18, new Color(0.75f, 0.55f, 0.15f), nunito, true);
            bloco.Add(l);
            var d = Rotulo(bloco, texto, 16, new Color(0.35f, 0.37f, 0.45f), nunito, false); d.style.whiteSpace = WhiteSpace.Normal; d.style.marginTop = 4;
            if (nivel < max)
            {
                var custo = Habilidades.Custo(quem, nivel + 1);
                bool temMat = Mochila.TemTudo(custo);
                var cm = Rotulo(bloco, "Custo: " + Mochila.Texto(custo), 13, temMat ? new Color(0.3f, 0.5f, 0.3f) : new Color(0.7f, 0.35f, 0.3f), nunito, true);
                cm.style.whiteSpace = WhiteSpace.Normal; cm.style.marginTop = 4;
                var b = Rotulo(bloco, "Melhorar (1 ponto + materiais)", 15, Color.white, nunito, true);
                b.style.alignSelf = Align.FlexStart; b.style.marginTop = 6;
                b.style.paddingLeft = 12; b.style.paddingRight = 12; b.style.paddingTop = 3; b.style.paddingBottom = 3; Redondo(b, 12);
                b.style.backgroundColor = Habilidades.Pontos > 0 && temMat ? new Color(0.36f, 0.6f, 0.3f) : new Color(0.55f, 0.55f, 0.6f);
                Clicavel(b, melhorar);
            }
            pai.Add(bloco);
        }

        void PreencherItens()
        {
            var c = _painel["Itens"]; c.Clear();
            c.style.flexGrow = 1;
            var topo = new VisualElement(); Linha(topo, 18);
            var t = Rotulo(topo, "Mochila", 40, Color.white, cinzel, true); Sombra(t);
            var ci = new System.Globalization.CultureInfo("pt-BR");
            var resumo = Rotulo(topo, $"{Jogo.Moedas.ToString("#,0", ci)} moedas  ·  {Progresso.Pocoes} poções de cura ({Controles.Rotulo("Pocao")})  ·  Nível {Jogo.Nivel} ({Jogo.Xp}/{Progresso.XpParaSubir(Jogo.Nivel)} XP)", 20, Creme, nunito, true);
            Sombra(resumo);
            c.Add(topo);

            var corpo = new VisualElement(); corpo.style.flexDirection = FlexDirection.Row; corpo.style.flexGrow = 1; corpo.style.marginTop = 12;
            // grade de itens
            var grade = new VisualElement(); grade.style.flexDirection = FlexDirection.Row; grade.style.flexWrap = Wrap.Wrap;
            grade.style.width = 760; grade.style.alignContent = Align.FlexStart;
            // detalhe do item escolhido
            var det = new VisualElement(); det.style.flexGrow = 1; det.style.marginLeft = 20; det.style.maxWidth = 520;
            det.style.backgroundColor = Creme; Redondo(det, 22); det.style.paddingLeft = 20; det.style.paddingRight = 20; det.style.paddingTop = 16; det.style.paddingBottom = 16;
            det.style.alignSelf = Align.FlexStart;

            void Detalhe(Mochila.Item it)
            {
                det.Clear();
                if (it == null) { Rotulo(det, "Mochila vazia por enquanto. Colha plantas (" + Controles.Rotulo("Interagir") + ") e abra baús pelo mundo!", 20, Ardosia, nunito, true).style.whiteSpace = WhiteSpace.Normal; return; }
                var cab = new VisualElement(); Linha(cab, 12);
                cab.Add(new Icone(Mochila.Desenho(it.id), 44, it.cor));
                Rotulo(cab, it.nome, 28, Ardosia, cinzel, true);
                det.Add(cab);
                Rotulo(det, $"Você tem: {Mochila.Qtd(it.id)}", 19, new Color(0.6f, 0.45f, 0.15f), nunito, true).style.marginTop = 8;
                var tx = Rotulo(det, it.texto, 18, new Color(0.3f, 0.32f, 0.4f), nunito, false); tx.style.whiteSpace = WhiteSpace.Normal; tx.style.marginTop = 8;
                var on = Rotulo(det, "Onde achar: " + it.onde, 17, new Color(0.35f, 0.5f, 0.35f), nunito, true); on.style.whiteSpace = WhiteSpace.Normal; on.style.marginTop = 8;
                if (Mochila.Usavel(it.id) && Mochila.Qtd(it.id) > 0)
                {
                    var b = Rotulo(det, "Usar", 18, Color.white, nunito, true);
                    b.style.alignSelf = Align.FlexStart; b.style.marginTop = 12; b.style.paddingLeft = 18; b.style.paddingRight = 18; b.style.paddingTop = 5; b.style.paddingBottom = 5;
                    Redondo(b, 14); b.style.backgroundColor = new Color(0.36f, 0.6f, 0.3f);
                    Clicavel(b, () => { Mochila.Usar(it.id); Som.Tocar("clique", 0.6f); PreencherItens(); });
                }
            }

            Mochila.Item primeiro = null;
            foreach (var kv in Mochila.Tudo())
            {
                var it = Mochila.Info(kv.Key); if (it == null) continue;
                primeiro ??= it;
                var cel = new VisualElement();
                cel.style.width = 140; cel.style.height = 128; cel.style.marginRight = 12; cel.style.marginBottom = 12;
                Redondo(cel, 18); cel.style.backgroundColor = new Color(0.08f, 0.1f, 0.16f, 0.55f); Borda(cel, 2, new Color(Ouro.r, Ouro.g, Ouro.b, 0.6f));
                cel.style.alignItems = Align.Center; cel.style.justifyContent = Justify.Center;
                var bola = new Icone(Mochila.Desenho(it.id), 56, it.cor);
                cel.Add(bola);
                var n = Rotulo(cel, it.nome, 15, Color.white, nunito, true); n.style.marginTop = 6; n.style.unityTextAlign = TextAnchor.MiddleCenter; n.style.whiteSpace = WhiteSpace.Normal; Sombra(n);
                var q = Rotulo(cel, "x" + kv.Value, 17, OuroClaro, nunito, true); Sombra(q);
                q.style.position = Position.Absolute; q.style.right = 10; q.style.top = 6;
                var item = it;
                Clicavel(cel, () => { Som.Tocar("clique", 0.5f); Detalhe(item); });
                grade.Add(cel);
            }
            Detalhe(primeiro);
            corpo.Add(grade);

            // coluna da direita: detalhe + baús por reino
            var dir = new VisualElement(); dir.style.flexGrow = 1;
            dir.Add(det);
            var baus = new VisualElement(); baus.style.marginLeft = 20; baus.style.marginTop = 16;
            var tb = Rotulo(baus, "Baús abertos", 24, Color.white, cinzel, true); Sombra(tb);
            var cont = new Dictionary<string, (int a, int t)>();
            foreach (var bau in Bau.Todos) { cont.TryGetValue(bau.regiao, out var v); cont[bau.regiao] = (v.a + (bau.Aberto ? 1 : 0), v.t + 1); }
            foreach (var r in Terreno.REGIOES)
            {
                if (!cont.TryGetValue(r.id, out var v)) continue;
                var l = new VisualElement(); l.style.flexDirection = FlexDirection.Row; l.style.justifyContent = Justify.SpaceBetween; l.style.maxWidth = 420; l.style.marginTop = 4;
                var a1 = Rotulo(l, r.nome, 18, Creme, nunito, true); Sombra(a1);
                var a2 = Rotulo(l, $"{v.a}/{v.t}", 18, v.a == v.t ? new Color(0.7f, 1f, 0.6f) : Color.white, nunito, true); Sombra(a2);
                baus.Add(l);
            }
            dir.Add(baus);
            corpo.Add(dir);
            c.Add(corpo);
        }

        float _tExplorar, _tHora;
        Label _horaT;
        readonly List<VisualElement> _bausMapa = new();
        float _tBausMapa;

        /// <summary>Baús fechados perto aparecem no minimapa como quadradinhos (dourado = esplêndido).</summary>
        void AtualizarBausMapa(Dario d)
        {
            if (_mapaEl == null || !cameraMapa) return;
            _tBausMapa -= Time.unscaledDeltaTime;
            if (_tBausMapa > 0f) return;
            _tBausMapa = 0.1f;
            int n = 0;
            if (d && !Terreno.EhInterior(d.transform.position))
            {
                float escala = 105f / cameraMapa.orthographicSize;
                foreach (var b in Bau.Todos)
                {
                    if (b.Aberto) continue;
                    var p = b.transform.position;
                    Vector2 o = new Vector2(-(p.x - d.transform.position.x), p.z - d.transform.position.z) * escala;
                    if (o.magnitude > 92f) continue;
                    if (n >= _bausMapa.Count)
                    {
                        var e = new VisualElement(); e.pickingMode = PickingMode.Ignore;
                        e.style.position = Position.Absolute; e.style.width = 12; e.style.height = 10; Redondo(e, 2); Borda(e, 2, Ardosia);
                        _mapaEl.Add(e); _seta?.BringToFront(); _bausMapa.Add(e);
                    }
                    var el = _bausMapa[n++];
                    el.style.display = DisplayStyle.Flex;
                    el.style.left = 105f + o.x - 6f; el.style.top = 105f + o.y - 5f;
                    el.style.backgroundColor = b.tipo == Bau.Tipo.Esplendido ? new Color(1f, 0.8f, 0.25f) : b.tipo == Bau.Tipo.Comum ? new Color(0.78f, 0.55f, 0.3f) : new Color(0.62f, 0.7f, 0.85f);
                }
            }
            for (int i = n; i < _bausMapa.Count; i++) _bausMapa[i].style.display = DisplayStyle.None;
        }



        // ------------------------------------------------------------------ aba Equipamento (forja nas lojas)

        void PreencherEquipamento()
        {
            var p = _painel["Equipamento"]; p.Clear(); p.style.flexGrow = 1;
            var topo = new VisualElement(); Linha(topo, 18); topo.style.marginBottom = 16;
            var t = Rotulo(topo, "Equipamento", 40, Color.white, cinzel, true); Sombra(t);
            bool forja = Equipamento.ForjaAberta;
            var aviso = Rotulo(topo, forja ? "Forja aberta: escolha o que melhorar" : "Para melhorar, fale com o lojista de qualquer vila (Forja)", 19, forja ? new Color(0.24f, 0.18f, 0.1f) : new Color(0.95f, 0.93f, 0.86f), nunito, true);
            if (forja) { aviso.style.backgroundColor = OuroClaro; aviso.style.paddingLeft = 14; aviso.style.paddingRight = 14; aviso.style.paddingTop = 4; aviso.style.paddingBottom = 4; Redondo(aviso, 14); }
            else Sombra(aviso);
            p.Add(topo);
            // relíquias das missões
            string rel = ""; foreach (var r in Equipamento.RELIQUIAS) if (Equipamento.Tem(r.id)) rel += (rel == "" ? "Relíquias: " : "  ·  ") + $"{r.nome} ({r.efeito})";
            if (rel != "") { var lr = Rotulo(p, rel, 18, OuroClaro, nunito, true); Sombra(lr); lr.style.marginBottom = 12; lr.style.whiteSpace = WhiteSpace.Normal; }
            var cols = new VisualElement(); cols.style.flexDirection = FlexDirection.Row; cols.style.flexGrow = 1;
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            var ci = new System.Globalization.CultureInfo("pt-BR");
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i;
                var c = new VisualElement();
                c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.marginRight = 21; Redondo(c, 24);
                c.style.backgroundColor = Creme; c.style.paddingLeft = 18; c.style.paddingRight = 18; c.style.paddingTop = 14; c.style.paddingBottom = 14;
                if (!Troca.NoGrupo(q)) c.style.opacity = 0.45f;
                var cab = new VisualElement(); Linha(cab, 12);
                cab.Add(Retrato(fotos[i], 58, Troca.CorDe(q)));
                Rotulo(cab, Troca.NOMES[i], 30, Ardosia, cinzel, true);
                c.Add(cab);
                foreach (Equipamento.Slot sl in System.Enum.GetValues(typeof(Equipamento.Slot)))
                {
                    int n = Equipamento.Nivel(q, sl);
                    var bloco = new VisualElement(); bloco.style.marginTop = 14;
                    var l = new VisualElement(); Linha(l, 8);
                    var tipo = Rotulo(l, sl == Equipamento.Slot.Arma ? "Arma" : sl == Equipamento.Slot.Armadura ? "Armadura" : "Amuleto", 13, Color.white, nunito, true);
                    tipo.style.backgroundColor = sl == Equipamento.Slot.Arma ? new Color(0.62f, 0.3f, 0.25f) : sl == Equipamento.Slot.Armadura ? new Color(0.3f, 0.42f, 0.6f) : new Color(0.5f, 0.32f, 0.62f);
                    tipo.style.paddingLeft = 8; tipo.style.paddingRight = 8; tipo.style.paddingTop = 2; tipo.style.paddingBottom = 2; Redondo(tipo, 10);
                    var nm = Rotulo(l, $"{Equipamento.Nome(q, sl)} +{n}", 18, Ardosia, nunito, true); nm.style.flexShrink = 1; nm.style.whiteSpace = WhiteSpace.Normal;
                    bloco.Add(l);
                    var ef = Rotulo(bloco, n > 0 ? Equipamento.Efeito(sl, n) : "Sem bônus ainda", 15, new Color(0.35f, 0.5f, 0.35f), nunito, true); ef.style.marginTop = 3;
                    if (n < Equipamento.MAX)
                    {
                        var custo = Equipamento.Custo(sl, n + 1); int moedas = Equipamento.Moedas(n + 1);
                        bool pode = Mochila.TemTudo(custo) && Jogo.Moedas >= moedas;
                        var cm = Rotulo(bloco, $"Próximo (+{n + 1}: {Equipamento.Efeito(sl, n + 1)}): {moedas.ToString("#,0", ci)} moedas · {Mochila.Texto(custo)}", 13, pode ? new Color(0.3f, 0.45f, 0.3f) : new Color(0.65f, 0.35f, 0.3f), nunito, true);
                        cm.style.whiteSpace = WhiteSpace.Normal; cm.style.marginTop = 3;
                        if (forja)
                        {
                            var b = Rotulo(bloco, $"Forjar +{n + 1}", 15, Color.white, nunito, true);
                            b.style.alignSelf = Align.FlexStart; b.style.marginTop = 6; b.style.paddingLeft = 12; b.style.paddingRight = 12; b.style.paddingTop = 3; b.style.paddingBottom = 3; Redondo(b, 12);
                            b.style.backgroundColor = pode ? new Color(0.36f, 0.6f, 0.3f) : new Color(0.55f, 0.55f, 0.6f);
                            var qq = q; var ss = sl;
                            Clicavel(b, () => { Equipamento.Forjar(qq, ss); PreencherEquipamento(); });
                        }
                    }
                    else Rotulo(bloco, "No máximo!", 14, new Color(0.75f, 0.55f, 0.15f), nunito, true);
                    c.Add(bloco);
                }
                cols.Add(c);
            }
            p.Add(cols);
        }

        // ------------------------------------------------------------------ aba Mapa (mapa ilustrado com névoa)

        VisualElement _mapaJanela, _mapaFolha, _mapaNevoa, _mapaMarcas;
        Label _mapaInfo, _mapaDica;
        float _mapaZoom = 1.6f;
        Vector2 _mapaPos;                // canto de cima à esquerda da folha dentro da janela
        bool _mapaArrastando, _mapaMoveu;
        Vector2 _mapaArrIni, _mapaPosIni;
        Estatua _mapaEscolhida;
        bool _mapaCentralizar;

        static Vector2 MapaUV(Vector3 p) => new((Terreno.X1 - p.x) / (Terreno.X1 - Terreno.X0), (p.z - Terreno.Z0) / (Terreno.Z1 - Terreno.Z0));

        VisualElement PainelMapa()
        {
            var c = new VisualElement(); c.style.flexGrow = 1; c.style.flexDirection = FlexDirection.Row; c.style.paddingBottom = 30;
            var jan = new VisualElement(); jan.style.flexGrow = 1; jan.style.overflow = Overflow.Hidden;
            Redondo(jan, 24); Borda(jan, 4, Ouro); jan.style.backgroundColor = new Color(0.84f, 0.79f, 0.68f);
            jan.pickingMode = PickingMode.Position;
            var folha = new VisualElement(); folha.style.position = Position.Absolute; folha.pickingMode = PickingMode.Ignore;
            if (mapaMundo) folha.style.backgroundImage = new StyleBackground(mapaMundo);
            var nevoa = new VisualElement(); nevoa.style.position = Position.Absolute; nevoa.style.left = 0; nevoa.style.top = 0; nevoa.style.right = 0; nevoa.style.bottom = 0; nevoa.pickingMode = PickingMode.Ignore;
            var marcas = new VisualElement(); marcas.style.position = Position.Absolute; marcas.style.left = 0; marcas.style.top = 0; marcas.style.right = 0; marcas.style.bottom = 0; marcas.pickingMode = PickingMode.Ignore;
            folha.Add(nevoa); folha.Add(marcas); jan.Add(folha);
            _mapaJanela = jan; _mapaFolha = folha; _mapaNevoa = nevoa; _mapaMarcas = marcas;
            jan.RegisterCallback<GeometryChangedEvent>(_ => AjustarMapa());
            jan.RegisterCallback<WheelEvent>(ev =>
            {
                float velho = _mapaZoom;
                _mapaZoom = Mathf.Clamp(_mapaZoom * (ev.delta.y > 0 ? 0.85f : 1.18f), 1f, 5f);
                Vector2 cur = ev.localMousePosition;
                _mapaPos = cur - (cur - _mapaPos) * (_mapaZoom / velho);
                AjustarMapa(); ev.StopPropagation();
            });
            jan.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 0) return;
                _mapaArrastando = true; _mapaMoveu = false; _mapaArrIni = ev.localPosition; _mapaPosIni = _mapaPos;
                jan.CapturePointer(ev.pointerId);
            });
            jan.RegisterCallback<PointerMoveEvent>(ev =>
            {
                if (!_mapaArrastando) return;
                Vector2 d = (Vector2)ev.localPosition - _mapaArrIni;
                if (d.sqrMagnitude > 25f) _mapaMoveu = true;
                if (_mapaMoveu) { _mapaPos = _mapaPosIni + d; AjustarMapa(); }
            });
            jan.RegisterCallback<PointerUpEvent>(ev => { _mapaArrastando = false; if (jan.HasPointerCapture(ev.pointerId)) jan.ReleasePointer(ev.pointerId); });
            c.Add(jan);

            // coluna da direita: informação e legenda
            var lado = new VisualElement(); lado.style.width = 330; lado.style.marginLeft = 22;
            var t = Rotulo(lado, "Mapa do Reino", 36, Color.white, cinzel, true); Sombra(t);
            _mapaInfo = Rotulo(lado, "", 19, Creme, nunito, true); Sombra(_mapaInfo); _mapaInfo.style.whiteSpace = WhiteSpace.Normal; _mapaInfo.style.marginTop = 8;
            var leg = new VisualElement(); leg.style.marginTop = 18; leg.style.backgroundColor = new Color(0.08f, 0.1f, 0.16f, 0.5f); Redondo(leg, 18);
            leg.style.paddingLeft = 16; leg.style.paddingRight = 16; leg.style.paddingTop = 12; leg.style.paddingBottom = 12;
            void L(VisualElement ic, string txt)
            {
                var l = new VisualElement(); Linha(l, 12); l.style.marginBottom = 8;
                var caixa = new VisualElement(); caixa.style.width = 30; caixa.style.alignItems = Align.Center; caixa.Add(ic); l.Add(caixa);
                var r = Rotulo(l, txt, 17, Creme, nunito, true); Sombra(r); leg.Add(l);
            }
            L(new Icone(Icone.Tipo.Seta, 24, new Color(0.22f, 0.71f, 0.95f)), "Você");
            L(new Icone(Icone.Tipo.Estrela, 24, new Color(1f, 0.86f, 0.4f)), "Objetivo da história");
            L(new Icone(Icone.Tipo.Missoes, 22, new Color(1f, 0.6f, 0.3f)), "Missão secundária");
            L(new Icone(Icone.Tipo.Losango, 20, new Color(0.45f, 0.85f, 1f)) { cheio = true }, "Estátua ativa (clique para viajar)");
            L(new Icone(Icone.Tipo.Losango, 20, new Color(0.6f, 0.6f, 0.65f)), "Estátua ainda apagada");
            var q = new VisualElement(); q.style.width = 12; q.style.height = 10; Redondo(q, 2); Borda(q, 2, Ardosia); q.style.backgroundColor = new Color(0.85f, 0.72f, 0.45f);
            L(q, "Baú já aberto");
            lado.Add(leg);
            _mapaDica = Rotulo(lado, DicaMapa(), 15, new Color(0.95f, 0.93f, 0.86f, 0.85f), nunito, false);
            _mapaDica.style.whiteSpace = WhiteSpace.Normal; _mapaDica.style.marginTop = 14; Sombra(_mapaDica);
            var centro = Rotulo(lado, "Centralizar em mim", 17, Color.white, nunito, true);
            centro.style.alignSelf = Align.FlexStart; centro.style.marginTop = 14; centro.style.paddingLeft = 16; centro.style.paddingRight = 16; centro.style.paddingTop = 5; centro.style.paddingBottom = 5;
            Redondo(centro, 14); centro.style.backgroundColor = new Color(0.3f, 0.45f, 0.62f);
            Clicavel(centro, () => { Som.Tocar("clique", 0.5f); _mapaCentralizar = true; AjustarMapa(); });
            c.Add(lado);
            return c;
        }

        void AjustarMapa()
        {
            if (_mapaJanela == null || _mapaFolha == null) return;
            float jw = _mapaJanela.resolvedStyle.width, jh = _mapaJanela.resolvedStyle.height;
            if (float.IsNaN(jw) || jw < 10f) return;
            if (_mapaCentralizar)
            {
                _mapaCentralizar = false;
                var dc = Dario.Atual;
                Vector3 alvo = dc && !Terreno.EhInterior(dc.transform.position) ? dc.transform.position : Terreno.PRACA;
                float aspc = mapaMundo ? mapaMundo.width / (float)mapaMundo.height : 0.9f;
                float bhc = jh, bwc = bhc * aspc; if (bwc < jw) { bwc = jw; bhc = bwc / aspc; }
                var uvc = MapaUV(alvo);
                _mapaPos = new Vector2(jw / 2f - uvc.x * bwc * _mapaZoom, jh / 2f - uvc.y * bhc * _mapaZoom);
            }
            float asp = mapaMundo ? mapaMundo.width / (float)mapaMundo.height : (Terreno.X1 - Terreno.X0) / (Terreno.Z1 - Terreno.Z0);
            float bh = jh, bw = bh * asp;
            if (bw < jw) { bw = jw; bh = bw / asp; }
            float w = bw * _mapaZoom, h = bh * _mapaZoom;
            // a folha sempre cobre a janela
            _mapaPos.x = Mathf.Clamp(_mapaPos.x, jw - w, 0f); _mapaPos.y = Mathf.Clamp(_mapaPos.y, jh - h, 0f);
            _mapaFolha.style.width = w; _mapaFolha.style.height = h;
            _mapaFolha.style.left = _mapaPos.x; _mapaFolha.style.top = _mapaPos.y;
            // ícones e nomes não crescem tanto com o zoom
            float k = Mathf.Lerp(1f, 1.35f, (_mapaZoom - 1f) / 4f);
            foreach (var e in _mapaMarcas.Children()) if (e.userData is float tam) { e.style.width = tam * k; e.style.height = tam * k; }
        }

        VisualElement MarcaMapa(Vector3 mundo, VisualElement e, float tam)
        {
            var uv = MapaUV(mundo);
            e.style.position = Position.Absolute;
            e.style.left = Length.Percent(uv.x * 100f); e.style.top = Length.Percent(uv.y * 100f);
            e.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            if (tam > 0f) { e.userData = tam; e.style.width = tam; e.style.height = tam; }
            _mapaMarcas.Add(e);
            return e;
        }

        void PreencherMapa(bool centralizar)
        {
            if (_mapaMarcas == null) return;
            _mapaMarcas.Clear();
            _mapaEscolhida = null; _mapaMoveu = false; if (_mapaDica != null) _mapaDica.text = DicaMapa();
            _mapaNevoa.style.backgroundImage = new StyleBackground(Exploracao.Textura());
            // nomes dos reinos (só os já vistos)
            foreach (var r in Terreno.REGIOES)
            {
                bool visto = Exploracao.Vista(r.centro);
                var l = new Label(visto ? r.nome : "???"); l.pickingMode = PickingMode.Ignore;
                Fonte(l, cinzel); l.style.fontSize = 22; l.style.color = new Color(0.25f, 0.18f, 0.12f);
                l.style.unityTextOutlineColor = new Color(1f, 0.96f, 0.86f, 0.9f); l.style.unityTextOutlineWidth = 1.4f;
                l.style.unityFontStyleAndWeight = FontStyle.Bold;
                MarcaMapa(r.centro + new Vector3(0, 0, -r.raio - 30f), l, 0f);
            }
            // baús já abertos
            foreach (var b in Bau.Todos)
            {
                if (!b.Aberto) continue;
                var q = new VisualElement(); q.pickingMode = PickingMode.Ignore; Redondo(q, 2); Borda(q, 1.5f, Ardosia);
                q.style.backgroundColor = b.tipo == Bau.Tipo.Esplendido ? new Color(1f, 0.8f, 0.3f) : new Color(0.85f, 0.72f, 0.45f);
                MarcaMapa(b.transform.position, q, 9f);
            }
            // missões secundárias com lugar
            foreach (var m in Progresso.Missoes)
            {
                if (m.feita || !m.temAlvo || m.principal || Terreno.EhInterior(m.alvo)) continue;
                var ic = new Icone(Icone.Tipo.Missoes, 24, new Color(1f, 0.6f, 0.3f)); ic.tooltip = m.titulo;
                MarcaMapa(m.alvo, SombraIcone(ic), 26f).pickingMode = PickingMode.Position;
            }
            // estátuas de viagem
            int ativas = 0;
            foreach (var e in Estatua.Todas)
            {
                bool ativa = Progresso.Estatuas.Contains(e.id);
                if (ativa) ativas++;
                if (!ativa && !Exploracao.Vista(e.transform.position)) continue;
                var ic = new Icone(Icone.Tipo.Losango, 22, ativa ? new Color(0.45f, 0.85f, 1f) : new Color(0.55f, 0.55f, 0.6f)) { cheio = ativa };
                var el = MarcaMapa(e.transform.position, SombraIcone(ic), 26f);
                el.tooltip = e.nome;
                if (ativa)
                {
                    var alvo = e;
                    Clicavel(el, () =>
                    {
                        if (_mapaMoveu) return;
                        Som.Tocar("clique", 0.6f);
                        if (_mapaEscolhida == alvo) { _mapaEscolhida = null; Jogo.FecharMenu(); alvo.ViajarAqui(); return; }
                        _mapaEscolhida = alvo;
                        _mapaInfo.text = $"Viajar para {alvo.nome}? {(Controles.Atual == Controles.Dispositivo.Teclado ? "Clique na estátua" : "Aperte " + Controles.Rotulo("Pular"))} de novo para ir.";
                    });
                }
            }
            // objetivo
            if (Progresso.ObjetivoPos.HasValue && !Terreno.EhInterior(Progresso.ObjetivoPos.Value))
                MarcaMapa(Progresso.ObjetivoPos.Value, SombraIcone(new Icone(Icone.Tipo.Estrela, 30, new Color(1f, 0.86f, 0.4f))), 32f);
            // você
            var d = Dario.Atual;
            if (d && !Terreno.EhInterior(d.transform.position))
            {
                var seta = SombraIcone(new Icone(Icone.Tipo.Seta, 30, new Color(0.22f, 0.71f, 0.95f)));
                MarcaMapa(d.transform.position, seta, 30f);
                seta.style.rotate = new Rotate(new Angle(d.modelo.eulerAngles.y + 180f, AngleUnit.Degree));
            }
            int abertos = 0; foreach (var b in Bau.Todos) if (b.Aberto) abertos++;
            _mapaInfo.text = $"{Exploracao.Porcentagem:0}% do reino explorado\n{ativas}/{Estatua.Todas.Count} estátuas de viagem ativas\n{abertos}/{Bau.Todos.Count} baús abertos";
            if (centralizar) { _mapaZoom = 2.2f; _mapaCentralizar = true; }
            AjustarMapa();
        }

        public void MostrarLugar(string nome) { _lugarT.text = nome; _tLugar = 4f; }

        readonly Queue<string> _filaAvisos = new();
        /// <summary>Recado curto no alto da tela. Dois ao mesmo tempo esperam a vez (antes o novo apagava o anterior sem dar tempo de ler).</summary>
        public void Aviso(string texto)
        {
            if (string.IsNullOrEmpty(texto) || _filaAvisos.Contains(texto)) return;
            if (texto == _avisoT.text && _tAviso > 0f) { _tAviso = Mathf.Max(_tAviso, 1.6f); return; }
            if (_filaAvisos.Count >= 4) _filaAvisos.Dequeue();
            _filaAvisos.Enqueue(texto);
        }

        void PassarAvisos(float dt)
        {
            bool cena = _cinema || _tCartao > 0f || Jogo.EmDialogo;   // cartão de chefe, faixas de cinema e conversa: o recado espera
            if (cena) { _aviso.style.opacity = Mathf.MoveTowards(_aviso.resolvedStyle.opacity, 0f, dt * 6f); return; }
            _tAviso -= dt;
            if (_filaAvisos.Count > 0 && _tAviso < 0.9f) { _avisoT.text = _filaAvisos.Dequeue(); _tAviso = 2.2f; }
            _aviso.style.opacity = Mathf.Clamp01(_tAviso * 2f);
        }

        public void Missao(string titulo, string texto) { _missaoT.text = titulo; _missaoD.text = texto; }

        /// <summary>Troca as dicas de tecla/botão conforme o aparelho em uso (teclado, Xbox ou PlayStation).</summary>
        void AtualizarRotulos()
        {
            if (_teclaInteracao != null) _teclaInteracao.text = Controles.Rotulo("Interagir");
            if (_teclaE != null) { _teclaE.text = Controles.Rotulo("HabilidadeE"); _teclaE.style.fontSize = _teclaE.text.Length > 1 ? 22 : 31; }
            if (_teclaQ != null) { _teclaQ.text = Controles.Rotulo("Suprema"); _teclaQ.style.fontSize = _teclaQ.text.Length > 1 ? 26 : 36; }
            bool tec = Controles.Atual == Controles.Dispositivo.Teclado;
            if (_legendaEsquiva != null) _legendaEsquiva.text = tec ? "Botão direito" : Controles.Rotulo("Esquivar") + ": esquivar";
            if (_legendaAtaque != null) _legendaAtaque.text = tec ? "Segurar: carregar" : "Segurar " + Controles.Rotulo("Atacar") + ": carregar";
            if (_pocoesT != null) _pocoesT.text = $"{Controles.Rotulo("Pocao")} · {Progresso.Pocoes} " + (Progresso.Pocoes == 1 ? "poção" : "poções");
        }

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
            Navegar(dt);
            var d = Dario.Atual;

            // seta do minimapa gira com o herói (o mapa fica com o norte para cima)
            if (d && _seta != null) _seta.style.rotate = new Rotate(new Angle(d.modelo.eulerAngles.y + 180f, AngleUnit.Degree));
            if (d && cameraMapa) cameraMapa.transform.position = new Vector3(d.transform.position.x, 80f, d.transform.position.z);

            float alvoOp = Jogo.EmDialogo || Jogo.Pausado || Jogo.EmCena || _cinema ? 0f : 1f;   // nas cenas a tela fica limpa
            foreach (var e in _itensHud)
            {
                float o = Mathf.MoveTowards(e.resolvedStyle.opacity, alvoOp, dt * 5f);
                if (e == _lugar) continue;
                e.style.opacity = o;
            }
            if (cameraMapa) cameraMapa.enabled = Time.frameCount % 3 == 0;
            AtualizarBausMapa(d);
            if (_mapaCentralizar && _abaAtual == "Mapa") AjustarMapa();
            if (!Jogo.Pausado) Culinaria.Atualizar(Time.deltaTime);
            _tHora -= dt;
            if (_tHora <= 0f && _horaT != null)
            {
                _tHora = 1f;
                string tempo = Clima.TempoAtual switch { Clima.Tempo.Chuva => " · Chuva", Clima.Tempo.Neve => " · Neve", Clima.Tempo.Areia => " · Areia", Clima.Tempo.Cinzas => " · Cinzas", Clima.Tempo.Neblina => " · Neblina", Clima.Tempo.Estrelas => " · Estrelas cadentes", _ => "" };
                _horaT.text = (Clima.NoiteDe(Clima.Hora) > 0.5f ? "Noite " : "Dia ") + Clima.HoraTexto + tempo + (Culinaria.Ativo != null ? "  ·  " + Culinaria.Status : "");
            }
            _tExplorar -= dt;
            if (_tExplorar <= 0f && d) { _tExplorar = 0.5f; Exploracao.Marcar(d.transform.position); }
            var tec = UnityEngine.InputSystem.Keyboard.current;
            if (tec != null && tec.f3Key.wasPressedThisFrame) { _mostrarFps = !_mostrarFps; _fps.style.display = _mostrarFps ? DisplayStyle.Flex : DisplayStyle.None; }
            _fpsAcum += dt; _fpsQuadros++;
            if (_fpsAcum >= 0.5f) { _fps.text = $"{_fpsQuadros / _fpsAcum:0} FPS  ·  {_fpsAcum / _fpsQuadros * 1000f:0.0} ms"; _fpsAcum = 0; _fpsQuadros = 0; }
            _tLugar -= dt;
            _lugar.style.opacity = _chefeBox.style.display == DisplayStyle.Flex || Jogo.EmDialogo || _cinema ? 0f : Mathf.Clamp01(Mathf.Min(_tLugar, 4f - _tLugar) * 2f);
            float alvoFaixa = _cinema ? 110f : 0f;
            _faixaCima.style.height = Mathf.MoveTowards(_faixaCima.resolvedStyle.height, alvoFaixa, dt * 500f);
            _faixaBaixo.style.height = Mathf.MoveTowards(_faixaBaixo.resolvedStyle.height, alvoFaixa, dt * 500f);
            _tCartao -= dt;
            _cartao.style.opacity = Mathf.Clamp01(Mathf.Min(_tCartao * 2f, (2.8f - _tCartao) * 3f));
            _tLegenda -= dt;
            _legenda.style.opacity = Mathf.Clamp01(_tLegenda * 3f) * (Jogo.EmDialogo ? 0f : 1f);
            _tClarao -= dt;
            _clarao.style.opacity = _durClarao > 0 ? Mathf.Clamp01(_tClarao / _durClarao) * 0.85f : 0f;
            _tTitulo -= dt;
            _tituloT.style.opacity = _durTitulo > 0 ? Mathf.Clamp01(Mathf.Min(_tTitulo * 2f, (_durTitulo - _tTitulo) * 3f)) : 0f;
            if (_pocoesT != null && _mudouPocoes.Mudou(Progresso.Pocoes * 4 + (int)Controles.Atual)) _pocoesT.text = $"{Controles.Rotulo("Pocao")} · {Progresso.Pocoes} " + (Progresso.Pocoes == 1 ? "poção" : "poções");
            if (_nivelT != null && _mudouNivel.Mudou(Jogo.Nivel)) _nivelT.text = "Nv " + Jogo.Nivel;
            AtualizarEstrela(d); AtualizarSecundaria(d);
            PassarAvisos(dt);

            if (_anelCarga != null && d) _anelCarga.Definir(d.EstadoTexto == "Carregar" ? d.Carga : 0f);
            AtualizarHabilidades();

            AtualizarAlvo(d);
            AtualizarNumeros(dt);
        }

        void AtualizarEstrela(Dario d)
        {
            var alvo = Progresso.ObjetivoPos;
            bool mostra = alvo.HasValue && d && !Jogo.EmDialogo && !Jogo.Pausado && !Jogo.EmCena && !_cinema && !Terreno.EhInterior(d.transform.position);
            _estrela.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (_estrelaMapa != null) _estrelaMapa.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (!mostra || _cam == null) return;
            Vector3 p = alvo.Value + Vector3.up * 2.5f;
            float dist = Vector3.Distance(d.transform.position, alvo.Value);
            if (_mudouEstrela.Mudou(dist > 4f ? Mathf.RoundToInt(dist) : 0)) _estrelaDist.text = dist > 4f ? $"{dist:0} m" : "";
            var panel = _raiz.panel;
            Vector3 sp = _cam.WorldToScreenPoint(p);
            bool atras = sp.z < 0f;
            if (atras) { sp.x = Screen.width - sp.x; sp.y = 0f; }
            float mx = 60f, my = 80f;
            sp.x = Mathf.Clamp(sp.x, mx, Screen.width - mx); sp.y = Mathf.Clamp(sp.y, Screen.height * 0.13f, Screen.height - my);   // embaixo para antes da barra de vida
            var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(sp.x, Screen.height - sp.y));
            pp = ForaDoPainel(pp); _estrela.style.left = pp.x - 20f; _estrela.style.top = pp.y - 20f;
            // minimapa (norte para cima, centrado no Dario)
            if (_estrelaMapa != null && cameraMapa)
            {
                float escala = 105f / cameraMapa.orthographicSize;
                Vector2 o = new Vector2(-(alvo.Value.x - d.transform.position.x), alvo.Value.z - d.transform.position.z) * escala;   // mapa com o norte (-Z) para cima
                if (o.magnitude > 88f) o = o.normalized * 88f;
                _estrelaMapa.style.left = 105f + o.x - 11f; _estrelaMapa.style.top = 105f + o.y - 11f;
            }
        }

        /// <summary>Tira o marcador de cima do texto da missão (à esquerda) e dos botões de luta (embaixo, à direita).</summary>
        Vector2 ForaDoPainel(Vector2 p)
        {
            var m = _rastreador != null ? _rastreador.layout : default;
            if (m.width > 1f && p.x < m.xMax + 24f && p.y > m.yMin - 34f && p.y < m.yMax + 30f) p.x = m.xMax + 24f;
            if (_raiz != null && p.x > _raiz.layout.width - 640f && p.y > _raiz.layout.height - 400f) p.x = _raiz.layout.width - 640f;
            return p;
        }
        VisualElement _rastreador;

        /// <summary>Secundária acompanhada: texto embaixo da missão principal e um losango azul no lugar dela.</summary>
        void AtualizarSecundaria(Dario d)
        {
            var m = Progresso.SecundariaAtual;
            _secBox.style.display = m != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (m != null) { if (_secT.text != m.titulo) _secT.text = m.titulo; if (_secD.text != m.texto) _secD.text = m.texto; }
            bool mostra = m != null && m.temAlvo && d && _cam && !Jogo.EmDialogo && !Jogo.Pausado && !Jogo.EmCena && !_cinema && !Terreno.EhInterior(d.transform.position) && !Terreno.EhInterior(m.alvo);
            if (mostra && Progresso.ObjetivoPos.HasValue && (Progresso.ObjetivoPos.Value - m.alvo).sqrMagnitude < 9f) mostra = false;   // no mesmo lugar da principal basta uma
            _estrela2.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (!mostra) return;
            float dist = Vector3.Distance(d.transform.position, m.alvo);
            if (_mudouEstrela2.Mudou(dist > 4f ? Mathf.RoundToInt(dist) : 0)) _estrela2Dist.text = dist > 4f ? $"{dist:0} m" : "";
            Vector3 sp = _cam.WorldToScreenPoint(m.alvo + Vector3.up * 2.2f);
            if (sp.z < 0f) { sp.x = Screen.width - sp.x; sp.y = 0f; }
            sp.x = Mathf.Clamp(sp.x, 60f, Screen.width - 60f); sp.y = Mathf.Clamp(sp.y, Screen.height * 0.13f, Screen.height - 80f);
            var pp = RuntimePanelUtils.ScreenToPanel(_raiz.panel, new Vector2(sp.x, Screen.height - sp.y));
            pp = ForaDoPainel(pp); _estrela2.style.left = pp.x - 15f; _estrela2.style.top = pp.y - 15f;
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
            string nomeAlvo = a is Inimigo ii ? ii.nomeExibido : a is Chefe ch ? ch.nome : "";
            _alvoBox.style.display = _chefeBox.style.display == DisplayStyle.Flex && nomeAlvo == _chefeNome.text ? DisplayStyle.None : DisplayStyle.Flex;   // chefe e fera já têm a barra do alto
            _alvoBox.style.left = p.x - 95; _alvoBox.style.top = p.y - 40;
            _alvoBarra.style.width = Length.Percent((a is Inimigo jj ? jj.Vida01 : a is Chefe cc ? cc.Vida01 : 1f) * 100f);
            _alvoNome.text = nomeAlvo;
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
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 4f, color = new Color(0, 0, 0, 0.9f) };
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
