using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Missão secundária de um morador (uma por quem pede): caçar, coletar ou visitar um lugar.
    /// Fala com o morador → aceita → faz → volta → recompensa (moedas e XP). O andamento fica nos flags do save.
    /// </summary>
    [RequireComponent(typeof(Conversavel))]
    public class Secundaria : MonoBehaviour
    {
        public enum Tipo { Caca, Coleta, Visita }

        public string id = "";
        public string titulo = "", texto = "";
        public Tipo tipo;
        public GameObject inimigo;      // Caça
        public int quantidade = 3;
        public int nivelExtra;
        public Vector3 area;
        public float raioArea = 14f;
        public string item = "item";    // Coleta / Visita
        public Color corItem = new(1f, 0.85f, 0.4f);
        public int moedas = 80, xp = 60;
        public List<Fala> pedido = new(), lembrete = new(), entrega = new(), depois = new();

        Conversavel _conv;
        readonly List<Inimigo> _vivos = new();
        readonly List<Pegavel> _itens = new();
        int _feitos;
        bool _ativo;

        string F(string s) => "sec_" + id + "_" + s;
        bool Aceita => Progresso.Flags.Contains(F("aceita"));
        bool Pronta => Progresso.Flags.Contains(F("pronta"));
        bool Feita => Progresso.Flags.Contains(F("feita"));

        void Start()
        {
            _conv = GetComponent<Conversavel>();
            _conv.acaoCustom = Falar;
            _conv.acao = "Falar";
            // quantos já tinham sido feitos antes de fechar o jogo
            string pre = F("n"); foreach (var f in Progresso.Flags) if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int n)) _feitos = Mathf.Max(_feitos, n);
        }

        void Contar()
        {
            Progresso.Flags.Remove(F("n" + _feitos)); _feitos++; Progresso.Flags.Add(F("n" + _feitos));
        }

        void Update()
        {
            if (_conv && _conv.acaoCustom == null) _conv.acaoCustom = Falar;
            if (!Aceita || Pronta || Feita) return;
            var d = Dario.Atual;
            if (d == null) return;
            float dist = Vector3.Distance(Plano(d.transform.position), Plano(area));
            if (!_ativo && dist < 80f) Ativar();
            else if (_ativo && dist > 220f) Desativar();
            if (_ativo && tipo == Tipo.Caca)
            {
                _vivos.RemoveAll(e => e == null);
                if (_vivos.Count == 0 && _feitos < quantidade) NascerLeva();
            }
        }

        static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

        void Falar()
        {
            if (Feita) { Dialogo.Atual?.Abrir(depois.Count > 0 ? depois : entrega); return; }
            if (Pronta)
            {
                Dialogo.Atual?.Abrir(entrega, null, null, () =>
                {
                    Progresso.Flags.Add(F("feita"));
                    Progresso.Concluir(id);
                    Jogo.GanharMoedas(moedas); Progresso.GanharXp(xp);
                    Jogo.Aviso($"+{moedas} moedas · +{xp} XP");
                    Som.Tocar("moedas", 0.8f);
                    Progresso.Salvar();
                });
                return;
            }
            if (Aceita) { Dialogo.Atual?.Abrir(lembrete.Count > 0 ? lembrete : pedido); return; }
            Dialogo.Atual?.Abrir(pedido, new[] { "Aceitar", "Agora não" }, i =>
            {
                if (i != 0) return;
                Progresso.Flags.Add(F("aceita"));
                Progresso.NovaMissao(id, titulo, texto, false, area);
                Som.Tocar("ui_confirma", 0.7f);
            });
        }

        void Ativar()
        {
            _ativo = true;
            if (tipo == Tipo.Coleta)
            {
                int falta = quantidade - _feitos;
                for (int i = 0; i < falta; i++)
                {
                    float a = (i + 0.37f) * Mathf.PI * 2f / Mathf.Max(1, falta) + Random.Range(-0.3f, 0.3f);
                    var p = area + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * raioArea * Random.Range(0.35f, 1f);
                    _itens.Add(Pegavel.Criar(item, p, corItem, Pegou));
                }
            }
            else if (tipo == Tipo.Visita)
                _itens.Add(Pegavel.Criar(item, area, corItem, Pegou));
        }

        void Desativar()
        {
            _ativo = false;
            foreach (var e in _vivos) if (e) Destroy(e.gameObject);
            _vivos.Clear();
            foreach (var p in _itens) if (p) Destroy(p.gameObject);
            _itens.Clear();
        }

        void NascerLeva()
        {
            if (inimigo == null) return;
            int n = Mathf.Min(3, quantidade - _feitos);
            for (int i = 0; i < n; i++)
            {
                Vector2 r = Random.insideUnitCircle * raioArea * 0.6f;
                float x = area.x + r.x, z = area.z + r.y;
                var go = Instantiate(inimigo, Espaco.Vago(new Vector3(x, Terreno.Altura(x, z), z), 0.6f, Espaco.DoHeroi) + Vector3.up * 0.4f, Quaternion.Euler(0, Random.value * 360f, 0));
                go.SetActive(true);
                var e = go.GetComponent<Inimigo>();
                if (e) { e.Fortalecer(nivelExtra); e.Morreu += Morreu; _vivos.Add(e); }
            }
        }

        void Morreu(Inimigo e)
        {
            _vivos.Remove(e);
            Contar();
            Jogo.Aviso($"{titulo}: {_feitos}/{quantidade}");
            if (_feitos >= quantidade) Pronto();
        }

        void Pegou()
        {
            Contar();
            if (tipo == Tipo.Coleta) Jogo.Aviso($"{titulo}: {_feitos}/{quantidade}");
            if (_feitos >= quantidade || tipo == Tipo.Visita) Pronto();
        }

        void Pronto()
        {
            Progresso.Flags.Remove(F("n" + _feitos)); Progresso.Flags.Add(F("pronta"));
            Progresso.NovaMissao(id, titulo, "Volte e fale com " + _conv.nome + ".", false, transform.position);
            Hud.Atual?.Titulo("Missão pronta: volte para " + _conv.nome, new Color(1f, 0.9f, 0.55f), 32, 1.8f);
            Som.Tocar("nivel", 0.6f);
            Desativar();
            Progresso.Salvar();
        }
    }
}
