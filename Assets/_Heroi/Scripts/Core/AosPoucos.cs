using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Faz o trabalho pesado em fatias: gente das vilas e bandos de monstros nascem um a um, dentro de um
    /// orçamento de tempo por quadro, em vez de todos no mesmo quadro (o que travava o jogo ao chegar num lugar).
    /// Com a tela escura de uma viagem o orçamento é maior, para terminar antes de clarear.
    /// </summary>
    public class AosPoucos : MonoBehaviour
    {
        const double JOGANDO = 2.0, TELA_ESCURA = 24.0;   // milissegundos por quadro

        static readonly Queue<System.Action> _fila = new();
        static AosPoucos _atual;

        /// <summary>Quantas tarefas ainda faltam (a tela só clareia quando chega a zero).</summary>
        public static int Pendentes => _fila.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { _fila.Clear(); _atual = null; }

        /// <summary>Agenda uma tarefa curta. Quem agenda confere, dentro dela, se ainda faz sentido rodar.</summary>
        public static void Fazer(System.Action tarefa)
        {
            if (!_atual) _atual = new GameObject("AosPoucos").AddComponent<AosPoucos>();
            _fila.Enqueue(tarefa);
        }

        /// <summary>Só para o Medidor: quanto a tarefa mais pesada deste quadro levou (ms).</summary>
        public static double MaisPesada { get; private set; }

        void OnDestroy() { if (_atual == this) { _atual = null; _fila.Clear(); } }

        void Update()
        {
            MaisPesada = 0;
            if (_fila.Count == 0) return;
            double limite = Viajar.Carregando ? TELA_ESCURA : JOGANDO;
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            while (_fila.Count > 0)
            {
                var tarefa = _fila.Dequeue();
                double antes = relogio.Elapsed.TotalMilliseconds;
                try { tarefa(); } catch (System.Exception e) { Debug.LogException(e); }
                double agora = relogio.Elapsed.TotalMilliseconds;
                if (agora - antes > MaisPesada) MaisPesada = agora - antes;
                if (agora > limite) break;
            }
        }
    }
}
