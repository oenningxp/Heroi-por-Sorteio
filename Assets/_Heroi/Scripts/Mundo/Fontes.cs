using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Onde conseguir cada item: o texto que aparece na árvore e os pontos para marcar no mapa.</summary>
    public static class Fontes
    {
        public class Fonte
        {
            public string texto;
            public readonly List<(Vector3 pos, string nome)> pontos = new();
            public Fonte(string texto) { this.texto = texto; }
        }

        public static List<Fonte> De(string item)
        {
            var l = new List<Fonte>();
            var info = Mochila.Info(item);
            if (info == null) return l;
            var d = Dario.Atual;
            Vector3 aqui = d ? d.transform.position : Terreno.PRACA;

            if (info.tipo == Mochila.Tipo.Planta)
            {
                // as plantas mais perto que ainda não foram colhidas
                var perto = new List<Vector3>(Coleta.Onde(item));
                perto.Sort((a, b) => (a - aqui).sqrMagnitude.CompareTo((b - aqui).sqrMagnitude));
                var porReino = new Dictionary<string, int>();
                var marcadas = new Fonte("");
                foreach (var p in perto)
                {
                    var r = Terreno.RegiaoDe(p.x, p.z);
                    porReino.TryGetValue(r.nome, out int n); porReino[r.nome] = n + 1;
                    if (marcadas.pontos.Count < 25) marcadas.pontos.Add((p, Mochila.Nome(item)));
                }
                var nomes = new List<string>();
                foreach (var kv in porReino) nomes.Add($"{kv.Key} ({kv.Value})");
                marcadas.texto = nomes.Count > 0 ? "Colher em: " + string.Join(", ", nomes) : "Colher em: " + info.onde + " (nascem de novo com o tempo)";
                l.Add(marcadas);
                var m = new Fonte("Mercador viajante: 3 por 90 moedas (varia a planta)");
                if (Eventos.MercadorPos is { } mp) m.pontos.Add((mp, "Mercador Bujão"));
                if (item != "erva_cura" && item != "flor_sol") l.Add(m);
                return l;
            }

            var tipos = item switch
            {
                "pedra_ascensao" => new[] { Bau.Tipo.Esplendido },
                "cristal_estelar" => new[] { Bau.Tipo.Precioso, Bau.Tipo.Esplendido },
                _ => new[] { Bau.Tipo.Comum, Bau.Tipo.Precioso, Bau.Tipo.Esplendido, Bau.Tipo.Guardado },
            };
            var baus = new Fonte("");
            int fechados = 0;
            var lista = new List<Vector3>();
            foreach (var b in Bau.Todos)
            {
                if (!b || b.Aberto || System.Array.IndexOf(tipos, b.tipo) < 0) continue;
                fechados++;
                if (Exploracao.Vista(b.transform.position)) lista.Add(b.transform.position);   // só os das áreas já visitadas
            }
            lista.Sort((a, b) => (a - aqui).sqrMagnitude.CompareTo((b - aqui).sqrMagnitude));
            for (int i = 0; i < lista.Count && i < 8; i++) baus.pontos.Add((lista[i], "Baú fechado"));
            string quais = item == "pedra_ascensao" ? "Baús esplêndidos" : item == "cristal_estelar" ? "Baús preciosos e esplêndidos" : "Baús";
            baus.texto = $"{quais}: {fechados} fechados ({lista.Count} em áreas que você já visitou)";
            l.Add(baus);

            var feras = new Fonte("Feras lendárias (uma em cada reino)");
            foreach (var f in Lendarias.PorVencer()) feras.pontos.Add((f.lugar, f.nome));
            if (item != "fragmento_estelar") l.Add(feras);

            var arena = new Fonte("Arena de Pedraluz (vencer as ondas)");
            arena.pontos.Add((Terreno.ARENA, "Arena"));
            l.Add(arena);

            var merc = new Fonte(item == "pedra_ascensao" ? "Mercador viajante: 1500 moedas" : item == "cristal_estelar" ? "Mercador viajante: 260 moedas" : "Mercador viajante: 3 por 150 moedas");
            if (Eventos.MercadorPos is { } pos) merc.pontos.Add((pos, "Mercador Bujão"));
            else merc.texto += " (aparece de vez em quando nas estradas)";
            l.Add(merc);
            if (item == "fragmento_estelar") l.Add(new Fonte("Poeira estelar brilhando pelo mundo e eventos na estrada"));
            return l;
        }
    }
}
