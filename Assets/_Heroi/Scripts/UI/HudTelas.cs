using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>Tela inicial (Continuar, Novo jogo, Capítulos, Opções, Sair) e créditos finais que sobem.</summary>
    public partial class Hud
    {
        /// <summary>A tela inicial já foi passada nesta execução (recomeçar a história não mostra de novo).</summary>
        public static bool TituloPassou;
        public static bool NaTelaInicial;

        VisualElement _telaIni, _telaIniMenu, _telaIniLado;
        VisualElement _creditos, _creditosRolo;
        bool _rolando;
        float _rolo, _roloFim;

        // ------------------------------------------------------------------ tela inicial

        /// <summary>Chamado no Start do Hud.</summary>
        void TalvezTelaInicial()
        {
            if (TituloPassou || Application.isBatchMode) return;
            NaTelaInicial = true;
            Jogo.Pausado = true;
            Time.timeScale = 0f;
            UnityEngine.Cursor.lockState = CursorLockMode.None; UnityEngine.Cursor.visible = true;

            _telaIni = new VisualElement();
            _telaIni.style.position = Position.Absolute; _telaIni.style.left = 0; _telaIni.style.right = 0; _telaIni.style.top = 0; _telaIni.style.bottom = 0;
            _telaIni.style.backgroundColor = new Color(0.05f, 0.06f, 0.12f, 0.55f);
            _telaIni.style.flexDirection = FlexDirection.Row;
            _telaIni.pickingMode = PickingMode.Position;

            // faixa escura à esquerda, com o título e os botões
            var col = new VisualElement();
            col.style.width = 640; col.style.paddingLeft = 90; col.style.paddingTop = 120;
            col.style.backgroundColor = new Color(0.04f, 0.05f, 0.1f, 0.72f);
            Borda(col, 0, Color.clear); col.style.borderRightWidth = 3; col.style.borderRightColor = new Color(Ouro.r, Ouro.g, Ouro.b, 0.55f);
            _telaIni.Add(col);

            var sub = Rotulo(col, "UMA AVENTURA DE", 20, OuroClaro, nunito, true); sub.style.letterSpacing = 6; Sombra(sub);
            var t1 = Rotulo(col, "Herói", 96, Color.white, cinzel, true); Sombra(t1); t1.style.marginTop = 6;
            var t2 = Rotulo(col, "por Sorteio", 60, new Color(1f, 0.86f, 0.45f), cinzel, true); Sombra(t2); t2.style.marginTop = -18;
            var est = new Icone(Icone.Tipo.Estrela, 34, new Color(1f, 0.86f, 0.45f)) { cheio = true };
            est.style.marginTop = 18; est.style.marginBottom = 40;
            col.Add(est);

            _telaIniMenu = new VisualElement();
            col.Add(_telaIniMenu);
            var rod = Rotulo(col, "v1.0 · " + (Progresso.TemSave ? "save encontrado" : "nenhum save ainda"), 16, new Color(1, 1, 1, 0.5f), nunito, false);
            rod.style.position = Position.Absolute; rod.style.bottom = 40; rod.style.left = 90;

            _telaIniLado = new VisualElement();
            _telaIniLado.style.flexGrow = 1; _telaIniLado.style.paddingLeft = 70; _telaIniLado.style.paddingTop = 150; _telaIniLado.style.paddingRight = 80;
            _telaIni.Add(_telaIniLado);

            _raiz.Add(_telaIni);
            MenuInicial();
        }

        void MenuInicial()
        {
            _telaIniMenu.Clear(); _telaIniLado.Clear();
            var primeiro = (Button)null;
            if (Progresso.TemSave && Progresso.Etapa > 0)
            {
                primeiro = ItemInicial("Continuar", () => SairTelaInicial(null));
                ItemInicial("Novo jogo", ConfirmarNovoJogo);
                ItemInicial("Capítulos", PainelCapitulos);
            }
            else primeiro = ItemInicial("Novo jogo", () => SairTelaInicial(null));
            ItemInicial("Opções", () => { _telaIniLado.Clear(); _telaIniLado.Add(PainelOpcoes()); });
            ItemInicial("Créditos", () => { _telaIniLado.Clear(); _telaIniLado.Add(TextoCreditos(false)); });
            ItemInicial("Sair", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            primeiro?.Focus();
        }

        Button ItemInicial(string texto, System.Action acao)
        {
            var b = new Button(() => { Som.Tocar("clique", 0.5f); acao(); }) { text = texto };
            b.style.backgroundColor = Color.clear; Borda(b, 0, Color.clear);
            b.style.borderLeftWidth = 4; b.style.borderLeftColor = Color.clear;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.style.fontSize = 34; b.style.color = new Color(0.95f, 0.93f, 0.86f);
            b.style.paddingLeft = 18; b.style.height = 58; b.style.marginBottom = 6; b.style.width = 420;
            if (cinzel) b.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(cinzel));
            void Aceso(bool sim)
            {
                b.style.borderLeftColor = sim ? new Color(1f, 0.86f, 0.45f) : Color.clear;
                b.style.color = sim ? new Color(1f, 0.92f, 0.65f) : new Color(0.95f, 0.93f, 0.86f);
                b.style.backgroundColor = sim ? new Color(1f, 1f, 1f, 0.06f) : Color.clear;
            }
            b.RegisterCallback<PointerEnterEvent>(_ => Aceso(true));
            b.RegisterCallback<PointerLeaveEvent>(_ => Aceso(false));
            b.RegisterCallback<FocusInEvent>(_ => Aceso(true));
            b.RegisterCallback<FocusOutEvent>(_ => Aceso(false));
            _telaIniMenu.Add(b);
            return b;
        }

        void ConfirmarNovoJogo()
        {
            _telaIniLado.Clear();
            var t = Rotulo(_telaIniLado, "Começar do zero?", 40, Color.white, cinzel, true); Sombra(t);
            var d = Rotulo(_telaIniLado, "O progresso salvo (capítulos, mochila, equipamento e mapa) será apagado. Não dá para desfazer.", 24, new Color(0.95f, 0.93f, 0.86f), nunito, false);
            d.style.whiteSpace = WhiteSpace.Normal; d.style.marginTop = 14; d.style.maxWidth = 760;
            var linha = new VisualElement(); linha.style.flexDirection = FlexDirection.Row; linha.style.marginTop = 30;
            linha.Add(BotaoTexto("Sim, apagar e começar", new Color(0.85f, 0.45f, 0.4f), () =>
            {
                Progresso.ApagarSave();
                TituloPassou = true; NaTelaInicial = false;
                Time.timeScale = 1f; Jogo.Pausado = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            }));
            linha.Add(BotaoTexto("Voltar", Ouro, MenuInicial));
            _telaIniLado.Add(linha);
        }

        /// <summary>Lista dos capítulos: os feitos levam até a estátua de viagem do reino.</summary>
        void PainelCapitulos()
        {
            _telaIniLado.Clear();
            var t = Rotulo(_telaIniLado, "Capítulos", 40, Color.white, cinzel, true); Sombra(t);
            var dica = Rotulo(_telaIniLado, "Capítulos concluídos podem ser visitados de novo pela estátua de viagem do reino.", 20, OuroClaro, nunito, false);
            dica.style.whiteSpace = WhiteSpace.Normal; dica.style.marginTop = 6; dica.style.marginBottom = 16;
            var lista = new ScrollView(); lista.style.maxHeight = 720;
            _telaIniLado.Add(lista);

            void Linha(string cap, string nome, string regiaoId, int estado)   // 0 bloqueado, 1 atual, 2 feito
            {
                var l = new VisualElement(); l.style.flexDirection = FlexDirection.Row; l.style.alignItems = Align.Center;
                l.style.height = 62; l.style.marginBottom = 8; l.style.paddingLeft = 18; l.style.paddingRight = 18;
                Redondo(l, 14); l.style.backgroundColor = new Color(0.08f, 0.1f, 0.16f, estado == 0 ? 0.35f : 0.7f);
                Borda(l, 2, estado == 1 ? new Color(1f, 0.86f, 0.45f) : new Color(Ouro.r, Ouro.g, Ouro.b, 0.35f));
                var c = Rotulo(l, cap, 18, OuroClaro, nunito, true); c.style.width = 130;
                var n = Rotulo(l, estado == 0 ? "???" : nome, 26, estado == 0 ? new Color(1, 1, 1, 0.4f) : Color.white, cinzel, true); n.style.flexGrow = 1;
                string st = estado == 2 ? "Concluído" : estado == 1 ? "Em andamento" : "Bloqueado";
                Rotulo(l, st, 18, estado == 2 ? VerdeVida : estado == 1 ? new Color(1f, 0.86f, 0.45f) : new Color(1, 1, 1, 0.4f), nunito, true).style.marginRight = 16;
                if (estado > 0)
                {
                    var est = EstatuaDoReino(regiaoId);
                    if (est)
                    {
                        var b = new Button(() => SairTelaInicial(() => est.ViajarAqui())) { text = "Ir" };
                        b.style.height = 40; b.style.width = 70; Redondo(b, 20); b.style.backgroundColor = Ouro; Borda(b, 2, Creme);
                        b.style.color = Ardosia; b.style.fontSize = 20; b.style.unityFontStyleAndWeight = FontStyle.Bold;
                        l.Add(b);
                    }
                }
                lista.Add(l);
            }

            bool comecou = Progresso.Etapa > 0;
            Linha("Prólogo", "O Sorteio", "pedraluz", Progresso.Etapa >= 11 ? 2 : 1);
            Linha("Capítulo 1", "A ponte dos formulários", "brumavale", Capitulos.Feito(1) ? 2 : Progresso.Etapa >= 11 ? 1 : 0);
            var caps = Capitulos.Atual ? Capitulos.Atual.Todos : null;
            if (caps != null)
            {
                var ordenados = new List<Capitulo>(caps);
                ordenados.Sort((x, y) => x.cap.CompareTo(y.cap));
                foreach (var c in ordenados)
                {
                    int e = c.Feito ? 2 : (comecou && Capitulos.Feito(1) && Capitulos.Liberado(c.cap) ? 1 : 0);
                    Linha("Capítulo " + c.cap, c.titulo, c.regiaoId, e);
                }
            }
            var voltar = BotaoTexto("Voltar", Ouro, MenuInicial); voltar.style.marginTop = 20; voltar.style.alignSelf = Align.FlexStart;
            _telaIniLado.Add(voltar);
        }

        static Estatua EstatuaDoReino(string regiaoId)
        {
            Estatua melhor = null; float md = float.MaxValue;
            var r = Terreno.RegiaoPorId(regiaoId);
            if (r == null) return null;
            foreach (var e in Estatua.Todas)
            {
                if (!e || !Progresso.Estatuas.Contains(e.id)) continue;
                var p = e.transform.position;
                if (Terreno.RegiaoDe(p.x, p.z) != r) continue;
                float d = (p - r.centro).sqrMagnitude;
                if (d < md) { md = d; melhor = e; }
            }
            return melhor;
        }

        void SairTelaInicial(System.Action depois)
        {
            TituloPassou = true;
            StartCoroutine(SairTela(depois));
        }

        IEnumerator SairTela(System.Action depois)
        {
            _telaIni.pickingMode = PickingMode.Ignore;
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { _telaIni.style.opacity = 1f - t / 0.6f; yield return null; }
            _telaIni.RemoveFromHierarchy(); _telaIni = null;
            NaTelaInicial = false;
            Jogo.Pausado = false; Time.timeScale = 1f;
            UnityEngine.Cursor.lockState = CursorLockMode.Locked; UnityEngine.Cursor.visible = false;
            depois?.Invoke();
        }

        // ------------------------------------------------------------------ créditos

        VisualElement TextoCreditos(bool rolo)
        {
            var c = new VisualElement();
            c.style.alignItems = rolo ? Align.Center : Align.FlexStart;
            void Titulo(string s) { var l = Rotulo(c, s, rolo ? 30 : 26, new Color(1f, 0.86f, 0.45f), cinzel, true); Sombra(l); l.style.marginTop = rolo ? 54 : 22; }
            void Nome(string s) { var l = Rotulo(c, s, rolo ? 26 : 20, Color.white, nunito, false); Sombra(l); l.style.marginTop = 6; l.style.whiteSpace = WhiteSpace.Normal; if (rolo) l.style.unityTextAlign = TextAnchor.MiddleCenter; }
            if (rolo)
            {
                var g = Rotulo(c, "HERÓI POR SORTEIO", 72, Color.white, cinzel, true); Sombra(g);
                var est = new Icone(Icone.Tipo.Estrela, 40, new Color(1f, 0.86f, 0.45f)) { cheio = true }; est.style.marginTop = 16; c.Add(est);
            }
            else { var g = Rotulo(c, "Créditos", 40, Color.white, cinzel, true); Sombra(g); }
            Titulo("Direção, história e dublagem"); Nome("Everaldo Oenning e amigos");
            Titulo("Programação, roteiro e montagem"); Nome("Claude (Anthropic), junto com o Everaldo");
            Titulo("Personagens"); Nome("Feitos para o jogo no VRoid Studio");
            Titulo("Modelos 3D"); Nome("Tripo AI · Quaternius (CC0) · modelos próprios feitos no Blender");
            Titulo("Animações"); Nome("Universal Animation Library — Quaternius (CC0)");
            Titulo("Efeitos de magia"); Nome("Magic Effects FREE — Hovl Studio");
            Titulo("Músicas"); Nome("RPG Orchestral Essentials — Jonathan Shaw");
            Titulo("Sons"); Nome("Kenney (CC0) · autores do OpenGameArt (CC0)");
            Titulo("Fontes"); Nome("Philosopher · Zen Maru Gothic (OFL)");
            Titulo("Vozes provisórias"); Nome("Piper (rhasspy) — faber, cadu, jeff (CC0), edresson (CC BY 4.0) · Microsoft Maria");
            Titulo("Motor"); Nome("Unity 6 · URP · UniVRM (MIT) · MCP for Unity (MIT)");
            if (rolo)
            {
                Titulo("Agradecimentos"); Nome("A todos que jogaram, riram e perderam para o porco.");
                var fim = Rotulo(c, "E o porco. O porco nunca foi pego.", 34, OuroClaro, cinzel, true); Sombra(fim); fim.style.marginTop = 140;
                var obr = Rotulo(c, "Obrigado por jogar!", 26, Color.white, nunito, true); Sombra(obr); obr.style.marginTop = 30; obr.style.marginBottom = 200;
            }
            return c;
        }

        /// <summary>Créditos que sobem pela tela (fim do jogo). Qualquer botão acelera; Esc pula.</summary>
        public IEnumerator RolarCreditos()
        {
            Jogo.EmCena = true;
            Musica.Atual?.Fixar("creditos");
            _creditos = new VisualElement();
            _creditos.style.position = Position.Absolute; _creditos.style.left = 0; _creditos.style.right = 0; _creditos.style.top = 0; _creditos.style.bottom = 0;
            _creditos.style.backgroundColor = new Color(0.03f, 0.03f, 0.07f, 1f);
            _creditos.style.overflow = Overflow.Hidden; _creditos.style.opacity = 0f;
            _creditosRolo = TextoCreditos(true);
            _creditosRolo.style.position = Position.Absolute; _creditosRolo.style.left = 0; _creditosRolo.style.right = 0;
            _creditos.Add(_creditosRolo);
            var pula = Rotulo(_creditos, "Segure para acelerar · Esc para pular", 16, new Color(1, 1, 1, 0.45f), nunito, false);
            pula.style.position = Position.Absolute; pula.style.right = 40; pula.style.bottom = 26;
            _raiz.Add(_creditos);

            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) { _creditos.style.opacity = t; yield return null; }
            _creditos.style.opacity = 1f;
            yield return null;   // um quadro para medir o tamanho do texto
            float alturaTela = _raiz.resolvedStyle.height > 0 ? _raiz.resolvedStyle.height : 1080f;
            _rolo = alturaTela;
            _roloFim = -_creditosRolo.resolvedStyle.height;
            if (float.IsNaN(_roloFim) || _roloFim > -500f) _roloFim = -3200f;
            _rolando = true;
            while (_rolando && _rolo > _roloFim)
            {
                bool rapido = (Controles.Atacar != null && Controles.Atacar.IsPressed()) || (Controles.Pular != null && Controles.Pular.IsPressed());
                _rolo -= Time.unscaledDeltaTime * (rapido ? 360f : 70f);
                _creditosRolo.style.top = _rolo;
                if (Controles.Pausar != null && Controles.Pausar.WasPressedThisFrame()) break;
                yield return null;
            }
            _rolando = false;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) { _creditos.style.opacity = 1f - t; yield return null; }
            _creditos.RemoveFromHierarchy(); _creditos = null;
            Musica.Atual?.Liberar();
            Jogo.EmCena = false;
            Jogo.Aviso("O reino é seu. Explore à vontade!");
        }
    }
}
