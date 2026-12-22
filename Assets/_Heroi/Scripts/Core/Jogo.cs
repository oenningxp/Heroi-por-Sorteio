using UnityEngine;

namespace Heroi
{
    /// <summary>Estado global simples da fatia: diálogo aberto, pausa, avisos e música de luta.</summary>
    [DefaultExecutionOrder(-100)]
    public class Jogo : MonoBehaviour
    {
        /// <summary>Cena de história rodando: o Dario não anda nem ataca.</summary>
        public static bool EmCena;
        public static Jogo Atual { get; private set; }
        public static bool EmDialogo;
        public static bool Pausado;
        public static int Moedas = 1250;
        public static event System.Action<int> MoedasMudaram;
        public static bool EmCombateAgora => Atual != null && Atual._tCombate < 6f;

        public static int Xp, Nivel = 4;
        public static void GanharXp(int q) => Progresso.GanharXp(Mathf.RoundToInt(q * Culinaria.Xp));

        public static void GanharMoedas(int q) { Moedas += q; MoedasMudaram?.Invoke(Moedas); }
        public static void GastarMoedas(int q) { Moedas = Mathf.Max(0, Moedas - q); MoedasMudaram?.Invoke(Moedas); }

        float _tCombate = 99f;

        void Awake()
        {
            Atual = this;
            EmDialogo = false; Pausado = false; EmCena = false; MouseSolto = false; Moedas = 20; Xp = 0; Nivel = 4;
            // novo jogo sem fechar o programa: nada do jogo anterior pode sobrar
            Combate.Zerar(); Culinaria.Zerar(); Clima.Hora = 9f; Equipamento.ForjaAberta = false; Grupo.Isca = null; Portal.Retorno = null; Capitulo.Zerar();
            Viajar.Recomecar();
            Controles.Garantir();
        }

        void Update()
        {
            Controles.Atualizar();
            Combate.Atualizar();
            _tCombate += Time.unscaledDeltaTime;
            Musica.Atual?.DefinirLuta(_tCombate < 6f && Combate.Alvos.Count > 0);
            if (Hud.NaTelaInicial) return;   // a tela inicial cuida dos botões

            if (Controles.Pausar.WasPressedThisFrame() && !EmDialogo)
            {
                if (Pausado) FecharMenu(); else AbrirMenu(null);
            }
            // M abre o mapa (e fecha, se ele já estiver aberto)
            else if (Controles.Mapa.WasPressedThisFrame() && !EmDialogo && !EmCena)
            {
                if (Pausado && Hud.Atual && Hud.Atual.AbaAtual == "Mapa") FecharMenu(); else AbrirMenu("Mapa");
            }
            var tec = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            // segurar Alt solta o mouse (para clicar nos ícones da tela), igual Genshin
            bool alt = tec != null && (tec.leftAltKey.isPressed || tec.rightAltKey.isPressed);
            if (!Pausado && !EmDialogo)
            {
                if (alt && !MouseSolto) { MouseSolto = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                else if (!alt && MouseSolto) { MouseSolto = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                // clicar na janela do jogo (fora da interface) prende o mouse de novo
                if (!MouseSolto && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame
                    && !(Hud.Atual && Hud.Atual.SobreInterface(mouse.position.ReadValue())))
                { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }
            else MouseSolto = false;
        }

        /// <summary>Mouse solto com Alt: o Dario não ataca com o clique.</summary>
        public static bool MouseSolto;

        public static void AbrirMenu(string aba)
        {
            if (EmDialogo) return;
            Pausado = true; MouseSolto = false;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Hud.Atual?.MostrarMenu(true, aba);
        }

        public static void FecharMenu()
        {
            Pausado = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            Hud.Atual?.MostrarMenu(false);
            Equipamento.ForjaAberta = false;
        }

        /// <summary>Um inimigo viu o herói: segura a música de luta por alguns segundos.</summary>
        public static void EmCombate() { if (Atual) Atual._tCombate = 0f; }

        public static void Aviso(string texto) => Hud.Atual?.Aviso(texto);
    }
}
