using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Câmera das conversas: enquadra quem está falando por cima do ombro de quem ouve, sempre do mesmo lado do eixo
    /// (plano e contraplano, como no cinema), e devolve a câmera do jogador quando o diálogo fecha.
    /// Se não houver um lugar livre para a câmera (parede, alguém na frente), fica a câmera normal.
    /// </summary>
    public class CameraConversa
    {
        const float FOV = 36f;

        float _k;                       // 0 = câmera do jogador, 1 = câmera da conversa
        bool _tem;
        Vector3 _pos, _olho;
        Fala _fala;
        Transform _outro;               // último interlocutor do herói nesta conversa
        float _t;

        /// <summary>Mistura a câmera da conversa por cima da câmera do jogador.</summary>
        public void Aplicar(ref Vector3 pos, ref Quaternion rot, ref float fov, float dt, LayerMask parede)
        {
            var dl = Dialogo.Atual; var d = Dario.Atual;
            bool aberto = dl && dl.Aberto && d && !Hud.NaTelaInicial;
            if (aberto && dl.FalaAtual != null && dl.FalaAtual != _fala) { _fala = dl.FalaAtual; Enquadrar(_fala, d, parede); }
            _k = Mathf.MoveTowards(_k, aberto && _tem ? 1f : 0f, dt * (aberto ? 2.4f : 3f));
            if (!aberto) { _fala = null; if (_k <= 0f) { _tem = false; _outro = null; } }
            VirarQuemFala(aberto, d, dt);
            TirarDaFrente(aberto && _tem && _k > 0.35f);
            if (_k <= 0f) return;
            _t += dt;
            float e = _k * _k * (3f - 2f * _k);
            // a câmera respira um pouco, para o quadro não ficar congelado
            Vector3 p = _pos + new Vector3(Mathf.Sin(_t * 0.5f) * 0.03f, Mathf.Sin(_t * 0.37f) * 0.02f, Mathf.Cos(_t * 0.43f) * 0.03f);
            // quem fala saiu do lugar (um chefe caindo derrotado, por exemplo): a câmera acompanha
            if (_falante && aberto)
            {
                Medir(_falante, out Vector3 agora, out _);
                var foi = agora - _alvoCabeca; if (foi.magnitude < 0.25f) foi = Vector3.zero;
                _desvio = Vector3.Lerp(_desvio, foi, 1f - Mathf.Exp(-4f * dt));
            }
            p += new Vector3(_desvio.x, 0f, _desvio.z) * 0.6f;
            pos = Vector3.Lerp(pos, p, e);
            rot = Quaternion.Slerp(rot, Quaternion.LookRotation(_olho + _desvio - p), e);
            fov = Mathf.Lerp(fov, FOV, e);
        }

        /// <summary>Morador ou chefe de pé que fala com o herói vira para ele (o Mestre Bordão discursava de costas). Quem está sentado, atrás do guichê ou caído fica como está.</summary>
        void VirarQuemFala(bool aberto, Dario d, float dt)
        {
            if (!aberto || !_vira) return;
            Vector3 v = d.transform.position - _vira.position; v.y = 0f;
            if (v.sqrMagnitude < 0.04f || v.sqrMagnitude > 400f) return;
            _vira.rotation = Quaternion.Slerp(_vira.rotation, Quaternion.LookRotation(v), 1f - Mathf.Exp(-7f * dt));
        }
        Transform _vira;

        /// <summary>Quem do grupo entrar entre a câmera e quem fala some da imagem até sair da frente.</summary>
        void TirarDaFrente(bool sim)
        {
            for (int i = 0; i < 4; i++)
            {
                var c = Troca.CorpoIA((Quem)i); if (!c) continue;
                bool some = false;
                if (sim && c.modelo != _falante && c.modelo != _outro)
                {
                    Vector3 a = c.transform.position + Vector3.up * 1.1f - _pos, v = _alvoCabeca - _pos;
                    float k = Mathf.Clamp01(Vector3.Dot(a, v) / Mathf.Max(0.01f, v.sqrMagnitude)); a.y *= 0.5f;
                    some = new Vector2(a.x, a.z).magnitude < 1f || (k < 0.93f && (a - v * k).magnitude < 0.5f);
                }
                c.Sumir(some);
            }
        }
        Transform _falante; Vector3 _alvoCabeca, _desvio;

        void Enquadrar(Fala f, Dario d, LayerMask parede)
        {
            Transform heroi = d.modelo ? d.modelo : d.transform;
            Transform quem = Achar(f.quem, d, heroi);
            if (!quem) return;                                  // narrador ou voz de longe: mantém o quadro
            bool ehHeroi = quem == heroi;
            if (!ehHeroi) { _outro = quem; d.OlharPara(quem.position); }
            var ch = ehHeroi ? null : quem.GetComponentInParent<Chefe>(); var cv = ehHeroi ? null : quem.GetComponentInParent<Conversavel>();
            _vira = ch && ch.Vivo ? ch.transform : cv && cv.girar && !quem.GetComponentInParent<Companheira>() ? cv.transform : null;
            // o grupo inteiro olha para quem fala; quem fala olha para o herói
            for (int i = 0; i < 4; i++) { var c = Troca.CorpoIA((Quem)i); if (c) c.PrestarAtencao(c.modelo == quem ? heroi : quem); }
            if (!ehHeroi) { var solto = quem.GetComponentInParent<Companheira>(); if (solto) solto.PrestarAtencao(heroi); }

            Medir(quem, out Vector3 cabeca, out float alt);
            _falante = quem; _alvoCabeca = cabeca; _desvio = Vector3.zero;
            Transform ouve = ehHeroi ? _outro : heroi;
            Vector3 eixo = ouve ? ouve.position - quem.position : quem.forward * 2f; eixo.y = 0f;
            float dist = eixo.magnitude;
            if (dist < 0.4f) { eixo = quem.forward; eixo.y = 0f; dist = 1.6f; }
            eixo.Normalize();
            if (dist > 12f) dist = 3f;
            // o lado sai sempre do herói para o outro: plano e contraplano ficam do mesmo lado do eixo
            Vector3 lado = Vector3.Cross(Vector3.up, ehHeroi ? eixo : -eixo);
            float esc = Mathf.Clamp(alt / 1.65f, 0.8f, 3.2f), perto = 2f * esc, ombro = dist < 3.3f ? Mathf.Max(perto, dist + 0.85f) : 3.1f * esc;   // longe demais para o ombro: plano médio só de quem fala

            // derrotado no chão: a câmera olha de cima, não pelos pés
            bool deitado = cabeca.y - quem.position.y < 0.7f * esc && alt < 1.1f;
            float sobe = deitado ? 1.15f : 0f; if (deitado) { ombro = 2.1f; perto = 1.9f; }

            var tentativas = new[]
            {
                new Vector3(ombro, 0.78f, 0.10f), new Vector3(ombro, -0.78f, 0.10f), new Vector3(perto, 1.0f, 0.05f), new Vector3(perto, -1.0f, 0.05f),
                new Vector3(perto * 0.8f, 1.5f, 0.12f), new Vector3(perto * 0.8f, -1.5f, 0.12f), new Vector3(ombro * 1.15f, 1.5f, 0.55f), new Vector3(ombro * 1.15f, -1.5f, 0.55f),
            };
            // segunda volta: aceita uma grade ou balcão logo na frente de quem fala (o guichê do cartório)
            foreach (float perdoa in new[] { 0f, 1.5f })
                foreach (var t in tentativas)
                {
                    Vector3 p = cabeca + eixo * t.x + lado * t.y * esc + Vector3.up * (t.z * esc + sobe);
                    if (!Livre(cabeca, p, quem, perdoa, parede)) continue;
                    _pos = p; _tem = true;
                    _olho = cabeca - lado * Mathf.Sign(t.y) * 0.26f * esc - Vector3.up * 0.13f * esc;   // quem fala fica no terço de fora, com espaço para quem ouve
                    return;
                }
            _tem = false;
        }

        /// <summary>Quem é o dono desta fala, por perto do herói.</summary>
        static Transform Achar(string nome, Dario d, Transform heroi)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            for (int i = 0; i < Troca.NOMES.Length; i++)
            {
                if (Troca.NOMES[i] != nome) continue;
                var q = (Quem)i;
                if (q == Troca.Ativo) return heroi;
                var c = Troca.CorpoIA(q);
                if (c) return Perto(c.transform, d, 22f) ? (c.modelo ? c.modelo : c.transform) : null;
                // ainda não entrou no grupo (cena de apresentação): o corpo pode estar solto no mundo
                if (i > 0 && Grupo.Atual) { var r = Grupo.Atual.Referencia(nome); if (r && r.gameObject.activeInHierarchy && Perto(r.transform, d, 22f)) return r.modelo ? r.modelo : r.transform; }
                return i == 0 ? heroi : null;
            }
            Transform melhor = null; float md = 26f;
            foreach (var c in Object.FindObjectsByType<Conversavel>())
                if (c.nome == nome) { float x = Vector3.Distance(c.transform.position, d.transform.position); if (x < md) { md = x; melhor = c.transform; } }
            if (melhor) return melhor;
            foreach (var a in Object.FindObjectsByType<Chefe>())
                if (a.nome == nome) { float x = Vector3.Distance(a.transform.position, d.transform.position); if (x < md) { md = x; melhor = a.transform; } }
            return melhor;
        }

        static bool Perto(Transform t, Dario d, float raio) => Vector3.Distance(t.position, d.transform.position) < raio;

        /// <summary>Onde fica a cabeça e qual a altura (osso da cabeça nos humanoides; caixa do modelo nos outros).</summary>
        static void Medir(Transform t, out Vector3 cabeca, out float alt)
        {
            var an = t.GetComponentInChildren<Animator>();
            var osso = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (osso) { cabeca = osso.position + Vector3.up * 0.08f; alt = Mathf.Max(0.8f, cabeca.y - t.position.y + 0.12f); return; }
            var b = new Bounds(t.position + Vector3.up, Vector3.one); bool tem = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            alt = Mathf.Clamp(b.size.y, 0.8f, 8f);
            cabeca = new Vector3(t.position.x, b.min.y + alt * 0.86f, t.position.z);
        }

        static readonly List<Transform> _gente = new();
        static bool Livre(Vector3 cabeca, Vector3 p, Transform quem, float perdoa, LayerMask parede)
        {
            if (!Terreno.EhInterior(p) && p.y < Terreno.Altura(p.x, p.z) + 0.35f) return false;
            Vector3 v = p - cabeca; float len = v.magnitude;
            if (perdoa > 0f && len > perdoa + 0.6f) { cabeca += v / len * perdoa; v = p - cabeca; len = v.magnitude; }
            foreach (var h in Physics.SphereCastAll(cabeca, 0.16f, v / len, len, parede, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(quem) && !quem.IsChildOf(h.transform) && h.distance > 0f) return false;
            if (Physics.CheckSphere(p, 0.2f, parede, QueryTriggerInteraction.Ignore)) return false;
            // a espada do herói (ele a segura de lado) não pode ficar na frente da lente
            var esp = Dario.Atual && Dario.Atual.espada ? Dario.Atual.espada.GetComponentInChildren<Renderer>() : null;
            if (esp && esp.enabled) { var cx = esp.bounds; cx.Expand(0.2f); if (cx.Contains(p) || (cx.IntersectRay(new Ray(p, -v.normalized), out float x) && x < 1.4f)) return false; }
            // ninguém tapando quem fala
            _gente.Clear();
            for (int i = 0; i < 4; i++) { var c = Troca.CorpoDe((Quem)i); if (c) _gente.Add(c); }
            foreach (var g in _gente)
            {
                if (g == quem || quem.IsChildOf(g) || g.IsChildOf(quem)) continue;
                Vector3 a = g.position + Vector3.up * 1.2f - cabeca; a.y = 0; Vector3 h = v; h.y = 0;
                float k = Mathf.Clamp01(Vector3.Dot(a, h) / Mathf.Max(0.01f, h.sqrMagnitude));
                if (k > 0.05f && (a - h * k).magnitude < 0.36f) return false;
            }
            return true;
        }
    }
}
