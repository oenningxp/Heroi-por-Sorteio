using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>A barra das skills 1–4, a roda de personagens (segurar Q) e a árvore de skills do menu.</summary>
    public partial class Hud
    {
        // ------------------------------------------------------------------ barra 1–4

        class Casa { public VisualElement raiz, botao, figura, sombra; public AnelVida anel; public Label tempo, tecla; public string icone; public int visto = -999; }
        readonly Casa[] _casas = new Casa[4];
        Label _nomeMira;

        static VisualElement Figura(string icone, float tam)
        {
            var f = new VisualElement(); f.pickingMode = PickingMode.Ignore;
            f.style.width = tam; f.style.height = tam; Redondo(f, tam * 0.2f); f.style.overflow = Overflow.Hidden;
            var t = IconesSkills.Pegar(icone);
            if (t) { f.style.backgroundImage = new StyleBackground(t); f.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); }
            else f.style.backgroundColor = new Color(0.2f, 0.33f, 0.52f);
            return f;
        }

        /// <summary>As quatro skills em cruz: 1 à esquerda, 2 em cima, 3 à direita e a suprema embaixo.</summary>
        void CriarBarraSkills()
        {
            const float LADO = 260f, C = LADO / 2f;
            var cruz = Caixa(_raiz, null, null, 228, 26, LADO, LADO);
            var centros = new[] { new Vector2(C - 84, C), new Vector2(C, C - 84), new Vector2(C + 84, C), new Vector2(C, C + 80) };
            for (int i = 0; i < 4; i++)
            {
                var c = new Casa();
                float tam = i == 3 ? 86 : 72;
                c.raiz = new VisualElement(); c.raiz.pickingMode = PickingMode.Ignore; c.raiz.style.position = Position.Absolute; c.raiz.style.alignItems = Align.Center;
                c.raiz.style.left = centros[i].x - tam / 2f; c.raiz.style.top = centros[i].y - tam / 2f; c.raiz.style.width = tam;
                c.botao = new VisualElement(); c.botao.style.width = tam; c.botao.style.height = tam;
                c.figura = Figura("", tam); c.botao.Add(c.figura);
                c.sombra = new VisualElement(); c.sombra.style.position = Position.Absolute; c.sombra.style.left = 0; c.sombra.style.right = 0; c.sombra.style.bottom = 0;
                c.sombra.style.backgroundColor = new Color(0.04f, 0.05f, 0.1f, 0.68f); c.botao.Add(c.sombra);
                var aro = new VisualElement(); aro.style.position = Position.Absolute; aro.style.left = 0; aro.style.top = 0; aro.style.width = tam; aro.style.height = tam; Redondo(aro, tam * 0.2f);
                Borda(aro, 3, i == 3 ? OuroClaro : new Color(1, 1, 1, 0.85f)); c.botao.Add(aro);
                c.tempo = Rotulo(c.botao, "", tam * 0.3f, Color.white, nunito, true); Sombra(c.tempo);
                c.tempo.style.position = Position.Absolute; c.tempo.style.left = 0; c.tempo.style.right = 0; c.tempo.style.top = tam * 0.28f; c.tempo.style.unityTextAlign = TextAnchor.MiddleCenter;
                c.raiz.Add(c.botao);
                c.tecla = Rotulo(c.raiz, (i + 1).ToString(), 16, new Color(0.16f, 0.13f, 0.1f), cinzel, true);
                c.tecla.style.backgroundColor = OuroClaro; Redondo(c.tecla, 9); c.tecla.style.paddingLeft = 8; c.tecla.style.paddingRight = 8; c.tecla.style.marginTop = -11;
                cruz.Add(c.raiz);
                _casas[i] = c;
            }
            // o nome só aparece enquanto se mira, em cima da cruz
            _nomeMira = Rotulo(cruz, "", 17, Color.white, nunito, true); Sombra(_nomeMira);
            _nomeMira.style.position = Position.Absolute; _nomeMira.style.left = 0; _nomeMira.style.right = 0; _nomeMira.style.top = -22; _nomeMira.style.unityTextAlign = TextAnchor.MiddleCenter;
        }

        static string TeclaSkill(int i)
        {
            if (Controles.Atual == Controles.Dispositivo.Teclado) return (i + 1).ToString();
            bool ps = Controles.Atual == Controles.Dispositivo.PlayStation;
            string[] b = ps ? new[] { "□", "△", "○", "✕" } : new[] { "X", "Y", "B", "A" };
            return (ps ? "R1+" : "RB+") + b[i];
        }

        void AtualizarHabilidades()
        {
            AtualizarRoda();
            if (_casas[0] == null) return;
            var q = Troca.Ativo;
            for (int i = 0; i < 4; i++)
            {
                var c = _casas[i]; var s = Skills.De(q, i);
                if (c.icone != s.icone + q) 
                {
                    var t = IconesSkills.Pegar(s.icone);
                    if (t) { c.figura.style.backgroundImage = new StyleBackground(t); c.icone = s.icone + q; }
                }
                bool aberta = Habilidades.Desbloqueada(q, i);
                float falta = Troca.Fichas[(int)q].recarga[i];
                float pronto = !aberta ? 0f : Habilidades.Prontidao(q, i);
                c.sombra.style.height = Length.Percent((1f - pronto) * 100f);
                int v = !aberta ? -1 : falta > 0f ? Mathf.CeilToInt(falta) : 0;
                if (v != c.visto) { c.visto = v; c.tempo.text = v < 0 ? $"Nv {Habilidades.NivelPedido(i)}" : v > 0 ? Habilidades.TempoTexto(falta) : ""; }
                float pulso = Habilidades.Mirando == i ? 1.12f : i == 3 && pronto >= 1f ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                c.botao.style.scale = new Scale(new Vector3(pulso, pulso, 1));
                string tecla = TeclaSkill(i);
                if (c.tecla.text != tecla) c.tecla.text = tecla;
            }
            string mira = Habilidades.Mirando >= 0 ? Skills.De(q, Habilidades.Mirando).nome : "";
            if (_nomeMira.text != mira) _nomeMira.text = mira;
        }

        // ------------------------------------------------------------------ roda de personagens

        VisualElement _roda;
        readonly VisualElement[] _rodaItem = new VisualElement[4];
        Label _rodaNome;

        void CriarRoda()
        {
            _roda = Caixa(_raiz, 0, 0, 0, 0, -1, -1);
            _roda.style.backgroundColor = new Color(0.04f, 0.06f, 0.12f, 0.45f);
            _roda.style.alignItems = Align.Center; _roda.style.justifyContent = Justify.Center;
            var disco = new VisualElement(); disco.pickingMode = PickingMode.Ignore; disco.style.width = 560; disco.style.height = 560; Redondo(disco, 280);
            disco.style.backgroundColor = new Color(0.07f, 0.09f, 0.16f, 0.82f); Borda(disco, 4, Ouro);
            _roda.Add(disco);
            var fotos = new[] { retratoDario, retratoCelestina, retratoLira, retratoHilda };
            var pos = new[] { new Vector2(195, 22), new Vector2(368, 195), new Vector2(195, 368), new Vector2(22, 195) };
            for (int i = 0; i < 4; i++)
            {
                var item = new VisualElement(); item.pickingMode = PickingMode.Ignore; item.style.position = Position.Absolute;
                item.style.left = pos[i].x - 4; item.style.top = pos[i].y - 4; item.style.width = 170; item.style.alignItems = Align.Center;
                var r = Retrato(fotos[i], 128, Troca.CorDe((Quem)i)); item.Add(r);
                var n = Rotulo(item, Troca.NOMES[i], 20, Color.white, cinzel, true); Sombra(n);
                disco.Add(item); _rodaItem[i] = item;
            }
            _rodaNome = Rotulo(disco, "", 17, Creme, nunito, true); Sombra(_rodaNome);
            _rodaNome.style.position = Position.Absolute; _rodaNome.style.left = 190; _rodaNome.style.width = 180; _rodaNome.style.top = 250;
            _rodaNome.style.unityTextAlign = TextAnchor.MiddleCenter; _rodaNome.style.whiteSpace = WhiteSpace.Normal;
        }

        void AtualizarRoda()
        {
            bool aberta = Troca.RodaAberta;
            if (_roda == null) { if (!aberta) return; CriarRoda(); }
            _roda.style.display = aberta ? DisplayStyle.Flex : DisplayStyle.None;
            if (!aberta) return;
            _roda.BringToFront();
            for (int i = 0; i < 4; i++)
            {
                var q = (Quem)i; bool tem = i == (int)Troca.Ativo || Troca.NoGrupo(q);
                bool sel = i == Troca.RodaEscolha;
                _rodaItem[i].style.opacity = !tem ? 0.25f : sel ? 1f : 0.7f;
                float k = sel ? 1.18f : 1f;
                _rodaItem[i].style.scale = new Scale(new Vector3(k, k, 1));
                var retrato = _rodaItem[i].ElementAt(0);
                Borda(retrato, sel ? 6 : 2, sel ? OuroClaro : new Color(1, 1, 1, 0.5f));
            }
            var e = (Quem)Troca.RodaEscolha;
            var f = Troca.Fichas[(int)e];
            _rodaNome.text = e != Troca.Ativo && !Troca.NoGrupo(e) ? "Ainda não está no grupo" : f.caida > 0f ? $"Tonta ({Mathf.CeilToInt(f.caida)} s)" : $"Vida {Mathf.RoundToInt(Troca.Vida01(e) * 100f)}%";
        }
    }
}
