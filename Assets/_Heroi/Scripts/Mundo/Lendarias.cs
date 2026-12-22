using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Feras lendárias: um chefe opcional por reino (fora de Pedraluz). É um monstro da região,
    /// gigante e muito mais forte, num lugar fixo longe da vila. Quem chega perto recebe uma missão
    /// no diário; vencida, dá Pedra de Ascensão, cristais e moedas, e não volta mais.
    /// </summary>
    public class Lendarias : MonoBehaviour
    {
        class Fera
        {
            public string id, nome, apelido;
            public Terreno.Regiao r;
            public Vector3 lugar;
            public GameObject prefab;
            public int nivel;
            public Inimigo viva;
            public bool avisou, apresentou;
        }

        static readonly Dictionary<string, (string nome, string apelido)> NOMES = new()
        {
            ["brumavale"] = ("Rei do Brejo", "Coaxa e o chão treme"),
            ["ferrovento"] = ("Ventania Velha", "Nunca deixou um chapéu na cabeça"),
            ["mares"] = ("Capitã Maré-Alta", "Dona das conchas que você pisou"),
            ["solcaldo"] = ("Duna Que Anda", "Ninguém sabe onde ela começa"),
            ["bosque"] = ("Ancião Musgoso", "Dorme há trezentos anos. Acordou de mau humor"),
            ["picos"] = ("Trovão das Alturas", "Desce o pico rolando, de propósito"),
            ["gelo"] = ("Geada Eterna", "Até o bafo dela é inverno"),
            ["rubro"] = ("Brasa Ancestral", "Esquenta o vulcão quando está entediada"),
            ["crepusculo"] = ("Sombra do Fim da Tarde", "Chega sempre na hora do jantar"),
        };

        readonly List<Fera> _feras = new();
        float _tChecar;

        static string Flag(string id) => "lenda_" + id;

        static Lendarias _atual;
        /// <summary>Onde moram as feras lendárias que ainda não foram vencidas.</summary>
        public static IEnumerable<(string nome, Vector3 lugar)> PorVencer()
        {
            if (!_atual) yield break;
            foreach (var f in _atual._feras) if (!Progresso.Flags.Contains(Flag(f.id))) yield return (f.nome, f.lugar);
        }

        void Start()
        {
            _atual = this;
            var ninhos = FindObjectsByType<Ninho>();
            var rng = new System.Random(20261218);
            float R() => (float)rng.NextDouble();
            foreach (var r in Terreno.REGIOES)
            {
                if (r.id == "pedraluz" || !NOMES.ContainsKey(r.id)) continue;
                // lugar: aberto, longe da vila, dentro do reino
                Vector3? p = null;
                for (int t = 0; t < 400 && p == null; t++)
                {
                    float a = R() * Mathf.PI * 2f, d = Mathf.Lerp(r.raio + 110f, r.raio + 260f, R());
                    float x = r.centro.x + Mathf.Cos(a) * d, z = r.centro.z + Mathf.Sin(a) * d;
                    if (!Desafios.Livre(x, z, 16f)) continue;
                    var reg = Terreno.RegiaoDe(x, z); if (reg != r) continue;
                    if (Terreno.DistEstrada(x, z) < 25f) continue;
                    p = new Vector3(x, Terreno.Altura(x, z), z);
                }
                if (p == null) continue;
                // monstro: o tipo mais forte do ninho mais perto
                Ninho perto = null; float md = float.MaxValue;
                foreach (var n in ninhos)
                {
                    if (!n || n.tipos == null || n.tipos.Length == 0) continue;
                    float dd = (n.transform.position - p.Value).sqrMagnitude;
                    if (dd < md) { md = dd; perto = n; }
                }
                if (!perto) continue;
                GameObject pf = null; float maior = -1f;
                foreach (var t in perto.tipos)
                {
                    if (!t) continue; var e = t.GetComponent<Inimigo>(); if (!e || e.voador) continue;
                    if (e.vidaMax > maior) { maior = e.vidaMax; pf = t; }
                }
                if (!pf) continue;
                _feras.Add(new Fera
                {
                    id = r.id, r = r, lugar = p.Value, prefab = pf, nivel = perto.nivelExtra + 4,
                    nome = NOMES[r.id].nome, apelido = NOMES[r.id].apelido,
                });
            }
        }

        void Update()
        {
            _tChecar -= Time.deltaTime;
            var d = Dario.Atual; if (!d) return;
            var p = d.transform.position;
            if (_tChecar <= 0f)
            {
                _tChecar = 1f;
                foreach (var f in _feras)
                {
                    if (Progresso.Flags.Contains(Flag(f.id))) continue;
                    float dist = Vector3.Distance(p, f.lugar);
                    // rumor: perto o bastante, depois do capítulo 1
                    if (!f.avisou && dist < 320f && Progresso.Fase >= 20 && !Jogo.EmCena)
                    {
                        f.avisou = true;
                        string mid = "lenda_" + f.id;
                        if (!Progresso.Missoes.Exists(m => m.id == mid))
                        {
                            Progresso.NovaMissao(mid, $"Fera lendária: {f.nome}", $"Dizem que algo enorme ronda {f.r.O}. \"{f.apelido}.\" Vá preparado.", false, f.lugar);
                            Jogo.Aviso($"Uma fera lendária ronda {f.r.O}!");
                        }
                    }
                    if (!f.viva && dist < 140f && Progresso.Fase >= 20) Surgir(f);
                    else if (f.viva && dist > 230f) { Destroy(f.viva.gameObject); f.viva = null; f.apresentou = false; }
                    // a apresentação espera o herói chegar perto (a do porto aparecia para quem só ia pegar o barco)
                    else if (f.viva && !f.apresentou && !Jogo.EmCena && !Jogo.EmDialogo && Vector3.Distance(p, f.viva.transform.position) < 62f) Apresentar(f);
                }
            }
            // barra de chefe enquanto ela está perto e viva
            Fera atual = null;
            foreach (var f in _feras) if (f.viva && f.viva.Vivo && Vector3.Distance(p, f.viva.transform.position) < 45f) { atual = f; break; }
            if (atual != null) Hud.Atual?.BarraChefe(atual.nome, atual.viva.Vida01, true);
            else if (_mostrando) Hud.Atual?.BarraChefe("", 0f, false);
            _mostrando = atual != null;
        }
        bool _mostrando;

        void Surgir(Fera f)
        {
            var go = Instantiate(f.prefab, f.lugar + Vector3.up * 0.5f, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            go.SetActive(true);
            go.name = "Lendaria_" + f.id;
            go.transform.localScale = f.prefab.transform.localScale * 2.4f;
            var e = go.GetComponent<Inimigo>();
            if (!e) { Destroy(go); return; }
            e.nomeExibido = f.nome;
            e.vidaMax *= 10f; e.xp *= 4;
            e.Fortalecer(f.nivel);            // também enche a vida com o máximo novo
            e.raioVisao = Mathf.Max(e.raioVisao, 24f); e.alturaMira *= 2.4f;
            e.Morreu += _ => Vencida(f);
            f.viva = e;
        }

        void Apresentar(Fera f)
        {
            f.apresentou = true;
            Hud.Atual?.CartaoChefe(f.nome, f.apelido);
            var cam = Dario.Atual ? Dario.Atual.cam : null;
            if (cam) cam.Apresentar(f.viva.transform, f.viva.alturaMira * 1.4f, 2.4f);
            Som.Tocar("critico", 0.8f);
        }

        void Vencida(Fera f)
        {
            Progresso.Flags.Add(Flag(f.id));
            Progresso.Concluir("lenda_" + f.id);
            var p = f.viva ? f.viva.transform.position : f.lugar;
            f.viva = null;
            Mochila.Dar("pedra_ascensao", 1, p);
            Mochila.Dar("cristal_estelar", 2, p + Vector3.right);
            int moedas = 300 + 40 * Jogo.Nivel;
            Jogo.GanharMoedas(moedas);
            Hud.Atual?.Numero(p + Vector3.up * 3f, $"+{moedas} moedas", new Color(1f, 0.86f, 0.4f), true);
            Hud.Atual?.Titulo("FERA LENDÁRIA VENCIDA", new Color(1f, 0.86f, 0.45f), 56, 2f);
            Hud.Atual?.BarraChefe("", 0f, false);
            Progresso.Salvar();
        }
    }
}
