using UnityEngine;
using UnityEngine.InputSystem;

namespace Heroi
{
    /// <summary>
    /// Ações do jogo (teclado e mouse, Xbox e PS), as mesmas do controles.gd do Godot.
    /// Criadas em código para não depender de um arquivo .inputactions.
    /// </summary>
    public static class Controles
    {
        public static InputAction Mover, Olhar, OlharControle, Pular, Correr, Atacar, Esquivar, Travar, Interagir, Pausar, Mapa,
            Trocar, HabilidadeE, Pocao, Membro1, Membro2, Membro3, Membro4;
        static bool _pronto;

        public static void Garantir()
        {
            // no Editor, ao apertar Play pela segunda vez a Unity desliga as ações sem recriar a classe: o jogo ficava surdo
            if (_pronto) { if (!Mover.enabled) Ligar(); return; }
            _pronto = true;

            Mover = new InputAction("Mover", InputActionType.Value);
            Mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Mover.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone");

            Olhar = new InputAction("Olhar", InputActionType.Value, "<Mouse>/delta");
            OlharControle = new InputAction("OlharControle", InputActionType.Value);
            OlharControle.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone");

            Pular = Botao("Pular", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Correr = Botao("Correr", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            Atacar = Botao("Atacar", "<Mouse>/leftButton", "<Gamepad>/buttonWest", "<Keyboard>/j");
            Esquivar = Botao("Esquivar", "<Mouse>/rightButton", "<Gamepad>/buttonEast", "<Keyboard>/k");
            Travar = Botao("Travar", "<Gamepad>/rightStickPress", "<Mouse>/middleButton");
            Interagir = Botao("Interagir", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            // grupo jogável: Q troca de personagem (segurar abre a roda), 1–4 skills (no controle: RB + botões), R poção
            Trocar = Botao("Trocar", "<Keyboard>/q", "<Gamepad>/leftShoulder");
            HabilidadeE = Botao("HabilidadeE", "<Keyboard>/e", "<Gamepad>/rightShoulder");   // próxima aba nos menus
            Pocao = Botao("Pocao", "<Keyboard>/r", "<Gamepad>/dpad/up");
            Membro1 = Botao("Membro1", "<Keyboard>/1"); Membro2 = Botao("Membro2", "<Keyboard>/2");
            Membro3 = Botao("Membro3", "<Keyboard>/3"); Membro4 = Botao("Membro4", "<Keyboard>/4");
            Pausar = Botao("Pausar", "<Keyboard>/escape", "<Gamepad>/start");
            Mapa = Botao("Mapa", "<Keyboard>/m", "<Gamepad>/select");

            Ligar();
        }

        static void Ligar()
        {
            foreach (var a in new[] { Mover, Olhar, OlharControle, Pular, Correr, Atacar, Esquivar, Travar, Interagir, Pausar, Mapa, Trocar, HabilidadeE, Pocao, Membro1, Membro2, Membro3, Membro4 })
                a.Enable();
        }

        /// <summary>RB segurado no controle: os botões da frente viram as skills.</summary>
        public static bool ModificadorSkill => Gamepad.current != null && Gamepad.current.rightShoulder.isPressed;

        /// <summary>A tecla da skill (0 a 3) foi apertada agora? Teclado 1–4; controle RB + X, Y, B, A.</summary>
        public static bool SkillApertada(int slot)
        {
            var tecla = slot == 0 ? Membro1 : slot == 1 ? Membro2 : slot == 2 ? Membro3 : Membro4;
            if (tecla.WasPressedThisFrame()) return true;
            var g = Gamepad.current;
            if (g == null || !g.rightShoulder.isPressed) return false;
            var b = slot == 0 ? g.buttonWest : slot == 1 ? g.buttonNorth : slot == 2 ? g.buttonEast : g.buttonSouth;
            return b.wasPressedThisFrame;
        }

        // ------------------------------------------------------------ dispositivo em uso (para as dicas na tela)

        public enum Dispositivo { Teclado, Xbox, PlayStation }
        public static Dispositivo Atual { get; private set; } = Dispositivo.Teclado;
        public static event System.Action Mudou;

        /// <summary>Chamado a cada quadro: o último aparelho que foi mexido decide as dicas (teclas ou botões).</summary>
        public static void Atualizar()
        {
            var g = Gamepad.current;
            if (g != null)
            {
                bool mexeu = g.leftStick.ReadValue().sqrMagnitude > 0.2f || g.rightStick.ReadValue().sqrMagnitude > 0.2f;
                if (!mexeu) foreach (var c in g.allControls) if (c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame) { mexeu = true; break; }
                if (mexeu)
                {
                    string n = (g.GetType().Name + " " + g.displayName + " " + g.layout).ToLowerInvariant();
                    var novo = n.Contains("dualshock") || n.Contains("dualsense") || n.Contains("playstation") || n.Contains("ps4") || n.Contains("ps5") ? Dispositivo.PlayStation : Dispositivo.Xbox;
                    MudarPara(novo);
                    return;
                }
            }
            var k = Keyboard.current; var m = Mouse.current;
            if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 4f)))
                MudarPara(Dispositivo.Teclado);
        }

        static void MudarPara(Dispositivo d)
        {
            if (d == Atual) return;
            Atual = d;
            Mudou?.Invoke();
        }

        /// <summary>Nome curto do botão de uma ação no aparelho em uso ("F", "Y", "△"...).</summary>
        public static string Rotulo(string acao)
        {
            switch (Atual)
            {
                case Dispositivo.Xbox:
                    return acao switch
                    {
                        "Interagir" => "Y", "HabilidadeE" => "RB", "Pocao" => "↑", "Trocar" => "LB",
                        "Esquivar" => "B", "Atacar" => "X", "Pular" => "A", "Mapa" => "View", "Pausar" => "Menu", "Travar" => "R3", _ => acao,
                    };
                case Dispositivo.PlayStation:
                    return acao switch
                    {
                        "Interagir" => "△", "HabilidadeE" => "R1", "Pocao" => "↑", "Trocar" => "L1",
                        "Esquivar" => "○", "Atacar" => "□", "Pular" => "✕", "Mapa" => "Share", "Pausar" => "Options", "Travar" => "R3", _ => acao,
                    };
                default:
                    return acao switch
                    {
                        "Interagir" => "F", "HabilidadeE" => "E", "Pocao" => "R", "Trocar" => "Q",
                        "Esquivar" => "Botão direito", "Atacar" => "Clique", "Pular" => "Espaço", "Mapa" => "M", "Pausar" => "Esc", "Travar" => "Botão do meio", _ => acao,
                    };
            }
        }

        static InputAction Botao(string nome, params string[] caminhos)
        {
            var a = new InputAction(nome, InputActionType.Button);
            foreach (var c in caminhos) a.AddBinding(c);
            return a;
        }

        /// <summary>True se o último aparelho usado foi um controle (para trocar os ícones da HUD).</summary>
        public static bool UsandoControle =>
            Gamepad.current != null && Gamepad.current.lastUpdateTime > (Keyboard.current?.lastUpdateTime ?? 0)
                                    && Gamepad.current.lastUpdateTime > (Mouse.current?.lastUpdateTime ?? 0);
    }
}
