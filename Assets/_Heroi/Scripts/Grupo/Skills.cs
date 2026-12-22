using UnityEngine;

namespace Heroi
{
    /// <summary>Como a skill é apontada: na hora (em volta de quem usa), num ponto do chão ou numa direção.</summary>
    public enum Apontar { Nenhum, Ponto, Linha }

    /// <summary>O que um aprimoramento de Nv 3 faz (vale para qualquer skill).</summary>
    public enum Mod { Nenhum, Dano, Area, Recarga, Atordoar, Chao, Repetir, Duracao, Cura, Moedas }

    public class Ramo
    {
        public string nome, texto; public Mod mod;
        public Ramo(string nome, Mod mod, string texto) { this.nome = nome; this.mod = mod; this.texto = texto; }
    }

    public class Skill
    {
        public string id, nome, texto, icone;
        public float recarga, alcance, raio;
        public Apontar mira;
        public Ramo a, b;

        public Skill(string id, string nome, float recarga, Apontar mira, float alcance, float raio, string icone, string texto, Ramo a, Ramo b)
        {
            this.id = id; this.nome = nome; this.recarga = recarga; this.mira = mira; this.alcance = alcance; this.raio = raio;
            this.icone = icone; this.texto = texto; this.a = a; this.b = b;
        }
    }

    /// <summary>As skills do grupo: 1, 2 e 3 (todo mundo usa) e a 4, suprema (só quem o jogador controla).</summary>
    public static class Skills
    {
        static Ramo R(string nome, Mod mod, string texto) => new(nome, mod, texto);

        // a skill 1 do Dario é a da classe equipada
        static readonly Skill[] CLASSE =
        {
            new("espadachim", "Corte Giratório", 8f, Apontar.Nenhum, 0f, 3.4f, "8", "Gira a espada e acerta todo mundo em volta.",
                R("Redemoinho duplo", Mod.Repetir, "Um segundo giro logo depois, com metade do dano."), R("Vendaval", Mod.Area, "Raio 35% maior.")),
            new("arqueiro", "Flecha da Sorte", 7f, Apontar.Linha, 18f, 1.4f, "7", "Um tiro em linha que atravessa vários inimigos. Crítico fácil.",
                R("Flecha gêmea", Mod.Repetir, "Uma segunda flecha, com metade do dano."), R("Mão leve", Mod.Recarga, "Recarga 25% menor.")),
            new("mago", "Bola de Fogo", 10f, Apontar.Ponto, 16f, 4.5f, "3", "Explosão no lugar apontado. A Lira acha um plágio.",
                R("Terra em brasa", Mod.Chao, "Deixa o chão em chamas por 4 s."), R("Supernova", Mod.Area, "Explosão 35% maior.")),
            new("clerigo", "Bênção de Graça", 14f, Apontar.Nenhum, 0f, 14f, "33", "Cura o grupo todo. De graça (a Celestina odeia).",
                R("Fonte de luz", Mod.Chao, "Deixa uma área que cura por 4 s."), R("Fé em dobro", Mod.Dano, "Cura 35% maior.")),
            new("guardiao", "Muralha", 15f, Apontar.Nenhum, 0f, 6f, "16", "Puxa os inimigos e reduz muito o dano por 5 s.",
                R("Fortaleza", Mod.Duracao, "Dura 50% mais."), R("Contragolpe", Mod.Atordoar, "Atordoa quem estiver perto.")),
        };

        static readonly Skill[] DARIO =
        {
            null,
            new("investida", "Investida Cortante", 9f, Apontar.Linha, 9f, 1.8f, "25", "Dispara na direção apontada cortando tudo no caminho.",
                R("Ida e volta", Mod.Repetir, "Um segundo corte no mesmo caminho."), R("Fio da navalha", Mod.Dano, "Dano 35% maior.")),
            new("moeda", "Moeda da Sorte", 14f, Apontar.Ponto, 16f, 4f, "47", "Joga uma moeda que explode em sorte e atordoa.",
                R("Troco", Mod.Moedas, "Cada inimigo acertado rende 1 moeda."), R("Cara ou coroa", Mod.Atordoar, "Atordoa por muito mais tempo.")),
            new("golpe", "Golpe da Sorte", 90f, Apontar.Nenhum, 0f, 6f, "38", "Uma chuva de golpes com crítico fácil e um salto no final.",
                R("Sorte grande", Mod.Dano, "Dano 35% maior."), R("Sem descanso", Mod.Recarga, "Recarga 25% menor.")),
        };

        static readonly Skill[] CELESTINA =
        {
            new("bencao", "Bênção Cobrada", 10f, Apontar.Nenhum, 0f, 13f, "cel1", "Cura todo o grupo por perto. Cobra 3 moedas, claro.",
                R("Juros compostos", Mod.Chao, "Deixa uma área que cura por 4 s."), R("Plano premium", Mod.Dano, "Cura 35% maior.")),
            new("escudo", "Escudo Sagrado", 16f, Apontar.Nenhum, 0f, 14f, "cel2", "Protege o grupo e reduz o dano recebido por 6 s.",
                R("Apólice estendida", Mod.Duracao, "Dura 50% mais."), R("Seguro saúde", Mod.Cura, "Também cura um pouco o grupo.")),
            new("raio", "Raio da Cobrança", 12f, Apontar.Ponto, 16f, 3f, "cel3", "Um raio de luz cai onde você apontar.",
                R("Dízimo", Mod.Moedas, "Cada inimigo acertado rende 1 moeda."), R("Segunda via", Mod.Repetir, "Um segundo raio, com metade do dano.")),
            new("milagre", "Milagre com Taxa", 120f, Apontar.Nenhum, 0f, 40f, "cel4", "Cura total, levanta quem caiu e 3 s de proteção. Cobra a taxa.",
                R("Graça prolongada", Mod.Duracao, "Proteção 50% mais longa."), R("Sem descanso", Mod.Recarga, "Recarga 25% menor.")),
        };

        static readonly Skill[] LIRA =
        {
            new("mimica", "Mímica Confusa", 12f, Apontar.Nenhum, 0f, 6.5f, "lir1", "Uma mímica tão confusa que os inimigos param para entender.",
                R("Plateia cheia", Mod.Area, "Alcance 35% maior."), R("Bis", Mod.Duracao, "Confusão 50% mais longa.")),
            new("fogo", "Bola de Fogo", 8f, Apontar.Ponto, 18f, 3.5f, "lir2", "Lança fogo no lugar apontado.",
                R("Fogo que fica", Mod.Chao, "Deixa o chão em chamas por 4 s."), R("Estilhaços", Mod.Repetir, "Uma segunda explosão, com metade do dano.")),
            new("gelo", "Prisão de Gelo", 15f, Apontar.Ponto, 16f, 4f, "lir3", "Congela os inimigos na área apontada.",
                R("Inverno longo", Mod.Duracao, "Congela por 50% mais tempo."), R("Nevasca", Mod.Area, "Área 35% maior.")),
            new("cataclisma", "Cataclisma Estelar", 300f, Apontar.Ponto, 24f, 15f, "lir4", "A grande magia: carrega e derruba o céu onde você apontar.",
                R("Céu inteiro", Mod.Area, "Área 35% maior."), R("Fôlego de maga", Mod.Recarga, "Recarga 25% menor.")),
        };

        static readonly Skill[] HILDA =
        {
            new("travesseirada", "Travesseirada", 9f, Apontar.Nenhum, 0f, 3.4f, "1", "Travesseiro na cara: empurra, atordoa e provoca.",
                R("Travesseiro de pedra", Mod.Dano, "Dano 35% maior."), R("Penas para todo lado", Mod.Area, "Alcance 35% maior.")),
            new("carga", "Carga de Escudo", 10f, Apontar.Linha, 9f, 2f, "14", "Avança com o escudo na direção apontada, atropelando tudo.",
                R("Rolo compressor", Mod.Atordoar, "Atordoa quem for atropelado."), R("Fôlego de sobra", Mod.Recarga, "Recarga 25% menor.")),
            new("salto", "Salto Esmagador", 14f, Apontar.Ponto, 10f, 4.5f, "13", "Pula até o lugar apontado e racha o chão.",
                R("Tremor", Mod.Repetir, "Um segundo tremor, com metade do dano."), R("Cratera", Mod.Area, "Área 35% maior.")),
            new("ronco", "Ronco Supremo", 90f, Apontar.Nenhum, 0f, 12f, "2", "Ronca tão alto que os inimigos vão atrás dela, e ela quase não sente.",
                R("Sono pesado", Mod.Duracao, "Dura 50% mais."), R("Ronco nocivo", Mod.Atordoar, "Atordoa quem chegar perto.")),
        };

        /// <summary>slot: 0, 1, 2 (teclas 1–3) e 3 (suprema, tecla 4).</summary>
        public static Skill De(Quem q, int slot) => q switch
        {
            Quem.Celestina => CELESTINA[slot],
            Quem.Lira => LIRA[slot],
            Quem.Hilda => HILDA[slot],
            _ => slot == 0 ? DaClasse(Habilidades.ClasseEquipada) : DARIO[slot],
        };

        public static Skill DaClasse(string id) { foreach (var s in CLASSE) if (s.id == id) return s; return CLASSE[0]; }
    }
}
