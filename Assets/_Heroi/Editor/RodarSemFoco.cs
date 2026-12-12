#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;

namespace Heroi.Editor
{
    /// <summary>
    /// Mantém o Play rodando quando a janela da Unity está em segundo plano (para testes automáticos pelo MCP).
    /// Liga/desliga em Heroi ▸ Rodar sem foco.
    /// </summary>
    [InitializeOnLoad]
    public static class RodarSemFoco
    {
        const string CHAVE = "Heroi.RodarSemFoco";
        static RodarSemFoco()
        {
            EditorApplication.update += () =>
            {
                if (EditorPrefs.GetBool(CHAVE, true) && EditorApplication.isPlaying && !EditorApplication.isPaused && !InternalEditorUtility.isApplicationActive)
                    EditorApplication.QueuePlayerLoopUpdate();
            };
        }

        [MenuItem("Heroi/Rodar sem foco")]
        static void Alternar() => EditorPrefs.SetBool(CHAVE, !EditorPrefs.GetBool(CHAVE, true));

        [MenuItem("Heroi/Rodar sem foco", true)]
        static bool Marcar() { Menu.SetChecked("Heroi/Rodar sem foco", EditorPrefs.GetBool(CHAVE, true)); return true; }
    }
}
#endif
