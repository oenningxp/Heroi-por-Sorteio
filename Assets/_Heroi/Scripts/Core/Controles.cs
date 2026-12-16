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
            Trocar, HabilidadeE, Suprema, Pocao, Membro1, Membro2, Membro3, Membro4;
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
            Travar = Botao("Travar", "<Gamepad>/rightStickPress", "<Mouse>/middleButton");
            Interagir = Botao("Interagir", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            // grupo jogável: Tab troca de personagem, E habilidade de classe, Q suprema, R poção
            Trocar = Botao("Trocar", "<Keyboard>/tab", "<Gamepad>/leftShoulder");
            HabilidadeE = Botao("HabilidadeE", "<Keyboard>/e", "<Gamepad>/rightShoulder");
            Suprema = Botao("Suprema", "<Keyboard>/q", "<Gamepad>/rightTrigger");
            Pocao = Botao("Pocao", "<Keyboard>/r", "<Gamepad>/dpad/up");
            Membro1 = Botao("Membro1", "<Keyboard>/1"); Membro2 = Botao("Membro2", "<Keyboard>/2");
            Membro3 = Botao("Membro3", "<Keyboard>/3"); Membro4 = Botao("Membro4", "<Keyboard>/4");
            Pausar = Botao("Pausar", "<Keyboard>/escape", "<Gamepad>/start");
            Mapa = Botao("Mapa", "<Keyboard>/m", "<Gamepad>/select");

            foreach (var a in new[] { Mover, Olhar, OlharControle, Pular, Correr, Atacar, Esquivar, Travar, Interagir, Pausar, Mapa, Trocar, HabilidadeE, Suprema, Pocao, Membro1, Membro2, Membro3, Membro4 })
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
