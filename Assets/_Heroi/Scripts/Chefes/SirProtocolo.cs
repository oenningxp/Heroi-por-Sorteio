using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// General 1 — Sir Protocolo, o burocrata (porte do SirProtocolo do brumavale.gd).
    /// Lança formulários e carimba o chão. De tempos em tempos começa um discurso: a barra de "convencimento" enche;
    /// se encher, o grupo desiste (todo mundo leva dano). Bater nele durante o discurso interrompe e abre a janela.
    /// </summary>
    public class SirProtocolo : Chefe
    {
        bool _discursando;
        float _convencimento;
        static readonly string[] FRASES =
        {
            "Conforme o regulamento de combate, artigo 4º...",
            "...e considerando o disposto no anexo B, parágrafo único...",
            "...fica o Herói notificado de que a sua derrota é obrigatória...",
            "...salvo disposição em contrário, que não há...",
        };

        protected override void Awake()
        {
            nome = "Sir Protocolo"; apelido = "O General que Exige Firma Reconhecida";
            vidaMax = 520f; danoBase = 12f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (_discursando)
            {
                Olhar(a.transform.position, dt);
                _convencimento += dt / (fase == 1 ? 5f : 4f);
                Hud.Atual?.BarraDiscurso("Discurso: " + FRASES[(int)t % FRASES.Length] + "   (ataque para interromper!)", _convencimento);
                if (_convencimento >= 1f) TerminarDiscurso(true);
                return Vector3.zero;
            }
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = dist > 5f ? AndarAte(a.transform.position, 3f, dt, 4f) : Vector3.zero;
            if (dist <= 5f) Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                float r = Random.value;
                if (r < 0.3f || (fase >= 2 && r < 0.45f)) ComecarDiscurso();
                else if (r < 0.7f)
                {
                    cd = 1.6f;
                    Acao("OverhandThrow", 1.2f);
                    for (int i = 0; i < 2 + fase; i++)
                        Arremesso(a.transform.position + new Vector3(Random.Range(-2.5f, 2.5f), 0, Random.Range(-2.5f, 2.5f)), danoBase, new Color(0.97f, 0.95f, 0.88f), 1.1f);
                    Grupo.Atual?.Falar("Sir Protocolo", "Preencha em três vias!");
                }
                else
                {
                    cd = 2.2f;
                    Acao("Sword_Heavy_A", 1f);
                    Vector3 dir = (a.transform.position - transform.position); dir.y = 0;
                    Area(transform.position + dir.normalized * 2.5f, 3.2f, 1.0f, danoBase * 1.4f, new Color(0.85f, 0.15f, 0.25f));
                }
            }
            return v;
        }

        void ComecarDiscurso()
        {
            _discursando = true; _convencimento = 0f;
            Acao("Idle_Talking_Loop");
            Grupo.Atual?.Falar("Sir Protocolo", "Permitam-me uma breve explanação de quarenta minutos...");
        }

        void TerminarDiscurso(bool convenceu)
        {
            _discursando = false;
            Hud.Atual?.BarraDiscurso(null, -1f);
            cd = 2.5f;
            Acao("Locomocao");
            if (convenceu)
            {
                Jogo.Aviso("O grupo foi convencido a desistir!");
                foreach (var v in Combate.Aliados())
                    if (v != null && v.Vivo) v.ReceberDano(danoBase * 1.5f, transform);
            }
            else
            {
                Grupo.Atual?.Falar("Sir Protocolo", "Interrompido?! Isso é extremamente irregular!");
                AbrirJanela(4.5f, "DESCONCENTRADO!");
            }
        }

        protected override void AoApanhar(float qtd, bool pesado)
        {
            if (_discursando && !Combate.DaIA) TerminarDiscurso(false);   // quem interrompe é o jogador: o grupo só assiste
        }
    }
}
