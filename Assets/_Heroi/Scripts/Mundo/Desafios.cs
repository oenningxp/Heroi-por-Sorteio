using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Quebra-cabeças do mundo aberto, montados ao iniciar (mesma semente, mesmo lugar):
    /// Braseiros: 3 braseiros em volta de um baú selado; acenda os 3 (F) antes de 25 s.
    /// Espírito-guia: uma luzinha que, seguida, leva até um baú escondido.
    /// Resolvidos ficam nas flags ("desafio_id").
    /// </summary>
    public class Desafios : MonoBehaviour
    {
        public static Desafios Atual { get; private set; }
        void Awake() { Atual = this; }

        void Start()
        {
            var pf = Resources.Load<GameObject>("Baus/BauPrecioso");
            if (!pf) { Debug.LogWarning("[Heroi] Resources/Baus/BauPrecioso não achado: sem desafios"); return; }
            var rng = new System.Random(20261216);
            float R() => (float)rng.NextDouble();
            var usados = new List<Vector3>();
            foreach (var b in Bau.Todos) usados.Add(b.transform.position);
            foreach (var r in Terreno.REGIOES)
            {
                int nivel = Mathf.Clamp(Mathf.RoundToInt(new Vector2(r.centro.x, r.centro.z).magnitude / 160f), 0, 8);
                for (int k = 0; k < 3; k++)
                {
                    Vector3? p = null;
                    for (int t = 0; t < 300 && p == null; t++)
                    {
                        float a = R() * Mathf.PI * 2f, d = Mathf.Lerp(r.raio + 40f, r.id == "pedraluz" || r.id == "brumavale" ? 210f : 340f, Mathf.Sqrt(R()));
                        float x = r.centro.x + Mathf.Cos(a) * d, z = r.centro.z + Mathf.Sin(a) * d;
                        if (!Livre(x, z, 9f)) continue;
                        var reg = Terreno.RegiaoDe(x, z); if (reg == null || reg.id != r.id) continue;
                        bool perto = false; foreach (var u in usados) if ((new Vector2(u.x - x, u.z - z)).magnitude < 40f) { perto = true; break; }
                        if (perto) continue;
                        p = new Vector3(x, Terreno.Altura(x, z), z);
                    }
                    if (p == null) continue;
                    usados.Add(p.Value);
                    string id = $"{r.id}_{k}";
                    if (k < 2) Braseiros(id, p.Value, r, nivel, pf, R() * 360f);
                    else Espirito(id, p.Value, r, nivel, pf, rng);
                }
            }
        }

        public static bool Livre(float x, float z, float margem)
        {
            if (x < Terreno.X0 + 120f || x > Terreno.X1 - 60f || z < Terreno.Z0 + 120f || z > Terreno.Z1 - 120f) return false;
            if (x > Terreno.MAR_X + 5f) return false;
            if (Terreno.NaAgua(x, z) || Terreno.DistAgua(x, z) < 3f) return false;
            if (Terreno.Ocupado(x, z, margem)) return false;
            float h = Terreno.Altura(x, z); if (h > 55f) return false;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                if (Mathf.Abs(Terreno.Altura(x + Mathf.Cos(a) * margem, z + Mathf.Sin(a) * margem) - h) > margem * 0.45f) return false;
            }
            foreach (var r in Terreno.REGIOES) if (new Vector2(x - r.centro.x, z - r.centro.z).magnitude < r.raio + 15f) return false;
            return true;
        }

        static Bau NovoBau(GameObject pf, string id, Vector3 p, float yaw, Terreno.Regiao r, int nivel, Transform pai)
        {
            var go = Instantiate(pf, p, Quaternion.Euler(0, yaw, 0), pai);
            go.name = "Bau desafio " + id;
            var b = go.GetComponent<Bau>();
            b.id = "desafio_" + id; b.regiao = r.id; b.nivel = nivel; b.tipo = Bau.Tipo.Precioso;
            return b;
        }

        // ------------------------------------------------------------ braseiros

        void Braseiros(string id, Vector3 c, Terreno.Regiao r, int nivel, GameObject pf, float yaw)
        {
            var raiz = new GameObject("Desafio braseiros " + id).transform; raiz.SetParent(transform); raiz.position = c;
            var bau = NovoBau(pf, id, c, yaw, r, nivel, raiz);
            bool feito = Progresso.Flags.Contains("desafio_" + id) || Progresso.Flags.Contains("bau_desafio_" + id);
            var g = raiz.gameObject.AddComponent<GrupoBraseiros>();
            g.id = id; g.bau = bau;
            for (int i = 0; i < 3; i++)
            {
                float a = (yaw + 90f + i * 120f) * Mathf.Deg2Rad;
                float x = c.x + Mathf.Cos(a) * 7f, z = c.z + Mathf.Sin(a) * 7f;
                var br = new GameObject("Braseiro").AddComponent<Braseiro>();
                br.transform.SetParent(raiz); br.transform.position = new Vector3(x, Terreno.Altura(x, z), z);
                br.grupo = g; g.braseiros.Add(br);
            }
            g.Iniciar(feito);
        }

        // ------------------------------------------------------------ espírito-guia

        void Espirito(string id, Vector3 fim, Terreno.Regiao r, int nivel, GameObject pf, System.Random rng)
        {
            var raiz = new GameObject("Desafio espírito " + id).transform; raiz.SetParent(transform); raiz.position = fim;
            var bau = NovoBau(pf, id, fim, (float)rng.NextDouble() * 360f, r, nivel, raiz);
            bool feito = Progresso.Flags.Contains("desafio_" + id) || Progresso.Flags.Contains("bau_desafio_" + id);
            if (feito) return;
            bau.gameObject.SetActive(false);
            // caminho de trás para frente: começa a 60-90 m do baú
            var pontos = new List<Vector3> { fim };
            Vector3 atual = fim;
            for (int i = 0; i < 4; i++)
            {
                for (int t = 0; t < 40; t++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 16f + (float)rng.NextDouble() * 10f;
                    float x = atual.x + Mathf.Cos(a) * d, z = atual.z + Mathf.Sin(a) * d;
                    if (Terreno.NaAgua(x, z) || Terreno.Ocupado(x, z, 1f)) continue;
                    if ((new Vector2(x - fim.x, z - fim.z)).magnitude < (new Vector2(atual.x - fim.x, atual.z - fim.z)).magnitude + 5f) continue;
                    atual = new Vector3(x, Terreno.Altura(x, z), z); pontos.Add(atual); break;
                }
            }
            pontos.Reverse();
            var go = new GameObject("Espirito-guia");
            go.transform.SetParent(raiz); go.transform.position = pontos[0] + Vector3.up * 1.4f;
            var e = go.AddComponent<EspiritoGuia>();
            e.id = id; e.caminho = pontos; e.bau = bau;
        }
    }
}
