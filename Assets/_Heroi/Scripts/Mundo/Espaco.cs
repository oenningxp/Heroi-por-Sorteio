using UnityEngine;
using UnityEngine.AI;

namespace Heroi
{
    /// <summary>
    /// Lugar livre no mundo: nada que a missão cria (monstro, item, ponto de passagem) pode nascer dentro de uma casa,
    /// de uma pedra, da água ou num canto sem caminho. Quem cria pede o ponto e recebe o vago mais perto dele.
    /// </summary>
    public static class Espaco
    {
        static readonly Collider[] _b = new Collider[32];

        /// <summary>Nada sólido neste ponto? (chão, gente, monstros e gatilhos não contam)</summary>
        public static bool Livre(Vector3 p, float raio)
        {
            if (!Terreno.EhInterior(p) && Terreno.NaAgua(p.x, p.z)) return false;
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (raio + 0.35f), p + Vector3.up * Mathf.Max(raio + 0.4f, 1.6f), raio, _b, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = _b[i];
                if (c.name.StartsWith("Chao") || c is CharacterController) continue;
                if (c.GetComponentInParent<Inimigo>() || c.GetComponentInParent<Companheira>() || c.GetComponentInParent<Conversavel>()) continue;
                return false;
            }
            return true;
        }

        /// <summary>Dá para ir andando de um ponto ao outro? (perto o bastante para a conta valer; longe, assume que sim)</summary>
        public static bool Alcanca(Vector3 de, Vector3 p)
        {
            if ((de - p).sqrMagnitude > 160f * 160f) return true;
            if (!NavMesh.SamplePosition(de, out var a, 3f, NavMesh.AllAreas)) return true;
            if (!NavMesh.SamplePosition(p, out var b, 1.2f, NavMesh.AllAreas)) return false;
            var c = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, c) && c.status != NavMeshPathStatus.PathInvalid
                && (c.status == NavMeshPathStatus.PathComplete || (c.corners.Length > 0 && Vector3.Distance(c.corners[c.corners.Length - 1], b.position) < 1.5f));
        }

        /// <summary>O ponto pedido, se estiver livre e com caminho a partir de "de"; senão, o vago mais perto (até "ate" metros).</summary>
        public static Vector3 Vago(Vector3 p, float raio = 0.5f, Vector3? de = null, float ate = 16f)
        {
            if (Livre(p, raio) && (de == null || Alcanca(de.Value, p))) return p;
            bool dentro = Terreno.EhInterior(p);
            for (float r = 1.2f; r <= ate; r += 1.2f)
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + (int)(r / 1.2f) * 0.5f) * Mathf.PI / 6f;
                    var q = new Vector3(p.x + Mathf.Cos(a) * r, p.y, p.z + Mathf.Sin(a) * r);
                    if (!dentro) q.y = Terreno.Altura(q.x, q.z);
                    if (Livre(q, raio) && (de == null || Alcanca(de.Value, q))) return q;
                }
            return p;
        }

        /// <summary>De onde o herói está agora (para conferir se existe caminho).</summary>
        public static Vector3? DoHeroi => Dario.Atual ? Dario.Atual.transform.position : (Vector3?)null;
    }
}
