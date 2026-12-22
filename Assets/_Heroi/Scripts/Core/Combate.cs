using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Algo que leva dano (inimigos, por enquanto).</summary>
    public interface IAlvo
    {
        Transform transform { get; }
        bool Vivo { get; }
        float AlturaMira { get; }
        void ReceberDano(float qtd, bool critico, Vector3 empurrao, bool pesado);
        /// <summary>Parte de um enigma (montes de cinza do Ignatius): só o jogador mexe, o grupo não resolve por ele.</summary>
        bool SoDoJogador => false;
    }

    /// <summary>Registro de alvos vivos, hitstop e câmera lenta (esquiva perfeita).</summary>
    public static class Combate
    {
        public static readonly List<IAlvo> Alvos = new();

        /// <summary>O golpe que está acertando agora veio de alguém do grupo na IA (e não do jogador).</summary>
        public static bool DaIA;
        public static void BaterIA(IAlvo a, float dano, bool critico, Vector3 empurrao)
        {
            if (a == null || !a.Vivo) return;
            DaIA = true;
            try { a.ReceberDano(dano, critico, empurrao, false); } finally { DaIA = false; }
        }

        // o projeto pode entrar no Play sem recarregar o domínio: zera o estado estático a cada Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Zerar() { Alvos.Clear(); DaIA = false; _lentoAte = 0f; _escalaLenta = 1f; _hitstop = null; Time.timeScale = 1f; }

        public static void Registrar(IAlvo a) { if (!Alvos.Contains(a)) Alvos.Add(a); }
        public static void Remover(IAlvo a)
        {
            Alvos.Remove(a);
            // o alvo travado sumiu (morreu, a arena acabou, o bando foi embora): solta a trava, senão o herói continuaria mirando num objeto que não existe
            var d = Dario.Atual; if (d && ReferenceEquals(d.AlvoTravado, a)) d.SoltarTrava();
        }

        /// <summary>Quem os golpes em área e os projéteis podem acertar: o jogador e a Hilda.</summary>
        public static readonly IAliado[] Atingiveis = new IAliado[2];
        public static IAliado[] Aliados() { Atingiveis[0] = Dario.Atual; Atingiveis[1] = Grupo.Atual ? Grupo.Atual.HildaIA : null; return Atingiveis; }

        static float _lentoAte;
        static float _escalaLenta = 1f;
        static Coroutine _hitstop;

        /// <summary>Congela o jogo por alguns centésimos: o golpe "pesa".</summary>
        public static void Hitstop(MonoBehaviour dono, float segundos)
        {
            if (segundos <= 0f || dono == null) return;
            if (_hitstop != null) dono.StopCoroutine(_hitstop);
            _hitstop = dono.StartCoroutine(HitstopCo(segundos));
        }

        static IEnumerator HitstopCo(float s)
        {
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(s);
            if (!Jogo.Pausado) Time.timeScale = EscalaAtual();   // abriu o menu bem na hora do golpe: o jogo continua parado
            _hitstop = null;
        }

        /// <summary>Câmera lenta da esquiva perfeita.</summary>
        public static void CameraLenta(float escala, float duracaoReal)
        {
            _escalaLenta = escala;
            _lentoAte = Time.unscaledTime + duracaoReal;
            Time.timeScale = escala;
        }

        public static bool EmCameraLenta => Time.unscaledTime < _lentoAte;

        static float EscalaAtual() => Time.unscaledTime < _lentoAte ? _escalaLenta : 1f;

        /// <summary>Chamado todo quadro pelo Jogo: devolve o tempo ao normal quando a câmera lenta acaba.</summary>
        public static void Atualizar()
        {
            if (_hitstop == null && !EmCameraLenta && Time.timeScale != 1f && Time.timeScale > 0f)
                Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, Time.unscaledDeltaTime * 3f);
        }
    }
}
