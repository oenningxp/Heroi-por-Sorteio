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
        public static InputAction Mover, Olhar, OlharControle, Pular, Correr, Atacar, Esquivar, Travar, Interagir, Pausar, Mapa;
        static bool _pronto;

        public static void Garantir()
        {
            if (_pronto) return;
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
            Travar = Botao("Travar", "<Keyboard>/tab", "<Gamepad>/rightStickPress", "<Mouse>/middleButton");
            Interagir = Botao("Interagir", "<Keyboard>/e", "<Gamepad>/buttonNorth", "<Keyboard>/f");
            Pausar = Botao("Pausar", "<Keyboard>/escape", "<Gamepad>/start");
            Mapa = Botao("Mapa", "<Keyboard>/m", "<Gamepad>/select");

            foreach (var a in new[] { Mover, Olhar, OlharControle, Pular, Correr, Atacar, Esquivar, Travar, Interagir, Pausar, Mapa })
                a.Enable();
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
