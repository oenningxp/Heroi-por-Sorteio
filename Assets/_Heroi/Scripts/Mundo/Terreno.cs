using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Forma do mundo aberto (usada pelo montador da cena e em tempo de jogo pela grama, inimigos e missões).
    /// Coordenadas Unity: Pedraluz no centro, o sul é +Z (estrada principal), o oeste é -X (portão oeste, bosque e lago).
    /// O reino inteiro: Pedraluz e os arredores do prólogo no meio, Brumavale ao sul e os outros oito reinos em volta,
    /// ligados por estradas de terra. Cada reino tem um bioma (cor do chão, relevo, vegetação e inimigos).
    /// </summary>
    public static class Terreno
    {
        // ------------------------------------------------------------ limites do mundo
        public const float X0 = -1450f, X1 = 1450f, Z0 = -1400f, Z1 = 1850f;
        public const float AGUA = -0.55f;

        /// <summary>Interiores (casas, cartório, palácio) ficam longe do mapa, a leste.</summary>
        public const float INTERIOR_X = 6000f;
        public static bool EhInterior(Vector3 p) => p.x > 4000f;

        // ------------------------------------------------------------ Pedraluz
        public static readonly Vector3 PRACA = new(0, 0, 0);
        public const float RAIO_MURALHA = 58f;
        public static readonly Vector3 CARTORIO = new(22, 0, 0);
        public static readonly Vector3 PALACIO = new(0, 0, -44);
        public static readonly Vector3 PORTAO_SUL = new(0, 0, RAIO_MURALHA);
        public static readonly Vector3 PORTAO_OESTE = new(-RAIO_MURALHA, 0, 0);
        public static readonly Vector3 INICIO = new(-4, 0, 9);

        // ------------------------------------------------------------ arredores (prólogo)
        public static readonly Vector3 CAMPO = new(30, 0, 98);
        public static readonly Vector3 TAVERNA = new(-26, 0, 92);
        public static readonly Vector3 COLINA = new(-66, 0, 112);
        public static readonly Vector3 QUARTEL = new(34, 0, 156);
        public static readonly Vector3 CLAREIRA = new(0, 0, 212);
        /// <summary>Arena de Pedraluz: chão aplainado e sem árvores nem capim alto.</summary>
        public static readonly Vector3 ARENA = new(84, 0, 108);

        // ------------------------------------------------------------ arredores maiores
        public static readonly Vector3 LAGO = new(-210, 0, 40);
        public const float RAIO_LAGO = 46f;
        public static readonly Vector3 BOSQUE = new(-170, 0, 200);
        public static readonly Vector3 BRUMAVALE = new(0, 0, 470);
        public static readonly Vector3 PANTANO = new(-55, 0, 480);
        public static readonly Vector3 COLINAS_LESTE = new(190, 0, 150);
        public static readonly Vector3 VULCAO = new(-1110, 0, 1330);
        public const float MAR_X = 1230f;   // daqui para fora é mar (Marés de Coral)

        // Bússola do jogo: o mapa tem o norte (-Z) para cima, então OESTE é +X e LESTE é -X. Os textos das missões seguem o mapa.

        // ------------------------------------------------------------ reinos
        public enum Bioma { Campo, Vento, Costa, Deserto, Floresta, Montanha, Neve, Vulcao, Crepusculo }

        public class Regiao
        {
            public string id, nome, capitulo, artigo = "";
            /// <summary>"de Pedraluz", "do Vale Rubro", "das Marés de Coral".</summary>
            public string De => artigo == "" ? "de " + nome : "d" + artigo + " " + nome;
            /// <summary>"Pedraluz", "o Vale Rubro", "as Marés de Coral".</summary>
            public string O => artigo == "" ? nome : artigo + " " + nome;
            public Vector3 centro;
            public float raio;          // raio da vila (chão plano)
            public Bioma bioma;
            public Color corChao;
        }

        public static readonly Regiao[] REGIOES =
        {
            new() { id = "pedraluz",   nome = "Pedraluz",              capitulo = "Prólogo",    centro = new(0, 0, 0),        raio = 64, bioma = Bioma.Campo,     corChao = new(0.47f, 0.70f, 0.33f) },
            new() { id = "brumavale",  nome = "Brumavale",             capitulo = "Capítulo 1", centro = new(0, 0, 470),      raio = 42, bioma = Bioma.Campo,     corChao = new(0.36f, 0.50f, 0.36f) },
            new() { id = "ferrovento", nome = "Ferrovento",            capitulo = "Capítulo 2", centro = new(720, 0, -760),   raio = 58, bioma = Bioma.Vento,     corChao = new(0.62f, 0.72f, 0.38f) },
            new() { id = "mares",      nome = "Marés de Coral",  artigo = "as", capitulo = "Capítulo 3", centro = new(1050, 0, 260),   raio = 58, bioma = Bioma.Costa,     corChao = new(0.52f, 0.74f, 0.40f) },
            new() { id = "solcaldo",   nome = "Solcaldo",              capitulo = "Capítulo 4", centro = new(820, 0, 1120),   raio = 58, bioma = Bioma.Deserto,   corChao = new(0.90f, 0.78f, 0.52f) },
            new() { id = "bosque",     nome = "Bosque Sussurrante", artigo = "o", capitulo = "Capítulo 5", centro = new(-900, 0, 160),   raio = 58, bioma = Bioma.Floresta,  corChao = new(0.28f, 0.50f, 0.27f) },
            new() { id = "picos",      nome = "Vale Rubro", artigo = "o",      capitulo = "Capítulo 9", centro = new(-60, 0, -1080),  raio = 56, bioma = Bioma.Montanha,  corChao = new(0.56f, 0.62f, 0.50f) },
            new() { id = "gelo",       nome = "Gelo-Eterno", artigo = "o",     capitulo = "Capítulo 8", centro = new(-880, 0, -820),  raio = 56, bioma = Bioma.Neve,      corChao = new(0.92f, 0.95f, 1.0f) },
            new() { id = "rubro",      nome = "Picos de Cinza", artigo = "os", capitulo = "Capítulo 7", centro = new(-880, 0, 1120),  raio = 56, bioma = Bioma.Vulcao,    corChao = new(0.42f, 0.30f, 0.27f) },
            new() { id = "crepusculo", nome = "Terras do Crepúsculo", artigo = "as", capitulo = "Capítulo 10", centro = new(0, 0, 1560),    raio = 60, bioma = Bioma.Crepusculo, corChao = new(0.50f, 0.42f, 0.66f) },
        };

        public static Regiao RegiaoPorId(string id) { foreach (var r in REGIOES) if (r.id == id) return r; return null; }

        /// <summary>Reino mais perto do ponto (por distância ao centro).</summary>
        public static Regiao RegiaoDe(float x, float z)
        {
            Regiao m = REGIOES[0]; float md = float.MaxValue;
            foreach (var r in REGIOES)
            {
                float d = (x - r.centro.x) * (x - r.centro.x) + (z - r.centro.z) * (z - r.centro.z);
                // Pedraluz e Brumavale dividem o meio do mapa: o bioma de campo vai até uns 420 m
                if (r.bioma == Bioma.Campo) d *= 0.55f;
                if (d < md) { md = d; m = r; }
            }
            return m;
        }

        // pesos de bioma (suaves): um cache por chamada em cada linha de execução (a grama usa isto fora do quadro principal)
        [System.ThreadStatic] static float[] _pesoLinha;

        /// <summary>Peso de cada bioma no ponto (somam 1). Transição suave de uns 150 m entre os reinos.</summary>
        public static float[] Pesos(float x, float z)
        {
            var _peso = _pesoLinha ??= new float[9];
            for (int i = 0; i < _peso.Length; i++) _peso[i] = 0f;
            float soma = 0f;
            foreach (var r in REGIOES)
            {
                float d = Mathf.Sqrt((x - r.centro.x) * (x - r.centro.x) + (z - r.centro.z) * (z - r.centro.z));
                if (r.bioma == Bioma.Campo) d *= 0.74f;
                float w = Mathf.Exp(-d / 95f);
                _peso[(int)r.bioma] += w; soma += w;
            }
            if (soma < 1e-20f) { _peso[0] = 1f; return _peso; }
            for (int i = 0; i < _peso.Length; i++) _peso[i] /= soma;
            return _peso;
        }

        public static Bioma BiomaDe(float x, float z)
        {
            var p = Pesos(x, z); int m = 0;
            for (int i = 1; i < p.Length; i++) if (p[i] > p[m]) m = i;
            return (Bioma)m;
        }

        public static float RioClaroZ(float x) => 300f + 14f * Mathf.Sin(x / 55f);
        public static float RioTurvoZ(float x) => 545f + 10f * Mathf.Sin(x / 45f + 1f);
        public static Vector3 PONTE_VELHA => new(0, 0, RioClaroZ(0));
        public static Vector3 PONTE_TURVA => new(0, 0, RioTurvoZ(0));
        /// <summary>Onde a estrada das colinas do leste cruza o Rio Claro (cruzamento torto: ponte mais longa e virada).</summary>
        public static Vector3 PONTE_LESTE => new(65f, 0, RioClaroZ(65f));
        public const float PONTE_LESTE_GIRO = 130.6f;
        /// <summary>Os rios do meio do mapa somem nas colinas (|x| > 420).</summary>
        static float RioForca(float x) => 1f - Suave(380f, 440f, Mathf.Abs(x));

        /// <summary>Estradas de terra (pontos em x,z).</summary>
        public static readonly Vector2[][] ESTRADAS =
        {
            // principal: portão sul → campos → quartel → clareira → Ponte Velha → Brumavale → Ponte Turva → encruzilhada do sul → Crepúsculo
            new Vector2[] { new(0, 56), new(0, 110), new(6, 160), new(0, 212), new(-8, 250), new(0, 286), new(0, 314), new(10, 360), new(4, 420), new(0, 470), new(0, 560), new(0, 640), new(-14, 780), new(0, 900), new(18, 1060), new(0, 1250), new(44, 1356), new(66, 1412), new(66, 1500), new(36, 1546), new(0, 1560) },   // contorna o castelo pelo leste
            new Vector2[] { new(0, 92), new(-16, 92) },                       // taverna
            new Vector2[] { new(5, 156), new(22, 156) },                      // quartel
            new Vector2[] { new(-56, 0), new(-100, 10), new(-150, 30) },      // portão oeste → lago
            new Vector2[] { new(-120, 18), new(-150, 120), new(-170, 200), new(-120, 260), new(-8, 250) }, // bosque velho, volta pra estrada
            new Vector2[] { new(10, 360), new(80, 300), new(160, 170) },      // colinas do leste
            // lago → Bosque Sussurrante
            new Vector2[] { new(-150, 30), new(-300, 0), new(-460, 60), new(-620, 120), new(-780, 140), new(-900, 160) },
            // Bosque → Gelo → Picos → Ferrovento (o arco do norte)
            new Vector2[] { new(-900, 160), new(-940, -100), new(-910, -380), new(-930, -600), new(-880, -820) },
            new Vector2[] { new(-880, -820), new(-700, -930), new(-480, -1010), new(-260, -1070), new(-60, -1080) },
            new Vector2[] { new(-60, -1080), new(160, -1020), new(380, -930), new(560, -850), new(720, -760) },
            // colinas do leste → Ferrovento e → Mares
            new Vector2[] { new(160, 170), new(300, 20), new(420, -230), new(560, -480), new(720, -760) },
            new Vector2[] { new(160, 170), new(360, 210), new(600, 240), new(840, 250), new(1050, 260) },
            // Mares → Solcaldo
            new Vector2[] { new(1050, 260), new(1060, 520), new(990, 760), new(900, 960), new(820, 1120) },
            // encruzilhada do sul → Solcaldo e → Rubro
            new Vector2[] { new(0, 900), new(220, 960), new(440, 1020), new(640, 1080), new(820, 1120) },
            new Vector2[] { new(0, 900), new(-220, 960), new(-440, 1020), new(-660, 1080), new(-880, 1120) },
            // Rubro → Bosque (o arco do oeste)
            new Vector2[] { new(-880, 1120), new(-960, 860), new(-980, 600), new(-930, 380), new(-900, 160) },
            // Pedraluz (portão oeste) → norte → Picos
            new Vector2[] { new(-150, 30), new(-200, -160), new(-180, -420), new(-120, -700), new(-60, -1080) },
        };

        static float Suave(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float DistSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
            return (p - (a + ab * t)).magnitude;
        }

        public static float DistEstrada(float x, float z)
        {
            var p = new Vector2(x, z); float m = 200f;   // só interessa perto da estrada
            foreach (var e in ESTRADAS)
                for (int i = 0; i < e.Length - 1; i++)
                {
                    // descarta o segmento rápido pela caixa
                    Vector2 a = e[i], b = e[i + 1];
                    float minx = Mathf.Min(a.x, b.x) - m, maxx = Mathf.Max(a.x, b.x) + m, minz = Mathf.Min(a.y, b.y) - m, maxz = Mathf.Max(a.y, b.y) + m;
                    if (x < minx || x > maxx || z < minz || z > maxz) continue;
                    m = Mathf.Min(m, DistSegmento(p, a, b));
                }
            return m;
        }

        /// <summary>Palcos das missões (x, z, raio, borda): chão plano no nível da vila, sem árvore, pedra ou ninho no meio.</summary>
        public static readonly Vector4[] PALCOS =
        {
            new(768, -806, 12, 16), new(675, -832, 20, 24),                                                   // Ferrovento: mina e forja secreta
            new(978, 222, 13, 14),                                                                            // Mares: a ilhota
            new(775, 1055, 15, 18), new(855, 1015, 25, 22),                                                   // Solcaldo: ruínas e covil
            new(-900, 65, 20, 24),                                                                            // Bosque: clareira da Mirabel
            new(-880, 1015, 26, 26), new(-920, 1050, 15, 16), new(-920, 1072, 13, 16),                        // Rubro: cratera e rio de lava
            new(-880, -940, 26, 26), new(-925, -865, 8, 14), new(-835, -875, 8, 14), new(-890, -905, 8, 14),  // Gelo: torre e faróis
            new(-60, -1185, 27, 30),                                                                          // Picos: salão da Condessa
            new(0, 1463, 72, 26),                                                                             // Crepúsculo: o castelo
        };

        /// <summary>O ponto está num palco de missão (com folga)?</summary>
        public static bool NoPalco(float x, float z, float folga)
        {
            foreach (var p in PALCOS) if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < (p.z + folga) * (p.z + folga)) return true;
            return false;
        }

        // zonas planas: x, z, raio, borda
        static Vector4[] _planos;
        static Vector4[] PLANOS
        {
            get
            {
                if (_planos != null) return _planos;
                var l = new System.Collections.Generic.List<Vector4>
                {
                    new(0, 0, 64, 18), new(CAMPO.x, CAMPO.z, 28, 14), new(TAVERNA.x, TAVERNA.z, 14, 10), new(QUARTEL.x, QUARTEL.z, 20, 10),
                    new(CLAREIRA.x, CLAREIRA.z, 12, 10), new(ARENA.x, ARENA.z, 22, 14), new(BRUMAVALE.x, BRUMAVALE.z, 42, 18), new(PANTANO.x, PANTANO.z, 26, 12),
                };
                foreach (var r in REGIOES) if (r.id != "pedraluz" && r.id != "brumavale") l.Add(new Vector4(r.centro.x, r.centro.z, r.raio, 30));
                l.AddRange(PALCOS);
                _planos = l.ToArray();
                return _planos;
            }
        }

        /// <summary>0 = plano (cidade, estrada, vilas), 1 = relevo livre.</summary>
        public static float Relevo(float x, float z)
        {
            float k = 1f;
            foreach (var p in PLANOS)
            {
                float dx = x - p.x, dz = z - p.y;
                float lim = p.z + p.w;
                if (dx > lim || dx < -lim || dz > lim || dz < -lim) continue;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                k = Mathf.Min(k, Suave(p.z, p.z + p.w, d));
            }
            k = Mathf.Min(k, Mathf.Lerp(0.12f, 1f, Suave(4f, 14f, DistEstrada(x, z))));
            return k;
        }

        /// <summary>Altura das vilas (as dos reinos novos ficam num platô; Pedraluz e as do prólogo no zero).</summary>
        static float AlturaVila(float x, float z)
        {
            var w = Pesos(x, z);   // contínuo: sem degrau na troca de bioma
            return 14f * w[(int)Bioma.Montanha] + 6f * w[(int)Bioma.Neve] + 8f * w[(int)Bioma.Vento];
        }

        public static float Altura(float x, float z)
        {
            float n1 = Mathf.PerlinNoise(x * 0.008f + 7.3f, z * 0.008f + 1.1f) * 2f - 1f;
            float n2 = Mathf.PerlinNoise(x * 0.025f + 3f, z * 0.025f + 9f) * 2f - 1f;
            float n3 = Mathf.PerlinNoise(x * 0.07f + 13f, z * 0.07f + 2f) * 2f - 1f;
            var w = Pesos(x, z);
            // relevo de cada bioma (soma ponderada)
            float campo = 2.2f + n1 * 7f + n2 * 2.2f + n3 * 0.5f + Suave(80f, 200f, x) * (6f + n2 * 4f) * (1f - Suave(380f, 520f, x));
            float vento = 10f + n1 * 9f + n2 * 3f + Mathf.Abs(n2) * 6f;
            float costa = 1.6f + n1 * 4f + n3 * 0.6f;
            float duna = Mathf.Sin(x * 0.045f + n1 * 2.5f) * Mathf.Cos(z * 0.03f) * 3.5f + n2 * 2f + 2f;
            float floresta = 3f + n1 * 8f + n2 * 3f;
            float rid = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.012f + 40f, z * 0.012f + 70f) * 2f - 1f);
            float montanha = 16f + rid * rid * 48f + n2 * 6f;
            float neve = 8f + n1 * 12f + rid * 14f + n2 * 3f;
            float vulcao = 3f + n1 * 6f + Mathf.Abs(n3) * 3f + n2 * 3f;
            float crep = 3f + n1 * 6f + n2 * 2.5f;
            float baseH = campo * w[0] + vento * w[1] + costa * w[2] + duna * w[3] + floresta * w[4] + montanha * w[5] + neve * w[6] + vulcao * w[7] + crep * w[8];
            float plano = AlturaVila(x, z);
            float h = Mathf.Lerp(plano, Mathf.Max(baseH, 0.35f), Relevo(x, z));
            // vulcão dos Picos de Cinza (cone com cratera)
            float dv = new Vector2(x - VULCAO.x, z - VULCAO.z).magnitude;
            if (dv < 200f) h = Mathf.Max(h, Mathf.Lerp(78f, h, Suave(0f, 200f, dv)) - Mathf.Max(0f, 24f - dv) * 1.6f);
            // pântano: lama baixa
            float dPan = new Vector2(x - PANTANO.x, z - PANTANO.z).magnitude;
            if (dPan < 30f) h = Mathf.Lerp(-0.25f, h, Suave(18f, 26f, dPan));
            // mar (Marés de Coral): praia descendo
            if (x > MAR_X - 80f) h = Mathf.Lerp(h, -7f, Suave(MAR_X - 30f, MAR_X + 70f, x + n2 * 20f));
            // montanhas nas bordas (fecham o mundo)
            float borda = Mathf.Max(-x + X0 + 110f, 0f) + Mathf.Max(-z + Z0 + 110f, 0f) + Mathf.Max(z - Z1 + 110f, 0f);
            if (x < MAR_X) borda += Mathf.Max(x - X1 + 110f, 0f);
            h += Mathf.Min(borda * borda * 0.012f + borda * 0.3f * (0.7f + 0.3f * n1), 70f + n1 * 8f);
            // rios e lago (cavados)
            float fr = RioForca(x);
            if (fr > 0f)
            {
                float hr = Cavar(h, Mathf.Abs(z - RioClaroZ(x)), 6f, 11f, -2.4f);
                hr = Cavar(hr, Mathf.Abs(z - RioTurvoZ(x)), 5f, 10f, -2.2f);
                h = Mathf.Lerp(h, hr, fr);
            }
            h = Cavar(h, new Vector2(x - LAGO.x, z - LAGO.z).magnitude, RAIO_LAGO - 12f, RAIO_LAGO + 4f, -2.8f);
            return h - 0.02f;
        }

        static float Cavar(float h, float d, float dentro, float fora, float fundo)
        {
            if (d > fora) return h;
            return Mathf.Min(h, Mathf.Lerp(fundo, Mathf.Max(h, 0.4f), Suave(dentro, fora, d)));
        }

        /// <summary>Distância até a margem dos rios, do lago e do mar (negativa dentro d'água).</summary>
        public static float DistAgua(float x, float z)
        {
            float d = 999f;
            if (RioForca(x) > 0.5f)
            {
                d = Mathf.Abs(z - RioClaroZ(x)) - 9f;
                d = Mathf.Min(d, Mathf.Abs(z - RioTurvoZ(x)) - 8f);
            }
            d = Mathf.Min(d, new Vector2(x - LAGO.x, z - LAGO.z).magnitude - (RAIO_LAGO - 2f));
            d = Mathf.Min(d, MAR_X + 20f - x);
            return d;
        }

        /// <summary>Quanto o corpo afunda quando boia (o peito fica na linha d'água).</summary>
        public const float BOIA = 1.02f;

        /// <summary>Quem está em p boia? (não dá pé, e não é ponte, convés nem dentro de casa) falta: quanto subir até a linha d'água.</summary>
        public static bool Boia(Vector3 p, out float falta)
        {
            falta = AGUA - BOIA - p.y;
            return falta > -0.25f && !EhInterior(p) && Altura(p.x, p.z) < AGUA - BOIA - 0.08f;
        }

        /// <summary>O próximo passo entra em água funda? (monstro que não voa para na margem)</summary>
        public static bool PassoNaAgua(Vector3 p, Vector3 dir)
        {
            if (EhInterior(p)) return false;
            var f = p + dir * 1.1f; float h = Altura(f.x, f.z);
            if (h > AGUA - 0.5f) return false;
            float aqui = Altura(p.x, p.z);
            return h < aqui - 0.02f && p.y - aqui < 1.5f;   // no convés e na ponte o fundo fica longe do pé: ali pode andar
        }

        /// <summary>Está na água (rio, lago ou mar)?</summary>
        public static bool NaAgua(float x, float z) => Altura(x, z) < AGUA + 0.15f;

        /// <summary>Cor do chão (vértice): grama com manchas, terra nas estradas, trigo, areia na beira d'água, pedra no alto, e o bioma de cada reino.</summary>
        public static Color Cor(float x, float z, float h)
        {
            Color grama = new(0.47f, 0.70f, 0.33f), gramaEsc = new(0.33f, 0.56f, 0.27f), gramaClara = new(0.62f, 0.78f, 0.36f);
            Color terra = new(0.72f, 0.60f, 0.44f), trigo = new(0.62f, 0.47f, 0.30f), pedra = new(0.58f, 0.6f, 0.56f);   // terra lavrada debaixo do trigo
            Color areia = new(0.86f, 0.80f, 0.62f), lama = new(0.36f, 0.36f, 0.25f), bosque = new(0.25f, 0.46f, 0.25f), cidade = new(0.66f, 0.6f, 0.5f);
            float n = Mathf.PerlinNoise(x * 0.08f + 50f, z * 0.08f);
            float n2 = Mathf.PerlinNoise(x * 0.02f + 20f, z * 0.02f + 40f);
            Color c = Color.Lerp(gramaEsc, grama, n);
            c = Color.Lerp(c, gramaClara, Suave(0.55f, 0.85f, n2) * 0.7f);
            // bosque velho mais escuro a oeste de Pedraluz e na Brumavale (névoa, pântano)
            float kBosque = Suave(-90f, -150f, x) * Suave(-40f, 20f, z) * Suave(-420f, -300f, x);
            c = Color.Lerp(c, bosque, kBosque * 0.7f);
            float kBruma = Suave(380f, 440f, z) * (1f - Suave(600f, 700f, z));
            c = Color.Lerp(c, new Color(0.36f, 0.5f, 0.36f), kBruma * 0.6f);
            // biomas dos reinos
            var w = Pesos(x, z);
            float v = 0.9f + 0.2f * n;
            Color bVento = Color.Lerp(new Color(0.62f, 0.72f, 0.38f), new Color(0.74f, 0.74f, 0.46f), n2) * v;
            Color bCosta = Color.Lerp(new Color(0.50f, 0.76f, 0.42f), new Color(0.62f, 0.80f, 0.44f), n2) * v;
            Color bDeserto = Color.Lerp(new Color(0.93f, 0.80f, 0.54f), new Color(0.86f, 0.68f, 0.44f), n2) * (0.95f + 0.1f * n);
            Color bFloresta = Color.Lerp(new Color(0.22f, 0.44f, 0.24f), new Color(0.32f, 0.52f, 0.26f), n) ;
            Color bMontanha = Color.Lerp(new Color(0.54f, 0.62f, 0.46f), new Color(0.62f, 0.62f, 0.60f), Suave(18f, 40f, h) + n * 0.2f);
            Color bNeve = Color.Lerp(new Color(0.90f, 0.94f, 1f), new Color(0.80f, 0.86f, 0.96f), n2 * 0.7f) * (0.97f + 0.05f * n);
            Color bVulcao = Color.Lerp(new Color(0.34f, 0.26f, 0.25f), new Color(0.55f, 0.28f, 0.22f), Suave(0.5f, 0.9f, n2)) * v;
            Color bCrep = Color.Lerp(new Color(0.46f, 0.38f, 0.64f), new Color(0.58f, 0.46f, 0.70f), n2) * v;
            Color bio = c * w[0] + bVento * w[1] + bCosta * w[2] + bDeserto * w[3] + bFloresta * w[4] + bMontanha * w[5] + bNeve * w[6] + bVulcao * w[7] + bCrep * w[8];
            c = bio; c.a = 1f;
            // chão de terra batida dentro da muralha e nas praças dos reinos
            float dP = new Vector2(x, z).magnitude;
            c = Color.Lerp(Color.Lerp(cidade, c, 0.35f + 0.3f * n), c, Suave(RAIO_MURALHA - 2f, RAIO_MURALHA + 6f, dP));
            // estradas
            float larg = 2.6f + (Mathf.PerlinNoise(x * 0.15f, z * 0.15f) - 0.5f) * 1.4f;
            Color terraBio = w[6] > 0.5f ? new Color(0.78f, 0.80f, 0.86f) : w[3] > 0.5f ? new Color(0.80f, 0.64f, 0.44f) : w[7] > 0.5f ? new Color(0.40f, 0.33f, 0.30f) : terra;
            c = Color.Lerp(terraBio, c, Suave(larg - 0.4f, larg + 1.2f, DistEstrada(x, z)));
            // plantação
            if (Mathf.Abs(x - CAMPO.x) < 14f && Mathf.Abs(z - CAMPO.z) < 15f) c = Color.Lerp(trigo, c, 0.15f);
            // pântano
            float dPan = new Vector2(x - PANTANO.x, z - PANTANO.z).magnitude;
            if (dPan < 40f) c = Color.Lerp(lama, c, Suave(18f, 27f, dPan + n * 4f));
            // lava e cinza perto do vulcão
            float dv = new Vector2(x - VULCAO.x, z - VULCAO.z).magnitude;
            if (dv < 220f) c = Color.Lerp(new Color(0.22f, 0.18f, 0.18f), c, Suave(40f, 220f, dv));
            // beira d'água: areia; morro alto: pedra (neve no alto das montanhas)
            c = Color.Lerp(areia, c, Suave(0f, 5f + (x > MAR_X - 100f ? 25f : 0f), DistAgua(x, z) + n * 2f));
            Color topo = (w[5] + w[6] > 0.4f) ? new Color(0.94f, 0.96f, 1f) : pedra;
            c = Color.Lerp(c, pedra, Suave(16f, 34f, h) * 0.55f);
            c = Color.Lerp(c, topo, Suave(42f, 62f, h) * 0.85f);
            return c;
        }

        /// <summary>Onde não nasce grama alta (estrada, cidade, plantação, água, lama, areia, neve, cinza).</summary>
        public static bool SemGrama(float x, float z)
        {
            if (LugarSemGrama(x, z) || BiomaSemGrama(x, z) || DistEstrada(x, z) < 3.2f) return true;
            float h = Altura(x, z);
            return h < 0.1f || h > 40f;
        }

        /// <summary>Areia, neve e cinza não têm grama alta.</summary>
        public static bool BiomaSemGrama(float x, float z)
        {
            var b = BiomaDe(x, z);
            return b == Bioma.Deserto || b == Bioma.Neve || b == Bioma.Vulcao;
        }

        /// <summary>Cidade, plantação, pântano, arena e praças das vilas (só distâncias: conta barata).</summary>
        public static bool LugarSemGrama(float x, float z)
        {
            if (x * x + z * z < (RAIO_MURALHA + 1f) * (RAIO_MURALHA + 1f)) return true;
            if (Mathf.Abs(x - CAMPO.x) < 15f && Mathf.Abs(z - CAMPO.z) < 16f) return true;
            if (Perto(x, z, PANTANO, 20f) || Perto(x, z, ARENA, 23f)) return true;
            // chão construído pelas missões: castelo, forja, salão de baile e mina
            if (Mathf.Abs(x) < 47f && z > 1409f && z < 1518f) return true;
            if (Perto(x, z, new Vector3(675, 0, -832), 17f) || Perto(x, z, new Vector3(-60, 0, -1185), 24f) || Perto(x, z, new Vector3(768, 0, -806), 9f)) return true;
            foreach (var r in REGIOES)
                if (r.id != "pedraluz" && Perto(x, z, r.centro, r.raio * 0.6f)) return true;
            return false;
        }

        static bool Perto(float x, float z, Vector3 c, float raio) { float dx = x - c.x, dz = z - c.z; return dx * dx + dz * dz < raio * raio; }

        // ------------------------------------------------------------ malha do chão (montador e grama usam a mesma grade)

        public const float PEDACO_CHAO = 200f;

        /// <summary>Distância entre os vértices do chão neste ponto: 4 m, ou 2 m nos pedaços com rio, lago ou praia (margem mais lisa).</summary>
        public static float PassoChao(float x, float z)
        {
            float px = X0 + Mathf.Floor((x - X0) / PEDACO_CHAO) * PEDACO_CHAO, pz = Z0 + Mathf.Floor((z - Z0) / PEDACO_CHAO) * PEDACO_CHAO;
            float ex = px + PEDACO_CHAO, ez = pz + PEDACO_CHAO;
            const float M = 14f;   // meia largura do rio cavado + folga
            if (px < 440f && ex > -440f && ((pz < 314f + M && ez > 286f - M) || (pz < 555f + M && ez > 535f - M))) return 2f;
            if (px < LAGO.x + RAIO_LAGO + M && ex > LAGO.x - RAIO_LAGO - M && pz < LAGO.z + RAIO_LAGO + M && ez > LAGO.z - RAIO_LAGO - M) return 2f;
            return 4f;
        }

        /// <summary>Lugar livre para árvore, pedra ou arbusto (fora de cidade, estrada, vilas e água).</summary>
        public static bool Ocupado(float x, float z, float margem)
        {
            if (new Vector2(x, z).magnitude < RAIO_MURALHA + 6f + margem * 0.5f) return true;
            if (DistEstrada(x, z) < 5f + margem) return true;
            foreach (var p in PLANOS)
            {
                float dx = x - p.x, dz = z - p.y;
                if (dx * dx + dz * dz < Mathf.Pow(p.z * 0.85f + margem * 0.3f + (p.z > 50f ? 18f : 0f), 2f)) return true;
            }
            if (NoPalco(x, z, 1f + margem * 0.4f)) return true;
            if (new Vector2(x - COLINA.x, z - COLINA.z).magnitude < 22f) return true;
            if (new Vector2(x - VULCAO.x, z - VULCAO.z).magnitude < 60f) return true;
            return Altura(x, z) < 0.5f;
        }
    }
}
