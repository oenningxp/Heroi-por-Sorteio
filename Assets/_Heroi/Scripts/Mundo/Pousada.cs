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
                new[] { $"Descansar ({preco})", "Agora não" }, i =>
                {
                    if (i != 0) return;
                    if (Jogo.Moedas < preco) { Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, "Sem moedas, sem travesseiro. Regra da casa.") }); return; }
                    Jogo.GastarMoedas(preco);
                    Dario.Atual?.Curar(99999f);
                    Troca.Descansar();
                    var g = Grupo.Atual;
                    if (g && g.magia == Grupo.Magia.Usada) g.magia = Grupo.Magia.Pronta;
                    Hud.Atual?.Titulo("Descansado! Vida cheia e magia da Lira renovada", new Color(0.8f, 0.92f, 1f), 30, 2f);
                    Som.Tocar("cura", 0.8f);
                    Progresso.Salvar();
                });
        }
    }

}
