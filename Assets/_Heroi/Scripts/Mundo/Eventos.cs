using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Acontecimentos na estrada do mundo aberto: o Mercador Viajante (itens raros) e emboscadas
    /// (bando que cerca o grupo; derrotado, deixa uma recompensa). Só depois do capítulo 1 e longe das vilas.
    /// </summary>
    public class Eventos : MonoBehaviour
    {
        float _tMercador = 240f, _tEmboscada = 300f;
        GameObject _mercador; float _mercadorResta;
        readonly List<Inimigo> _emboscada = new();
        bool _emboscadaAtiva; Vector3 _emboscadaLugar;
        Ninho[] _ninhos;
        bool _comprouPedra;

        void Start() { _ninhos = FindObjectsByType<Ninho>(); }

        static bool PertoDeVila(Vector3 p)
        {
            foreach (var r in Terreno.REGIOES) if (new Vector2(p.x - r.centro.x, p.z - r.centro.z).magnitude < r.raio + 45f) return true;
            return false;
        }

        void Update()
        {
            var d = Dario.Atual; if (!d) return;
            var p = d.transform.position;
            bool livre = !Terreno.EhInterior(p) && !Jogo.EmCena && !Jogo.EmDialogo && Progresso.Fase >= 20 && !PertoDeVila(p);
            // mercador: some depois de um tempo ou se ficar longe
            if (_mercador)
            {
                _mercadorResta -= Time.deltaTime;
                if (_mercadorResta <= 0f || Vector3.Distance(_mercador.transform.position, p) > 160f) { Destroy(_mercador); _mercador = null; }
            }
            // emboscada em andamento
            if (_emboscadaAtiva)
            {
                _emboscada.RemoveAll(e => e == null || !e.Vivo);
                if (_emboscada.Count == 0) TerminarEmboscada();
                else if (Vector3.Distance(_emboscadaLugar, p) > 120f) { foreach (var e in _emboscada) if (e) Destroy(e.gameObject); _emboscada.Clear(); _emboscadaAtiva = false; }
            }
            if (!livre) return;
            bool naEstrada = Terreno.DistEstrada(p.x, p.z) < 8f;
            _tMercador -= Time.deltaTime; _tEmboscada -= Time.deltaTime;
            if (_tMercador <= 0f && naEstrada && !_mercador) { _tMercador = Random.Range(420f, 720f); Mercador(d); }
            if (_tEmboscada <= 0f && naEstrada && !_emboscadaAtiva && Clima.NoiteDe(Clima.Hora) < 0.5f) { _tEmboscada = Random.Range(300f, 540f); Emboscada(d); }
        }

        // ------------------------------------------------------------ mercador viajante

        void Mercador(Dario d)
        {
            Vector3 frente = d.modelo ? d.modelo.forward : d.transform.forward; frente.y = 0; frente.Normalize();
            Vector3 p = d.transform.position + frente * 18f + Vector3.Cross(Vector3.up, frente) * 4f;
            if (Terreno.NaAgua(p.x, p.z)) return;
            p.y = Terreno.Altura(p.x, p.z);
            var go = Povo.Avulso(p, Quaternion.LookRotation(d.transform.position - p).eulerAngles.y, 777, "Idle_Loop", null);
            if (!go) return;
            go.name = "Mercador Viajante";
            var fig = go.GetComponent<Figurante>(); if (fig) Destroy(fig);
            var c = go.AddComponent<Conversavel>();
            c.nome = "Mercador Bujão"; c.acao = "Negociar"; c.raio = 2.8f; c.girar = true;
            c.anim = go.GetComponentInChildren<Animator>();
            c.acaoCustom = () => Negociar(c.nome);
            // mochila enorme nas costas (para ele ser reconhecido de longe)
            var pfM = Resources.Load<GameObject>("Cenarios/MochilaMercador");
            if (pfM) { var mochila = Instantiate(pfM, go.transform); mochila.transform.localPosition = new Vector3(0, 0.62f, -0.17f); mochila.transform.localRotation = Quaternion.identity; }
            _mercador = go; _ondeMercador = go; _mercadorResta = 240f; _comprouPedra = false;
            Jogo.Aviso("Um mercador viajante está na estrada!");
            Efeitos.Brilho(p + Vector3.up, new Color(1f, 0.85f, 0.4f));
        }

        /// <summary>Onde o mercador está agora (null se não passou).</summary>
        public static Vector3? MercadorPos => _ondeMercador ? _ondeMercador.transform.position : null;
        static GameObject _ondeMercador;

        void Negociar(string nome)
        {
            var dp = Dario.Atual.transform.position; var reg = Terreno.RegiaoDe(dp.x, dp.z);
            // planta de um reino distante, para quem ainda não foi lá
            string[] todas = { "brasa_flor", "flor_crepusculo", "lirio_gelo", "alga_perolada", "cacto_gota", "musgo_alto", "cogumelo_lunar" };
            string planta = todas[(System.DateTime.Now.Minute + (reg != null ? reg.id.Length : 0)) % todas.Length];
            var ops = new List<string>();
            var acoes = new List<System.Action>();
            void Oferta(string txt, int preco, System.Action dar)
            {
                ops.Add($"{txt} ({preco} moedas)");
                acoes.Add(() =>
                {
                    if (Jogo.Moedas < preco) { Dialogo.Atual?.Abrir(new[] { new Fala(nome, "Sem moedas, sem negócio. Mas a conversa é de graça!") }); return; }
                    Jogo.GastarMoedas(preco); dar(); Som.Tocar("moedas", 0.8f);
                });
            }
            if (!_comprouPedra) Oferta("Pedra de Ascensão", 1500, () => { _comprouPedra = true; Mochila.Dar("pedra_ascensao", 1, Dario.Atual.transform.position); });
            Oferta("Cristal Estelar", 260, () => Mochila.Dar("cristal_estelar", 1, Dario.Atual.transform.position));
            Oferta("3 Fragmentos Estelares", 150, () => Mochila.Dar("fragmento_estelar", 3, Dario.Atual.transform.position));
            Oferta($"3× {Mochila.Nome(planta)}", 90, () => Mochila.Dar(planta, 3, Dario.Atual.transform.position));
            ops.Add("Só olhando");
            Dialogo.Atual?.Abrir(new[] { new Fala(nome, $"Olá, herói! Mercadoria de todos os reinos, preço de nenhum. Você tem {Jogo.Moedas} moedas.") }, ops.ToArray(), i =>
            {
                if (i < acoes.Count) acoes[i]();
            });
        }

        // ------------------------------------------------------------ emboscada

        void Emboscada(Dario d)
        {
            if (_ninhos == null || _ninhos.Length == 0) return;
            Ninho perto = null; float md = 600f;
            foreach (var n in _ninhos) { if (!n || n.tipos == null || n.tipos.Length == 0) continue; float dd = Vector3.Distance(n.transform.position, d.transform.position); if (dd < md) { md = dd; perto = n; } }
            if (!perto) return;
            int qtd = Random.Range(3, 6);
            var c = d.transform.position;
            for (int i = 0; i < qtd; i++)
            {
                float a = i * Mathf.PI * 2f / qtd + Random.Range(-0.3f, 0.3f);
                float x = c.x + Mathf.Cos(a) * 10f, z = c.z + Mathf.Sin(a) * 10f;
                if (Terreno.NaAgua(x, z)) continue;
                var pf = perto.tipos[Random.Range(0, perto.tipos.Length)]; if (!pf) continue;
                var go = Instantiate(pf, new Vector3(x, Terreno.Altura(x, z) + 0.4f, z), Quaternion.LookRotation(c - new Vector3(x, c.y, z)));
                go.SetActive(true); go.name = "Emboscada_" + pf.name;
                var e = go.GetComponent<Inimigo>();
                if (e) { e.Fortalecer(perto.nivelExtra + 1); _emboscada.Add(e); }
                Efeitos.Brilho(go.transform.position + Vector3.up, new Color(1f, 0.4f, 0.3f));
            }
            if (_emboscada.Count == 0) return;
            _emboscadaAtiva = true; _emboscadaLugar = c;
            Hud.Atual?.Titulo("Emboscada!", new Color(1f, 0.45f, 0.35f), 46, 1.2f);
            Som.Tocar("critico", 0.7f);
        }

        void TerminarEmboscada()
        {
            _emboscadaAtiva = false;
            int moedas = 60 + 20 * Jogo.Nivel;
            Jogo.GanharMoedas(moedas);
            var p = Dario.Atual ? Dario.Atual.transform.position : _emboscadaLugar;
            Hud.Atual?.Numero(p + Vector3.up * 2f, $"+{moedas} moedas", new Color(1f, 0.86f, 0.4f), true);
            Mochila.Dar("fragmento_estelar", Random.Range(1, 3), p);
            Jogo.Aviso("Emboscada vencida! Os bandidos deixaram o que roubaram.");
            Som.Tocar("ui_confirma", 0.7f);
        }
    }
}
