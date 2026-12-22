using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>O bilhete dourado do sorteio: cai girando no meio da tela, com o nome do sorteado, e depois vai para o canto.</summary>
    public partial class Hud
    {
        VisualElement _bilhete; readonly List<(Icone i, float fase)> _brilhos = new();
        Coroutine _animBilhete;

        public void Bilhete(string nome)
        {
            FecharBilhete();
            const float L = 900f, A = 340f;
            _bilhete = new VisualElement { pickingMode = PickingMode.Ignore };
            var s = _bilhete.style;
            s.position = Position.Absolute; s.width = L; s.height = A; s.left = Length.Percent(50); s.marginLeft = -L / 2f; s.top = 250; s.opacity = 0f;
            _bilhete.generateVisualContent += mgc =>
            {
                var p = mgc.painter2D; var r = new Rect(0, 0, L, A); const float C = 26f, DENTE = 30f;
                void Forma(float m)
                {
                    float x0 = m, y0 = m, x1 = r.width - m, y1 = r.height - m, my = r.height / 2f;
                    p.BeginPath();
                    p.MoveTo(new Vector2(x0 + C, y0)); p.LineTo(new Vector2(x1 - C, y0)); p.ArcTo(new Vector2(x1, y0), new Vector2(x1, y0 + C), C);
                    p.LineTo(new Vector2(x1, my - DENTE)); p.Arc(new Vector2(x1, my), DENTE, -90f, 90f, ArcDirection.CounterClockwise);
                    p.LineTo(new Vector2(x1, y1 - C)); p.ArcTo(new Vector2(x1, y1), new Vector2(x1 - C, y1), C);
                    p.LineTo(new Vector2(x0 + C, y1)); p.ArcTo(new Vector2(x0, y1), new Vector2(x0, y1 - C), C);
                    p.LineTo(new Vector2(x0, my + DENTE)); p.Arc(new Vector2(x0, my), DENTE, 90f, -90f, ArcDirection.CounterClockwise);
                    p.LineTo(new Vector2(x0, y0 + C)); p.ArcTo(new Vector2(x0, y0), new Vector2(x0 + C, y0), C);
                    p.ClosePath();
                }
                p.fillColor = new Color(0f, 0f, 0f, 0.35f); Forma(-6f); p.Fill();                                   // sombra
                p.fillColor = new Color(0.98f, 0.79f, 0.32f); Forma(0f); p.Fill();                                  // ouro
                p.fillColor = new Color(1f, 0.945f, 0.8f); Forma(13f); p.Fill();                                    // papel
                p.strokeColor = new Color(0.72f, 0.45f, 0.14f); p.lineWidth = 3f; Forma(22f); p.Stroke();           // filete
                p.strokeColor = new Color(0.72f, 0.45f, 0.14f, 0.85f); p.lineWidth = 4f; p.lineCap = LineCap.Round;  // picote do canhoto
                for (float y = 40f; y < A - 40f; y += 18f) { p.BeginPath(); p.MoveTo(new Vector2(L - 150f, y)); p.LineTo(new Vector2(L - 150f, y + 8f)); p.Stroke(); }
            };
            var meio = new VisualElement { pickingMode = PickingMode.Ignore };
            meio.style.position = Position.Absolute; meio.style.left = 40; meio.style.right = 160; meio.style.top = 0; meio.style.bottom = 0; meio.style.alignItems = Align.Center; meio.style.justifyContent = Justify.Center;
            _bilhete.Add(meio);
            var marrom = new Color(0.45f, 0.28f, 0.12f);
            var t = Rotulo(meio, "LOTERIA DO HERÓI", 30, marrom, cinzel, true); t.style.letterSpacing = 9f;
            var n = Rotulo(meio, nome, 128, new Color(0.72f, 0.13f, 0.18f), cinzel, true); n.style.marginTop = -6; n.style.marginBottom = -6; n.style.letterSpacing = 6f;
            Rotulo(meio, "Herói Oficial nº 0001 · sem direito a troca", 24, marrom, nunito, true);
            var canhoto = new VisualElement { pickingMode = PickingMode.Ignore };
            canhoto.style.position = Position.Absolute; canhoto.style.right = 24; canhoto.style.width = 116; canhoto.style.top = 0; canhoto.style.bottom = 0; canhoto.style.alignItems = Align.Center; canhoto.style.justifyContent = Justify.Center;
            _bilhete.Add(canhoto);
            canhoto.Add(new Icone(Icone.Tipo.Estrela, 58, new Color(0.86f, 0.56f, 0.12f)) { cheio = true });
            var v = Rotulo(canhoto, "VIA DO\nCONTRIBUINTE", 14, marrom, nunito, true); v.style.unityTextAlign = TextAnchor.MiddleCenter; v.style.whiteSpace = WhiteSpace.Normal; v.style.marginTop = 10;
            // brilhos em volta
            _brilhos.Clear(); var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                var b = new Icone(Icone.Tipo.Estrela, 20 + rng.Next(26), new Color(1f, 0.9f, 0.5f)) { cheio = true };
                float a = i / 14f * Mathf.PI * 2f; b.style.position = Position.Absolute; b.style.left = L / 2f + Mathf.Cos(a) * (L * 0.56f + rng.Next(40)) - 16f; b.style.top = A / 2f + Mathf.Sin(a) * (A * 0.66f + rng.Next(40)) - 16f;
                _bilhete.Add(b); _brilhos.Add((b, (float)rng.NextDouble() * 6f));
            }
            _raiz.Add(_bilhete); _preto?.BringToFront();
            Som.Tocar("nivel", 0.9f);
            _animBilhete = StartCoroutine(AnimarBilhete());
        }

        IEnumerator AnimarBilhete()
        {
            for (float t = 0f; _bilhete != null; t += Time.unscaledDeltaTime)
            {
                // entra com um quique
                float k = Mathf.Clamp01(t / 0.55f) - 1f, e = 1f + 2.4f * k * k * k + 1.4f * k * k;
                float c = _bilheteCanto > 0f ? Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - _bilheteCanto) / 0.6f) : 0f;
                float esc = Mathf.Lerp(0.25f, 1f, e) * Mathf.Lerp(1f, 0.52f, c);
                _bilhete.style.opacity = Mathf.Clamp01(t * 6f);
                _bilhete.style.scale = new Scale(Vector3.one * esc);
                _bilhete.style.rotate = new Rotate(new Angle(Mathf.Lerp(-22f, -3f, e) + Mathf.Sin(t * 1.6f) * 0.8f, AngleUnit.Degree));
                _bilhete.style.translate = new Translate(Mathf.Lerp(0f, -690f, c), Mathf.Lerp(0f, -170f, c));
                foreach (var (i, f) in _brilhos) i.style.opacity = Mathf.Clamp01(Mathf.Sin(t * 3f + f)) * (1f - c);
                yield return null;
            }
        }

        float _bilheteCanto;
        /// <summary>O bilhete vai para o canto, para a conversa seguir com ele à vista.</summary>
        public void GuardarBilhete() { if (_bilhete != null) _bilheteCanto = Time.unscaledTime; }

        public void FecharBilhete()
        {
            if (_animBilhete != null) { StopCoroutine(_animBilhete); _animBilhete = null; }
            _bilhete?.RemoveFromHierarchy(); _bilhete = null; _bilheteCanto = 0f; _brilhos.Clear();
        }
    }
}
