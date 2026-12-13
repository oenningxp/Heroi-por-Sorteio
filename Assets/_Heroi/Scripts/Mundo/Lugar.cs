using UnityEngine;

namespace Heroi
{
    /// <summary>Mostra o nome do lugar no topo da tela quando o Dario chega (uma vez por visita).</summary>
    public class Lugar : MonoBehaviour
    {
        public string nome = "";
        public float raio = 12f;
        bool _dentro;

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            var a = d.transform.position; var b = transform.position; a.y = b.y = 0;
            bool dentro = (a - b).sqrMagnitude < raio * raio;
            if (dentro && !_dentro && !Jogo.EmDialogo) Hud.Atual?.MostrarLugar(nome);
            _dentro = dentro;
        }
    }
}
