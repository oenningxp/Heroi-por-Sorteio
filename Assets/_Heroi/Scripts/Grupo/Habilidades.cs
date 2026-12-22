using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Regras das habilidades: cada um tem 4 (teclas 1–4), com recarga por tempo. A 4 é a suprema, que só sai de quem o jogador
    /// controla; quem está na IA usa 1–3 sozinho. A 2 e a 3 precisam ser desbloqueadas; todas sobem de nível e no Nv 3
    /// ganham um de dois aprimoramentos. Os dados das skills estão em Skills.cs; o que cada uma faz, em HabilidadesCast.cs.
    /// </summary>
    public partial class Habilidades : MonoBehaviour
    {
        public static Habilidades Atual { get; private set; }

        // ------------------------------------------------------------ dados

        public class Classe { public string id, nome, habilidade, texto; }

        public static readonly Classe[] CLASSES =
        {
            new() { id = "espadachim", nome = "Espadachim", habilidade = "Corte Giratório", texto = "Gira a espada e acerta todo mundo em volta." },
            new() { id = "arqueiro", nome = "Arqueiro", habilidade = "Flecha da Sorte", texto = "Um tiro em linha que atravessa vários inimigos. Crítico fácil." },
            new() { id = "mago", nome = "Mago", habilidade = "Bola de Fogo", texto = "Explosão no alvo. A Lira acha um plágio." },
            new() { id = "clerigo", nome = "Clérigo", habilidade = "Bênção de Graça", texto = "Cura o grupo todo. De graça (a Celestina odeia)." },
            new() { id = "guardiao", nome = "Guardião", habilidade = "Muralha", texto = "Puxa os inimigos e reduz muito o dano por 5 s." },
        };

        // ------------------------------------------------------------ níveis, pontos e classes (flags do Progresso)

        static string Chave(Quem q) => Troca.NOMES[(int)q].ToLowerInvariant();

        // guardados por alguns quadros: a tela e o combate perguntam o tempo todo, e a resposta mora nas marcas do save
        static readonly int[] _nivel = new int[16]; static string _classe = "espadachim"; static int _lerEm;
        static void Atualizar()
        {
            if (Time.frameCount < _lerEm && _lerEm - Time.frameCount <= 30) return;
            _lerEm = Time.frameCount + 30;
            for (int i = 0; i < 16; i++) _nivel[i] = NivelDe((Quem)(i / 4), TIPO[i % 4]);
            _classe = LerClasse();
        }
        /// <summary>Mudou alguma coisa (evoluiu, trocou de classe, save carregado): lê de novo na próxima pergunta.</summary>
        public static void Reler() => _lerEm = 0;

        static readonly string[] TIPO = { "E", "S2", "S3", "Q" };   // os nomes "E" e "Q" são os dos saves antigos
        public static int Nivel(Quem q, int slot) { Atualizar(); return _nivel[(int)q * 4 + slot]; }
        static int NivelDe(Quem q, string tipo) { int n = 1; for (int i = 2; i <= 5; i++) if (Progresso.Flags.Contains($"hab:{Chave(q)}:{tipo}:{i}")) n = i; return n; }

        /// <summary>Nível máximo de uma skill: 3, ou 5 depois da Pedra de Ascensão.</summary>
        public static int NivelMax(Quem q) => Ascendido(q) ? 5 : 3;
        public static bool Ascendido(Quem q) => Progresso.Flags.Contains("asc:" + Chave(q));

        /// <summary>Plantas que cada herói usa para evoluir (principal, secundária).</summary>
        public static (string a, string b) Materiais(Quem q) => q switch
        {
            Quem.Celestina => ("alga_perolada", "cacto_gota"),
            Quem.Lira => ("cogumelo_lunar", "flor_crepusculo"),
            Quem.Hilda => ("lirio_gelo", "musgo_alto"),
            _ => ("flor_sol", "erva_cura"),
        };

        /// <summary>Custo em materiais para chegar ao nível "alvo" (2 a 5). Também custa 1 ponto.</summary>
        public static (string id, int n)[] Custo(Quem q, int alvo)
        {
            var (a, b) = Materiais(q);
            return alvo switch
            {
                2 => new[] { (a, 4), ("fragmento_estelar", 2) },
                3 => new[] { (a, 6), (b, 3), ("cristal_estelar", 2) },
                4 => new[] { (a, 10), (b, 6), ("cristal_estelar", 3) },
                _ => new[] { (a, 14), (b, 10), ("cristal_estelar", 5) },
            };
        }

        public static bool Ascender(Quem q)
        {
            if (Ascendido(q)) return false;
            if (!Mochila.Gastar("pedra_ascensao", 1)) { Jogo.Aviso("Precisa de uma Pedra de Ascensão (baús esplêndidos)"); return false; }
            Progresso.Flags.Add("asc:" + Chave(q));
            Hud.Atual?.Titulo($"{Troca.NOMES[(int)q]} ascendeu! Níveis 4 e 5 liberados", new Color(1f, 0.8f, 0.35f), 40, 1.8f);
            Som.Tocar("nivel", 0.8f);
            Progresso.Salvar();
            return true;
        }

        public static bool ClasseLiberada(string id) => id == "espadachim" || Progresso.Flags.Contains("classe:" + id);

        public static string ClasseEquipada { get { Atualizar(); return _classe; } }
        static string LerClasse()
        {
            foreach (var c in CLASSES) if (Progresso.Flags.Contains("classeEq:" + c.id) && ClasseLiberada(c.id)) return c.id;
            return "espadachim";
        }

        public static Classe ClasseAtual { get { var id = ClasseEquipada; foreach (var c in CLASSES) if (c.id == id) return c; return CLASSES[0]; } }

        static int Gastos()
        {
            int n = 0;
            foreach (var f in Progresso.Flags) if (f.StartsWith("hab:") || f.StartsWith("classe:") || f.StartsWith("skill:")) n++;
            return n;
        }

        /// <summary>2 pontos por nível do grupo acima do 3.</summary>
        public static int Pontos => Mathf.Max(0, 2 * (Jogo.Nivel - 3) + Extras() - Gastos());

        /// <summary>Estrelas de Habilidade achadas em baús (+1 ponto cada).</summary>
        static int Extras() { int n = 0; foreach (var f in Progresso.Flags) if (f.StartsWith("ptextra:")) n++; return n; }

        /// <summary>Nível do grupo que a skill pede para ser desbloqueada (0 = já vem liberada).</summary>
        public static int NivelPedido(int slot) => slot == 1 ? 5 : slot == 2 ? 8 : 0;
        public static bool Desbloqueada(Quem q, int slot) => NivelPedido(slot) == 0 || Progresso.Flags.Contains($"skill:{Chave(q)}:{slot + 1}");

        public static bool Desbloquear(Quem q, int slot)
        {
            if (Desbloqueada(q, slot)) return false;
            if (Jogo.Nivel < NivelPedido(slot)) { Jogo.Aviso($"Libera no nível {NivelPedido(slot)} do grupo"); return false; }
            if (Pontos <= 0) { Jogo.Aviso("Sem pontos de habilidade (suba de nível)"); return false; }
            Progresso.Flags.Add($"skill:{Chave(q)}:{slot + 1}");
            Som.Tocar("nivel", 0.6f);
            Progresso.Salvar();
            return true;
        }

        /// <summary>Sobe o nível de uma skill. Custa 1 ponto e materiais.</summary>
        public static bool Melhorar(Quem q, int slot)
        {
            if (!Desbloqueada(q, slot)) { Jogo.Aviso("Desbloqueie a skill primeiro"); return false; }
            int atual = Nivel(q, slot);
            if (atual >= NivelMax(q)) { Jogo.Aviso(atual >= 5 ? "Já está no nível máximo" : "Nível máximo: use uma Pedra de Ascensão"); return false; }
            if (Pontos <= 0) { Jogo.Aviso("Sem pontos de habilidade (suba de nível)"); return false; }
            var custo = Custo(q, atual + 1);
            if (!Mochila.TemTudo(custo)) { Jogo.Aviso("Faltam materiais: " + Mochila.Texto(custo)); return false; }
            Mochila.GastarTudo(custo);
            Progresso.Flags.Add($"hab:{Chave(q)}:{TIPO[slot]}:{atual + 1}"); Reler();
            Som.Tocar("nivel", 0.6f);
            Progresso.Salvar();
            return true;
        }

        // o aprimoramento do Nv 3 (a skill 1 do Dario guarda um por classe)
        static string ChaveRamo(Quem q, int slot) => $"ramo:{Chave(q)}:{(q == Quem.Dario && slot == 0 ? ClasseEquipada : (slot + 1).ToString())}:";
        /// <summary>0 = nenhum escolhido, 1 = o primeiro, 2 = o segundo.</summary>
        public static int RamoEscolhido(Quem q, int slot) { var k = ChaveRamo(q, slot); return Progresso.Flags.Contains(k + "1") ? 1 : Progresso.Flags.Contains(k + "2") ? 2 : 0; }
        /// <summary>Escolhe (ou troca, de graça) o aprimoramento.</summary>
        public static void EscolherRamo(Quem q, int slot, int qual)
        {
            if (Nivel(q, slot) < 3) { Jogo.Aviso("O aprimoramento abre no Nv 3"); return; }
            var k = ChaveRamo(q, slot);
            Progresso.Flags.Remove(k + "1"); Progresso.Flags.Remove(k + "2"); Progresso.Flags.Add(k + qual);
            Som.Tocar("nivel", 0.5f);
            Progresso.Salvar();
        }
        public static Mod ModDe(Quem q, int slot)
        {
            int r = RamoEscolhido(q, slot);
            if (r == 0 || Nivel(q, slot) < 3) return Mod.Nenhum;
            var s = Skills.De(q, slot);
            return r == 1 ? s.a.mod : s.b.mod;
        }

        public static bool LiberarClasse(string id)
        {
            if (ClasseLiberada(id)) return false;
            if (Pontos <= 0) { Jogo.Aviso("Sem pontos de habilidade (suba de nível)"); return false; }
            Progresso.Flags.Add("classe:" + id);
            EquiparClasse(id);
            Som.Tocar("nivel", 0.6f);
            return true;
        }

        public static void EquiparClasse(string id)
        {
            if (!ClasseLiberada(id)) return;
            Progresso.Flags.RemoveWhere(f => f.StartsWith("classeEq:"));
            Progresso.Flags.Add("classeEq:" + id); Reler();
            Progresso.Salvar();
        }

        // ------------------------------------------------------------ recargas

        public static float RecargaTotal(Quem q, int slot)
        {
            float t = Skills.De(q, slot).recarga * (1f - 0.07f * (Nivel(q, slot) - 1));
            if (ModDe(q, slot) == Mod.Recarga) t *= 0.75f;
            // a suprema também anda mais rápido com o que antes enchia a energia (prato, arma)
            return slot == 3 ? t / Mathf.Max(0.5f, Equipamento.MultEnergia(q)) : t * Equipamento.FatorRecarga(q);
        }

        /// <summary>0 = acabou de usar, 1 = pronta.</summary>
        public static float Prontidao(Quem q, int slot) => 1f - Mathf.Clamp01(Troca.Fichas[(int)q].recarga[slot] / Mathf.Max(0.1f, RecargaTotal(q, slot)));

        public static string Nome(Quem q, int slot) => Skills.De(q, slot).nome;
        public static string TempoTexto(float s) => s >= 60f ? $"{Mathf.FloorToInt(s / 60f)}:{Mathf.FloorToInt(s % 60f):00}" : Mathf.CeilToInt(s) + "s";

        /// <summary>Quanto a Lira demora para carregar na aula da história.</summary>
        public static float CargaCataclismaIA => Mathf.Max(3f, 15f - 3f * (Nivel(Quem.Lira, 3) - 1));

        // modificadores temporários do corpo do jogador (Muralha, Milagre, Ronco sonâmbulo)
        static float _protecaoAte, _protecaoFator = 1f;
        public static float FatorDanoRecebido => Time.time < _protecaoAte ? _protecaoFator : 1f;
        /// <summary>Golpes do jogador: arma, prato e +3% por nível acima do 4 (as habilidades já crescem com o nível em DanoBase).</summary>
        public static float BonusDano => Equipamento.MultDano(Troca.Ativo) * (1f + 0.03f * Mathf.Max(0, Jogo.Nivel - 4));

        static void Proteger(float segundos, float fator)
        {
            if (Time.time < _protecaoAte && _protecaoFator <= fator) { _protecaoAte = Mathf.Max(_protecaoAte, Time.time + segundos); return; }
            _protecaoAte = Time.time + segundos; _protecaoFator = fator;
        }
    }
}
