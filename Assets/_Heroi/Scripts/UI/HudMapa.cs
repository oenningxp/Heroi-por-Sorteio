using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>Navegação do mapa (M): botões de zoom, lista de reinos, filtros, marcador próprio e as marcas de "onde achar".</summary>
    public partial class Hud
    {
        bool _fMissoes = true, _fEstatuas = true, _fBaus, _fPlantas;
        readonly List<(Vector3 pos, string nome)> _marcasFonte = new();
        string _marcasTitulo = "";
        const string MARCA = "marca:";

        static Vector3? MarcaPropria
        {
            get
            {
                foreach (var f in Progresso.Flags)
                {
                    if (!f.StartsWith(MARCA)) continue;
                    var p = f.Substring(MARCA.Length).Split(':');
                    if (p.Length == 2 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int z)) return new Vector3(x, Terreno.Altura(x, z), z);
                }
                return null;
            }
        }

        static void PorMarca(Vector3? p)
        {
            Progresso.Flags.RemoveWhere(f => f.StartsWith(MARCA));
            if (p is { } v) Progresso.Flags.Add($"{MARCA}{Mathf.RoundToInt(v.x)}:{Mathf.RoundToInt(v.z)}");
        }

        Vector2 TamanhoFolha()
        {
            float jw = _mapaJanela.resolvedStyle.width, jh = _mapaJanela.resolvedStyle.height;
            float asp = mapaMundo ? mapaMundo.width / (float)mapaMundo.height : (Terreno.X1 - Terreno.X0) / (Terreno.Z1 - Terreno.Z0);
            float bh = jh, bw = bh * asp;
            if (bw < jw) { bw = jw; bh = bw / asp; }
            return new Vector2(bw, bh);
        }

        /// <summary>Muda o zoom mantendo parado o ponto da janela indicado.</summary>
        void Zoom(float fator, Vector2? foco = null)
        {
            if (_mapaJanela == null) return;
            var meio = foco ?? new Vector2(_mapaJanela.resolvedStyle.width, _mapaJanela.resolvedStyle.height) / 2f;
            float velho = _mapaZoom;
            _mapaZoom = Mathf.Clamp(_mapaZoom * fator, 1f, ZOOM_MAX);
            _mapaPos = meio - (meio - _mapaPos) * (_mapaZoom / velho);
            AjustarMapa();
        }

        const float ZOOM_MAX = 7f;

        void CentrarEm(Vector3 mundo, float zoom)
        {
            _mapaZoom = Mathf.Clamp(zoom, 1f, ZOOM_MAX);
            var t = TamanhoFolha() * _mapaZoom; var uv = MapaUV(mundo);
            _mapaPos = new Vector2(_mapaJanela.resolvedStyle.width / 2f - uv.x * t.x, _mapaJanela.resolvedStyle.height / 2f - uv.y * t.y);
            AjustarMapa();
        }

        void ExtrasDoMapa(VisualElement jan, VisualElement lado)
        {
            // botões + e − no canto do mapa
            var bts = new VisualElement(); bts.style.position = Position.Absolute; bts.style.right = 14; bts.style.bottom = 14;
            foreach (var (txt, f) in new[] { ("+", 1.3f), ("−", 1f / 1.3f) })
            {
                float fator = f;
                var b = Rotulo(bts, txt, 30, Color.white, nunito, true); b.style.width = 48; b.style.height = 48; Redondo(b, 24);
                b.style.unityTextAlign = TextAnchor.MiddleCenter; b.style.marginTop = 8; b.style.backgroundColor = new Color(0.14f, 0.18f, 0.28f, 0.92f); Borda(b, 2, Ouro);
                Clicavel(b, () => { Som.Tocar("clique", 0.4f); Zoom(fator); });
                b.RegisterCallback<PointerDownEvent>(ev => ev.StopPropagation());
            }
            jan.Add(bts);

            // botão direito: marcador próprio (clicar em cima dele de novo tira)
            jan.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 1) return;
                var t = TamanhoFolha() * _mapaZoom;
                Vector2 uv = ((Vector2)ev.localPosition - _mapaPos) / t;
                var p = new Vector3(Terreno.X1 - uv.x * (Terreno.X1 - Terreno.X0), 0f, Terreno.Z0 + uv.y * (Terreno.Z1 - Terreno.Z0));
                var antes = MarcaPropria;
                bool tirar = antes is { } a && Vector2.Distance(MapaUV(a) * t, uv * t) < 26f;
                PorMarca(tirar ? null : p);
                Som.Tocar("clique", 0.6f); PreencherMapa(false);
            });

            var filtros = new VisualElement(); filtros.style.flexDirection = FlexDirection.Row; filtros.style.flexWrap = Wrap.Wrap; filtros.style.marginTop = 12;
            void Filtro(string nome, System.Func<bool> ler, System.Action virar)
            {
                var b = Rotulo(filtros, nome, 15, Color.white, nunito, true);
                b.style.paddingLeft = 12; b.style.paddingRight = 12; b.style.paddingTop = 4; b.style.paddingBottom = 4; Redondo(b, 12); b.style.marginRight = 8; b.style.marginBottom = 6;
                void Pintar() => b.style.backgroundColor = ler() ? new Color(0.36f, 0.6f, 0.3f) : new Color(0.3f, 0.32f, 0.4f);
                Pintar();
                Clicavel(b, () => { virar(); Pintar(); Som.Tocar("clique", 0.4f); PreencherMapa(false); });
            }
            Filtro("Missões", () => _fMissoes, () => _fMissoes = !_fMissoes);
            Filtro("Estátuas", () => _fEstatuas, () => _fEstatuas = !_fEstatuas);
            Filtro("Baús", () => _fBaus, () => _fBaus = !_fBaus);
            Filtro("Plantas", () => _fPlantas, () => _fPlantas = !_fPlantas);
            lado.Add(filtros);

            var tr = Rotulo(lado, "Ir para o reino", 18, Color.white, cinzel, true); tr.style.marginTop = 6; Sombra(tr);
            var reinos = new VisualElement(); reinos.style.flexDirection = FlexDirection.Row; reinos.style.flexWrap = Wrap.Wrap; reinos.style.marginTop = 4;
            foreach (var r in Terreno.REGIOES)
            {
                var reg = r;
                var b = Rotulo(reinos, r.nome, 14, Creme, nunito, true);
                b.style.backgroundColor = new Color(0.08f, 0.1f, 0.16f, 0.75f); b.style.paddingLeft = 9; b.style.paddingRight = 9; b.style.paddingTop = 2; b.style.paddingBottom = 2;
                Redondo(b, 10); b.style.marginRight = 6; b.style.marginBottom = 5;
                Clicavel(b, () => { Som.Tocar("clique", 0.4f); CentrarEm(reg.centro, 3f); });
            }
            lado.Add(reinos);
        }

        void MarcaBolinha(Vector3 pos, Color cor, float tam, string dica)
        {
            var q = new VisualElement(); Redondo(q, 30); Borda(q, 1.5f, Ardosia); q.style.backgroundColor = cor; q.tooltip = dica;
            MarcaMapa(pos, q, tam);
        }

        void MarcasExtras()
        {
            if (_fBaus)
                foreach (var b in Bau.Todos)
                    if (!b.Aberto && Exploracao.Vista(b.transform.position))
                        MarcaBolinha(b.transform.position, b.tipo == Bau.Tipo.Esplendido ? new Color(1f, 0.75f, 0.15f) : new Color(0.75f, 0.45f, 0.2f), 13f, "Baú fechado");
            if (_fPlantas)
                foreach (var (item, pos) in Coleta.Plantas())
                    if (Exploracao.Vista(pos)) MarcaBolinha(pos, Mochila.Info(item)?.cor ?? Color.green, 8f, Mochila.Nome(item));
            foreach (var (pos, nome) in _marcasFonte)
            {
                var ic = SombraIcone(new Icone(Icone.Tipo.Losango, 24, new Color(1f, 0.3f, 0.55f)) { cheio = true });
                ic.tooltip = nome; MarcaMapa(pos, ic, 24f);
            }
            if (MarcaPropria is { } m)
            {
                var ic = SombraIcone(new Icone(Icone.Tipo.Estrela, 28, new Color(0.45f, 1f, 0.55f)));
                ic.tooltip = "Seu marcador"; MarcaMapa(m, ic, 28f);
            }
            if (_marcasFonte.Count > 0)
            {
                var limpar = new Label($"Marcados: {_marcasTitulo} ◆  (clique para limpar)"); Fonte(limpar, nunito);
                limpar.style.fontSize = 16; limpar.style.color = Color.white; limpar.style.backgroundColor = new Color(0.55f, 0.15f, 0.35f, 0.92f);
                limpar.style.position = Position.Absolute; limpar.style.left = 14 - _mapaPos.x; limpar.style.top = 14 - _mapaPos.y;
                limpar.style.paddingLeft = 12; limpar.style.paddingRight = 12; limpar.style.paddingTop = 5; limpar.style.paddingBottom = 5; Redondo(limpar, 12);
                Clicavel(limpar, () => { _marcasFonte.Clear(); PreencherMapa(false); });
                _mapaMarcas.Add(limpar); _avisoMarcas = limpar;
            }
            else _avisoMarcas = null;
        }

        VisualElement _avisoMarcas;

        /// <summary>Chamado pela árvore de skills: abre o mapa já mostrando onde o item está.</summary>
        public void MostrarNoMapa(string titulo, List<(Vector3 pos, string nome)> pontos)
        {
            if (pontos == null || pontos.Count == 0) return;
            _marcasFonte.Clear(); _marcasFonte.AddRange(pontos); _marcasTitulo = titulo;
            var alvo = pontos[0].pos;   // o mais perto vem primeiro
            MostrarAba("Mapa");
            _mapaCentralizar = false;
            _mapaJanela.schedule.Execute(() => { _mapaCentralizar = false; CentrarEm(alvo, 3.2f); }).StartingIn(60);
        }

        /// <summary>WASD e setas movem o mapa (o jogo está pausado: usa o tempo real).</summary>
        void TecladoNoMapa(float dt)
        {
            var k = Keyboard.current;
            if (k == null || _abaAtual != "Mapa" || !Jogo.Pausado || _mapaJanela == null) return;
            Vector2 v = Vector2.zero;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x += 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            if (v != Vector2.zero) { _mapaPos += v * 900f * dt; AjustarMapa(); }
            if (k.equalsKey.isPressed || k.numpadPlusKey.isPressed) Zoom(Mathf.Exp(1.6f * dt));
            if (k.minusKey.isPressed || k.numpadMinusKey.isPressed) Zoom(Mathf.Exp(-1.6f * dt));
        }

        // ------------------------------------------------------------------ guia na tela até o marcador

        Label _guia;

        void AtualizarGuia()
        {
            var d = Dario.Atual; var m = MarcaPropria;
            bool mostra = d && d.cam && m.HasValue && !Jogo.Pausado && !Jogo.EmDialogo && !Jogo.EmCena && !Terreno.EhInterior(d.transform.position);
            if (mostra && Vector3.Distance(d.transform.position, m.Value) < 8f) { PorMarca(null); Aviso("Você chegou ao seu marcador"); mostra = false; }
            if (_guia == null)
            {
                if (!mostra) return;
                _guia = Rotulo(_raiz, "", 17, new Color(0.6f, 1f, 0.65f), nunito, true); Sombra(_guia);
                _guia.style.position = Position.Absolute; _guia.style.width = 90; _guia.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            _guia.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (!mostra) return;
            var cam = d.cam.GetComponent<Camera>();
            Vector3 alvo = m.Value + Vector3.up * 2f;
            Vector3 vp = cam.WorldToViewportPoint(alvo);
            if (vp.z < 0f) { vp.x = vp.x > 0.5f ? 0f : 1f; vp.y = 0.5f; }   // atrás: vai para a borda do lado
            float w = _raiz.resolvedStyle.width, h = _raiz.resolvedStyle.height;
            _guia.style.left = Mathf.Clamp(vp.x, 0.04f, 0.96f) * w - 45f;
            _guia.style.top = (1f - Mathf.Clamp(vp.y, 0.1f, 0.86f)) * h - 24f;
            _guia.text = $"◆\n{Mathf.RoundToInt(Vector3.Distance(d.transform.position, m.Value))} m";
        }
    }
}
