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

        static Estatua _perto;
        bool Ativa => Progresso.Estatuas.Contains(id);

        void OnEnable() => Todas.Add(this);
        void OnDisable() => Todas.Remove(this);

        void Start() => Visual();

        void Visual()
        {
            if (luz) luz.color = Ativa ? new Color(0.5f, 0.85f, 1f) : new Color(0.5f, 0.5f, 0.55f);
            if (luz) luz.intensity = Ativa ? 2.2f : 0.4f;
            if (cristal) cristal.material.SetColor("_EmissaoCor", Ativa ? new Color(0.3f, 0.7f, 1f) : new Color(0.05f, 0.05f, 0.08f));
        }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            if (cristal) cristal.transform.Rotate(0, 50f * Time.deltaTime, 0);
            float dist = Vector3.Distance(d.transform.position, transform.position);
            if (dist < 5f && !Ativa)
            {
                Progresso.Estatuas.Add(id);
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

        void Menu()
        {
            var destinos = Todas.FindAll(e => e != this && Progresso.Estatuas.Contains(e.id));
            if (destinos.Count == 0)
            {
                Dialogo.Atual?.Abrir(new[] { new Fala("", "Ative outras estátuas pelo mundo para viajar entre elas.") });
                return;
            }
            // até 4 destinos por vez (os mais longe primeiro: viagem rápida serve pra isso)
            destinos.Sort((a, b) => Vector3.Distance(b.transform.position, transform.position).CompareTo(Vector3.Distance(a.transform.position, transform.position)));
            if (destinos.Count > 3) destinos = destinos.GetRange(0, 3);
            var nomes = new List<string>();
            foreach (var e in destinos) nomes.Add(e.nome);
            nomes.Add("Ficar aqui");
            Dialogo.Atual?.Abrir(new[] { new Fala("", "Para onde a estátua deve te levar?") }, nomes.ToArray(), i =>
            {
                if (i < destinos.Count)
                {
                    var alvo = destinos[i];
                    var p = alvo.transform.position + alvo.transform.forward * 3f;
                    StartCoroutine(Ir(p, alvo.transform.eulerAngles.y));
                }
            });
        }

        System.Collections.IEnumerator Ir(Vector3 p, float yaw)
        {
            Jogo.EmCena = true;
            if (Hud.Atual) yield return Hud.Atual.Escurecer(1f, 0.35f);
            p.y = Terreno.Altura(p.x, p.z) + 0.2f;
            Viajar.Levar(p, yaw);
            yield return new WaitForSeconds(0.3f);
            if (Hud.Atual) yield return Hud.Atual.Escurecer(0f, 0.4f);
            Jogo.EmCena = false;
        }
    }
}
