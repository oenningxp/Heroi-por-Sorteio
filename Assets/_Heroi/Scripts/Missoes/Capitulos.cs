using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Capítulos 2 a 10 e o final (porte dos capitulos/*.gd). Cada capítulo começa quando o grupo chega ao reino dele
    /// e o capítulo está liberado: 2 a 5 depois do capítulo 1 (o jogador escolhe a ordem), 6 depois dos quatro,
    /// e do 7 em diante em sequência. Um capítulo por vez. Capítulos feitos ficam marcados nas flags (capN_feito).
    /// </summary>
    public class Capitulos : MonoBehaviour
    {
        public static Capitulos Atual { get; private set; }

        [Header("Prefabs (montador)")]
        public GameObject[] inimigos;
        public GameObject[] generais;

        readonly List<Capitulo> _caps = new();
        Capitulo _rodando;
        float _tChecar;
        string _ultimoAviso = "";

        public IReadOnlyList<Capitulo> Todos => _caps;
        public CapPedraluz Pedraluz => _caps.Find(c => c is CapPedraluz) as CapPedraluz;

        void Awake()
        {
            Atual = this;
            _caps.Add(new CapFerrovento());
            _caps.Add(new CapMares());
            _caps.Add(new CapSolcaldo());
            _caps.Add(new CapBosque());
            _caps.Add(new CapPedraluz());
            _caps.Add(new CapPicos());
            _caps.Add(new CapGelo());
            _caps.Add(new CapRubro());
            _caps.Add(new CapCrepusculo());
            foreach (var c in _caps) c.Preparar(this);
        }

        /// <summary>
        /// Monta os cenários de todos os capítulos logo no começo (um por quadro, ainda na tela inicial ou no
        /// carregamento), em vez de montar quando o jogador chega perto, o que dava um tranco no meio do caminho.
        /// </summary>
        IEnumerator Start()
        {
            yield return null;
            foreach (var c in _caps) { c.GarantirMontado(); yield return null; }
            // fechou o jogo entre a última luta e os créditos: o final passa agora
            while (Hud.NaTelaInicial || Dario.Atual == null) yield return null;
            if (CapPedraluz.EpilogoPendente && Pedraluz != null) { yield return new WaitForSeconds(1.5f); while (Jogo.EmCena || Jogo.EmDialogo) yield return null; yield return Pedraluz.Epilogo(); }
        }

        public GameObject PrefabInimigo(string tipo)
        {
            if (inimigos == null) return null;
            foreach (var p in inimigos) { if (p == null) continue; var e = p.GetComponent<Inimigo>(); if (e && e.tipo == tipo) return p; }
            return null;
        }

        public GameObject PrefabGeneral(string chave)
        {
            if (generais == null) return null;
            foreach (var p in generais) if (p && p.name == chave) return p;
            return null;
        }

        public static bool Feito(int cap) => cap == 1 ? Progresso.Fase >= 20 : Progresso.Flags.Contains($"cap{cap}_feito");

        public static bool Liberado(int cap)
        {
            if (cap <= 1) return true;
            if (!Feito(1)) return false;
            if (cap <= 5) return true;
            if (cap == 6) return Feito(2) && Feito(3) && Feito(4) && Feito(5);
            return Feito(cap - 1);
        }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            _tChecar -= Time.deltaTime;
            if (_tChecar > 0f) return;
            _tChecar = 0.5f;
            Vector3 p = d.transform.position;
            if (Terreno.EhInterior(p)) return;

            foreach (var c in _caps)
            {
                var r = c.Regiao;
                if (r == null) continue;
                float dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(r.centro.x, r.centro.z));
                if (dist < 320f) c.GarantirMontado();
                // começa o capítulo ao entrar no reino
                if (_rodando == null && !c.Feito && Liberado(c.cap) && dist < r.raio + c.Folga && !Jogo.EmCena && !Jogo.EmDialogo && Progresso.Fase >= 20)
                {
                    _rodando = c;
                    StartCoroutine(Rodar(c));
                }
            }
            if (_rodando == null && Progresso.Fase >= 20) ObjetivoLivre();
        }

        IEnumerator Rodar(Capitulo c)
        {
            Debug.Log($"[Heroi] Capítulo {c.cap} começou");
            Troca.VoltarDario();
            yield return c.Historia();
            if (_rodando == c) _rodando = null;
        }

        public void CapituloTerminou(Capitulo c)
        {
            if (_rodando == c) _rodando = null;
            _ultimoAviso = "";
            ObjetivoLivre();
        }

        /// <summary>Sem capítulo em andamento: diz para onde ir.</summary>
        void ObjetivoLivre()
        {
            string texto; Vector3? alvo = null;
            var abertos = new List<Capitulo>();
            foreach (var c in _caps) if (!c.Feito && Liberado(c.cap)) abertos.Add(c);
            if (abertos.Count == 0)
            {
                texto = Final.Concluido ? "Fim de jogo! Explore à vontade: os reinos, as missões e os ninhos continuam lá." : "Explore os reinos.";
            }
            else if (abertos.Count == 1)
            {
                var c = abertos[0];
                texto = $"Capítulo {c.cap}: vá até {c.Regiao.nome} ({c.titulo})";
                alvo = c.Regiao.centro;
            }
            else
            {
                texto = "Capítulos liberados: " + string.Join(", ", abertos.ConvertAll(c => $"{c.cap} · {c.Regiao.nome}")) + ". Escolha um reino!";
                // a estrela aponta para o mais perto
                float md = 1e9f; var d = Dario.Atual;
                foreach (var c in abertos) { float dd = Vector3.Distance(c.Regiao.centro, d.transform.position); if (dd < md) { md = dd; alvo = c.Regiao.centro; } }
            }
            if (texto == _ultimoAviso && Progresso.ObjetivoTexto == texto) return;   // ao carregar o save, outro texto podia entrar por cima e a estrela sumia
            _ultimoAviso = texto;
            Progresso.Objetivo("Mundo livre", texto, alvo);
        }
    }
}
