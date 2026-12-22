using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Interação com plantas e baús do mundo (um só por cena, criado sozinho): acha o mais perto do herói,
    /// mostra "F Colher ..." / "F Abrir baú" e executa. Mais barato que cada planta checar o F.
    /// </summary>
    public class Coleta : MonoBehaviour
    {
        public interface IColetavel
        {
            Vector3 Posicao { get; }
            float Raio { get; }
            bool Disponivel { get; }
            string Acao { get; }
            void Coletar();
        }

        static Coleta _atual;
        static readonly List<IColetavel> _itens = new();
        IColetavel _perto;
        float _tBusca, _tBrilho;

        public static void Registrar(IColetavel c)
        {
            if (!_atual && Application.isPlaying) { var go = new GameObject("Coleta"); _atual = go.AddComponent<Coleta>(); }
            if (!_itens.Contains(c)) _itens.Add(c);
        }
        public static void Remover(IColetavel c) { _itens.Remove(c); }

        /// <summary>Todas as plantas que dá para colher agora.</summary>
        public static IEnumerable<(string item, Vector3 pos)> Plantas()
        {
            foreach (var c in _itens) if (c is Planta p && p && p.Disponivel) yield return (p.item, p.transform.position);
        }

        /// <summary>Onde há essa planta para colher agora.</summary>
        public static IEnumerable<Vector3> Onde(string item)
        {
            foreach (var c in _itens) if (c is Planta p && p && p.item == item && p.Disponivel) yield return p.transform.position;
        }

        void OnDestroy() { if (_atual == this) _atual = null; }

        void Update()
        {
            var d = Dario.Atual;
            if (!d || Jogo.EmDialogo || Jogo.EmCena || Jogo.Pausado) { Limpar(); return; }
            Vector3 p = d.transform.position;
            _tBusca -= Time.deltaTime;
            if (_tBusca <= 0f || (_perto != null && !_perto.Disponivel))
            {
                _tBusca = 0.12f;
                IColetavel melhor = null; float md = float.MaxValue;
                for (int i = _itens.Count - 1; i >= 0; i--)
                {
                    var c = _itens[i];
                    if (c == null || (c is Object o && !o)) { _itens.RemoveAt(i); continue; }
                    if (!c.Disponivel) continue;
                    var cp = c.Posicao;
                    float dx = cp.x - p.x, dz = cp.z - p.z, dy = Mathf.Abs(cp.y - p.y);
                    float d2 = dx * dx + dz * dz;
                    if (dy < 3f && d2 < c.Raio * c.Raio && d2 < md) { md = d2; melhor = c; }
                }
                if (melhor != _perto) { _perto = melhor; Hud.Atual?.Interacao(_perto?.Acao); }
            }
            // brilhinho nas plantas próximas, para o jogador achar no meio do mato
            _tBrilho -= Time.deltaTime;
            if (_tBrilho <= 0f)
            {
                _tBrilho = 1.4f; int n = 0;
                foreach (var c in _itens)
                {
                    if (!(c is Planta pl) || !pl || !c.Disponivel) continue;
                    var cp = c.Posicao; float dx = cp.x - p.x, dz = cp.z - p.z, d2 = dx * dx + dz * dz;
                    if (d2 < 4f || d2 > 22f * 22f) continue;
                    var info = Mochila.Info(pl.item);
                    Efeitos.Brilho(cp + Vector3.up * 0.7f, info != null ? Color.Lerp(info.cor, Color.white, 0.4f) * 0.6f : Color.white);
                    if (++n >= 5) break;
                }
            }
            if (_perto != null && Controles.Interagir.WasPressedThisFrame())
            {
                var c = _perto; Limpar();
                c.Coletar();
            }
        }

        void Limpar() { if (_perto != null) { _perto = null; Hud.Atual?.Interacao(null); } }

        // ------------------------------------------------------------ plantas por reino

        public static string[] PlantasDe(string regiao) => regiao switch
        {
            "ferrovento" => new[] { "flor_sol", "erva_cura", "musgo_alto" },
            "mares" => new[] { "alga_perolada", "erva_cura" },
            "solcaldo" => new[] { "cacto_gota", "flor_sol" },
            "bosque" => new[] { "cogumelo_lunar", "erva_cura" },
            "picos" => new[] { "musgo_alto", "flor_sol" },
            "gelo" => new[] { "lirio_gelo", "musgo_alto" },
            "rubro" => new[] { "brasa_flor", "cacto_gota" },
            "crepusculo" => new[] { "flor_crepusculo", "cogumelo_lunar" },
            _ => new[] { "erva_cura", "flor_sol" },
        };
    }
}
