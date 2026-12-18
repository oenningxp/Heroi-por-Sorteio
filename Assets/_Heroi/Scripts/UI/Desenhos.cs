using UnityEngine;
using UnityEngine.UIElements;

namespace Heroi
{
    /// <summary>Anel de vida em volta do retrato (arco desenhado com Painter2D).</summary>
    public class AnelVida : VisualElement
    {
        public float valor = 1f;
        public float espessura = 5f;
        public Color cor = new(0.61f, 0.88f, 0.35f);
        public Color fundo = new(0f, 0f, 0f, 0.35f);

        public AnelVida() { generateVisualContent += Desenhar; pickingMode = PickingMode.Ignore; }

        public void Definir(float v) { if (Mathf.Abs(v - valor) > 0.001f) { valor = v; MarkDirtyRepaint(); } }

        void Desenhar(MeshGenerationContext mgc)
        {
            var r = contentRect;
            var c = r.center;
            float raio = Mathf.Min(r.width, r.height) * 0.5f - espessura * 0.5f;
            var p = mgc.painter2D;
            p.lineWidth = espessura;
            p.lineCap = LineCap.Butt;
            p.strokeColor = fundo;
            p.BeginPath(); p.Arc(c, raio, 0f, 360f); p.Stroke();
            if (valor <= 0.001f) return;
            p.strokeColor = cor;
            p.lineCap = LineCap.Round;
            p.BeginPath(); p.Arc(c, raio, -90f, -90f + 360f * Mathf.Clamp01(valor)); p.Stroke();
        }
    }

    /// <summary>Ícones simples desenhados em linha (sem imagens nem emoji), no traço do mockup.</summary>
    public class Icone : VisualElement
    {
        public enum Tipo { Mapa, Missoes, Estrela, Bolsa, Grupo, Alvo, Moeda, Espada, Rolar, Losango, Fechar, Engrenagem, Seta,
            // itens da mochila (desenho cheio na cor do item, contorno mais escuro)
            Folha, Flor, Cogumelo, Cacto, Sino, Chama, Alga, Musgo, Fragmento, Cristal, PedraRara, Frasco }
        public Tipo tipo;
        public Color cor = Color.white;
        public float traco = 2.2f;
        public bool cheio;

        public Icone(Tipo t, float tam, Color? c = null)
        {
            tipo = t;
            if (c.HasValue) cor = c.Value;
            style.width = tam; style.height = tam;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Desenhar;
        }

        void Desenhar(MeshGenerationContext mgc)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height) / 24f;     // os desenhos usam a grade 24x24 do mockup
            Vector2 o = new(r.x + (r.width - 24 * s) / 2f, r.y + (r.height - 24 * s) / 2f);
            Vector2 P(float x, float y) => o + new Vector2(x * s, y * s);
            var p = mgc.painter2D;
            p.strokeColor = cor; p.fillColor = cor;
            p.lineWidth = traco * s * 1.1f;
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;

            void Linha(params Vector2[] pts) { p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.Stroke(); }
            void Fechada(bool encher, params Vector2[] pts) { p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.ClosePath(); if (encher) p.Fill(); else p.Stroke(); }
            void Circulo(float x, float y, float rr, bool encher = false) { p.BeginPath(); p.Arc(P(x, y), rr * s, 0f, 360f); if (encher) p.Fill(); else p.Stroke(); }

            switch (tipo)
            {
                case Tipo.Mapa:
                    Fechada(false, P(3, 6), P(9, 4), P(15, 6), P(21, 4), P(21, 18), P(15, 20), P(9, 18), P(3, 20));
                    Linha(P(9, 4), P(9, 18)); Linha(P(15, 6), P(15, 20)); break;
                case Tipo.Missoes:
                    Fechada(false, P(4, 4), P(11, 4), P(13, 6), P(13, 20), P(11, 18), P(4, 18));
                    Fechada(false, P(20, 4), P(15, 4), P(13, 6), P(13, 20), P(15, 18), P(20, 18)); break;
                case Tipo.Estrela:
                    Fechada(cheio, P(12, 3), P(14.5f, 9.5f), P(21, 12), P(14.5f, 14.5f), P(12, 21), P(9.5f, 14.5f), P(3, 12), P(9.5f, 9.5f)); break;
                case Tipo.Bolsa:
                    Fechada(false, P(5, 8), P(19, 8), P(18, 20), P(6, 20));
                    Linha(P(9, 8), P(9, 6), P(10, 4), P(14, 4), P(15, 6), P(15, 8)); Linha(P(9, 13), P(15, 13)); break;
                case Tipo.Grupo:
                    Circulo(9, 8, 3.5f); Linha(P(3, 20), P(4, 16), P(9, 14), P(14, 16), P(15, 20));
                    p.BeginPath(); p.Arc(P(16, 8), 3 * s, -90f, 90f); p.Stroke(); Linha(P(18, 14), P(21, 16), P(21, 19)); break;
                case Tipo.Alvo:
                    Circulo(12, 12, 8); Circulo(12, 12, 3);
                    Linha(P(12, 1), P(12, 5)); Linha(P(12, 19), P(12, 23)); Linha(P(1, 12), P(5, 12)); Linha(P(19, 12), P(23, 12)); break;
                case Tipo.Moeda:
                    p.fillColor = new Color(0.93f, 0.78f, 0.43f); Circulo(12, 12, 9.5f, true);
                    p.strokeColor = new Color(0.66f, 0.52f, 0.24f); Circulo(12, 12, 5f); break;
                case Tipo.Espada:
                    Linha(P(4, 20), P(18, 6)); Linha(P(14, 4), P(20, 10)); Linha(P(6, 14), P(10, 18)); break;
                case Tipo.Rolar:
                    p.BeginPath(); p.Arc(P(12, 12), 8 * s, 200f, 500f); p.Stroke(); Linha(P(18, 2), P(18, 6), P(14, 6)); break;
                case Tipo.Losango:
                    Fechada(cheio, P(12, 3), P(21, 12), P(12, 21), P(3, 12)); break;
                case Tipo.Fechar:
                    Linha(P(5, 5), P(19, 19)); Linha(P(19, 5), P(5, 19)); break;
                case Tipo.Engrenagem:
                    Circulo(12, 12, 3.5f); Circulo(12, 12, 7.5f);
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Linha(P(12 + Mathf.Cos(a) * 8, 12 + Mathf.Sin(a) * 8), P(12 + Mathf.Cos(a) * 10.5f, 12 + Mathf.Sin(a) * 10.5f)); }
                    break;
                case Tipo.Seta:
                    Fechada(true, P(12, 2), P(19, 22), P(12, 17), P(5, 22)); break;
                default:
                    DesenharItem(p, P, s);
                    break;
            }
        }

        // ícones dos itens: cheios na cor do item e contorno escuro (fica legível em qualquer fundo)
        void DesenharItem(Painter2D p, System.Func<float, float, Vector2> P, float s)
        {
            Color escuro = Color.Lerp(cor, Color.black, 0.55f), claro = Color.Lerp(cor, Color.white, 0.45f);
            p.lineWidth = 1.6f * s; p.strokeColor = escuro;
            void Forma(Color c, params Vector2[] pts) { p.fillColor = c; p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.ClosePath(); p.Fill(); p.Stroke(); }
            void Bola(float x, float y, float rr, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(P(x, y), rr * s, 0f, 360f); p.Fill(); p.Stroke(); }
            void Traco(Color c, params Vector2[] pts) { p.strokeColor = c; p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.Stroke(); p.strokeColor = escuro; }
            Vector2[] Folha(float cx, float cy, float comp, float larg, float ang)
            {
                var l = new Vector2[12];
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f * Mathf.PI * 2f;
                    float x = Mathf.Cos(t) * comp * 0.5f, y = Mathf.Sin(t) * larg * 0.5f * (1f - 0.35f * Mathf.Cos(t));
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    l[i] = P(cx + x * ca - y * sa, cy + x * sa + y * ca);
                }
                return l;
            }
            Color caule = new(0.3f, 0.55f, 0.25f);
            switch (tipo)
            {
                case Tipo.Folha:
                    Traco(escuro, P(12, 21), P(12, 12));
                    Forma(cor, Folha(8, 10, 10, 6, -0.9f)); Forma(cor, Folha(16, 10, 10, 6, -2.25f)); Forma(claro, Folha(12, 6, 8, 5, -1.57f)); break;
                case Tipo.Flor:
                    Traco(caule, P(12, 22), P(12, 13));
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; Bola(12 + Mathf.Cos(a) * 4.5f, 9 + Mathf.Sin(a) * 4.5f, 3.2f, cor); }
                    Bola(12, 9, 2.6f, claro); break;
                case Tipo.Cogumelo:
                    Forma(claro, P(10, 21), P(10.5f, 13), P(13.5f, 13), P(14, 21));
                    Forma(cor, P(3, 14), P(5, 8), P(9, 5), P(15, 5), P(19, 8), P(21, 14));
                    Bola(9, 10, 1.3f, claro); Bola(15, 9, 1.1f, claro); break;
                case Tipo.Cacto:
                    Forma(new Color(0.35f, 0.62f, 0.4f), P(9, 21), P(9, 11), P(10, 9), P(14, 9), P(15, 11), P(15, 21));
                    Forma(new Color(0.35f, 0.62f, 0.4f), P(5, 16), P(5, 12), P(7, 12), P(7, 14), P(9, 14), P(9, 16));
                    Forma(cor, P(12, 2), P(15, 6.5f), P(12, 9), P(9, 6.5f)); break;
                case Tipo.Sino:
                    Traco(caule, P(12, 2), P(12, 6));
                    Forma(cor, P(8, 6), P(16, 6), P(17, 13), P(20, 18), P(4, 18), P(7, 13)); Bola(12, 19.5f, 1.8f, claro); break;
                case Tipo.Chama:
                    Forma(cor, P(12, 2), P(17, 9), P(18, 15), P(15, 21), P(9, 21), P(6, 15), P(7, 10), P(9, 12));
                    Forma(claro, P(12, 10), P(14.5f, 15), P(13.5f, 19), P(10.5f, 19), P(9.5f, 15)); break;
                case Tipo.Alga:
                    Traco(cor, P(7, 22), P(5, 16), P(8, 10), P(6, 3)); Traco(cor, P(12, 22), P(14, 15), P(11, 9), P(13, 2)); Traco(cor, P(17, 22), P(19, 16), P(16, 10), P(18, 4));
                    Bola(8, 10, 1.6f, Color.white); Bola(14, 15, 1.6f, Color.white); Bola(16, 7, 1.4f, Color.white); break;
                case Tipo.Musgo:
                    Bola(7, 16, 5f, cor); Bola(16, 16, 5.5f, cor); Bola(12, 11, 5.5f, claro); Traco(caule, P(12, 6), P(12, 3)); Bola(12, 3, 1.4f, claro); break;
                case Tipo.Fragmento:
                    Forma(cor, P(12, 2), P(15, 9), P(22, 12), P(15, 15), P(12, 22), P(9, 15), P(2, 12), P(9, 9)); Bola(12, 12, 2f, Color.white); break;
                case Tipo.Cristal:
                    Forma(cor, P(12, 2), P(18, 8), P(16, 21), P(8, 21), P(6, 8)); Forma(claro, P(12, 2), P(14, 8), P(12, 21), P(10, 8)); break;
                case Tipo.PedraRara:
                    Forma(cor, P(5, 9), P(9, 4), P(16, 4), P(20, 9), P(12, 21)); Forma(claro, P(9, 4), P(12, 9), P(16, 4)); Traco(escuro, P(5, 9), P(20, 9)); break;
                case Tipo.Frasco:
                    Forma(new Color(0.9f, 0.92f, 0.96f), P(10, 2), P(14, 2), P(14, 8), P(19, 14), P(17, 21), P(7, 21), P(5, 14), P(10, 8));
                    Forma(cor, P(6.5f, 14), P(17.5f, 14), P(16.2f, 19.5f), P(7.8f, 19.5f)); break;
            }
        }
    }
}
