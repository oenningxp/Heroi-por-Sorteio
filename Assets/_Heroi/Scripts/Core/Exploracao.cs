using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Névoa do mapa: grade de células de 50 m que vão sendo descobertas por onde o herói passa (raio de ~130 m).
    /// Salva no save como texto hexadecimal. A textura da névoa segue a orientação do mapa (norte -Z para cima, +X à esquerda).
    /// </summary>
    public static class Exploracao
    {
        public const float CELULA = 50f, RAIO = 130f;
        public static readonly int NX = Mathf.CeilToInt((Terreno.X1 - Terreno.X0) / CELULA);
        public static readonly int NZ = Mathf.CeilToInt((Terreno.Z1 - Terreno.Z0) / CELULA);
        static bool[] _vista = new bool[NX * NZ];
        static Texture2D _tex;
        static bool _sujo = true;
        public static int Descobertas { get; private set; }

        public static void Limpar() { _vista = new bool[NX * NZ]; Descobertas = 0; _sujo = true; }

        public static bool Vista(Vector3 p)
        {
            int cx = Mathf.FloorToInt((p.x - Terreno.X0) / CELULA), cz = Mathf.FloorToInt((p.z - Terreno.Z0) / CELULA);
            return cx >= 0 && cz >= 0 && cx < NX && cz < NZ && _vista[cz * NX + cx];
        }

        public static void Marcar(Vector3 p, float raio = RAIO)
        {
            if (Terreno.EhInterior(p)) return;
            int r = Mathf.CeilToInt(raio / CELULA);
            int cx = Mathf.FloorToInt((p.x - Terreno.X0) / CELULA), cz = Mathf.FloorToInt((p.z - Terreno.Z0) / CELULA);
            for (int i = -r; i <= r; i++)
                for (int j = -r; j <= r; j++)
                {
                    int x = cx + i, z = cz + j;
                    if (x < 0 || z < 0 || x >= NX || z >= NZ) continue;
                    float dx = (x + 0.5f) * CELULA + Terreno.X0 - p.x, dz = (z + 0.5f) * CELULA + Terreno.Z0 - p.z;
                    if (dx * dx + dz * dz > raio * raio) continue;
                    int k = z * NX + x;
                    if (!_vista[k]) { _vista[k] = true; Descobertas++; _sujo = true; }
                }
        }

        public static float Porcentagem => 100f * Descobertas / (NX * NZ);

        /// <summary>Textura da névoa (alfa alto = ainda não visto), filtrada para as bordas ficarem macias.</summary>
        public static Texture2D Textura()
        {
            if (!_tex) { _tex = new Texture2D(NX, NZ, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; _sujo = true; }
            if (!_sujo) return _tex;
            var px = new Color32[NX * NZ];
            var nevoa = new Color32(214, 204, 182, 222);
            var limpo = new Color32(214, 204, 182, 0);
            for (int z = 0; z < NZ; z++)
                for (int x = 0; x < NX; x++)
                {
                    // coluna do mapa: +X fica à esquerda; linha da textura: 0 embaixo = +Z (sul) embaixo
                    int col = NX - 1 - x, lin = NZ - 1 - z;
                    px[lin * NX + col] = _vista[z * NX + x] ? limpo : nevoa;
                }
            _tex.SetPixels32(px); _tex.Apply(false);
            _sujo = false;
            return _tex;
        }

        public static string Serializar()
        {
            var sb = new System.Text.StringBuilder(_vista.Length / 4 + 1);
            for (int i = 0; i < _vista.Length; i += 4)
            {
                int v = 0;
                for (int b = 0; b < 4; b++) if (i + b < _vista.Length && _vista[i + b]) v |= 1 << b;
                sb.Append("0123456789abcdef"[v]);
            }
            return sb.ToString();
        }

        public static void Carregar(string s)
        {
            Limpar();
            if (string.IsNullOrEmpty(s)) return;
            for (int c = 0; c < s.Length; c++)
            {
                int v = "0123456789abcdef".IndexOf(s[c]); if (v < 0) continue;
                for (int b = 0; b < 4; b++)
                {
                    int i = c * 4 + b;
                    if (i < _vista.Length && (v & (1 << b)) != 0) { _vista[i] = true; Descobertas++; }
                }
            }
            _sujo = true;
        }
    }
}
