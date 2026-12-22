using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Heroi
{
    /// <summary>Primeira cena: a arte do jogo, uma frase do reino e a barra enquanto o mundo carrega.</summary>
    public class Abertura : MonoBehaviour
    {
        public Texture2D fundo;
        public Font fonteTitulo, fonteTexto;

        static readonly string[] FRASES =
        {
            "Sorteando um herói...", "Reconhecendo firma em três vias...", "Escondendo o porco...", "Acordando a Hilda. Pode demorar...",
            "Ensaiando as mímicas da Lira...", "Calculando os juros da Celestina...", "Passando chá de camomila para o Rei...", "Varrendo a areia do deserto...",
        };

        AsyncOperation _op;
        float _mostrado; string _frase;
        GUIStyle _t1, _t2, _f; Texture2D _branco;

        IEnumerator Start()
        {
            _frase = FRASES[Random.Range(0, FRASES.Length)];
            Application.backgroundLoadingPriority = ThreadPriority.High;
            Cursor.visible = false;
            yield return null; yield return null;   // deixa a arte aparecer antes de começar o trabalho pesado
            _op = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex + 1);
        }

        void OnGUI()
        {
            if (_t1 == null)
            {
                _branco = Texture2D.whiteTexture;
                _t1 = new GUIStyle { font = fonteTitulo, alignment = TextAnchor.LowerLeft }; _t2 = new GUIStyle(_t1); _f = new GUIStyle { font = fonteTexto, alignment = TextAnchor.LowerLeft };
            }
            float W = Screen.width, H = Screen.height, u = H / 1080f;
            GUI.color = Color.white;
            if (fundo) GUI.DrawTexture(new Rect(0, 0, W, H), fundo, ScaleMode.ScaleAndCrop);
            else { GUI.color = new Color(0.07f, 0.08f, 0.16f); GUI.DrawTexture(new Rect(0, 0, W, H), _branco); }
            // sombra embaixo para o texto
            GUI.color = new Color(0.03f, 0.04f, 0.09f, 0.62f); GUI.DrawTexture(new Rect(0, H - 210f * u, W, 210f * u), _branco);
            void Texto(GUIStyle s, string t, float x, float y, int tam, Color cor)
            {
                s.fontSize = Mathf.RoundToInt(tam * u);
                s.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(x + 2f * u, y + 2f * u, W, tam * 1.4f * u), t, s);
                s.normal.textColor = cor; GUI.Label(new Rect(x, y, W, tam * 1.4f * u), t, s);
            }
            GUI.color = Color.white;
            Texto(_t1, "Herói por Sorteio", 90f * u, H - 205f * u, 64, new Color(1f, 0.88f, 0.5f));
            Texto(_f, _frase, 92f * u, H - 112f * u, 26, new Color(0.95f, 0.93f, 0.88f));
            float alvo = _op == null ? 0.03f : Mathf.Clamp01(_op.progress / 0.9f);
            _mostrado = Mathf.MoveTowards(_mostrado, alvo, Time.unscaledDeltaTime * 1.5f);
            var b = new Rect(90f * u, H - 60f * u, W - 180f * u, 10f * u);
            GUI.color = new Color(1f, 1f, 1f, 0.18f); GUI.DrawTexture(b, _branco);
            GUI.color = new Color(1f, 0.82f, 0.36f); GUI.DrawTexture(new Rect(b.x, b.y, b.width * _mostrado, b.height), _branco);
            GUI.color = Color.white;
        }
    }
}
