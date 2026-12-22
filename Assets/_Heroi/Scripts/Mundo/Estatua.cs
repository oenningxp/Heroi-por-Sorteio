using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Estátua de viagem: passar perto ativa; apertando E perto de uma estátua ativa dá para viajar para outra já ativada.
    /// </summary>
    public class Estatua : MonoBehaviour
    {
        public string id = "";
        public string nome = "";
        public Light luz;
        public Renderer cristal;
        public static readonly List<Estatua> Todas = new();

        static Estatua _perto; float _baseCristal;
        bool Ativa => Progresso.Estatuas.Contains(id);

        void OnEnable() => Todas.Add(this);
        void OnDisable() => Todas.Remove(this);

        void Start()
        {
            Visual();
            // fogueira de acampamento ao lado (cozinha da Culinária)
            if (!Terreno.EhInterior(transform.position))
            {
                // procura um canto livre em volta (sem barraca, poço ou casa)
                Vector3? livre = null;
                for (int anel = 0; anel < 4 && livre == null; anel++)
                    for (int k = 0; k < 12 && livre == null; k++)
                    {
                        float a = (k * 30f + 90f) * Mathf.Deg2Rad, r = 5f + anel * 1.8f;
                        var c = transform.position + transform.right * (Mathf.Cos(a) * r) + transform.forward * (Mathf.Sin(a) * r);
                        c.y = Terreno.Altura(c.x, c.z);
                        if (!Physics.CheckSphere(c + Vector3.up * 1.2f, 1.1f, ~0, QueryTriggerInteraction.Ignore)) livre = c;
                    }
                if (livre.HasValue) Fogueira.Criar(livre.Value);
            }
        }

        void Visual()
        {
            if (luz) luz.color = Ativa ? new Color(0.5f, 0.85f, 1f) : new Color(0.5f, 0.5f, 0.55f);
            if (luz) luz.intensity = Ativa ? 2.2f : 0.4f;
            if (cristal) cristal.material.SetColor("_EmissaoCor", Ativa ? new Color(0.22f, 0.5f, 0.75f) : new Color(0.05f, 0.05f, 0.08f));
            if (cristal && _baseCristal == 0f) _baseCristal = cristal.transform.localPosition.y;
        }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            if (cristal)
            {
                cristal.transform.Rotate(0, 50f * Time.deltaTime, 0, Space.World);
                var cp = cristal.transform.localPosition; cp.y = _baseCristal + Mathf.Sin(Time.time * 1.4f) * 0.09f; cristal.transform.localPosition = cp;
            }
            float dist = Vector3.Distance(d.transform.position, transform.position);
            if (dist < 5f && !Ativa)
            {
                Progresso.Estatuas.Add(id); Progresso.AtualizarExplorar();
                Visual();
                Hud.Atual?.Titulo("Estátua de viagem ativada", new Color(0.6f, 0.9f, 1f), 40, 1.4f);
                Som.Tocar("nivel", 0.7f);
                Efeitos.Cura(transform.position);
                Progresso.Salvar();
            }
            bool perto = dist < 3f && !Jogo.EmDialogo && !Jogo.EmCena && !Jogo.Pausado && Ativa;
            if (perto && (_perto == null || _perto == this)) { _perto = this; Hud.Atual?.Interacao("Viajar"); }
            else if (_perto == this) { _perto = null; Hud.Atual?.Interacao(null); }
            if (_perto == this && Controles.Interagir.WasPressedThisFrame()) Menu();
        }

        void Menu() => Pagina(0);

        /// <summary>Lista os destinos ativos em páginas de 3 (um por reino), com "Mais..." para a próxima.</summary>
        void Pagina(int ini)
        {
            var destinos = Todas.FindAll(e => e != this && Progresso.Estatuas.Contains(e.id));
            if (destinos.Count == 0)
            {
                Dialogo.Atual?.Abrir(new[] { new Fala("", "Ative as estátuas dos outros reinos para viajar entre elas (uma em cada reino).") });
                return;
            }
            destinos.Sort((a, b) => string.CompareOrdinal(a.nome, b.nome));
            if (ini >= destinos.Count) ini = 0;
            int n = Mathf.Min(3, destinos.Count - ini);
            var nomes = new List<string>();
            for (int i = 0; i < n; i++) nomes.Add(destinos[ini + i].nome);
            bool mais = destinos.Count > 3;
            nomes.Add(mais ? "Mais destinos..." : "Ficar aqui");
            Dialogo.Atual?.Abrir(new[] { new Fala("", "Para onde a estátua deve te levar?") }, nomes.ToArray(), i =>
            {
                if (i < n)
                {
                    var alvo = destinos[ini + i];
                    var p = alvo.transform.position + alvo.transform.forward * 3f;
                    StartCoroutine(Ir(p, alvo.transform.eulerAngles.y));
                }
                else if (mais) StartCoroutine(Depois(ini + 3));
            });
        }

        /// <summary>Viagem rápida até esta estátua (usada pelo mapa).</summary>
        public void ViajarAqui()
        {
            if (Jogo.EmCena) return;
            if (!string.IsNullOrEmpty(Progresso.SemViagem)) { Jogo.Aviso(Progresso.SemViagem); return; }
            StartCoroutine(Ir(transform.position + transform.forward * 3f, transform.eulerAngles.y));
        }

        System.Collections.IEnumerator Depois(int ini) { yield return null; yield return null; while (Jogo.EmDialogo) yield return null; Pagina(ini); }

        System.Collections.IEnumerator Ir(Vector3 p, float yaw)
        {
            Jogo.EmCena = true;
            if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, 0.35f);
            p.y = Terreno.Altura(p.x, p.z) + 0.2f;
            Viajar.Levar(p, yaw);
            yield return Viajar.EsperarEstabilizar();
            if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, 0.4f);
            Jogo.EmCena = false;
        }
    }
}
