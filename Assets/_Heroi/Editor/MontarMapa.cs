using System.IO;
using UnityEditor;
using UnityEngine;

namespace Heroi.Editor
{
    // Mapa ilustrado do mundo (aba Mapa do menu): pintado a partir do relevo e das cores do Terreno,
    // com sombra de relevo, água em degradê, estradas, vilas e borda de pergaminho. Norte (-Z) para cima, igual ao minimapa.
    public static class MontarMapa
    {
        public const string CAMINHO = "Assets/_Heroi/Arte/Gerado/MapaMundo.png";
        public const int LARG = 1024;

        public static int Altura => Mathf.RoundToInt(LARG * (Terreno.Z1 - Terreno.Z0) / (Terreno.X1 - Terreno.X0));

        [MenuItem("Heroi/Gerar mapa do mundo")]
        public static Texture2D Gerar()
        {
            int W = LARG, H = Altura;
            float mx = (Terreno.X1 - Terreno.X0) / W, mz = (Terreno.Z1 - Terreno.Z0) / H;
            var alt = new float[W * H];
            for (int py = 0; py < H; py++)
                for (int px = 0; px < W; px++)
                {
                    var p = Mundo(px, py, W, H);
                    alt[py * W + px] = Terreno.Altura(p.x, p.y);
                }
            // suaviza o relevo para a sombra ficar de pintura (sem granulado)
            for (int passada = 0; passada < 2; passada++)
            {
                var tmp = new float[W * H];
                for (int py = 0; py < H; py++)
                    for (int px = 0; px < W; px++)
                    {
                        float soma = 0f; int n = 0;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int x = px + dx, y = py + dy;
                                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                                soma += alt[y * W + x]; n++;
                            }
                        tmp[py * W + px] = soma / n;
                    }
                // a água continua com a altura de verdade (margens nítidas)
                for (int i = 0; i < alt.Length; i++) if (alt[i] >= Terreno.AGUA) alt[i] = Mathf.Max(tmp[i], Terreno.AGUA + 0.01f);
            }
            var cores = new Color32[W * H];
            Color papel = new(0.91f, 0.86f, 0.74f), aguaRasa = new(0.47f, 0.74f, 0.86f), aguaFunda = new(0.22f, 0.45f, 0.70f);
            Color estrada = new(0.93f, 0.85f, 0.64f), estradaBorda = new(0.55f, 0.43f, 0.3f), vila = new(0.86f, 0.78f, 0.62f);
            Vector3 luz = new Vector3(1f, 1.4f, -1f).normalized;   // vem do canto de cima à esquerda do mapa (+X, -Z)
            for (int py = 0; py < H; py++)
                for (int px = 0; px < W; px++)
                {
                    int i = py * W + px;
                    var p = Mundo(px, py, W, H);
                    float h = alt[i];
                    // inclinação em coordenadas do mundo (px cresce para -X, py cresce para +Z)
                    float hE = alt[py * W + Mathf.Max(0, px - 1)], hO = alt[py * W + Mathf.Min(W - 1, px + 1)];
                    float hN = alt[Mathf.Max(0, py - 1) * W + px], hS = alt[Mathf.Min(H - 1, py + 1) * W + px];
                    float dhdx = (hE - hO) / (2f * mx), dhdz = (hS - hN) / (2f * mz);
                    var n = new Vector3(-dhdx * 0.9f, 1f, -dhdz * 0.9f).normalized;
                    float sombra = Mathf.Clamp(0.62f + 0.48f * Vector3.Dot(n, luz), 0.7f, 1.12f);
                    Color c;
                    if (h < Terreno.AGUA)
                    {
                        float fundo = Mathf.Clamp01((Terreno.AGUA - h) / 4f);
                        c = Color.Lerp(aguaRasa, aguaFunda, Mathf.Pow(fundo, 0.6f));
                        // ondinhas desenhadas no mar e no lago
                        float onda = Mathf.Sin(p.x * 0.09f + Mathf.Sin(p.y * 0.03f) * 3f);
                        if (onda > 0.96f && fundo > 0.3f) c = Color.Lerp(c, Color.white, 0.25f);
                        if (fundo < 0.08f) c = Color.Lerp(c, new Color(0.85f, 0.95f, 1f), 0.5f);   // espuma da margem
                    }
                    else
                    {
                        c = Terreno.Cor(p.x, p.y, h);
                        // montanhas altas clareiam (neve/pedra) para leitura
                        c = Color.Lerp(c, new Color(0.92f, 0.92f, 0.95f), Mathf.Clamp01((h - 45f) / 25f) * 0.6f);
                        c *= sombra;
                        float de = Terreno.DistEstrada(p.x, p.y);
                        if (de < 4.5f) c = Color.Lerp(c, estradaBorda, 0.55f);
                        if (de < 3f) c = estrada * Mathf.Lerp(0.95f, 1.05f, sombra - 0.5f);
                    }
                    // vilas: praça clara com contorno
                    foreach (var r in Terreno.REGIOES)
                    {
                        float d = new Vector2(p.x - r.centro.x, p.y - r.centro.z).magnitude;
                        float rv = r.id == "pedraluz" ? Terreno.RAIO_MURALHA : r.raio * 0.62f;
                        if (d < rv) c = Color.Lerp(c, vila, 0.75f);
                        else if (d < rv + 5f) c = Color.Lerp(c, new Color(0.45f, 0.36f, 0.28f), 0.8f);
                    }
                    // grão de papel e borda de pergaminho
                    float grao = 0.95f + 0.07f * Mathf.PerlinNoise(px * 0.35f, py * 0.35f);
                    c *= grao;
                    float bx = Mathf.Min(px, W - 1 - px) / (float)W, by = Mathf.Min(py, H - 1 - py) / (float)H;
                    float borda = Mathf.Clamp01(Mathf.Min(bx, by) / 0.045f);
                    c = Color.Lerp(papel * 0.92f, c, Mathf.SmoothStep(0f, 1f, borda));
                    c.a = 1f;
                    cores[(H - 1 - py) * W + px] = c;   // linha 0 da textura é a de baixo
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(cores); tex.Apply();
            File.WriteAllBytes(CAMINHO, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CAMINHO, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(CAMINHO);
            ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(CAMINHO);
        }

        /// <summary>Pixel do mapa (0,0 = canto de cima à esquerda) para (x, z) do mundo.</summary>
        static Vector2 Mundo(int px, int py, int W, int H) =>
            new(Terreno.X1 - (px + 0.5f) / W * (Terreno.X1 - Terreno.X0), Terreno.Z0 + (py + 0.5f) / H * (Terreno.Z1 - Terreno.Z0));
    }
}
