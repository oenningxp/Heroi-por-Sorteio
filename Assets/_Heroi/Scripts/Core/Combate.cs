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
    }

    /// <summary>Registro de alvos vivos, hitstop e câmera lenta (esquiva perfeita).</summary>
    public static class Combate
    {
        public static readonly List<IAlvo> Alvos = new();

        // o projeto pode entrar no Play sem recarregar o domínio: zera o estado estático a cada Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Alvos.Clear(); _lentoAte = 0f; _escalaLenta = 1f; _hitstop = null; Time.timeScale = 1f; }

        public static void Registrar(IAlvo a) { if (!Alvos.Contains(a)) Alvos.Add(a); }
        public static void Remover(IAlvo a) { Alvos.Remove(a); }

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
            Time.timeScale = EscalaAtual();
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
