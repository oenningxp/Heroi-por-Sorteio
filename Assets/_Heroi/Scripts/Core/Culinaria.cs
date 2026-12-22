using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Culinária: na fogueira das estátuas ou na cozinha da pousada as plantas viram pratos com efeito por 6 minutos.
    /// Um prato por vez (comer outro troca o efeito). Os bônus entram nas contas do Equipamento.
    /// </summary>
    public static class Culinaria
    {
        public class Prato
        {
            public string id, nome, efeito;
            public (string id, int n)[] custo;
            public float dano, defesa, energia, recarga, regen, xp;   // frações (0.2 = +20%)
        }

        public static readonly Prato[] PRATOS =
        {
            new() { id = "sopa", nome = "Sopa da Vó", efeito = "recupera vida aos poucos", regen = 0.015f, custo = new[] { ("erva_cura", 2), ("musgo_alto", 1) } },
            new() { id = "espetinho", nome = "Espetinho Flor-Sol", efeito = "+20% de dano", dano = 0.2f, custo = new[] { ("flor_sol", 2), ("brasa_flor", 1) } },
            new() { id = "ensopado", nome = "Ensopado do Porto", efeito = "-20% de dano recebido", defesa = 0.2f, custo = new[] { ("alga_perolada", 2), ("cogumelo_lunar", 1) } },
            new() { id = "cha", nome = "Chá de Lírio", efeito = "Suprema 30% mais rápida e -15% de recarga das skills", energia = 0.3f, recarga = 0.15f, custo = new[] { ("lirio_gelo", 2), ("flor_crepusculo", 1) } },
            new() { id = "salada", nome = "Salada do Deserto", efeito = "+25% de experiência", xp = 0.25f, custo = new[] { ("cacto_gota", 2), ("erva_cura", 1) } },
            new() { id = "banquete", nome = "Banquete do Herói", efeito = "+10% de dano, -10% de dano recebido, suprema 15% mais rápida e vida aos poucos", dano = 0.1f, defesa = 0.1f, energia = 0.15f, regen = 0.008f,
                    custo = new[] { ("erva_cura", 1), ("flor_sol", 1), ("alga_perolada", 1), ("lirio_gelo", 1), ("brasa_flor", 1) } },
        };

        public const float DURACAO = 360f;
        public static Prato Ativo { get; private set; }
        public static float Resta { get; private set; }

        public static void Zerar() { Ativo = null; Resta = 0f; }

        /// <summary>O efeito do prato continua de onde parou ao carregar o jogo.</summary>
        public static void Restaurar(string id, float resta)
        {
            Zerar();
            if (string.IsNullOrEmpty(id) || resta <= 0f) return;
            foreach (var p in PRATOS) if (p.id == id) { Ativo = p; Resta = Mathf.Min(resta, DURACAO); }
        }

        static Prato A => Ativo != null && Resta > 0f ? Ativo : null;
        public static float Dano => 1f + (A?.dano ?? 0f);
        public static float Defesa => 1f - (A?.defesa ?? 0f);
        public static float Energia => 1f + (A?.energia ?? 0f);
        public static float Recarga => 1f - (A?.recarga ?? 0f);
        public static float Xp => 1f + (A?.xp ?? 0f);

        public static bool Cozinhar(Prato p)
        {
            if (!Mochila.GastarTudo(p.custo)) return false;
            Ativo = p; Resta = DURACAO;
            Hud.Atual?.Titulo($"{p.nome}! {p.efeito}", new Color(1f, 0.85f, 0.55f), 32, 1.8f);
            Som.Tocar("cura", 0.7f);
            if (Dario.Atual) Efeitos.Cura(Dario.Atual.transform.position);
            return true;
        }

        static float _tRegen;

        /// <summary>Chamado pelo HUD a cada quadro (fora do menu).</summary>
        public static void Atualizar(float dt)
        {
            if (Ativo == null) return;
            Resta -= dt;
            if (Resta <= 0f) { Jogo.Aviso($"O efeito de {Ativo.nome} acabou"); Ativo = null; return; }
            if (Ativo.regen > 0f && Dario.Atual)
            {
                _tRegen -= dt;
                if (_tRegen <= 0f) { _tRegen = 2f; var d = Dario.Atual; if (d.vida < d.vidaMax) d.Curar(d.vidaMax * Ativo.regen * 2f); }
            }
        }

        public static string Status => A == null ? "" : $"{A.nome} {Mathf.FloorToInt(Resta / 60f)}:{Mathf.FloorToInt(Resta % 60f):00}";

        /// <summary>Diálogo de cozinhar (fogueira ou pousada): lista os pratos com o custo e o que você tem.</summary>
        public static void AbrirCozinha(string quem, int pagina = 0)
        {
            int ini = pagina * 3, n = Mathf.Min(3, PRATOS.Length - ini);
            var ops = new System.Collections.Generic.List<string>();
            for (int i = 0; i < n; i++) { var p = PRATOS[ini + i]; ops.Add($"{p.nome} ({p.efeito}): {Mochila.Texto(p.custo)}"); }
            ops.Add(ini + 3 < PRATOS.Length ? "Mais pratos..." : "Voltar");
            string fala = Ativo != null && Resta > 0f ? $"Você ainda está com o efeito de {Ativo.nome}. Comer outro prato troca o efeito." : "O que vamos cozinhar? Cada prato dura 6 minutos.";
            Dialogo.Atual?.Abrir(new[] { new Fala(quem, fala) }, ops.ToArray(), i =>
            {
                if (i < n)
                {
                    if (!Cozinhar(PRATOS[ini + i]))
                        Dialogo.Atual?.Abrir(new[] { new Fala(quem, "Faltam ingredientes. A aba Itens do menu diz onde achar cada planta.") });
                }
                else if (ini + 3 < PRATOS.Length) Hud.Atual?.StartCoroutine(Depois(quem, pagina + 1));
            });
        }

        static System.Collections.IEnumerator Depois(string quem, int pagina) { yield return null; yield return null; while (Jogo.EmDialogo) yield return null; AbrirCozinha(quem, pagina); }
    }
}
