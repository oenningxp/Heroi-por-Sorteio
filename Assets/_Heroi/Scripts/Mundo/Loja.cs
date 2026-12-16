using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Lojista: vende poções e cuida da forja (melhorar arma, armadura e amuleto). Fica atrás do balcão da loja (sala compartilhada de todas as vilas).</summary>
    [RequireComponent(typeof(Conversavel))]
    public class Loja : MonoBehaviour
    {
        public int preco = 40;
        Conversavel _c;

        void Start() { _c = GetComponent<Conversavel>(); _c.acao = "Comprar"; _c.acaoCustom = Abrir; }
        void Update() { if (_c.acaoCustom == null) _c.acaoCustom = Abrir; }

        void Abrir()
        {
            int tres = preco * 3 - 10;
            Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, $"Poção de cura fresquinha! {preco} moedas cada, três por {tres}. Você tem {Jogo.Moedas}.") },
                new[] { $"Comprar 1 poção ({preco})", $"Comprar 3 poções ({tres})", "Forja: melhorar equipamento", "Só olhando" }, i =>
                {
                    if (i == 2) { Equipamento.ForjaAberta = true; Jogo.AbrirMenu("Equipamento"); return; }
                    int custo = i == 0 ? preco : i == 1 ? tres : 0, qtd = i == 0 ? 1 : i == 1 ? 3 : 0;
                    if (qtd == 0) return;
                    if (Jogo.Moedas < custo) { Dialogo.Atual?.Abrir(new[] { new Fala(_c.nome, "Fiado só para heróis com contrato assinado. Volte com mais moedas.") }); return; }
                    Jogo.GastarMoedas(custo); Progresso.DarPocoes(qtd); Som.Tocar("moedas", 0.8f);
                });
        }
    }

}
