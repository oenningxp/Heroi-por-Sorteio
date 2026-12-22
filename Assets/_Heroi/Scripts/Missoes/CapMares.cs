using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Capítulo 3 — Mar de enjoo (Marés de Coral). Porte do mares.gd.
    /// Na Unity o mar fica a leste do reino (Terreno.MAR_X): o cais sai da praia e os navios ficam na água.
    /// </summary>
    public class CapMares : Capitulo
    {
        static readonly Vector3 VILA = V(0, 30), ILHOTA = V(-72, -8);
        Vector3 _cais, _navioGrupo, _navioAlmirante, _praia;   // mundo
        Conversavel _capitao, _armador, _pescadora;
        const float CONVES = 0.55f;

        public CapMares() { cap = 3; regiaoId = "mares"; titulo = "Mar de enjoo"; origem = VILA; }

        protected override void Montar()
        {
            float zc = R.centro.z;
            float xCais = Terreno.MAR_X - 6f;
            _cais = new Vector3(xCais, Mathf.Max(Terreno.Altura(xCais, zc), CONVES), zc);
            _navioGrupo = new Vector3(Terreno.MAR_X + 130f, CONVES, zc - 70f);
            _navioAlmirante = new Vector3(Terreno.MAR_X + 150f, CONVES, zc + 80f);
            float xp = Terreno.MAR_X - 30f;
            _praia = new Vector3(xp, Terreno.Altura(xp, zc + 150f), zc + 150f);

            // cais de madeira entrando no mar
            var cais = Plataforma("Cais", _cais + Vector3.right * 14f, new Vector3(34f, 1f, 4.5f), new Color(0.55f, 0.4f, 0.25f));
            foreach (float lado in new[] { -1f, 1f })
            {
                var g = Peca(PrimitiveType.Cube, cais, new Vector3(0, 0.5f, lado * 2.35f), new Vector3(34f, 0.9f, 0.2f), new Color(0.45f, 0.32f, 0.2f), true);
            }
            foreach (float lado in new[] { -2.1f, 2.1f }) for (int i = 0; i < 8; i++) Peca(PrimitiveType.Cylinder, cais, new Vector3(-15f + i * 4.3f, -1.6f, lado), new Vector3(0.35f, 1.6f, 0.35f), new Color(0.4f, 0.3f, 0.2f));
            var tabuas = Texturado(new Color(0.72f, 0.55f, 0.37f), "tabuas", 2.2f); foreach (var r in cais.GetComponentsInChildren<Renderer>()) r.sharedMaterial = tabuas;
            for (float x = -18f; x <= 6f; x += 1.2f) Grama.Clareira(cais.position + new Vector3(x, 0, 0), 3f);   // a grama da praia atravessava o piso
            CameraHeroi.Cercas.Clear();
            Navegavel(cais);
            var lugarCais = new GameObject("Lugar Cais").AddComponent<Lugar>(); lugarCais.transform.SetParent(raiz); lugarCais.transform.position = _cais; lugarCais.nome = "Cais do Porto"; lugarCais.raio = 12f;
            Navio(_navioGrupo, new Color(0.55f, 0.4f, 0.25f), "Lambari");
            Navio(_navioAlmirante, new Color(0.28f, 0.18f, 0.25f), "Vômito Negro");
            var ilhota = Cilindro(11f, 0.2f, ILHOTA + V(0, 0.05f, 0), new Color(0.9f, 0.85f, 0.65f), false);

            _capitao = Npc("Capitão do Porto", VILA + V(0, -12), Mathf.PI);
            _armador = Npc("Armador Quilha", VILA + V(10, -14), -Mathf.PI / 2f);
            var pPesc = _cais + new Vector3(-6f, 0, 4f); pPesc.y = Terreno.Altura(pPesc.x, pPesc.z);
            _pescadora = Npc("Pescadora Maré", VILA, Mathf.PI / 2f);
            _pescadora.transform.position = pPesc;

            Secundaria(_pescadora, "pesca", "Torneio de pesca", "Fale com a Pescadora Maré no cais para pescar", new[]
            {
                L("Pescadora Maré", "Torneio de pesca do porto! Quem pescar três peixes antes de eu terminar a cantiga, ganha.", "MAR_C3_001"),
                L("Hilda", "Pescar é dormir com uma vara na mão. Sou ótima nisso.", "HIL_C3_001"),
            }, Pesca);
            Secundaria(_capitao, "marinheiros", "Marinheiros na ilhota", "Resgate os 3 marinheiros na praia a leste", new[]
            {
                L("Capitão do Porto", "Três marinheiros meus estão presos na ilhota leste, cercados de caranguejos gigantes.", "CAP_C3_001"),
                L("Celestina", "Resgate com seguro? Doze moedas por marinheiro.", "CEL_C3_001"),
            }, Marinheiros);
        }

        /// <summary>Convés de navio na água (chão, bordas, mastro e vela) com navmesh para o grupo.</summary>
        void Navio(Vector3 centro, Color cor, string nome)
        {
            var n = Plataforma("Navio " + nome, centro, new Vector3(14f, 1f, 26f), cor);
            var borda = cor * 0.8f; borda.a = 1f;
            foreach (float lado in new[] { -1f, 1f }) Peca(PrimitiveType.Cube, n, new Vector3(7f * lado, 0.6f, 0), new Vector3(0.4f, 1.2f, 26f), borda, true);
            foreach (float z in new[] { -13f, 13f }) Peca(PrimitiveType.Cube, n, new Vector3(0, 0.6f, z), new Vector3(14f, 1.2f, 0.4f), borda, true);
            Peca(PrimitiveType.Cube, n, new Vector3(0, -1.2f, 0), new Vector3(12f, 2f, 24f), borda);   // casco
            Peca(PrimitiveType.Cylinder, n, new Vector3(0, 7f, -2f), new Vector3(0.6f, 7f, 0.6f), new Color(0.45f, 0.32f, 0.2f));
            Peca(PrimitiveType.Cube, n, new Vector3(0, 9f, -2.2f), new Vector3(9f, 7f, 0.1f), new Color(0.95f, 0.93f, 0.85f));
            Navegavel(n);
            CameraHeroi.Cercas.Add(new Bounds(centro + Vector3.up * 6f, new Vector3(12.6f, 14f, 24.4f)));
            var modelo = Modelo(nome == "Lambari" ? "NavioLambari" : "NavioAlmirante", n.position, 0f, n.gameObject);
            if (modelo) modelo.transform.SetParent(n, true);
            var l = new GameObject("Lugar " + nome).AddComponent<Lugar>(); l.transform.SetParent(n, false); l.nome = nome; l.raio = 14f;
        }

        public override IEnumerator Historia()
        {
            yield return TituloCapitulo();
            int perdeu = 40;
            if (Falta("barco"))
            {
                Principal("Chegue ao porto das Marés de Coral", VILA);
                yield return FalarCom(_capitao, "Fale com o Capitão do Porto");
                yield return Falar(
                    L("Capitão do Porto", "Ninguém sai, ninguém entra. Os navios do Almirante Maresia cercaram a baía.", "CAP_C3_002"),
                    L("Dario", "E se a gente for até o navio dele?", "DAR_C3_001"),
                    L("Capitão do Porto", "Precisa de barco. O Armador Quilha tem um. Mas ele é... difícil de negociar.", "CAP_C3_003"),
                    L("Celestina", "Difícil de negociar? Deixa comigo.", "CEL_C3_002"));
                yield return FalarCom(_armador, "Consiga um barco com o Armador Quilha");
                perdeu = Mathf.Min(40, Jogo.Moedas);
                yield return Falar(
                    L("Armador Quilha", "O Lambari? Barco bom. Oitenta moedas.", "QUI_C3_001"),
                    L("Celestina", "Oitenta? Ofereço vinte e uma bênção.", "CEL_C3_003"),
                    L("Armador Quilha", "Setenta.", "QUI_C3_002"),
                    L("Celestina", "Vinte e cinco e eu rezo pelo seu barco.", "CEL_C3_004"),
                    L("Armador Quilha", "Fechado em quarenta, e você para de rezar.", "QUI_C3_003"),
                    L("Celestina", "Ótimo! Pago com a bolsa do grupo... que... onde está a bolsa do grupo?", "CEL_C3_005"),
                    L("Dario", "Você estava segurando.", "DAR_C3_002"),
                    L("Celestina", "Caiu no mar. Mas o negócio está fechado! Pagamos com o que sobrou.", "CEL_C3_006"));
                Jogo.GastarMoedas(perdeu);
                Marcar("barco");
            }
            if (Falta("cais"))
            {
                yield return IrAteMundo(_cais, "Vá até o cais (oeste, na praia)", 8f);
                var piratas = new List<Inimigo>();
                foreach (var t in new[] { "pirata", "caranguejo", "pirata", "caranguejo" })
                {
                    var p = _cais + new Vector3(-10f + Random.Range(-4f, 4f), 0, Random.Range(-6f, 6f)); p.y = Terreno.Altura(p.x, p.z) + 0.4f;
                    var e = InimigoMundo(host.PrefabInimigo(t), p); if (e) piratas.Add(e);
                }
                yield return Derrotar(piratas, "Piratas no cais! Defenda o barco");
                yield return Falar(
                    L("Dario", "Olha só: uma bolsa boiando aqui no cais. Que sorte.", "DAR_C3_003"),
                    L("Celestina", "ESSA É A BOLSA DO GRUPO!", "CEL_C3_007"),
                    L("Dario", "Era. Agora é a bolsa que eu achei.", "DAR_C3_004"));
                Jogo.GanharMoedas(perdeu / 2);
                Marcar("cais");
            }
            if (Falta("travessia"))
            {
                yield return IrAteMundo(_cais + Vector3.right * 28f, "Embarque no Lambari (ponta do cais)", 4f);
                yield return Travessia();
                Marcar("travessia");
            }
            else yield return IrAteMundo(_cais, "Volte ao cais para abordar o navio do Almirante Maresia", 10f);
            ObjetivoMundo("Aborde o navio do Almirante Maresia", _navioAlmirante);
            yield return Falar(
                L("Dario", "Lá está ele. O Vômito Negro. O navio do Almirante.", "DAR_C3_007"),
                L("Celestina", "Que nome horroroso pra um navio.", "CEL_C3_011"),
                L("Hilda", "Que navio? Cochilei.", "HIL_C3_004"));
            Jogo.EmCena = true;
            yield return Escurecer(0.4f);
            NoMar(true);
            LevarMundo(_navioAlmirante + new Vector3(0, 0.3f, -9f), 0f);
            yield return Clarear(0.4f);
            Jogo.EmCena = false;
            yield return LutaAlmirante();
            // de volta ao cais
            Jogo.EmCena = true;
            yield return Escurecer(0.5f);
            LevarMundo(_cais + new Vector3(-4f, 0.3f, 0), -90f);
            NoMar(false);
            yield return Clarear(0.5f);
            Jogo.EmCena = false;
            yield return FimCapitulo();
        }

        /// <summary>No navio não há como sair andando: a viagem rápida espera e o save guarda o cais como posição.</summary>
        void NoMar(bool sim)
        {
            Progresso.PontoDeVolta = sim ? _cais + new Vector3(-4f, 0.3f, 0) : (Vector3?)null;
            Progresso.SemViagem = sim ? "No meio do mar não dá para viajar. Primeiro, a luta!" : "";
        }

        IEnumerator Travessia()
        {
            Jogo.EmCena = true;
            yield return Escurecer(0.5f);
            NoMar(true);
            LevarMundo(_navioGrupo + new Vector3(0, 0.3f, 8f), 180f);
            Tempestade(true);
            yield return Clarear(0.5f);
            Jogo.EmCena = false;
            var raios = host.StartCoroutine(Relampagos());
            yield return Falar(
                L("", "No meio do mar, o céu fecha. Trovão. Ondas do tamanho de casas."),
                L("Dario", "Tempestade! E... piratas pulando no convés. No meio da tempestade. Que dedicação.", "DAR_C3_005"));
            yield return Derrotar(NoConves(new[] { "pirata", "pirata", "caranguejo" }), "Defenda o Lambari na tempestade");
            yield return Derrotar(NoConves(new[] { "pirata", "caranguejo", "pirata", "pirata" }), "Mais piratas! Segure o convés");
            yield return Falar(L("", "Uma onda gigante cobre o Lambari..."));
            Jogo.EmCena = true;
            yield return Escurecer(0.8f);
            host.StopCoroutine(raios);
            Tempestade(false);
            LevarMundo(_praia, -90f);
            NoMar(false);
            var hilda = Corpo("Hilda"); if (hilda) hilda.Acao("IdleToLay", 1f);
            yield return Espera(0.6f);
            yield return Clarear(1f);
            Jogo.EmCena = false;
            yield return Falar(
                L("Dario", "Praia... Estamos vivos. O Lambari afundou.", "DAR_C3_006"),
                L("Celestina", "Quarenta moedas no fundo do mar. Eu vou chorar.", "CEL_C3_008"),
                L("Hilda", "(acordando, se espreguiçando) Ahh... que cochilo bom. Balançou um pouquinho, né?", "HIL_C3_002"),
                L("Lira", "(só sons, apontando o mar, depois a Hilda, desesperada) HM! HM-HM!", "LIR_C3_001"),
                L("Hilda", "Naufrágio? Que naufrágio? Foi um ótimo cochilo.", "HIL_C3_003"));
            if (hilda) hilda.Acao("LayToIdle", 1f);
        }

        List<Inimigo> NoConves(string[] tipos)
        {
            var l = new List<Inimigo>();
            for (int i = 0; i < tipos.Length; i++)
            {
                var p = _navioGrupo + new Vector3(Random.Range(-4f, 4f), 0.5f, -5f + Random.Range(-3f, 3f));
                var e = InimigoMundo(host.PrefabInimigo(tipos[i]), p); if (e) l.Add(e);
            }
            return l;
        }

        IEnumerator Relampagos()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(3f, 7f));
                Hud.Atual?.Clarao(new Color(0.85f, 0.9f, 1f), 0.25f);
                Som.Tocar("magia_fogo", 0.3f);
            }
        }

        void Tempestade(bool ligar)
        {
            if (Clima.Atual) Clima.Atual.noite = ligar;
        }

        IEnumerator LutaAlmirante()
        {
            var a = General<AlmiranteMaresia>("almirantemaresia", V(0, 0));
            a.transform.position = _navioAlmirante + new Vector3(0, 0.6f, 5f);
            a.centro = _navioAlmirante;
            yield return Falar(
                L("Almirante Maresia", "Quem ousa subir no Vômito Negro?! Eu sou o Almirante Mares— (urgh)", "MAS_C3_001"),
                L("Dario", "Você tá verde.", "DAR_C3_008"),
                L("Almirante Maresia", "Estou ÓTIMO. O mar é minha casa. Minha casa só... balança muito. (urgh)", "MAS_C3_002"),
                L("Almirante Maresia", "E o meu chefe nunca está de dia pra me dar folga! Só à noite! Quem trabalha só à noite?!", "MAS_C3_003"),
                L("", "Quando uma ONDA bate no navio, o Almirante passa mal e fica vulnerável. Role para não levar o tranco!"));
            Pista(3);
            yield return LutarChefe(a, "Derrote o Almirante Maresia (ataque quando a onda bater)");
            yield return Falar(
                L("Almirante Maresia", "Chega... eu me rendo... só me leva pra terra firme... (BLEEEH)", "MAS_C3_004"),
                L("Celestina", "Cura de enjoo: oito moedas.", "CEL_C3_009"),
                L("Almirante Maresia", "PAGO! PAGO O QUE FOR!", "MAS_C3_005"),
                L("Celestina", "(contando as moedas, radiante) O mar é lindo.", "CEL_C3_010"));
            Jogo.GanharMoedas(8);
            if (a) Object.Destroy(a.gameObject);
        }

        IEnumerator Pesca()
        {
            yield return IrAteMundo(_cais + Vector3.right * 8f, "Vá até o meio do cais para pescar", 3f);
            yield return MinigameTempo("TORNEIO DE PESCA", 6, 3, 0.8f);
            if (Ganhou)
            {
                yield return Falar(
                    L("Pescadora Maré", "Três peixes! Campeão do porto!", "MAR_C3_002"),
                    L("Hilda", "Eu dormi e pesquei uma bota. Conta?", "HIL_C3_005"));
                Progresso.DarPocoes(2);
                ConcluirSecundaria("pesca", 70, 40);
            }
            else
            {
                yield return Falar(L("Pescadora Maré", "Os peixes riram de você. Tenta de novo outra hora!", "MAR_C3_003"));
                DesistirSecundaria("pesca");
            }
        }

        IEnumerator Marinheiros()
        {
            var guardas = Bando(new[] { "caranguejo" }, 4, ILHOTA, 6f);
            yield return Coletar(new[] { ILHOTA + V(-4, 2), ILHOTA + V(3, -3), ILHOTA + V(0, 5) }, "marinheiro resgatado", "Resgate os marinheiros", new Color(0.6f, 0.85f, 1f));
            yield return Derrotar(guardas, "Espante os caranguejos");
            yield return FalarCom(_capitao, "Volte ao Capitão do Porto");
            yield return Falar(
                L("Capitão do Porto", "Todos voltaram! Toma, uma carta náutica... e umas moedas.", "CAP_C3_004"),
                L("Celestina", "E o seguro? Trinta e seis moedas.", "CEL_C3_012"),
                L("Capitão do Porto", "Que seguro?!", "CAP_C3_005"));
            ConcluirSecundaria("marinheiros", 90, 50);
        }
    }

    /// <summary>
    /// General 3 — Almirante Maresia: luta no convés. De tempos em tempos vem uma ONDA (com aviso):
    /// quem não estiver rolando leva um tranco, e o Almirante fica enjoado (janela de dano).
    /// </summary>
    public class AlmiranteMaresia : Chefe
    {
        public Vector3 centro;
        float _tOnda = 7f;
        bool _avisou;

        protected override void Awake()
        {
            nome = "Almirante Maresia"; apelido = "O Almirante que Enjoa no Mar";
            vidaMax = 620f; danoBase = 14f;
            base.Awake();
        }

        protected override Vector3 IA(float dt)
        {
            var a = Alvo();
            if (a == null) return Vector3.zero;
            _tOnda -= dt;
            if (_tOnda < 1.8f && !_avisou) { _avisou = true; Jogo.Aviso("ONDA VINDO! (role!)"); }
            if (_tOnda <= 0f) Onda();
            if (vulneravel)
            {
                if (modelo) modelo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 9f);
                return Vector3.zero;
            }
            if (modelo) modelo.localRotation = Quaternion.identity;
            float dist = Vector3.Distance(transform.position, a.transform.position);
            Vector3 v = dist > 3f ? AndarAte(a.transform.position, 3.8f, dt, 2.5f) : Vector3.zero;
            if (dist <= 3f) Olhar(a.transform.position, dt);
            if (cd <= 0f)
            {
                if (Random.value < 0.5f && dist < 6f)
                {
                    cd = 1.5f;
                    Acao("Sword_Heavy_A");
                    var d = a.transform.position - transform.position; d.y = 0;
                    Area(transform.position + d.normalized * 2.2f, 2.6f, 0.7f, danoBase, new Color(1f, 0.3f, 0.25f));
                }
                else
                {
                    cd = 2.4f;
                    Acao("OverhandThrow");
                    for (int i = 0; i < 2 + fase; i++)
                        Arremesso(centro + new Vector3(Random.Range(-6f, 6f), 0.5f, Random.Range(-11f, 11f)), danoBase * 1.2f, new Color(0.2f, 0.2f, 0.22f), 1.2f);
                    Arremesso(a.transform.position, danoBase * 1.2f, new Color(0.2f, 0.2f, 0.22f), 1.2f);
                }
            }
            return v;
        }

        void Onda()
        {
            _tOnda = Random.Range(9f, 12f) - fase;
            _avisou = false;
            Hud.Atual?.Clarao(new Color(0.6f, 0.85f, 1f), 0.4f);
            var d = Dario.Atual;
            if (d && d.EstadoTexto != "Rolar") d.ReceberDano(danoBase * 0.5f, transform);
            d?.cam.Tremer(0.5f);
            string[] f = { "BLEEEH!", "Ai, meu estômago...", "Para o mundo que eu quero descer!" };
            Grupo.Atual?.Falar("Almirante Maresia", f[Random.Range(0, f.Length)]);
            AbrirJanela(5f, "ENJOADO!");
        }
    }
}
