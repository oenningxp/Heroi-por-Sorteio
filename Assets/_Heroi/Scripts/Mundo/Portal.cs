using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>Porta que leva para outro lugar (interiores): perto dela aperte F. A história pode trancar e reagir.</summary>
    public class Portal : MonoBehaviour
    {
        public string id = "";
        public string acao = "Entrar";
        public Vector3 destino;
        public float yawDestino;
        public float raio = 2.4f;
        public System.Func<bool> podeEntrar;
        public List<Fala> trancada = new();
        public System.Action aoPassar;
        /// <summary>Porta de casa: guarda onde voltar (os interiores são salas compartilhadas).</summary>
        public bool marcaRetorno;
        public Vector3 retorno; public float yawRetorno;
        /// <summary>Saída de sala compartilhada: volta para a última porta usada.</summary>
        public bool voltaDinamica;
        public static Vector3? Retorno; public static float RetornoYaw;
        public static System.Action<Portal> AoEntrarEmCasa;
        public string tipoInterior = "";

        static Portal _perto;
        public static readonly Dictionary<string, Portal> Todos = new();

        void Awake() { if (!string.IsNullOrEmpty(id)) Todos[id] = this; }
        void OnDestroy() { if (Todos.TryGetValue(id, out var p) && p == this) Todos.Remove(id); }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            bool perto = Vector3.Distance(d.transform.position, transform.position) < raio && !Jogo.EmDialogo && !Jogo.EmCena && !Jogo.Pausado;
            if (perto && (_perto == null || _perto == this)) { _perto = this; Hud.Atual?.Interacao(acao); }
            else if (_perto == this) { _perto = null; Hud.Atual?.Interacao(null); }
            if (_perto == this && Controles.Interagir.WasPressedThisFrame()) Usar();
        }

        public void Usar()
        {
            if (podeEntrar != null && !podeEntrar())
            {
                if (trancada.Count > 0) Dialogo.Atual?.Abrir(trancada);
                return;
            }
            _perto = null; Hud.Atual?.Interacao(null);
            StartCoroutine(Passar());
        }

        IEnumerator Passar()
        {
            Jogo.EmCena = true;
            Som.Tocar("porta", 0.8f);
            if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, 0.25f);
            var dest = destino; float yaw = yawDestino;
            if (voltaDinamica && Retorno.HasValue) { dest = Retorno.Value; yaw = RetornoYaw; Retorno = null; }
            if (marcaRetorno) { Retorno = retorno; RetornoYaw = yawRetorno; AoEntrarEmCasa?.Invoke(this); }
            Viajar.Levar(dest, yaw);
            yield return Viajar.EsperarEstabilizar();
            if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, 0.3f);
            Jogo.EmCena = false;
            aoPassar?.Invoke();
        }
    }

    /// <summary>Leva o Dario (e o grupo) para outro ponto.</summary>
    public static class Viajar
    {
        /// <summary>A tela está escura esperando o lugar novo ficar pronto.</summary>
        public static bool Carregando { get; private set; }
        /// <summary>O herói acabou de ser levado para outro lugar (as vilas conferem já se precisam acordar).</summary>
        public static event System.Action Chegou;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Chegou = null; Recomecar(); }

        /// <summary>A cena começou de novo (novo jogo): nenhuma viagem está no meio.</summary>
        public static void Recomecar() { Carregando = false; Viajou = false; }

        /// <summary>Alguém foi levado para outro lugar e a tela ainda não clareou.</summary>
        public static bool Viajou { get; private set; }

        /// <summary>
        /// Com a tela ainda escura: espera a grama e os moradores do lugar novo nascerem e os primeiros quadros
        /// (texturas, shaders) passarem antes de clarear. No máximo 3 segundos.
        /// </summary>
        public static IEnumerator EsperarEstabilizar(float maximo = 3f)
        {
            Carregando = true;
            float t = 0f; int bons = 0, quadros = 0;
            while (t < maximo)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                t += dt; quadros++;
                bons = dt < 1f / 28f ? bons + 1 : 0;
                var d = Dario.Atual;
                bool dentro = d && Terreno.EhInterior(d.transform.position);
                bool grama = dentro || !Grama.Atual || !Grama.Atual.isActiveAndEnabled || Grama.Atual.Pronta;
                if (quadros >= 4 && bons >= 4 && grama && AosPoucos.Pendentes == 0) break;
            }
            Carregando = false; Viajou = false;
        }

        public static void Levar(Vector3 pos, float yaw)
        {
            var d = Dario.Atual;
            if (d == null) return;
            d.Teleportar(pos, yaw);
            Viajou = true;
            Chegou?.Invoke();
            var g = Grupo.Atual;
            if (g == null) return;
            int i = 0;
            foreach (var c in new[] { g.celestina, g.lira, g.hilda })
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                c.Teleportar(pos + Quaternion.Euler(0, yaw + 150f + 30f * i, 0) * Vector3.forward * 1.8f);
                i++;
            }
        }
    }
}
