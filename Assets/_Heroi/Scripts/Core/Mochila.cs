using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Mochila do grupo: plantas colhidas no mundo, materiais dos baús e poções de alquimia.
    /// Salva junto do Progresso (lista "id=quantidade"). Catálogo de itens fica aqui.
    /// </summary>
    public static class Mochila
    {
        public enum Tipo { Planta, Material, Pocao, Raro }

        public class Item
        {
            public string id, nome, texto, onde;
            public Tipo tipo;
            public Color cor;
        }

        public static readonly Item[] CATALOGO =
        {
            // plantas (cada reino tem as suas)
            new() { id = "erva_cura", nome = "Erva-Cura", tipo = Tipo.Planta, cor = new Color(0.45f, 0.85f, 0.45f), onde = "Campos de Pedraluz, Brumavale e Ferrovento", texto = "Folhinha que cheira a sopa de vó. Base de toda poção de cura." },
            new() { id = "flor_sol", nome = "Flor-Sol", tipo = Tipo.Planta, cor = new Color(1f, 0.8f, 0.25f), onde = "Campos e colinas de vento", texto = "Vira para o Dario mesmo quando o sol está do outro lado. Fortalece o Dario." },
            new() { id = "cogumelo_lunar", nome = "Cogumelo Lunar", tipo = Tipo.Planta, cor = new Color(0.62f, 0.62f, 1f), onde = "Bosque Sussurrante", texto = "Brilha de noite e de dia, por teimosia. A Lira jura que ele fala." },
            new() { id = "cacto_gota", nome = "Cacto-Gota", tipo = Tipo.Planta, cor = new Color(0.3f, 0.85f, 0.8f), onde = "Desertos de Solcaldo", texto = "Guarda uma gota de água fresca no topo. A Celestina cobra para beber." },
            new() { id = "lirio_gelo", nome = "Lírio do Gelo", tipo = Tipo.Planta, cor = new Color(0.7f, 0.9f, 1f), onde = "Gelo-Eterno", texto = "Pétalas de cristal que não derretem. A Hilda dorme melhor perto delas." },
            new() { id = "brasa_flor", nome = "Brasa-Flor", tipo = Tipo.Planta, cor = new Color(1f, 0.38f, 0.2f), onde = "Picos de Cinza, perto do vulcão", texto = "Quente demais para cheirar. Acelera tudo que toca." },
            new() { id = "alga_perolada", nome = "Alga Perolada", tipo = Tipo.Planta, cor = new Color(0.35f, 0.75f, 0.7f), onde = "Praias das Marés de Coral", texto = "Tem pérolas miúdas grudadas. A Celestina já vendeu três como joia." },
            new() { id = "musgo_alto", nome = "Musgo Alto", tipo = Tipo.Planta, cor = new Color(0.55f, 0.7f, 0.4f), onde = "Vale Rubro e Gelo-Eterno", texto = "Só cresce onde o ar é rarefeito. Macio como travesseiro de general." },
            new() { id = "flor_crepusculo", nome = "Flor do Crepúsculo", tipo = Tipo.Planta, cor = new Color(0.75f, 0.5f, 1f), onde = "Terras do Crepúsculo", texto = "Abre só no fim da tarde, ou seja, sempre. Cheia de magia estelar." },
            // materiais dos baús
            new() { id = "fragmento_estelar", nome = "Fragmento Estelar", tipo = Tipo.Material, cor = new Color(0.7f, 0.85f, 1f), onde = "Baús de todo o reino", texto = "Pedacinho de estrela caída. Usado para melhorar habilidades." },
            new() { id = "cristal_estelar", nome = "Cristal Estelar", tipo = Tipo.Material, cor = new Color(0.55f, 0.5f, 1f), onde = "Baús preciosos e esplêndidos", texto = "Uma estrela inteira cabendo na mão. Para os níveis altos das habilidades." },
            new() { id = "pedra_ascensao", nome = "Pedra de Ascensão", tipo = Tipo.Raro, cor = new Color(1f, 0.75f, 0.3f), onde = "Baús esplêndidos", texto = "Libera os níveis 4 e 5 das habilidades de um herói (menu Habilidades)." },
            // poções da alquimia (pousada)
            new() { id = "pocao_energia", nome = "Tônico de Energia", tipo = Tipo.Pocao, cor = new Color(0.55f, 0.65f, 1f), onde = "Alquimia na pousada", texto = "+50% de energia da suprema para quem está jogando agora." },
            new() { id = "pocao_recarga", nome = "Elixir Ligeiro", tipo = Tipo.Pocao, cor = new Color(1f, 0.55f, 0.3f), onde = "Alquimia na pousada", texto = "Zera a recarga da habilidade E do grupo todo." },
        };

        static readonly Dictionary<string, int> _q = new();
        public static event System.Action Mudou;

        /// <summary>Desenho do item na mochila.</summary>
        public static global::Heroi.Icone.Tipo Desenho(string id) => id switch
        {
            "erva_cura" => global::Heroi.Icone.Tipo.Folha, "flor_sol" => global::Heroi.Icone.Tipo.Flor, "cogumelo_lunar" => global::Heroi.Icone.Tipo.Cogumelo,
            "cacto_gota" => global::Heroi.Icone.Tipo.Cacto, "lirio_gelo" => global::Heroi.Icone.Tipo.Sino, "brasa_flor" => global::Heroi.Icone.Tipo.Chama,
            "alga_perolada" => global::Heroi.Icone.Tipo.Alga, "musgo_alto" => global::Heroi.Icone.Tipo.Musgo, "flor_crepusculo" => global::Heroi.Icone.Tipo.Sino,
            "fragmento_estelar" => global::Heroi.Icone.Tipo.Fragmento, "cristal_estelar" => global::Heroi.Icone.Tipo.Cristal, "pedra_ascensao" => global::Heroi.Icone.Tipo.PedraRara,
            _ => global::Heroi.Icone.Tipo.Frasco,
        };

        public static Item Info(string id) { foreach (var i in CATALOGO) if (i.id == id) return i; return null; }
        public static string Nome(string id) => Info(id)?.nome ?? id;
        public static int Qtd(string id) => _q.TryGetValue(id, out int n) ? n : 0;
        public static bool Tem(string id, int n) => Qtd(id) >= n;

        public static void Dar(string id, int n, Vector3? onde = null)
        {
            if (n <= 0) return;
            _q[id] = Qtd(id) + n;
            var info = Info(id);
            if (onde.HasValue) Hud.Atual?.Numero(onde.Value + Vector3.up * 1.2f, $"+{n} {Nome(id)}", info != null ? Color.Lerp(info.cor, Color.white, 0.35f) : Color.white, false);
            Mudou?.Invoke();
        }

        public static bool Gastar(string id, int n)
        {
            if (!Tem(id, n)) return false;
            _q[id] = Qtd(id) - n; if (_q[id] <= 0) _q.Remove(id);
            Mudou?.Invoke();
            return true;
        }

        /// <summary>Tem tudo da lista de custo?</summary>
        public static bool TemTudo((string id, int n)[] custo) { foreach (var c in custo) if (!Tem(c.id, c.n)) return false; return true; }
        public static bool GastarTudo((string id, int n)[] custo)
        {
            if (!TemTudo(custo)) return false;
            foreach (var c in custo) Gastar(c.id, c.n);
            return true;
        }
        public static string Texto((string id, int n)[] custo)
        {
            var l = new List<string>();
            foreach (var c in custo) l.Add($"{c.n}× {Nome(c.id)} (tem {Qtd(c.id)})");
            return string.Join(" · ", l);
        }

        public static IEnumerable<KeyValuePair<string, int>> Tudo()
        {
            foreach (var i in CATALOGO) if (Qtd(i.id) > 0) yield return new KeyValuePair<string, int>(i.id, Qtd(i.id));
        }

        // ------------------------------------------------------------ usar

        public static bool Usavel(string id) => id == "pocao_energia" || id == "pocao_recarga";

        public static bool Usar(string id)
        {
            if (!Usavel(id) || !Tem(id, 1)) return false;
            var d = Dario.Atual;
            if (id == "pocao_energia")
            {
                var f = Troca.Fichas[(int)Troca.Ativo];
                if (f.energia >= Habilidades.ENERGIA_SUPREMA - 0.5f) { Jogo.Aviso("Energia já está cheia"); return false; }
                f.energia = Mathf.Min(Habilidades.ENERGIA_SUPREMA, f.energia + Habilidades.ENERGIA_SUPREMA * 0.5f);
            }
            else
            {
                bool algum = false;
                foreach (var f in Troca.Fichas) if (f.recargaE > 0f) { f.recargaE = 0f; algum = true; }
                if (!algum) { Jogo.Aviso("Nenhuma habilidade em recarga"); return false; }
            }
            Gastar(id, 1);
            if (d) Efeitos.Cura(d.transform.position);
            Som.Tocar("cura", 0.7f);
            Jogo.Aviso(Nome(id) + "!");
            return true;
        }

        // ------------------------------------------------------------ alquimia (pousada)

        public class Receita { public string id, nome; public int qtd = 1; public (string id, int n)[] custo; }

        public static readonly Receita[] RECEITAS =
        {
            new() { id = "pocao", nome = "Poção de cura", custo = new[] { ("erva_cura", 3) } },
            new() { id = "pocao_energia", nome = "Tônico de Energia", custo = new[] { ("flor_sol", 2), ("cogumelo_lunar", 1) } },
            new() { id = "pocao_recarga", nome = "Elixir Ligeiro", custo = new[] { ("cacto_gota", 2), ("brasa_flor", 1) } },
            new() { id = "cristal_estelar", nome = "Cristal Estelar (fundir)", custo = new[] { ("fragmento_estelar", 5) } },
        };

        public static bool Preparar(Receita r)
        {
            if (!GastarTudo(r.custo)) return false;
            if (r.id == "pocao") Progresso.DarPocoes(r.qtd); else Dar(r.id, r.qtd);
            Som.Tocar("cura", 0.6f);
            return true;
        }

        // ------------------------------------------------------------ save

        public static void Limpar() { _q.Clear(); }

        public static List<string> Serializar()
        {
            var l = new List<string>();
            foreach (var kv in _q) l.Add(kv.Key + "=" + kv.Value);
            return l;
        }

        public static void Carregar(List<string> l)
        {
            _q.Clear();
            if (l == null) return;
            foreach (var s in l)
            {
                int i = s.IndexOf('='); if (i <= 0) continue;
                if (int.TryParse(s.Substring(i + 1), out int n) && n > 0) _q[s.Substring(0, i)] = n;
            }
        }
    }
}
