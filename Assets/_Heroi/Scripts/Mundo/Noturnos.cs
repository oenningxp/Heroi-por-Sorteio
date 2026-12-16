using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Coisas que só existem de noite no mundo aberto: poeira estelar para colher (dá fragmentos) e bandos
    /// noturnos mais fortes (mais XP) longe das vilas. Somem quando amanhece.
    /// </summary>
    public class Noturnos : MonoBehaviour
    {
        Ninho[] _ninhos;
        readonly List<Inimigo> _bando = new();
        readonly List<PoeiraEstelar> _poeira = new();
        float _t = 5f; int _tick; bool _avisou;

        void Start() { _ninhos = FindObjectsByType<Ninho>(FindObjectsSortMode.None); }

        static bool PertoDeVila(Vector3 p)
        {
            foreach (var r in Terreno.REGIOES) if (new Vector2(p.x - r.centro.x, p.z - r.centro.z).magnitude < r.raio + 50f) return true;
            return false;
        }

        void Update()
        {
            var d = Dario.Atual; if (!d) return;
            var p = d.transform.position;
            bool noite = Clima.NoiteDe(Clima.Hora) > 0.8f && Clima.Atual && !Clima.Atual.noite;
            bool fora = !Terreno.EhInterior(p) && !Jogo.EmCena && Progresso.Etapa >= 20;
            _bando.RemoveAll(e => e == null || !e.Vivo);
            _poeira.RemoveAll(x => x == null);
            if (!noite)
            {
                _avisou = false;
                foreach (var x in _poeira) if (x) Destroy(x.gameObject);
                _poeira.Clear();
                for (int i = _bando.Count - 1; i >= 0; i--)
                    if (Vector3.Distance(_bando[i].transform.position, p) > 30f) { Destroy(_bando[i].gameObject); _bando.RemoveAt(i); }
                return;
            }
            // longe demais: some
            for (int i = _poeira.Count - 1; i >= 0; i--) if (Vector3.Distance(_poeira[i].transform.position, p) > 120f) { Destroy(_poeira[i].gameObject); _poeira.RemoveAt(i); }
            for (int i = _bando.Count - 1; i >= 0; i--) if (Vector3.Distance(_bando[i].transform.position, p) > 140f) { Destroy(_bando[i].gameObject); _bando.RemoveAt(i); }
            _t -= Time.deltaTime;
            if (_t > 0f || !fora) return;
            _t = 6f; _tick++;
            if (_poeira.Count < 7) NovaPoeira(p);
            if (_tick % 8 == 0 && _bando.Count < 5 && !PertoDeVila(p)) NovoBando(d);
        }

        void NovaPoeira(Vector3 p)
        {
            for (int k = 0; k < 6; k++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(18f, 55f);
                float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                if (Terreno.NaAgua(x, z) || Terreno.Ocupado(x, z, 0f)) continue;
                var go = new GameObject("PoeiraEstelar");
                go.transform.position = new Vector3(x, Terreno.Altura(x, z) + 1.1f, z);
                _poeira.Add(go.AddComponent<PoeiraEstelar>());
                return;
            }
        }

        void NovoBando(Dario d)
        {
            if (_ninhos == null || _ninhos.Length == 0) return;
            Ninho perto = null; float md = 700f;
            foreach (var n in _ninhos) { if (!n || n.tipos == null || n.tipos.Length == 0) continue; float dd = Vector3.Distance(n.transform.position, d.transform.position); if (dd < md) { md = dd; perto = n; } }
            if (!perto) return;
            Vector3 frente = d.modelo ? d.modelo.forward : d.transform.forward; frente.y = 0; frente.Normalize();
            Vector3 c = d.transform.position + frente * 26f + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
            if (Terreno.NaAgua(c.x, c.z)) return;
            int qtd = Random.Range(2, 4);
            for (int i = 0; i < qtd; i++)
            {
                var pf = perto.tipos[Random.Range(0, perto.tipos.Length)]; if (!pf) continue;
                float x = c.x + Random.Range(-4f, 4f), z = c.z + Random.Range(-4f, 4f);
                var go = Instantiate(pf, new Vector3(x, Terreno.Altura(x, z) + 0.4f, z), Quaternion.Euler(0, Random.value * 360f, 0));
                go.SetActive(true); go.name = "Noturno_" + pf.name;
                var e = go.GetComponent<Inimigo>();
                if (e) { e.Fortalecer(perto.nivelExtra + 2); _bando.Add(e); }
                Efeitos.Brilho(go.transform.position + Vector3.up, new Color(0.6f, 0.4f, 1f));
            }
            if (!_avisou) { _avisou = true; Jogo.Aviso("Criaturas da noite rondam por aqui!"); }
        }
    }
}
