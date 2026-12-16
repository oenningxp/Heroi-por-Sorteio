using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Estalajadeiro: descansar cura o grupo e renova a magia da Lira.</summary>
    [RequireComponent(typeof(Conversavel))]
    public class Pousada : MonoBehaviour
    {
        public int preco = 20;
        Conversavel _c;

        void Start() { _c = GetComponent<Conversavel>(); _c.acao = "Falar"; _c.acaoCustom = Abrir; }
        void Update() { if (_c.acaoCustom == null) _c.acaoCustom = Abrir; }

        void Abrir()
        {
            Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, $"Cama macia, sopa quente e nenhum javali. {preco} moedas a noite.") },
                new[] { $"Descansar até de manhã ({preco})", "Alquimia (plantas viram poções)", "Cozinha (pratos com efeito)", "Agora não" }, i =>
                {
                    if (i == 1) { Alquimia(); return; }
                    if (i == 2) { Culinaria.AbrirCozinha(_c.nome); return; }
                    if (i != 0) return;
                    if (Jogo.Moedas < preco) { Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, "Sem moedas, sem travesseiro. Regra da casa.") }); return; }
                    Jogo.GastarMoedas(preco);
                    Dario.Atual?.Curar(99999f);
                    Troca.Descansar();
                    Clima.PularPara(7.5f);
                    var g = Grupo.Atual;
                    if (g && g.magia == Grupo.Magia.Usada) g.magia = Grupo.Magia.Pronta;
                    Hud.Atual?.Titulo("Descansado! Vida cheia e magia da Lira renovada", new Color(0.8f, 0.92f, 1f), 30, 2f);
                    Som.Tocar("cura", 0.8f);
                    Progresso.Salvar();
                });
        }

        void Alquimia()
        {
            var rs = Mochila.RECEITAS;
            var ops = new string[rs.Length + 1];
            for (int k = 0; k < rs.Length; k++) ops[k] = $"{rs[k].nome}: {Mochila.Texto(rs[k].custo)}";
            ops[rs.Length] = "Voltar";
            Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, "Me dá as plantas que eu faço a mágica. A panela é velha, mas a receita é da minha avó.") }, ops, i =>
            {
                if (i >= rs.Length) return;
                var r = rs[i];
                if (!Mochila.Preparar(r))
                {
                    Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, "Faltam ingredientes. Procura no mato, perto dos rios e nas trilhas.") }, new[] { "Ok" }, _ => Alquimia());
                    return;
                }
                Hud.Atual?.Titulo(r.nome + " pronta!", new Color(0.8f, 1f, 0.8f), 30, 1.4f);
                Progresso.Salvar();
                Alquimia();
            });
        }
    }

}
