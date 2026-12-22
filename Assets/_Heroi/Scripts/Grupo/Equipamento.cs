using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Equipamento do grupo: cada herói tem arma, armadura e amuleto, de +0 a +5, melhorados na forja das lojas.
    /// Arma: +8% de dano por nível. Armadura: -6% de dano recebido por nível. Amuleto: suprema 10% mais rápida e -4% de recarga das skills por nível.
    /// Nível salvo nas flags ("eq:dario:arma:3").
    /// </summary>
    public static class Equipamento
    {
        public enum Slot { Arma, Armadura, Amuleto }
        public const int MAX = 5;

        static readonly string[,] NOMES =
        {
            { "Espada de Aventureiro", "Casaco de Viagem", "Trevo da Sorte" },
            { "Cajado da Taxa", "Manto Branco", "Moeda Abençoada" },
            { "Varinha Estelar", "Chapéu de Bruxa", "Fragmento de Cometa" },
            { "Escudo-Travesseiro", "Armadura Fofa", "Sino de Ninar" },
        };

        public static string Nome(Quem q, Slot s) => NOMES[(int)q, (int)s];
        static string Chave(Quem q, Slot s) => $"eq:{Troca.NOMES[(int)q].ToLowerInvariant()}:{s.ToString().ToLowerInvariant()}:";

        static readonly int[] _niveis = new int[12]; static int _lerEm;
        /// <summary>Os níveis moram nas marcas do save; o combate e a tela perguntam todo quadro, então ficam guardados por alguns quadros.</summary>
        public static int Nivel(Quem q, Slot s)
        {
            if (Time.frameCount >= _lerEm || _lerEm - Time.frameCount > 30)
            {
                _lerEm = Time.frameCount + 30;
                for (int i = 0; i < 12; i++) _niveis[i] = Ler((Quem)(i / 3), (Slot)(i % 3));
                _temCajado = Tem("cajado_lendario"); _temBrasa = Tem("armadura_brasa"); _temTrevo = Tem("trevo");
            }
            return _niveis[(int)q * 3 + (int)s];
        }

        /// <summary>Mudou alguma coisa (forja, save carregado): lê de novo na próxima pergunta.</summary>
        public static void Reler() => _lerEm = 0;

        static int Ler(Quem q, Slot s)
        {
            string k = Chave(q, s); int n = 0;
            foreach (var f in Progresso.Flags) if (f.StartsWith(k, System.StringComparison.Ordinal) && int.TryParse(f.Substring(k.Length), out int v) && v > n) n = v;
            return n;
        }

        public static string Efeito(Slot s, int n) => s switch
        {
            Slot.Arma => $"+{8 * n}% de dano",
            Slot.Armadura => $"-{6 * n}% de dano recebido",
            _ => $"suprema +{10 * n}% mais rápida · -{4 * n}% de recarga das skills",
        };

        /// <summary>Custo para chegar ao nível "alvo" (1 a 5).</summary>
        public static int Moedas(int alvo) => 50 * alvo + 30 * alvo * alvo;
        public static (string id, int n)[] Custo(Slot s, int alvo)
        {
            string planta = s switch { Slot.Arma => "brasa_flor", Slot.Armadura => "musgo_alto", _ => "flor_crepusculo" };
            var l = new System.Collections.Generic.List<(string, int)> { ("fragmento_estelar", alvo + 1) };
            if (alvo >= 3) { l.Add(("cristal_estelar", alvo - 2)); l.Add((planta, 2 * (alvo - 2))); }
            return l.ToArray();
        }

        public static bool Forjar(Quem q, Slot s)
        {
            int n = Nivel(q, s);
            if (n >= MAX) { Jogo.Aviso("Já está no máximo (+5)"); return false; }
            int moedas = Moedas(n + 1); var custo = Custo(s, n + 1);
            if (Jogo.Moedas < moedas) { Jogo.Aviso($"Faltam moedas ({moedas})"); return false; }
            if (!Mochila.TemTudo(custo)) { Jogo.Aviso("Faltam materiais: " + Mochila.Texto(custo)); return false; }
            Jogo.GastarMoedas(moedas); Mochila.GastarTudo(custo);
            Progresso.Flags.RemoveWhere(f => f.StartsWith(Chave(q, s)));
            Progresso.Flags.Add(Chave(q, s) + (n + 1)); Reler();
            Som.Tocar("espada_saca", 0.8f); Som.Tocar("nivel", 0.5f);
            Hud.Atual?.Titulo($"{Nome(q, s)} +{n + 1}!", new Color(1f, 0.8f, 0.4f), 36, 1.4f);
            Progresso.Salvar();
            return true;
        }

        // ------------------------------------------------------------ relíquias: prêmios das missões secundárias dos capítulos (marca "item_...")

        public static readonly (string id, string nome, string efeito)[] RELIQUIAS =
        {
            ("cajado_lendario", "Cajado Lendário da Lira", "+15% de dano da Lira"),
            ("trevo", "Trevo da Sorte", "+5% de chance de crítico"),
            ("armadura_brasa", "Armadura de Brasa", "-8% de dano recebido por todos"),
        };
        static bool _temCajado, _temBrasa, _temTrevo;
        public static bool Tem(string reliquia) => Progresso.Flags.Contains("item_" + reliquia);

        // ------------------------------------------------------------ efeitos
        // (inclui o prato da Culinária que estiver ativo)
        public static float MultDano(Quem q) => (1f + 0.08f * Nivel(q, Slot.Arma)) * Culinaria.Dano * (_temCajado && q == Quem.Lira ? 1.15f : 1f);
        public static float FatorDefesa(Quem q) => (1f - 0.06f * Nivel(q, Slot.Armadura)) * Culinaria.Defesa * (_temBrasa ? 0.92f : 1f);
        /// <summary>Chance a mais de crítico (Trevo da Sorte).</summary>
        public static float CriticoExtra { get { Nivel(Quem.Dario, Slot.Arma); return _temTrevo ? 0.05f : 0f; } }
        public static float MultEnergia(Quem q) => (1f + 0.1f * Nivel(q, Slot.Amuleto)) * Culinaria.Energia;
        public static float FatorRecarga(Quem q) => (1f - 0.04f * Nivel(q, Slot.Amuleto)) * Culinaria.Recarga;

        /// <summary>Forja aberta pelo lojista: só então o menu deixa melhorar.</summary>
        public static bool ForjaAberta;
    }
}
