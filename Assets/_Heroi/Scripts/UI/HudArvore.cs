using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>Aba Habilidades: um galho por skill (desbloquear → Nv 2 → Nv 3 → Ascensão → Nv 4 → Nv 5), com os itens e onde achar.</summary>
    public partial class Hud
    {
        int _arvQuem, _arvSlot, _arvPasso;       // passo: 0 desbloquear, 1–5 nível, 6 ascensão
        string _arvItem;

        static readonly Color Texto = new(0.95f, 0.93f, 0.86f), Cinza = new(0.36f, 0.38f, 0.46f), Verde = new(0.36f, 0.62f, 0.3f), Vermelho = new(0.72f, 0.3f, 0.26f);

        VisualElement Botao(VisualElement pai, string texto, float tam, Color fundo, System.Action acao)
        {
            var b = Rotulo(pai, texto, tam, Color.white, nunito, true);
            b.pickingMode = PickingMode.Position;
            b.style.backgroundColor = fundo; Redondo(b, 12); b.style.alignSelf = Align.FlexStart; b.style.whiteSpace = WhiteSpace.Normal;
            b.style.paddingLeft = 14; b.style.paddingRight = 14; b.style.paddingTop = 5; b.style.paddingBottom = 5;
            Clicavel(b, () => { acao(); });
            return b;
        }

        void Refazer() { Som.Tocar("clique", 0.5f); PreencherHabilidades(); }

        void PreencherHabilidades()
        {
            var p = _painel["Habilidades"];
            p.Clear();
            p.style.flexGrow = 1;
            var topo = new VisualElement(); Linha(topo, 18); topo.style.marginBottom = 14;
            var t = Rotulo(topo, "Árvore de skills", 38, Color.white, cinzel, true); Sombra(t);
            var pts = Rotulo(topo, $"{Habilidades.Pontos} pontos", 23, new Color(0.24f, 0.18f, 0.1f), nunito, true);
            pts.style.backgroundColor = OuroClaro; pts.style.paddingLeft = 16; pts.style.paddingRight = 16; pts.style.paddingTop = 3; pts.style.paddingBottom = 3; Redondo(pts, 16);
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var aba = new VisualElement(); Linha(aba, 8); Redondo(aba, 22); aba.style.paddingRight = 14; aba.style.paddingLeft = 4; aba.style.paddingTop = 4; aba.style.paddingBottom = 4;
                aba.style.backgroundColor = k == _arvQuem ? Creme : new Color(0.08f, 0.1f, 0.16f, 0.6f);
                aba.Add(Retrato(fotos[i], 40, Troca.CorDe((Quem)i)));
                Rotulo(aba, Troca.NOMES[i], 19, k == _arvQuem ? Ardosia : Texto, cinzel, true);
                if (!Troca.NoGrupo((Quem)i)) aba.style.opacity = 0.45f;
                aba.pickingMode = PickingMode.Position;
                Clicavel(aba, () => { _arvQuem = k; _arvSlot = 0; _arvPasso = 0; _arvItem = null; Refazer(); });
                topo.Add(aba);
            }
            p.Add(topo);

            var q = (Quem)_arvQuem;
            var corpo = new VisualElement(); corpo.style.flexDirection = FlexDirection.Row; corpo.style.flexGrow = 1;
            var galhos = new VisualElement(); galhos.style.flexGrow = 1; galhos.style.flexShrink = 1;
            for (int slot = 0; slot < 4; slot++) Galho(galhos, q, slot);
            if (q == Quem.Dario) Classes(galhos);
            corpo.Add(galhos);
            var lado = new ScrollView(ScrollViewMode.Vertical); lado.style.width = 470; lado.style.flexShrink = 0; lado.style.marginLeft = 18; lado.style.marginBottom = 20;
            lado.style.backgroundColor = Creme; Redondo(lado, 22);
            lado.contentContainer.style.paddingLeft = 22; lado.contentContainer.style.paddingRight = 22; lado.contentContainer.style.paddingTop = 16; lado.contentContainer.style.paddingBottom = 16;
            Detalhe(lado, q);
            corpo.Add(lado);
            p.Add(corpo);
        }

        void Galho(VisualElement pai, Quem q, int slot)
        {
            var s = Skills.De(q, slot);
            var linha = new VisualElement(); linha.style.flexDirection = FlexDirection.Row; linha.style.alignItems = Align.Center; linha.style.marginBottom = 12;
            linha.style.backgroundColor = new Color(0.08f, 0.1f, 0.16f, slot == _arvSlot ? 0.85f : 0.55f); Redondo(linha, 18);
            linha.style.paddingLeft = 12; linha.style.paddingTop = 10; linha.style.paddingBottom = 10; linha.style.paddingRight = 12;
            var fig = Figura(s.icone, 70); linha.Add(fig);
            var nomes = new VisualElement(); nomes.style.width = 215; nomes.style.marginLeft = 12;
            var n = Rotulo(nomes, s.nome, 19, Color.white, nunito, true); n.style.whiteSpace = WhiteSpace.Normal;
            Rotulo(nomes, (slot == 3 ? "Tecla 4 · suprema" : $"Tecla {slot + 1}") + " · " + Habilidades.TempoTexto(Habilidades.RecargaTotal(q, slot)), 14, OuroClaro, nunito, true);
            linha.Add(nomes);

            bool aberta = Habilidades.Desbloqueada(q, slot);
            int nivel = Habilidades.Nivel(q, slot);
            bool asc = Habilidades.Ascendido(q);
            // passos do galho, na ordem
            var passos = new (int passo, string rotulo, bool feito)[]
            {
                (0, "Liberar", aberta), (2, "2", aberta && nivel >= 2), (3, "3 ★", aberta && nivel >= 3),
                (6, "Asc.", asc), (4, "4", nivel >= 4), (5, "5", nivel >= 5),
            };
            bool anteriorFeito = true;
            foreach (var (passo, rotulo, feito) in passos)
            {
                if (passo == 0 && Habilidades.NivelPedido(slot) == 0) continue;
                if (passo != 0)
                {
                    var fio = new VisualElement(); fio.style.width = 16; fio.style.height = 4; fio.style.backgroundColor = feito ? OuroClaro : new Color(1, 1, 1, 0.18f); linha.Add(fio);
                }
                bool proximo = !feito && anteriorFeito;
                var no = new VisualElement(); no.style.minWidth = 54; no.style.height = 54; Redondo(no, 27); no.style.alignItems = Align.Center; no.style.justifyContent = Justify.Center;
                no.style.paddingLeft = 6; no.style.paddingRight = 6;
                no.style.backgroundColor = feito ? OuroClaro : proximo ? new Color(0.25f, 0.4f, 0.62f) : new Color(0.2f, 0.22f, 0.3f);
                bool sel = slot == _arvSlot && passo == _arvPasso;
                Borda(no, sel ? 4 : 2, sel ? Color.white : new Color(1, 1, 1, 0.3f));
                Rotulo(no, passo == 0 || passo == 6 ? rotulo : "Nv " + rotulo, 14, feito ? Ardosia : Color.white, nunito, true);
                no.pickingMode = PickingMode.Position;
                int sl = slot, ps = passo;
                Clicavel(no, () => { _arvSlot = sl; _arvPasso = ps; _arvItem = null; Refazer(); });
                linha.Add(no);
                anteriorFeito = feito;
            }
            pai.Add(linha);
        }

        void Classes(VisualElement pai)
        {
            var l = new VisualElement(); l.style.flexDirection = FlexDirection.Row; l.style.flexWrap = Wrap.Wrap; l.style.alignItems = Align.Center;
            var tc = Rotulo(l, "Classe (muda a skill 1):", 17, Texto, nunito, true); tc.style.marginRight = 10; Sombra(tc);
            foreach (var cl in Habilidades.CLASSES)
            {
                string id = cl.id;
                bool lib = Habilidades.ClasseLiberada(id), eq = Habilidades.ClasseEquipada == id;
                var b = Botao(l, lib ? cl.nome : $"{cl.nome} (1 ponto)", 15, eq ? new Color(0.75f, 0.55f, 0.15f) : lib ? new Color(0.3f, 0.45f, 0.62f) : new Color(0.45f, 0.3f, 0.62f),
                    () => { if (Habilidades.ClasseLiberada(id)) Habilidades.EquiparClasse(id); else Habilidades.LiberarClasse(id); _arvSlot = 0; Refazer(); });
                b.style.marginRight = 8; b.style.marginBottom = 6;
            }
            pai.Add(l);
        }

        void Linha3(VisualElement pai, string texto, float tam, Color cor, float cima = 6f, bool negrito = false)
        {
            var r = Rotulo(pai, texto, tam, cor, nunito, negrito); r.style.whiteSpace = WhiteSpace.Normal; r.style.marginTop = cima;
        }

        void Detalhe(VisualElement lado, Quem q)
        {
            int slot = _arvSlot; var s = Skills.De(q, slot);
            bool aberta = Habilidades.Desbloqueada(q, slot);
            int nivel = Habilidades.Nivel(q, slot), max = Habilidades.NivelMax(q);
            Linha3(lado, s.nome, 26, Ardosia, 0, true);
            Linha3(lado, s.texto, 16, Cinza);
            Linha3(lado, aberta ? $"Nível {nivel} de {max} · recarga {Habilidades.TempoTexto(Habilidades.RecargaTotal(q, slot))}" : "Bloqueada", 16, new Color(0.6f, 0.45f, 0.15f), 8, true);
            if (slot == 3) Linha3(lado, "Suprema: só sai quando você controla " + Troca.NOMES[(int)q] + ".", 14, Cinza);

            if (_arvPasso == 0 && !aberta)
            {
                int pede = Habilidades.NivelPedido(slot);
                Linha3(lado, $"Para desbloquear: nível {pede} do grupo (agora {Jogo.Nivel}) e 1 ponto. Não pede itens.", 17, Jogo.Nivel >= pede && Habilidades.Pontos > 0 ? Verde : Vermelho, 14, true);
                var b = Botao(lado, "Desbloquear", 18, Jogo.Nivel >= pede && Habilidades.Pontos > 0 ? Verde : new Color(0.55f, 0.55f, 0.6f), () => { Habilidades.Desbloquear(q, slot); Refazer(); });
                b.style.marginTop = 10;
            }
            else if (_arvPasso == 6)
            {
                Linha3(lado, "A Ascensão vale para as 4 skills de " + Troca.NOMES[(int)q] + " e libera os níveis 4 e 5.", 16, Ardosia, 14, true);
                if (Habilidades.Ascendido(q)) Linha3(lado, "Já ascendeu.", 16, Verde, 8, true);
                else
                {
                    Itens(lado, new[] { ("pedra_ascensao", 1) });
                    var b = Botao(lado, "Ascender", 18, Mochila.Tem("pedra_ascensao", 1) ? new Color(0.8f, 0.55f, 0.15f) : new Color(0.55f, 0.55f, 0.6f), () => { Habilidades.Ascender(q); Refazer(); });
                    b.style.marginTop = 10;
                }
            }
            else
            {
                int alvo = _arvPasso < 2 ? Mathf.Min(nivel + 1, 5) : _arvPasso;
                Linha3(lado, $"Nv {alvo}: +25% de dano ou cura e -7% de recarga" + (alvo == 3 ? " · abre o aprimoramento ★" : ""), 16, Ardosia, 14, true);
                if (nivel >= alvo) Linha3(lado, "Você já tem este nível.", 16, Verde, 6, true);
                else
                {
                    var custo = Habilidades.Custo(q, alvo);
                    Itens(lado, custo);
                    Linha3(lado, $"E 1 ponto de habilidade (você tem {Habilidades.Pontos}).", 15, Habilidades.Pontos > 0 ? Verde : Vermelho, 8, true);
                    string porque = !aberta ? "Desbloqueie a skill antes" : alvo > nivel + 1 ? "Suba o nível anterior antes" : alvo > max ? "Precisa da Ascensão antes" : null;
                    bool pode = porque == null && Habilidades.Pontos > 0 && Mochila.TemTudo(custo);
                    if (porque != null) Linha3(lado, porque + ".", 15, Vermelho, 6, true);
                    var b = Botao(lado, $"Subir para Nv {alvo}", 18, pode ? Verde : new Color(0.55f, 0.55f, 0.6f), () => { if (porque == null) Habilidades.Melhorar(q, slot); else Jogo.Aviso(porque); Refazer(); });
                    b.style.marginTop = 10;
                }
            }

            // aprimoramento do Nv 3
            Linha3(lado, "★ Aprimoramento (Nv 3) — escolha um, pode trocar quando quiser", 16, Ardosia, 18, true);
            int escolhido = Habilidades.RamoEscolhido(q, slot);
            for (int i = 1; i <= 2; i++)
            {
                int k = i; var r = i == 1 ? s.a : s.b;
                var c = new VisualElement(); c.style.marginTop = 8; Redondo(c, 12); c.style.paddingLeft = 12; c.style.paddingRight = 12; c.style.paddingTop = 6; c.style.paddingBottom = 8;
                c.style.backgroundColor = escolhido == i ? new Color(0.98f, 0.82f, 0.4f) : new Color(0, 0, 0, 0.06f);
                Linha3(c, (escolhido == i ? "✓ " : "") + r.nome, 17, Ardosia, 0, true);
                Linha3(c, r.texto, 15, Cinza, 2);
                if (nivel < 3) c.style.opacity = 0.55f;
                c.pickingMode = PickingMode.Position;
                Clicavel(c, () => { Habilidades.EscolherRamo(q, slot, k); Refazer(); });
                lado.Add(c);
            }
        }

        /// <summary>Lista de itens do custo: quanto tem, e (clicando) onde conseguir.</summary>
        void Itens(VisualElement pai, (string id, int n)[] custo)
        {
            Linha3(pai, "Itens (clique para ver onde conseguir):", 14, Cinza, 10, true);
            foreach (var (id, n) in custo)
            {
                string item = id; var info = Mochila.Info(id); int tem = Mochila.Qtd(id);
                var l = new VisualElement(); Linha(l, 10); l.style.marginTop = 6; Redondo(l, 12); l.style.paddingLeft = 8; l.style.paddingRight = 10; l.style.paddingTop = 4; l.style.paddingBottom = 4;
                l.style.backgroundColor = _arvItem == id ? new Color(0.2f, 0.33f, 0.52f, 0.18f) : new Color(0, 0, 0, 0.06f);
                var ic = new VisualElement(); ic.style.width = 36; ic.style.height = 36; Redondo(ic, 18); ic.style.backgroundColor = new Color(0.1f, 0.12f, 0.2f); ic.style.alignItems = Align.Center; ic.style.justifyContent = Justify.Center;
                ic.Add(new Icone(Mochila.Desenho(id), 24, info != null ? info.cor : Color.white)); l.Add(ic);
                var nm = Rotulo(l, Mochila.Nome(id), 17, Ardosia, nunito, true); nm.style.flexGrow = 1;
                Rotulo(l, $"{tem} de {n}", 17, tem >= n ? Verde : Vermelho, nunito, true);
                l.pickingMode = PickingMode.Position;
                Clicavel(l, () => { _arvItem = _arvItem == item ? null : item; Refazer(); });
                pai.Add(l);
                if (_arvItem != id) continue;
                foreach (var f in Fontes.De(id))
                {
                    Linha3(pai, "• " + f.texto, 14, Ardosia, 5);
                    if (f.pontos.Count == 0) continue;
                    var fonte = f;
                    var b = Botao(pai, "Mostrar no mapa", 14, new Color(0.3f, 0.45f, 0.62f), () => MostrarNoMapa(Mochila.Nome(item), fonte.pontos));
                    b.style.marginTop = 3; b.style.marginLeft = 14;
                }
            }
        }
    }
}
