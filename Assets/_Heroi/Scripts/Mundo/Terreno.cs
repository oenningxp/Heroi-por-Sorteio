using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Forma do mundo aberto (usada pelo montador da cena e em tempo de jogo pela grama, inimigos e missões).
    /// Coordenadas Unity: Pedraluz no centro, o sul é +Z (estrada principal), o oeste é -X (portão oeste, bosque e lago).
    /// </summary>
    public static class Terreno
    {
        // ------------------------------------------------------------ limites do mundo
        public const float X0 = -340f, X1 = 340f, Z0 = -220f, Z1 = 640f;
        public const float AGUA = -0.55f;

        // ------------------------------------------------------------ Pedraluz
        public static readonly Vector3 PRACA = new(0, 0, 0);
        public const float RAIO_MURALHA = 58f;
        public static readonly Vector3 CARTORIO = new(22, 0, 0);
        public static readonly Vector3 PALACIO = new(0, 0, -44);
        public static readonly Vector3 PORTAO_SUL = new(0, 0, RAIO_MURALHA);
        public static readonly Vector3 PORTAO_OESTE = new(-RAIO_MURALHA, 0, 0);
        public static readonly Vector3 TREINO = new(5.6f, 0, 12.4f);
        public static readonly Vector3 INICIO = new(-4, 0, 9);

        // ------------------------------------------------------------ arredores (prólogo)
        public static readonly Vector3 CAMPO = new(30, 0, 98);
        public static readonly Vector3 TAVERNA = new(-26, 0, 92);
        public static readonly Vector3 COLINA = new(-66, 0, 112);
        public static readonly Vector3 QUARTEL = new(34, 0, 156);
        public static readonly Vector3 CLAREIRA = new(0, 0, 212);

        // ------------------------------------------------------------ resto do mundo
        public static readonly Vector3 LAGO = new(-210, 0, 40);
        public const float RAIO_LAGO = 46f;
        public static readonly Vector3 BOSQUE = new(-170, 0, 200);
        public static readonly Vector3 BRUMAVALE = new(0, 0, 470);
        public static readonly Vector3 PANTANO = new(-55, 0, 480);
        public static readonly Vector3 COLINAS_LESTE = new(190, 0, 150);

        public static float RioClaroZ(float x) => 300f + 14f * Mathf.Sin(x / 55f);
        public static float RioTurvoZ(float x) => 545f + 10f * Mathf.Sin(x / 45f + 1f);
        public static Vector3 PONTE_VELHA => new(0, 0, RioClaroZ(0));
        public static Vector3 PONTE_TURVA => new(0, 0, RioTurvoZ(0));

        /// <summary>Estradas de terra (pontos em x,z).</summary>
        public static readonly Vector2[][] ESTRADAS =
        {
            // principal: portão sul → campos → quartel → clareira → Ponte Velha → Brumavale → Ponte Turva
            new Vector2[] { new(0, 56), new(0, 110), new(6, 160), new(0, 212), new(-8, 250), new(0, 286), new(0, 314), new(10, 360), new(4, 420), new(0, 470), new(0, 560) },
            new Vector2[] { new(0, 92), new(-16, 92) },                       // taverna
            new Vector2[] { new(5, 156), new(22, 156) },                      // quartel
            new Vector2[] { new(-56, 0), new(-100, 10), new(-150, 30) },      // portão oeste → lago
            new Vector2[] { new(-120, 18), new(-150, 120), new(-170, 200), new(-120, 260), new(-8, 250) }, // bosque, volta pra estrada
            new Vector2[] { new(10, 360), new(80, 300), new(160, 170) },      // colinas do leste
        };

        static float Suave(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float DistSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return (p - (a + ab * t)).magnitude;
        }

        public static float DistEstrada(float x, float z)
        {
            var p = new Vector2(x, z); float m = 9999f;
            foreach (var e in ESTRADAS)
                for (int i = 0; i < e.Length - 1; i++) m = Mathf.Min(m, DistSegmento(p, e[i], e[i + 1]));
            return m;
        }

        // zonas planas: x, z, raio, borda
        static readonly Vector4[] PLANOS =
        {
            new(0, 0, 64, 18), new(CAMPO.x, CAMPO.z, 28, 14), new(TAVERNA.x, TAVERNA.z, 14, 10), new(QUARTEL.x, QUARTEL.z, 20, 10),
            new(CLAREIRA.x, CLAREIRA.z, 12, 10), new(BRUMAVALE.x, BRUMAVALE.z, 42, 18), new(PANTANO.x, PANTANO.z, 26, 12),
        };

        /// <summary>0 = plano (cidade, estrada, vilas), 1 = relevo livre.</summary>
        public static float Relevo(float x, float z)
        {
            float k = 1f;
            foreach (var p in PLANOS)
            {
                float d = new Vector2(x - p.x, z - p.y).magnitude;
                k = Mathf.Min(k, Suave(p.z, p.z + p.w, d));
            }
            k = Mathf.Min(k, Mathf.Lerp(0.12f, 1f, Suave(4f, 14f, DistEstrada(x, z))));
            return k;
        }

        public static float Altura(float x, float z)
        {
            float n1 = Mathf.PerlinNoise(x * 0.008f + 7.3f, z * 0.008f + 1.1f) * 2f - 1f;
            float n2 = Mathf.PerlinNoise(x * 0.025f + 3f, z * 0.025f + 9f) * 2f - 1f;
            float n3 = Mathf.PerlinNoise(x * 0.07f + 13f, z * 0.07f + 2f) * 2f - 1f;
            float baseH = 2.2f + n1 * 7f + n2 * 2.2f + n3 * 0.5f;
            // as colinas do leste são mais altas
            baseH += Suave(80f, 200f, x) * (6f + n2 * 4f);
            float h = Mathf.Lerp(0f, Mathf.Max(baseH, 0.35f), Relevo(x, z));
            // pântano: lama baixa
            float dPan = new Vector2(x - PANTANO.x, z - PANTANO.z).magnitude;
            h = Mathf.Lerp(-0.25f, h, Suave(18f, 26f, dPan));
            // montanhas nas bordas (fecham o mundo)
            float borda = Mathf.Max(Mathf.Abs(x) - 285f, 0f) + Mathf.Max(-z - 165f, 0f) + Mathf.Max(z - 590f, 0f);
            h += Mathf.Min(borda * borda * 0.012f + borda * 0.3f * (0.7f + 0.3f * n1), 55f + n1 * 8f);
            // rios e lago (cavados)
            h = Cavar(h, Mathf.Abs(z - RioClaroZ(x)), 6f, 11f, -2.4f);
            h = Cavar(h, Mathf.Abs(z - RioTurvoZ(x)), 5f, 10f, -2.2f);
            h = Cavar(h, new Vector2(x - LAGO.x, z - LAGO.z).magnitude, RAIO_LAGO - 12f, RAIO_LAGO + 4f, -2.8f);
            return h - 0.02f;
        }

        static float Cavar(float h, float d, float dentro, float fora, float fundo)
        {
            if (d > fora) return h;
            return Mathf.Min(h, Mathf.Lerp(fundo, Mathf.Max(h, 0.4f), Suave(dentro, fora, d)));
        }

        /// <summary>Distância até a margem dos rios e do lago (negativa dentro d'água).</summary>
        public static float DistAgua(float x, float z)
        {
            float d = Mathf.Abs(z - RioClaroZ(x)) - 9f;
            d = Mathf.Min(d, Mathf.Abs(z - RioTurvoZ(x)) - 8f);
            d = Mathf.Min(d, new Vector2(x - LAGO.x, z - LAGO.z).magnitude - (RAIO_LAGO - 2f));
            return d;
        }

        /// <summary>Está na água (rio ou lago)?</summary>
        public static bool NaAgua(float x, float z) => Altura(x, z) < AGUA + 0.15f;

        /// <summary>Cor do chão (vértice): grama com manchas, terra nas estradas, trigo, areia na beira d'água, pedra no alto.</summary>
        public static Color Cor(float x, float z, float h)
        {
            Color grama = new(0.47f, 0.70f, 0.33f), gramaEsc = new(0.33f, 0.56f, 0.27f), gramaClara = new(0.62f, 0.78f, 0.36f);
            Color terra = new(0.72f, 0.60f, 0.44f), trigo = new(0.84f, 0.74f, 0.42f), pedra = new(0.58f, 0.6f, 0.56f);
            Color areia = new(0.86f, 0.80f, 0.62f), lama = new(0.36f, 0.36f, 0.25f), bosque = new(0.25f, 0.46f, 0.25f), cidade = new(0.66f, 0.6f, 0.5f);
            float n = Mathf.PerlinNoise(x * 0.08f + 50f, z * 0.08f);
            float n2 = Mathf.PerlinNoise(x * 0.02f + 20f, z * 0.02f + 40f);
            Color c = Color.Lerp(gramaEsc, grama, n);
            c = Color.Lerp(c, gramaClara, Suave(0.55f, 0.85f, n2) * 0.7f);
            // bosque mais escuro a oeste e na Brumavale (névoa, pântano)
            float kBosque = Suave(-90f, -150f, x) * Suave(-40f, 20f, z);
            c = Color.Lerp(c, bosque, kBosque * 0.7f);
            float kBruma = Suave(380f, 440f, z);
            c = Color.Lerp(c, new Color(0.36f, 0.5f, 0.36f), kBruma * 0.6f);
            // chão de terra batida dentro da muralha
            float dP = new Vector2(x, z).magnitude;
            c = Color.Lerp(Color.Lerp(cidade, c, 0.35f + 0.3f * n), c, Suave(RAIO_MURALHA - 2f, RAIO_MURALHA + 6f, dP));
            // estradas
            float larg = 2.6f + (Mathf.PerlinNoise(x * 0.15f, z * 0.15f) - 0.5f) * 1.4f;
            c = Color.Lerp(terra, c, Suave(larg - 0.4f, larg + 1.2f, DistEstrada(x, z)));
            // plantação
            if (Mathf.Abs(x - CAMPO.x) < 14f && Mathf.Abs(z - CAMPO.z) < 15f) c = Color.Lerp(trigo, c, 0.15f);
            // pântano
            float dPan = new Vector2(x - PANTANO.x, z - PANTANO.z).magnitude;
            c = Color.Lerp(lama, c, Suave(18f, 27f, dPan + n * 4f));
            // beira d'água: areia; morro alto: pedra
            c = Color.Lerp(areia, c, Suave(0f, 5f, DistAgua(x, z) + n * 2f));
            c = Color.Lerp(c, pedra, Suave(12f, 28f, h) * 0.65f);
            return c;
        }

        /// <summary>Onde não nasce grama alta (estrada, cidade, plantação, água, lama).</summary>
        public static bool SemGrama(float x, float z)
        {
            if (new Vector2(x, z).sqrMagnitude < (RAIO_MURALHA + 1f) * (RAIO_MURALHA + 1f)) return true;
            if (DistEstrada(x, z) < 3.2f) return true;
            if (Mathf.Abs(x - CAMPO.x) < 15f && Mathf.Abs(z - CAMPO.z) < 16f) return true;
            if (new Vector2(x - PANTANO.x, z - PANTANO.z).magnitude < 20f) return true;
            if (new Vector2(x - BRUMAVALE.x, z - BRUMAVALE.z).magnitude < 24f) return true;
            return Altura(x, z) < 0.1f;
        }

        /// <summary>Lugar livre para árvore, pedra ou arbusto (fora de cidade, estrada, vilas e água).</summary>
        public static bool Ocupado(float x, float z, float margem)
        {
            if (new Vector2(x, z).magnitude < RAIO_MURALHA + 6f + margem * 0.5f) return true;
            if (DistEstrada(x, z) < 5f + margem) return true;
            foreach (var p in PLANOS)
                if (new Vector2(x - p.x, z - p.y).magnitude < p.z * 0.85f + margem * 0.3f) return true;
            if (new Vector2(x - COLINA.x, z - COLINA.z).magnitude < 22f) return true;
            return Altura(x, z) < 0.5f;
        }
    }
}
