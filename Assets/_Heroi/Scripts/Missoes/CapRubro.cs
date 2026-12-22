using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Capítulo 9 — O baile sem sangue (Vale Rubro). Porte do rubro.gd.
    /// Na Unity acontece no reino das montanhas (região "picos"): o castelo da Condessa fica no alto.
    /// </summary>
    public class CapRubro : Capitulo
    {
        static readonly Vector3 VILA = V(0, 60), SALAO = V(0, -45);
        Conversavel _porteiro, _valsa, _governanta;

        public CapRubro() { cap = 9; regiaoId = "picos"; titulo = "O baile sem sangue"; origem = VILA; }

        protected override void Montar()
        {
            // o salão de baile: chão de mármore, paredes, lustres
            var piso = Caixa(new Vector3(34, 0.3f, 34), SALAO + V(0, 0.1f, 0), new Color(0.85f, 0.8f, 0.78f));
            piso.GetComponent<Renderer>().sharedMaterial = Texturado(new Color(1f, 0.94f, 0.95f), "xadrez", 4f, 0f);
            Material papel = Texturado(new Color(0.62f, 0.17f, 0.26f), "papel", 3f), lambri = Texturado(new Color(0.42f, 0.26f, 0.2f), "tabuas", 2.2f), friso = Liso(new Color(0.9f, 0.7f, 0.32f));
            void Parede(Vector3 tam, Vector3 g)
            {
                bool deitada = tam.x > tam.z;   // papel de parede em cima, lambri embaixo e frisos dourados
                Caixa(tam, g, Color.white).GetComponent<Renderer>().sharedMaterial = papel;
                void Faixa(float y, float alt, float esp, Material m)
                {
                    var f = Caixa(deitada ? new Vector3(tam.x, alt, tam.z + esp) : new Vector3(tam.x + esp, alt, tam.z), new Vector3(g.x, y, g.z), Color.white);
                    f.GetComponent<Renderer>().sharedMaterial = m; Object.Destroy(f.GetComponent<Collider>());
                }
                Faixa(0.95f, 1.7f, 0.16f, lambri); Faixa(1.86f, 0.14f, 0.3f, friso); Faixa(7.95f, 0.24f, 0.4f, friso);
            }
            foreach (float lado in new[] { -1f, 1f }) Parede(new Vector3(1, 8, 34), SALAO + V(17f * lado, 4, 0));
            Parede(new Vector3(34, 8, 1), SALAO + V(0, 4, -17));
            foreach (float lado in new[] { -1f, 1f }) Parede(new Vector3(13, 8, 1), SALAO + V(10.5f * lado, 4, 17));
            Vector3 No(float x, float y, float z) => Chao(SALAO + V(x, 0, z)) + Vector3.up * y;
            // colunas, vitrais, estandartes e candelabros
            foreach (float lado in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -13f, -4.4f, 4.4f, 13f }) Solido(Modelo("ColunaPalacio", No(-15.2f * lado, 0.25f, z), 0f, new Vector3(0.95f, 1.08f, 0.95f)), 0.6f, 7f);
                foreach (float z in new[] { -8.7f, 0f, 8.7f }) Aceso(Modelo("Vitral", No(-16.42f * lado, 1.95f, z), 90f * lado, Vector3.one * 1.25f));
                Tingir(Modelo("Estandarte", No(-7.6f * lado, 2.6f, -16.42f), 0f, Vector3.one * 1.15f), new Color(0.75f, 0.2f, 0.3f));
                Solido(Modelo("Candelabro", No(-4.6f * lado, 0.25f, -15.4f), 20f * lado, Vector3.one * 1.3f), 0.3f, 2f);
                Solido(Modelo("Candelabro", No(-12.6f * lado, 0.25f, 15.2f), 60f * lado, Vector3.one * 1.3f), 0.3f, 2f);
            }
            Aceso(Modelo("Vitral", No(0, 2.0f, -16.42f), 0f, Vector3.one * 1.45f));
            // por fora: pedra, ameias, torres nos cantos e uma laje (por dentro, forro de tábuas)
            Material pedra = Texturado(new Color(0.46f, 0.4f, 0.47f), "blocos", 4.2f), forro = Texturado(new Color(0.34f, 0.2f, 0.16f), "tabuas", 3f, 0f);
            void Enfeite(Vector3 tam, Vector3 g, Material m) { var o = Caixa(tam, g, Color.white); o.GetComponent<Renderer>().sharedMaterial = m; Object.Destroy(o.GetComponent<Collider>()); var ob = o.GetComponent<UnityEngine.AI.NavMeshObstacle>(); if (ob) Object.Destroy(ob); }
            foreach (float lado in new[] { -1f, 1f })
            {
                Enfeite(new Vector3(0.7f, 9f, 36.2f), SALAO + V(17.85f * lado, 4.4f, 0), pedra);
                Enfeite(new Vector3(13.6f, 9f, 0.7f), SALAO + V(10.9f * lado, 4.4f, 17.85f), pedra);
            }
            Enfeite(new Vector3(36.4f, 9f, 0.7f), SALAO + V(0, 4.4f, -17.85f), pedra);
            Enfeite(new Vector3(8.2f, 1.9f, 1.7f), SALAO + V(0, 7.95f, 17.35f), pedra);   // verga da porta
            Enfeite(new Vector3(36f, 0.4f, 36f), SALAO + V(0, 8.3f, 0), pedra); Enfeite(new Vector3(34f, 0.1f, 34f), SALAO + V(0, 8.06f, 0), forro);
            for (int i = 0; i < 13; i++)
                foreach (float lado in new[] { -1f, 1f })
                {
                    float p = -15.6f + i * 2.6f;
                    Enfeite(new Vector3(1.3f, 1.1f, 0.7f), SALAO + V(p, 9.4f, 17.85f * lado), pedra); Enfeite(new Vector3(0.7f, 1.1f, 1.3f), SALAO + V(17.85f * lado, 9.4f, p), pedra);
                }
            foreach (float x in new[] { -18.7f, 18.7f }) foreach (float z in new[] { -18.7f, 18.7f }) Solido(Modelo("TorreCastelo", Chao(SALAO + V(x, 0, z)), x + z, Vector3.one * 0.85f), 2.6f, 11f);
            foreach (float x in new[] { -5.6f, 5.6f })
            {
                Tingir(Modelo("Estandarte", Chao(SALAO + V(x, 0, 18.25f)) + Vector3.up * 3.4f, 0f, Vector3.one * 1.5f), new Color(0.75f, 0.2f, 0.3f));
                FogoVivo.Novo(raiz, Chao(SALAO + V(x * 0.82f, 0, 18.7f)) + Vector3.up * 2.4f, 0.8f, 9f, 2f);
            }
            // vigas que seguram os lustres
            foreach (float z in new[] { -8f, 8f }) Object.Destroy(Caixa(new Vector3(33f, 0.45f, 0.4f), SALAO + V(0, 7.9f, z), new Color(0.4f, 0.26f, 0.18f)).GetComponent<Collider>());
            foreach (float x in new[] { -8f, 8f }) foreach (float z in new[] { -8f, 8f })
                {
                    Luz(SALAO + V(x, 5.4f, z), new Color(1f, 0.75f, 0.55f), 2.4f, 15f);
                    if (Modelo("Lustre", No(x, 7.75f, z), x * z, Vector3.one * 1.9f)) continue;
                    var l = Cilindro(0.9f, 0.8f, SALAO + V(x, 7f, z), Color.white, false);
                    l.GetComponent<Renderer>().sharedMaterial = Efeitos.MaterialBrilho(new Color(1f, 0.85f, 0.55f));
                }
            NomeLugar("Salão da Condessa", SALAO, 16f);

            _porteiro = Npc("Mordomo Sombrio", SALAO + V(0, 20), 0f);
            _valsa = Npc("Mestre de Valsa", VILA + V(7, -4), -Mathf.PI / 2f);
            _governanta = Npc("Governanta Rosa", VILA + V(-7, -4), Mathf.PI / 2f);
            Secundaria(_valsa, "valsa", "Concurso de valsa", "Fale com o Mestre de Valsa para dançar", new[]
            {
                L("Mestre de Valsa", "Concurso de valsa! Um, dois, três... e ninguém pisa no pé de ninguém.", "VAL_C9_001"),
                L("Celestina", "Danço com o Herói. Por dez moedas.", "CEL_C9_001"),
                L("Dario", "VOCÊ me cobra pra dançar COMIGO?", "DAR_C9_001"),
            }, Valsa);
            Secundaria(_governanta, "servos", "Os servos enfeitiçados", "Desperte os 4 servos enfeitiçados pelo vale", new[]
            {
                L("Governanta Rosa", "Os criados do vale foram enfeitiçados pela Condessa. Andam como sonâmbulos.", "ROS_C9_001"),
                L("Hilda", "Sonâmbulos! Meus colegas de profissão.", "HIL_C9_001"),
            }, Servos);
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            if (Falta("convite"))
            {
                Principal("Entre no vale sob a neblina vermelha", VILA);
                yield return Falar(
                    L("Dario", "Vale Rubro. Neblina vermelha, árvores mortas, morcegos. Aconchegante.", "DAR_C9_002"),
                    L("Celestina", "Que lugar sinistro. Os preços aqui devem ser ótimos.", "CEL_C9_002"));
                yield return IrAte(VILA + V(0, 16), "Entre no vale sob a neblina", 10f);
                yield return Derrotar(Bando(new[] { "morcego_rubro", "servo", "morcego_rubro" }, 4, VILA + V(0, 26), 7f), "Criaturas da neblina!");
                yield return Falar(
                    L("", "Uma carta lacrada cai do céu, trazida por um morcego de gravata."),
                    L("Dario", "\"A Condessa Valéria convida o Herói Oficial para o Grande Baile. Traje elegante.\"", "DAR_C9_003"),
                    L("Dario", "Esse papel... tem a mesma marca d'água dos convites reais de Pedraluz. Mesma gráfica.", "DAR_C9_004"),
                    L("Lira", "(só sons, fazendo uma coroa, um ponto de interrogação e um X) Hm. HM.", "LIR_C9_001"));
                Pista(9);
                Marcar("convite");
            }
            if (Falta("pistas"))
            {
                yield return FalarCom(_porteiro, "Entregue o convite ao Mordomo, na porta do salão");
                yield return Falar(
                    L("Mordomo Sombrio", "Convite... em ordem. Traje... (olha a Hilda de armadura) ...aceitável.", "MOR_C9_001"),
                    L("Mordomo Sombrio", "Lembrem: é proibido sangrar no salão. A Condessa é muito... sensível.", "MOR_C9_002"));
                yield return Coletar(new[] { SALAO + V(-12, -12), SALAO + V(12, -10), SALAO + V(0, -14) }, "pista", "Investigue o salão (3 pistas)", new Color(1f, 0.6f, 0.6f));
                yield return Falar(
                    L("Dario", "Um diário: \"Hoje alguém cortou o dedo no jantar. Desmaiei de novo. Ninguém pode saber.\"", "DAR_C9_005"),
                    L("Dario", "Garrafas de suco de tomate escondidas. E um frasco de sais pra desmaio.", "DAR_C9_006"),
                    L("Dario", "A vampira mais temida do exército desmaia quando vê sangue!", "DAR_C9_007"),
                    L("Hilda", "(com um brilho estranho nos olhos) Sangue, é? Eu tenho bastante.", "HIL_C9_002"));
                Marcar("pistas");
            }
            else yield return IrAte(SALAO, "Volte ao salão da Condessa", 9f);
            yield return LutaCondessa();
            yield return FimCapitulo();
        }

        IEnumerator LutaCondessa()
        {
            var v = General<CondessaValeria>("condessavaleria", SALAO + V(0, -8));
            yield return Falar(
                L("Condessa Valéria", "Herói Oficial. Que prazer. Que pescoço. Vamos dançar a última valsa da sua vida?", "VLR_C9_001"),
                L("Dario", "Prefiro não.", "DAR_C9_008"),
                L("Condessa Valéria", "Ninguém prefere.", "VLR_C9_002"),
                L("", "A Condessa é rápida e letal. Mas quando a Hilda se machuca perto dela, ela DESMAIA: atraia a Condessa para perto da Hilda!"));
            host.StartCoroutine(HildaSangra(v));
            yield return LutarChefe(v, "Derrote a Condessa (leve ela até a Hilda)");
            yield return Falar(
                L("Condessa Valéria", "(acordando, tonta) Ai... o tapete... tinha uma gota... no tapete...", "VLR_C9_003"),
                L("Condessa Valéria", "Tá bom, eu me rendo. Mas ninguém conta pro exército que eu desmaio. Tenho uma reputação.", "VLR_C9_004"),
                L("Hilda", "(cheia de curativos, radiante) Esse foi o MELHOR dia da minha vida.", "HIL_C9_003"),
                L("Celestina", "Cada curativo foi uma moeda. Foram quarenta e dois curativos.", "CEL_C9_003"));
            if (v) Object.Destroy(v.gameObject);
        }

        /// <summary>Momento do grupo: a Hilda se machuca de propósito de tempos em tempos (masoquista).</summary>
        IEnumerator HildaSangra(CondessaValeria v)
        {
            bool primeira = true;
            while (v && v.Vivo)
            {
                yield return new WaitForSeconds(9f);
                if (!v || !v.Vivo) yield break;
                var h = Troca.CorpoDe(Quem.Hilda);
                if (h == null) continue;
                Hud.Atual?.Numero(h.position + Vector3.up * 2.4f, "*corte*", new Color(1f, 0.2f, 0.25f), true);
                Efeitos.Faisca(h.position + Vector3.up * 1.2f, false);
                if (primeira) { primeira = false; Rapida("Hilda", "Ui! Me cortei! De propósito! Que delícia!"); }
                else { string[] f = { "Mais um cortezinho...", "Ai! Isso! Mais forte!", "Olha, Condessa, sangue!" }; Rapida("Hilda", f[Random.Range(0, f.Length)]); }
                v.VerSangue(h.position);
            }
        }

        IEnumerator Valsa()
        {
            yield return MinigameTempo("CONCURSO DE VALSA", 6, 4, 0.8f);
            if (Ganhou)
            {
                yield return Falar(
                    L("Mestre de Valsa", "Um, dois, três, perfeito! O casal vencedor!", "VAL_C9_002"),
                    L("Celestina", "Dez moedas. O prêmio é meu, o esforço foi seu.", "CEL_C9_004"));
                ConcluirSecundaria("valsa", 130, 60);
            }
            else
            {
                yield return Falar(L("Mestre de Valsa", "Vocês pisaram em todos os pés do salão. Tentem de novo.", "VAL_C9_003"));
                DesistirSecundaria("valsa");
            }
        }

        IEnumerator Servos()
        {
            var lugares = new[] { V(-40, 30), V(40, 25), V(-35, -10), V(45, -20) };
            string[] falas = { "...Onde eu tô? Que roupa é essa?", "Eu sonhei que era um mordomo. Ah, eu SOU um mordomo.", "Obrigado! Eu tava limpando o mesmo prato há três semanas.", "Livre! Vou tirar férias!" };
            var servos = new List<Conversavel>();
            foreach (var p in lugares) servos.Add(Npc("Servo sonâmbulo", p, Random.value * 6.28f));
            for (int i = 0; i < servos.Count; i++)
            {
                var s = servos[i];
                yield return FalarCom(s, $"Desperte os servos enfeitiçados ({i}/4)");
                var l = new List<Inimigo>();
                for (int k = 0; k < 2; k++) { var e = InimigoMundo(host.PrefabInimigo("morcego_rubro"), s.transform.position + new Vector3(Random.Range(-3f, 3f), 0.5f, -4f)); if (e) l.Add(e); }
                yield return Derrotar(l, "Espante os morcegos do servo");
                Rapida("Servo sonâmbulo", falas[i]);
                if (s) Object.Destroy(s.gameObject);
            }
            yield return FalarCom(_governanta, "Volte à Governanta Rosa");
            yield return Falar(L("Governanta Rosa", "Todos acordados! O vale agradece, Herói.", "ROS_C9_002"));
            ConcluirSecundaria("servos", 140, 70);
        }
    }

    /// <summary>
    /// General 9 — Condessa Valéria: rápida, avança como um raio e corta. Quando alguém sangra perto dela (a Hilda),
    /// desmaia: janela de dano longa.
    /// </summary>
    public class CondessaValeria : Chefe
    {
        float _desmaiada, _investindo;
        Vector3 _dir;

        protected override void Awake()
        {
            nome = "Condessa Valéria"; apelido = "A Vampira que Desmaia com Sangue";
            vidaMax = 900f; danoBase = 24f; multFora = 0.25f; multDentro = 2f;
            base.Awake();
        }

        public void VerSangue(Vector3 onde)
        {
            if (Vector3.Distance(transform.position, onde) < 9f && _desmaiada <= 0f)
            {
                _desmaiada = 5.5f;
                string[] f = { "Sangue... no meu salão... (desmaia)", "Ai, não, não olha, não olha... (desmaia)", "Que horror! Que lindo! Que horr— (desmaia)" };
                Grupo.Atual?.Falar("Condessa Valéria", f[Random.Range(0, f.Length)]);
                if (modelo) modelo.localRotation = Quaternion.Euler(-80f, 0, 0);
                AbrirJanela(5.5f, "DESMAIOU!");
            }
            else Hud.Atual?.Numero(transform.position + Vector3.up * 3f, "Longe demais pra ver...", new Color(0.9f, 0.8f, 0.85f), false);
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            if (_desmaiada > 0f)
            {
                _desmaiada -= dt;
                if (_desmaiada <= 0f && modelo) modelo.localRotation = Quaternion.identity;
                return Vector3.zero;
            }
            if (_investindo > 0f)
            {
                _investindo -= dt;
                if (Vector3.Distance(a.transform.position, transform.position) < 1.6f) { a.ReceberDano(danoBase, transform); _investindo = 0f; }
                return _dir * 16f;
            }
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = AndarAte(a.transform.position, 5f + fase * 0.6f, dt, 2.2f);
            if (cd <= 0f)
            {
                if (dist > 5f || Random.value < 0.4f)
                {
                    cd = 1.6f;
                    _dir = a.transform.position - transform.position; _dir.y = 0; _dir = _dir.normalized;
                    Area(transform.position + _dir * 6f, 1.6f, 0.45f, danoBase * 0.6f, new Color(0.7f, 0.05f, 0.15f));
                    _investindo = 0.5f;
                }
                else
                {
                    cd = 1.2f;
                    Acao("Sword_Heavy_A", 1.3f);
                    var d = a.transform.position - transform.position; d.y = 0;
                    Area(transform.position + d.normalized * 1.8f, 2.4f, 0.5f, danoBase, new Color(0.7f, 0.05f, 0.15f));
                }
            }
            return v;
        }
    }
}
