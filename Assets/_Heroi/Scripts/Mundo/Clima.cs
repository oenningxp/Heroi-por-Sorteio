using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Luz, céu e neblina do mundo: dia e noite (um dia inteiro = 24 min reais), tempo por reino
    /// (chuva, neve, areia, cinzas, neblina e chuva de estrelas no Crepúsculo), névoa da Brumavale e a
    /// noite forçada das cenas da história (campo "noite").
    /// </summary>
    public class Clima : MonoBehaviour
    {
        public Light sol;
        public static Clima Atual { get; private set; }
        public bool noite;                       // noite forçada pela história (acampamento, navios)

        public enum Tempo { Limpo, Chuva, Neve, Areia, Cinzas, Neblina, Estrelas }

        public const float MINUTOS_POR_DIA = 24f;
        public static float Hora = 9f;           // 0..24, salva no Progresso
        public static Tempo TempoAtual { get; private set; } = Tempo.Limpo;
        /// <summary>0 de dia, 1 de noite (inclui a noite das cenas).</summary>
        public static float Escuro => Atual ? Atual._kNoite : 0f;
        public static bool EhNoite => Escuro > 0.6f;

        Color _fogCor, _ambCeu, _ambMeio, _ambChao, _solCor;
        float _fogIni, _fogFim, _solInt;
        Quaternion _solRot;
        Material _ceu;
        Color _ceuTopo, _ceuMeio, _ceuHor;
        float _k, _kNoite, _kAurora, _kTempo;
        float _tTrocaTempo = 2f;                 // horas de jogo até sortear o tempo de novo
        Tempo _sorteado = Tempo.Limpo;
        ParticleSystem _ps;
        Tempo _psTipo = (Tempo)(-1);

        void Awake()
        {
            Atual = this;
            _fogCor = RenderSettings.fogColor; _fogIni = RenderSettings.fogStartDistance; _fogFim = RenderSettings.fogEndDistance;
            _ambCeu = RenderSettings.ambientSkyColor; _ambMeio = RenderSettings.ambientEquatorColor; _ambChao = RenderSettings.ambientGroundColor;
            if (sol) { _solCor = sol.color; _solInt = sol.intensity; _solRot = sol.transform.rotation; }
            _ceu = RenderSettings.skybox;
            if (_ceu && _ceu.HasProperty("_CorTopo")) { _ceu = new Material(_ceu); RenderSettings.skybox = _ceu; _ceuTopo = _ceu.GetColor("_CorTopo"); _ceuMeio = _ceu.GetColor("_CorMeio"); _ceuHor = _ceu.GetColor("_CorHorizonte"); }
            if (!GetComponent<Noturnos>()) gameObject.AddComponent<Noturnos>();
            if (!GetComponent<Desafios>()) gameObject.AddComponent<Desafios>();
            if (!GetComponent<Eventos>()) gameObject.AddComponent<Eventos>();
            if (!GetComponent<Lendarias>()) gameObject.AddComponent<Lendarias>();
            if (!GetComponent<Aquecer>()) gameObject.AddComponent<Aquecer>();
            if (!GetComponent<Arena>()) gameObject.AddComponent<Arena>();
        }

        // cor da neblina/céu por bioma (Campo usa a cor original)
        static readonly Color[] NEVOA_BIOMA =
        {
            new(0, 0, 0, 0), new(0.78f, 0.86f, 0.94f), new(0.74f, 0.86f, 0.96f), new(0.96f, 0.86f, 0.68f), new(0.62f, 0.74f, 0.62f),
            new(0.80f, 0.84f, 0.92f), new(0.88f, 0.92f, 1f), new(0.62f, 0.38f, 0.32f), new(0.56f, 0.44f, 0.72f),
        };
        Color _bioCor; float _bioK;

        /// <summary>Quanto de noite é numa hora (0 = dia, 1 = noite fechada).</summary>
        public static float NoiteDe(float h)
        {
            if (h >= 21f || h < 4f) return 1f;
            if (h >= 18.5f) return Mathf.SmoothStep(0f, 1f, (h - 18.5f) / 2.5f);
            if (h < 6.5f) return Mathf.SmoothStep(1f, 0f, (h - 4f) / 2.5f);
            return 0f;
        }

        public static string HoraTexto => $"{Mathf.FloorToInt(Hora):00}:{Mathf.FloorToInt(Hora % 1f * 60f / 10f) * 10:00}";

        /// <summary>Pula para uma hora (descansar na pousada, por exemplo).</summary>
        public static void PularPara(float h) { Hora = Mathf.Repeat(h, 24f); }

        void SortearTempo(Terreno.Bioma b)
        {
            float r = Random.value;
            _sorteado = b switch
            {
                Terreno.Bioma.Deserto => r < 0.25f ? Tempo.Areia : Tempo.Limpo,
                Terreno.Bioma.Neve => r < 0.45f ? Tempo.Neve : r < 0.55f ? Tempo.Neblina : Tempo.Limpo,
                Terreno.Bioma.Montanha => r < 0.3f ? Tempo.Neve : r < 0.45f ? Tempo.Neblina : Tempo.Limpo,
                Terreno.Bioma.Vulcao => r < 0.45f ? Tempo.Cinzas : Tempo.Limpo,
                Terreno.Bioma.Crepusculo => r < 0.35f ? Tempo.Estrelas : r < 0.45f ? Tempo.Neblina : Tempo.Limpo,
                Terreno.Bioma.Floresta => r < 0.3f ? Tempo.Chuva : r < 0.45f ? Tempo.Neblina : Tempo.Limpo,
                Terreno.Bioma.Costa => r < 0.3f ? Tempo.Chuva : Tempo.Limpo,
                _ => r < 0.22f ? Tempo.Chuva : r < 0.3f ? Tempo.Neblina : Tempo.Limpo,
            };
            _tTrocaTempo = Random.Range(2.5f, 6f);
        }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            float z = d.transform.position.z, x = d.transform.position.x;
            bool dentro = Terreno.EhInterior(d.transform.position);

            // ---------------- relógio (a noite passa um pouco mais rápido)
            if (!Jogo.EmCena && !Jogo.EmDialogo)
            {
                float ritmo = 24f / (MINUTOS_POR_DIA * 60f) * (NoiteDe(Hora) > 0.5f ? 1.6f : 1f);
                float antes = Hora;
                Hora = Mathf.Repeat(Hora + Time.deltaTime * ritmo, 24f);
                _tTrocaTempo -= Mathf.Repeat(Hora - antes, 24f);
            }
            var bioma = Terreno.BiomaDe(x, z);
            if (_tTrocaTempo <= 0f) SortearTempo(bioma);
            // o tempo sorteado vira o efeito do lugar onde o herói está (chuva vira neve no gelo, etc.)
            Tempo alvoTempo = _sorteado;
            if (alvoTempo == Tempo.Chuva && (bioma == Terreno.Bioma.Neve || bioma == Terreno.Bioma.Montanha)) alvoTempo = Tempo.Neve;
            if (alvoTempo == Tempo.Chuva && bioma == Terreno.Bioma.Deserto) alvoTempo = Tempo.Areia;
            if (alvoTempo == Tempo.Neve && bioma != Terreno.Bioma.Neve && bioma != Terreno.Bioma.Montanha) alvoTempo = Tempo.Chuva;
            if (alvoTempo == Tempo.Cinzas && bioma != Terreno.Bioma.Vulcao) alvoTempo = Tempo.Limpo;
            if (alvoTempo == Tempo.Areia && bioma != Terreno.Bioma.Deserto) alvoTempo = Tempo.Limpo;
            if (alvoTempo == Tempo.Estrelas && bioma != Terreno.Bioma.Crepusculo) alvoTempo = Tempo.Limpo;
            if (dentro || Jogo.EmCena) alvoTempo = Tempo.Limpo;
            if (alvoTempo != TempoAtual)
            {
                _kTempo = Mathf.MoveTowards(_kTempo, 0f, Time.deltaTime * 0.25f);
                if (_kTempo <= 0.001f) TempoAtual = alvoTempo;
            }
            else _kTempo = Mathf.MoveTowards(_kTempo, TempoAtual == Tempo.Limpo ? 0f : 1f, Time.deltaTime * 0.15f);
            AtualizarParticulas(d.transform.position);

            // névoa: Brumavale e o pântano (sul) e o Bosque Velho (oeste); neblina do tempo
            float dB = new Vector2(x - Terreno.BRUMAVALE.x, z - Terreno.BRUMAVALE.z).magnitude;
            float alvo = dentro ? 0f : Mathf.Max(1f - Mathf.Clamp01((dB - 110f) / 50f), 0.5f * Mathf.Clamp01((-x - 120f) / 60f) * Mathf.Clamp01((z - 80f) / 60f) * Mathf.Clamp01((x + 380f) / 60f));
            if (TempoAtual == Tempo.Neblina) alvo = Mathf.Max(alvo, 0.8f * _kTempo);
            if (TempoAtual == Tempo.Areia) alvo = Mathf.Max(alvo, 0.55f * _kTempo);
            _k = Mathf.MoveTowards(_k, alvo, Time.deltaTime * 0.3f);
            float noiteCiclo = dentro ? 0f : NoiteDe(Hora);
            _kNoite = Mathf.MoveTowards(_kNoite, Mathf.Max(noite ? 1f : 0f, noiteCiclo), Time.deltaTime * 0.8f);
            float aurora = dentro || noite ? 0f : Mathf.Max(1f - Mathf.Abs(Hora - 6.3f) / 1.4f, 1f - Mathf.Abs(Hora - 18.6f) / 1.6f);
            _kAurora = Mathf.MoveTowards(_kAurora, Mathf.Clamp01(aurora), Time.deltaTime * 0.5f);
            float chuva = (TempoAtual == Tempo.Chuva || TempoAtual == Tempo.Neve) ? _kTempo : TempoAtual == Tempo.Cinzas ? _kTempo * 0.6f : 0f;

            // tom do reino (neblina e céu)
            Color bio = Color.black; float kb = 0f;
            if (!dentro)
            {
                var w = Terreno.Pesos(x, z);
                for (int i = 1; i < w.Length; i++) { bio += NEVOA_BIOMA[i] * w[i]; kb += w[i]; }
                if (kb > 0.001f) bio /= kb;
            }
            _bioCor = Color.Lerp(_bioCor, bio, Time.deltaTime * 0.6f);
            _bioK = Mathf.MoveTowards(_bioK, kb, Time.deltaTime * 0.3f);
            Color fogBase = Color.Lerp(_fogCor, _bioCor, _bioK * 0.85f);
            Color dourado = new(1f, 0.66f, 0.45f), cinzaChuva = new(0.55f, 0.6f, 0.66f);
            fogBase = Color.Lerp(fogBase, dourado, _kAurora * 0.45f);
            fogBase = Color.Lerp(fogBase, cinzaChuva, chuva * 0.6f);
            if (TempoAtual == Tempo.Areia) fogBase = Color.Lerp(fogBase, new Color(0.9f, 0.76f, 0.52f), _kTempo * 0.8f);
            if (TempoAtual == Tempo.Cinzas) fogBase = Color.Lerp(fogBase, new Color(0.45f, 0.3f, 0.27f), _kTempo * 0.6f);

            Color nevoa = new(0.66f, 0.72f, 0.68f), noiteCor = new(0.10f, 0.12f, 0.25f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(fogBase, TempoAtual == Tempo.Areia ? fogBase : nevoa, _k), noiteCor, _kNoite);
            RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(_fogIni, 8f, _k), 10f, chuva * 0.5f);
            RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(_fogFim, 120f, _k), _fogFim * 0.55f, chuva), 160f, _kNoite);
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(Color.Lerp(Color.Lerp(_ambCeu, _bioCor, _bioK * 0.35f), new Color(0.6f, 0.66f, 0.66f), Mathf.Max(_k, chuva * 0.7f)), dourado * 0.9f, _kAurora * 0.3f), new Color(0.16f, 0.2f, 0.4f), _kNoite);
            RenderSettings.ambientEquatorColor = Color.Lerp(_ambMeio, new Color(0.12f, 0.14f, 0.26f), _kNoite);
            RenderSettings.ambientGroundColor = Color.Lerp(_ambChao, new Color(0.06f, 0.06f, 0.1f), _kNoite);
            if (sol)
            {
                sol.color = Color.Lerp(Color.Lerp(Color.Lerp(Color.Lerp(_solCor, _bioCor, _bioK * 0.25f), new Color(0.9f, 0.95f, 0.9f), _k), dourado, _kAurora * 0.75f), new Color(0.55f, 0.62f, 1f), _kNoite);
                sol.intensity = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(_solInt, _solInt * 0.6f, _k), _solInt * 0.55f, chuva), 0.28f, _kNoite);
                // o sol anda pelo céu; de noite a luz é a da lua (alta, azulada)
                if (!dentro && !noite)
                {
                    var e0 = _solRot.eulerAngles;
                    float dia = Mathf.Clamp01((Hora - 5f) / 14f);                // 5h → 19h
                    float elev = Mathf.Lerp(8f, 62f, Mathf.Sin(dia * Mathf.PI));
                    float az = e0.y + Mathf.Lerp(-70f, 70f, dia);
                    var rotSol = Quaternion.Euler(elev, az, 0f);
                    var rotLua = Quaternion.Euler(52f, e0.y + 160f, 0f);
                    sol.transform.rotation = Quaternion.Slerp(rotSol, rotLua, NoiteDe(Hora));
                }
                else sol.transform.rotation = Quaternion.Slerp(sol.transform.rotation, _solRot, Time.deltaTime * 2f);
            }
            Shader.SetGlobalFloat("_HeroiNoite", _kNoite);   // janelas das casas acesas
            if (_ceu && _ceu.HasProperty("_CorTopo"))
            {
                Color hor = Color.Lerp(Color.Lerp(_ceuHor, _bioCor, _bioK * 0.7f), new Color(1f, 0.62f, 0.42f), _kAurora * 0.8f), meio = Color.Lerp(Color.Lerp(_ceuMeio, _bioCor, _bioK * 0.4f), new Color(0.95f, 0.7f, 0.6f), _kAurora * 0.4f);
                hor = Color.Lerp(hor, cinzaChuva, chuva * 0.7f); meio = Color.Lerp(meio, cinzaChuva * 0.9f, chuva * 0.7f);
                Color topo = Color.Lerp(_ceuTopo, new Color(0.45f, 0.5f, 0.58f), chuva * 0.7f);
                // de dia o sol é pequeno e brilhante; de noite a lua fica grande e pálida
                _ceu.SetFloat("_TamSol", Mathf.Lerp(0.0007f, 0.0016f, _kNoite)); _ceu.SetColor("_CorSol", Color.Lerp(new Color(1f, 0.95f, 0.82f), new Color(0.72f, 0.8f, 1f), _kNoite));
                _ceu.SetColor("_CorTopo", Color.Lerp(Color.Lerp(topo, new Color(0.42f, 0.5f, 0.52f), _k), new Color(0.04f, 0.06f, 0.18f), _kNoite));
                _ceu.SetColor("_CorMeio", Color.Lerp(Color.Lerp(meio, new Color(0.6f, 0.66f, 0.64f), _k), new Color(0.08f, 0.1f, 0.26f), _kNoite));
                _ceu.SetColor("_CorHorizonte", Color.Lerp(Color.Lerp(hor, new Color(0.7f, 0.76f, 0.72f), _k), new Color(0.16f, 0.18f, 0.36f), _kNoite));
            }
        }

        // ------------------------------------------------------------ partículas do tempo (seguem o herói)

        void AtualizarParticulas(Vector3 p)
        {
            bool quer = TempoAtual != Tempo.Limpo && TempoAtual != Tempo.Neblina && _kTempo > 0.02f;
            if (!quer) { if (_ps && _ps.isPlaying) _ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            if (!_ps || _psTipo != TempoAtual) CriarParticulas(TempoAtual);
            if (!_ps.isPlaying) _ps.Play();
            _ps.transform.position = p + Vector3.up * (TempoAtual == Tempo.Areia ? 3f : 14f);
            var em = _ps.emission;
            float taxa = TempoAtual switch { Tempo.Chuva => 900f, Tempo.Neve => 260f, Tempo.Areia => 220f, Tempo.Cinzas => 140f, _ => 30f };
            em.rateOverTime = taxa * _kTempo * Graficos.FatorParticulas;
        }

        void CriarParticulas(Tempo t)
        {
            if (_ps) Destroy(_ps.gameObject);
            _psTipo = t;
            var go = new GameObject("Tempo_" + t);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 3000;
            var sh = _ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 1f, 40f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = Resources.Load<Material>("Mats/Particula");
            if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cor = _ps.colorOverLifetime; cor.enabled = true;
            var g = new Gradient();
            switch (t)
            {
                case Tempo.Chuva:
                    main.startLifetime = 0.9f; main.startSpeed = 0f; main.startSize3D = true;
                    main.startSizeX = 0.03f; main.startSizeY = 0.7f; main.startSizeZ = 0.03f;
                    main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.55f); main.gravityModifier = 2.2f;
                    r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f;
                    var vel = _ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                    vel.y = new ParticleSystem.MinMaxCurve(-14f, -17f); vel.x = new ParticleSystem.MinMaxCurve(-1f, -1.5f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0.6f, 0.85f), new GradientAlphaKey(0f, 1) });
                    break;
                case Tempo.Neve:
                    main.startLifetime = 7f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                    main.startColor = new Color(1f, 1f, 1f, 0.9f); main.gravityModifier = 0.06f;
                    var no = _ps.noise; no.enabled = true; no.strength = 0.6f; no.frequency = 0.3f;
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.9f, 0.1f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1) });
                    break;
                case Tempo.Areia:
                    sh.scale = new Vector3(50f, 6f, 50f);
                    main.startLifetime = 3f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
                    main.startColor = new Color(0.95f, 0.82f, 0.58f, 0.7f);
                    var va = _ps.velocityOverLifetime; va.enabled = true; va.space = ParticleSystemSimulationSpace.World;
                    va.x = new ParticleSystem.MinMaxCurve(6f, 10f); va.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); va.z = new ParticleSystem.MinMaxCurve(1f, 2f);
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.7f, 0.2f), new GradientAlphaKey(0f, 1) });
                    break;
                case Tempo.Cinzas:
                    main.startLifetime = 8f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.2f, 1f), new Color(0.3f, 0.25f, 0.25f, 1f));
                    main.gravityModifier = 0.03f;
                    var nc = _ps.noise; nc.enabled = true; nc.strength = 0.8f; nc.frequency = 0.25f;
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1) });
                    break;
                default:  // estrelas cadentes do Crepúsculo: faíscas brilhantes que caem devagar
                    main.startLifetime = 2.5f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f), new Color(0.8f, 0.7f, 1f));
                    var ve = _ps.velocityOverLifetime; ve.enabled = true; ve.space = ParticleSystemSimulationSpace.World;
                    ve.x = new ParticleSystem.MinMaxCurve(3f, 5f); ve.y = new ParticleSystem.MinMaxCurve(-6f, -8f); ve.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                    r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.15f;
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) });
                    break;
            }
            cor.color = g;
            _ps.Play();
        }
    }
}
