using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Equipamento do grupo: cada herói tem arma, armadura e amuleto, de +0 a +5, melhorados na forja das lojas.
    /// Arma: +8% de dano por nível. Armadura: -6% de dano recebido por nível. Amuleto: +10% de energia da suprema e -4% de recarga da E por nível.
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

        public static int Nivel(Quem q, Slot s)
        {
            string k = Chave(q, s); int n = 0;
            foreach (var f in Progresso.Flags) if (f.StartsWith(k) && int.TryParse(f.Substring(k.Length), out int v) && v > n) n = v;
            return n;
        }

        public static string Efeito(Slot s, int n) => s switch
        {
            Slot.Arma => $"+{8 * n}% de dano",
            Slot.Armadura => $"-{6 * n}% de dano recebido",
            _ => $"+{10 * n}% de energia · -{4 * n}% de recarga da E",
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
            Progresso.Flags.Add(Chave(q, s) + (n + 1));
            Som.Tocar("espada_saca", 0.8f); Som.Tocar("nivel", 0.5f);
            Hud.Atual?.Titulo($"{Nome(q, s)} +{n + 1}!", new Color(1f, 0.8f, 0.4f), 36, 1.4f);
            Progresso.Salvar();
            return true;
        }

        // ------------------------------------------------------------ efeitos
        // (inclui o prato da Culinária que estiver ativo)
        public static float MultDano(Quem q) => (1f + 0.08f * Nivel(q, Slot.Arma)) * Culinaria.Dano;
        public static float FatorDefesa(Quem q) => (1f - 0.06f * Nivel(q, Slot.Armadura)) * Culinaria.Defesa;
        public static float MultEnergia(Quem q) => (1f + 0.1f * Nivel(q, Slot.Amuleto)) * Culinaria.Energia;
        public static float FatorRecarga(Quem q) => (1f - 0.04f * Nivel(q, Slot.Amuleto)) * Culinaria.Recarga;

        /// <summary>Forja aberta pelo lojista: só então o menu deixa melhorar.</summary>
        public static bool ForjaAberta;
    }
}
