using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Passos no ritmo do pé, com o som do chão que se está pisando. A batida sai quando a passada chega na abertura
    /// máxima (o calcanhar da frente toca o chão), lida nos ossos dos pés: andar, trotar e correr acertam sozinhos.
    /// </summary>
    public class Pisada
    {
        Animator _anim; Transform _esq, _dir;
        float _ultimo, _espera;
        bool _abrindo, _noAr;

        /// <summary>Chamar depois da animação (LateUpdate). vol: 1 para quem o jogador controla.</summary>
        public void Atualizar(Animator anim, Transform corpo, Transform modelo, float velocidade, bool noChao, float vol, bool noMundo)
        {
            if (anim != _anim)
            {
                _anim = anim; _esq = _dir = null;
                if (anim && anim.isHuman) { _esq = anim.GetBoneTransform(HumanBodyBones.LeftFoot); _dir = anim.GetBoneTransform(HumanBodyBones.RightFoot); }
                _abrindo = false; _ultimo = 0f;
            }
            _espera -= Time.deltaTime;
            if (!noChao) { _noAr = true; return; }
            if (_noAr) { _noAr = false; Tocar(corpo.position, vol * 1.3f, noMundo); _espera = 0.2f; return; }   // aterrissou
            if (!_esq || !_dir || velocidade < 0.8f) { _abrindo = false; _ultimo = 0f; return; }
            float abertura = Mathf.Abs(Vector3.Dot(_esq.position - _dir.position, modelo.forward));
            bool abrindo = abertura > _ultimo;
            if (_abrindo && !abrindo && _ultimo > 0.16f && _espera <= 0f)
            {
                Tocar(corpo.position, vol * Mathf.Clamp(0.45f + velocidade * 0.07f, 0.5f, 1.05f), noMundo);
                _espera = 0.16f;
            }
            _abrindo = abrindo; _ultimo = abertura;
        }

        static void Tocar(Vector3 p, float vol, bool noMundo)
        {
            string nome = "passo_" + Chao.Em(p);
            if (!Som.Tem(nome)) nome = "passo";
            if (noMundo) Som.Tocar(nome, 0.42f * vol, p); else Som.Tocar(nome, 0.42f * vol);
        }
    }

    /// <summary>De que é o chão num ponto: grama, terra, pedra, madeira, areia, neve ou agua.</summary>
    public static class Chao
    {
        static readonly RaycastHit[] _batidas = new RaycastHit[8];

        public static string Em(Vector3 p)
        {
            bool dentro = Terreno.EhInterior(p);
            if (!dentro && p.y < Terreno.AGUA + 0.2f && Terreno.Altura(p.x, p.z) < Terreno.AGUA + 0.1f) return "agua";

            // em cima de alguma coisa construída (ponte, píer, palanque, degrau, pedra)?
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, _batidas, 1.4f, 1 << 0, QueryTriggerInteraction.Ignore);
            float perto = float.MaxValue; Collider sob = null;
            for (int i = 0; i < n; i++)
                if (_batidas[i].distance < perto && !(_batidas[i].collider is CharacterController)) { perto = _batidas[i].distance; sob = _batidas[i].collider; }
            if (sob)
            {
                string nome = Nomes(sob);
                if (Tem(nome, "ponte", "pier", "palanque", "palco", "deck", "tabua", "madeira", "wood", "conves", "navio", "crate", "cart")) return "madeira";
                if (Tem(nome, "stair", "degrau", "casa_base", "bloco", "pedra", "rock", "rocha", "torre", "muralha", "marmore")) return "pedra";
            }
            if (dentro) return "madeira";
            if (Pisos.Calcado(p.x, p.z)) return "pedra";

            var bioma = Terreno.BiomaDe(p.x, p.z);
            float h = Terreno.Altura(p.x, p.z);
            if (bioma == Terreno.Bioma.Neve || h > 46f) return "neve";
            if (bioma == Terreno.Bioma.Deserto) return "areia";
            if (bioma == Terreno.Bioma.Vulcao || h > 30f) return "pedra";
            if (Terreno.DistAgua(p.x, p.z) < 4f) return "areia";
            if (Terreno.DistEstrada(p.x, p.z) < 2.4f || p.x * p.x + p.z * p.z < Terreno.RAIO_MURALHA * Terreno.RAIO_MURALHA) return "terra";
            return "grama";
        }

        static string Nomes(Collider c)
        {
            var t = c.transform; string s = t.name;
            for (int i = 0; i < 2 && t.parent; i++) { t = t.parent; s += " " + t.name; }
            if (c.TryGetComponent<Renderer>(out var r) && r.sharedMaterial) s += " " + r.sharedMaterial.name;
            return s.ToLowerInvariant();
        }

        static bool Tem(string s, params string[] partes) { foreach (var p in partes) if (s.Contains(p)) return true; return false; }
    }
}
