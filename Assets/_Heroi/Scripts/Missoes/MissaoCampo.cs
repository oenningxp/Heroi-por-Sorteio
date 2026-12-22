using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// O laço da fatia: javalis no campo. Derrotar todos fecha a missão; uma nova leva aparece depois de um tempo.
    /// Mostra o nome do lugar ao entrar em cada área.
    /// </summary>
    public class MissaoCampo : MonoBehaviour
    {
        public GameObject prefabJavali;
        public GameObject prefabChefe;
        public Transform pontoChefe;
        public GameObject[] bestiario;   // F8: chama o próximo tipo de inimigo perto do Dario (para ver os 23)
        bool _chefeVeio; int _proxBestiario;
        public Transform[] pontos;
        public Vector3 centroPraca = Vector3.zero;
        public float raioPraca = 30f;
        public Vector3 centroCampo = new(0, 0, 80);
        public float raioCampo = 32f;

        readonly List<Inimigo> _vivos = new();
        int _leva;
        float _tProxima = 0.5f;
        string _lugar = "";
        int _derrotados;

        void Update()
        {
#if UNITY_EDITOR
            var tec = UnityEngine.InputSystem.Keyboard.current;
            if (tec != null && tec.f8Key.wasPressedThisFrame) Bestiario();
#endif
            if (_vivos.Count == 0)
            {
                _tProxima -= Time.deltaTime;
                if (_tProxima <= 0f) NovaLeva();
            }
            var d = Dario.Atual;
            if (d)
            {
                Vector3 p = d.transform.position;
                string lugar = Plano(p, centroPraca) < raioPraca ? "Praça de Pedraluz" : Plano(p, centroCampo) < raioCampo ? "Campos do Sul" : "Estrada de Pedraluz";
                if (lugar != _lugar) { _lugar = lugar; if (Time.timeSinceLevelLoad > 1f) Hud.Atual?.MostrarLugar(lugar); }
            }
        }

        static float Plano(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        void NovaLeva()
        {
            _leva++;
            int qtd = Mathf.Min(4 + _leva, pontos.Length);   // 5 na primeira leva: o bastante para a Lira querer o Cataclisma
            for (int i = 0; i < qtd; i++)
            {
                var go = Instantiate(prefabJavali, pontos[i].position, pontos[i].rotation);
                go.name = "Javali " + (i + 1);
                go.SetActive(true);
                var j = go.GetComponent<Inimigo>();
                j.Morreu += Morreu;
                _vivos.Add(j);
            }
            _derrotados = 0;
            AtualizarTexto();
        }

        void Morreu(Inimigo j)
        {
            _vivos.Remove(j);
            _derrotados++;
            Som.Tocar("moedas", 0.6f);
            AtualizarTexto();
            if (_vivos.Count == 0)
            {
                Jogo.Aviso("Plantação salva!");
                Som.Tocar("nivel", 0.8f);
                if (!_chefeVeio && prefabChefe)
                {
                    _chefeVeio = true;
                    _tProxima = 9999f;
                    StartCoroutine(ChegaChefe());
                }
                else
                {
                    Hud.Atual?.Missao("Javalis no campo — concluída", "Volte à praça e fale com a Celestina. Outra leva vem aí...");
                    _tProxima = 25f;
                }
            }
        }

        System.Collections.IEnumerator ChegaChefe()
        {
            Grupo.Atual?.Falar("???", "ALTO LÁ! Essa plantação não tem alvará de colheita!");
            yield return new WaitForSeconds(3f);
            var go = Instantiate(prefabChefe, pontoChefe.position, pontoChefe.rotation);
            go.SetActive(true);
            var c = go.GetComponent<Chefe>();
            Hud.Atual?.Missao("Notificação oficial", "Derrote o Sir Protocolo. Interrompa o discurso batendo nele!");
            c.Derrotado += () =>
            {
                Hud.Atual?.Missao("Sir Protocolo — arquivado", "O general saiu correndo para protocolar uma reclamação.");
                _tProxima = 30f;
            };
            yield return c.Entrada();
        }

        void Bestiario()
        {
            if (bestiario == null || bestiario.Length == 0 || Dario.Atual == null) return;
            var pf = bestiario[_proxBestiario % bestiario.Length];
            _proxBestiario++;
            var d = Dario.Atual;
            var go = Instantiate(pf, d.transform.position + d.Frente() * 7f + Vector3.up, Quaternion.identity);
            go.SetActive(true);
            Jogo.Aviso(go.GetComponent<Inimigo>().nomeExibido);
        }

        void AtualizarTexto()
        {
            int total = _vivos.Count + _derrotados;
            if (_vivos.Count > 0)
                Hud.Atual?.Missao("Javalis no campo", $"Derrote os javalis da plantação · {_derrotados}/{total}");
        }
    }
}
