using UnityEngine;

namespace Heroi
{
    /// <summary>Estado global simples da fatia: diálogo aberto, pausa, avisos e música de luta.</summary>
    public class Jogo : MonoBehaviour
    {
        public static Jogo Atual { get; private set; }
        public static bool EmDialogo;
        public static bool Pausado;
        public static int Moedas = 1250;
        public static event System.Action<int> MoedasMudaram;
        public static bool EmCombateAgora => Atual != null && Atual._tCombate < 6f;

        public static int Xp, Nivel = 4;
        public static void GanharXp(int q) { Xp += q; }

        public static void GanharMoedas(int q) { Moedas += q; MoedasMudaram?.Invoke(Moedas); }
        public static void GastarMoedas(int q) { Moedas = Mathf.Max(0, Moedas - q); MoedasMudaram?.Invoke(Moedas); }

        float _tCombate = 99f;

        void Awake()
        {
            Atual = this;
            EmDialogo = false; Pausado = false; Moedas = 1250;
            Application.targetFrameRate = -1;
            Controles.Garantir();
        }

        void Update()
        {
            Combate.Atualizar();
            _tCombate += Time.unscaledDeltaTime;
            Musica.Atual?.DefinirLuta(_tCombate < 6f && Combate.Alvos.Count > 0);

            if (Controles.Pausar.WasPressedThisFrame() && !EmDialogo)
            {
                Pausado = !Pausado;
                Time.timeScale = Pausado ? 0f : 1f;
                Cursor.lockState = Pausado ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Pausado;
                Hud.Atual?.MostrarMenu(Pausado);
            }
            // clicar na janela do jogo prende o mouse de novo
            if (!Pausado && !EmDialogo && Cursor.lockState != CursorLockMode.Locked &&
                UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
        }

        /// <summary>Um inimigo viu o herói: segura a música de luta por alguns segundos.</summary>
        public static void EmCombate() { if (Atual) Atual._tCombate = 0f; }

        public static void Aviso(string texto) => Hud.Atual?.Aviso(texto);
    }
}
