using UnityEngine;

namespace Heroi
{
    /// <summary>Efeitos rápidos feitos com ParticleSystem em código: faísca de acerto, brilho, poeira e estrelinhas de tonto.</summary>
    public static class Efeitos
    {
        static Material _matParticula;

        static Material MatParticula()
        {
            if (_matParticula) return _matParticula;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            _matParticula = new Material(sh);
            _matParticula.SetFloat("_Surface", 1f);   // transparente
            _matParticula.SetFloat("_Blend", 2f);     // aditivo
            _matParticula.SetOverrideTag("RenderType", "Transparent");
            _matParticula.renderQueue = 3000;
            _matParticula.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _matParticula.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _matParticula.SetInt("_ZWrite", 0);
            _matParticula.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _matParticula.EnableKeyword("_BLENDMODE_ADD");
            _matParticula.mainTexture = TexturaBolinha();
            return _matParticula;
        }

        static Texture2D TexturaBolinha()
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        static ParticleSystem Novo(string nome, Vector3 pos, Color cor, int qtd, float vel, float tam, float vida, float gravidade = 0f)
        {
            var go = new GameObject(nome);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.2f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida);
            main.startSpeed = new ParticleSystem.MinMaxCurve(vel * 0.4f, vel);
            main.startSize = new ParticleSystem.MinMaxCurve(tam * 0.5f, tam);
            main.startColor = cor;
            main.gravityModifier = gravidade;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)qtd) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatParticula();
            ps.Play();
            return ps;
        }

        public static void Estouro(Vector3 pos, Color cor, int qtd, float vel, float tam, float vida, float gravidade = 0f) => Novo("Estouro", pos, cor, qtd, vel, tam, vida, gravidade);

        public static void Faisca(Vector3 pos, bool critico)
        {
            if (BibliotecaEfeitos.Tocar(critico ? "acerto_critico" : "acerto", pos, critico ? 0.7f : 0.5f, 0.15f, 1.5f)) return;
            Novo("Faisca", pos, critico ? new Color(1f, 0.8f, 0.35f) * 2.5f : new Color(1f, 0.95f, 0.8f) * 1.8f, critico ? 26 : 14, critico ? 9f : 6f, 0.22f, 0.3f, 0.6f);
        }

        public static void Brilho(Vector3 pos, Color cor) => Novo("Brilho", pos, cor * 2f, 20, 3f, 0.3f, 0.5f);

        public static void Poeira(Vector3 pos) { if (!BibliotecaEfeitos.Tocar("poeira", pos, 0.32f, 0.12f, 1.6f)) Novo("Poeira", pos, new Color(0.85f, 0.8f, 0.7f, 0.8f), 18, 2.5f, 0.6f, 0.8f, -0.05f); }

        /// <summary>Impacto no chão (carimbo do chefe, investida pesada).</summary>
        public static void Impacto(Vector3 pos, float raio)
        {
            var go = BibliotecaEfeitos.Tocar("impacto_chao", pos, raio / 3f, 0.3f, 3f);
            if (!go) { Faisca(pos + Vector3.up * 0.3f, true); Poeira(pos); return; }
            // a fumaça do pacote é escura, enorme e tapava a luta inteira por dois segundos
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
                if (ps.name == "Smoke") { var m = ps.main; m.startSizeMultiplier *= 0.5f; m.startLifetimeMultiplier *= 0.6f; m.startColor = new Color(0.5f, 0.42f, 0.36f, 0.32f); }
        }

        static readonly System.Collections.Generic.Dictionary<Color, Material> _brilhos = new();
        /// <summary>Material que brilha sozinho (projéteis, anéis de chefe).</summary>
        public static Material MaterialBrilho(Color cor)
        {
            if (_brilhos.TryGetValue(cor, out var m) && m) return m;
            m = new Material(Shader.Find("Heroi/Toon"));
            m.SetColor("_BaseColor", cor); m.SetFloat("_Emissao", 1f); m.SetColor("_EmissaoCor", cor * 0.8f);
            m.SetFloat("_OutlineWidth", 0.8f);
            _brilhos[cor] = m;
            return m;
        }

        public static void Cura(Vector3 pos)
        {
            if (BibliotecaEfeitos.Tocar("cura", pos, 0.8f, 1.2f, 3.5f)) return;
            var ps = Novo("Cura", pos + Vector3.up * 0.2f, new Color(0.55f, 1f, 0.6f) * 1.8f, 26, 1.6f, 0.22f, 1.1f, -0.25f);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.6f;
            ps.transform.rotation = Quaternion.Euler(-90, 0, 0);
        }

        /// <summary>Anel brilhante no chão (aviso de onde a magia vai cair).</summary>
        public static GameObject AnelChao(Vector3 centro, float raio, Color cor)
        {
            var go = new GameObject("AnelChao");
            go.transform.position = centro + Vector3.up * 0.1f;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 64;
            lr.widthMultiplier = 0.45f;
            for (int i = 0; i < 64; i++) { float a = i * Mathf.PI * 2f / 64f; lr.SetPosition(i, new Vector3(Mathf.Cos(a) * raio, 0, Mathf.Sin(a) * raio)); }
            lr.sharedMaterial = MatParticula();
            lr.startColor = lr.endColor = cor * 1.6f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // marcas internas girando
            var dentro = new GameObject("Runas"); dentro.transform.SetParent(go.transform, false);
            var l2 = dentro.AddComponent<LineRenderer>();
            l2.useWorldSpace = false; l2.loop = true; l2.positionCount = 6; l2.widthMultiplier = 0.2f;
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI * 2f / 6f * 2f; l2.SetPosition(i, new Vector3(Mathf.Cos(a) * raio * 0.85f, 0, Mathf.Sin(a) * raio * 0.85f)); }
            l2.sharedMaterial = MatParticula(); l2.startColor = l2.endColor = cor;
            return go;
        }

        /// <summary>Círculo mágico girando aos pés de quem conjura, com brilho subindo.</summary>
        public static GameObject CirculoMagico(Transform dono, Color cor)
        {
            var hovl = BibliotecaEfeitos.Tocar("circulo_magico", dono.position + Vector3.up * 0.05f, 0.9f, 0f, 0f, dono);
            if (hovl) return hovl;   // quem chamou destrói quando a magia acaba
            var go = AnelChao(dono.position, 1.6f, cor);
            go.transform.SetParent(dono, true);
            var ps = Novo("Brilho", dono.position, cor * 2f, 0, 1.2f, 0.12f, 1.2f, -0.2f);
            ps.transform.SetParent(go.transform, true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.duration = 1f; main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission; em.rateOverTime = 28f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.4f;
            ps.transform.rotation = Quaternion.Euler(-90, 0, 0);
            ps.Play();
            return go;
        }

        /// <summary>A explosão do Cataclisma Estelar: coluna de luz, estrelas caindo e poeira.</summary>
        public static void Explosao(Vector3 pos, float raio)
        {
            if (BibliotecaEfeitos.Tocar("explosao", pos, raio / 4f, 0.4f, 4f))
            {
                BibliotecaEfeitos.Tocar("meteoros", pos, raio / 6f, 0.8f, 4f);
                var lz = new GameObject("Clarao").AddComponent<Light>();
                lz.transform.position = pos + Vector3.up * 3f; lz.type = LightType.Point; lz.range = raio * 2.5f; lz.intensity = 8f; lz.color = new Color(1f, 0.9f, 0.7f);
                Object.Destroy(lz.gameObject, 0.5f);
                return;
            }
            var luz = Novo("Explosao", pos + Vector3.up, new Color(1f, 0.92f, 0.65f) * 3f, 160, raio * 1.4f, 1.2f, 1.2f, 0.4f);
            var sh = luz.shape; sh.radius = raio * 0.2f;
            Novo("Estrelas", pos + Vector3.up * 14f, new Color(0.8f, 0.75f, 1f) * 3f, 90, 18f, 0.5f, 1.4f, 2.5f);
            Novo("Poeira", pos, new Color(0.9f, 0.85f, 0.75f, 0.8f), 60, raio * 0.6f, 2.2f, 1.8f, -0.05f);
            var l = new GameObject("Clarao").AddComponent<Light>();
            l.transform.position = pos + Vector3.up * 3f; l.type = LightType.Point; l.range = raio * 2.5f; l.intensity = 8f; l.color = new Color(1f, 0.9f, 0.7f);
            Object.Destroy(l.gameObject, 0.5f);
            var anel = AnelChao(pos, raio, new Color(1f, 0.85f, 0.5f));
            Object.Destroy(anel, 0.6f);
        }

        /// <summary>Marola: um anel que abre na superfície da água e some.</summary>
        public static void Marola(Vector3 pos, float raio = 1.4f, float vida = 1.2f)
        {
            var go = new GameObject("Marola"); go.transform.position = new Vector3(pos.x, Terreno.AGUA + 0.05f, pos.z);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 28; lr.widthMultiplier = 0.09f;
            for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2f / 28f; lr.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            lr.sharedMaterial = MatParticula(); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = go.AddComponent<MarolaFx>(); m.linha = lr; m.raio = raio; m.vida = vida;
        }

        /// <summary>Respingo de quem cai na água.</summary>
        public static void Respingo(Vector3 pos)
        {
            pos.y = Terreno.AGUA + 0.1f;
            var ps = Novo("Respingo", pos, new Color(0.8f, 0.95f, 1f, 0.9f), 34, 5.5f, 0.28f, 0.8f, 1.6f);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 34f; sh.radius = 0.5f;
            ps.transform.rotation = Quaternion.Euler(-90, 0, 0);
            Marola(pos, 2.6f, 1.4f); Marola(pos, 1.6f, 1.1f);
        }

        /// <summary>Ondas do ronco da Hilda.</summary>
        public static void Ondas(Vector3 pos)
        {
            for (int i = 0; i < 3; i++)
            {
                var a = AnelChao(pos, 2f + i * 2.5f, new Color(1f, 0.92f, 0.7f) * 0.8f);
                Object.Destroy(a, 0.5f + i * 0.25f);
            }
        }

        /// <summary>Estrelinhas girando sobre a cabeça (tonto).</summary>
        public static GameObject Estrelinhas(Transform dono, float altura)
        {
            var raiz = new GameObject("Estrelinhas");
            raiz.transform.SetParent(dono, false);
            raiz.transform.localPosition = new Vector3(0, altura, 0);
            for (int i = 0; i < 4; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(e.GetComponent<Collider>());
                e.transform.SetParent(raiz.transform, false);
                float a = i * Mathf.PI / 2f;
                e.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.45f, 0, Mathf.Sin(a) * 0.45f);
                e.transform.localScale = Vector3.one * 0.13f;
                var r = e.GetComponent<Renderer>();
                r.sharedMaterial = MatParticula();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return raiz;
        }
    }

    /// <summary>Abre e apaga uma marola.</summary>
    public class MarolaFx : MonoBehaviour
    {
        public LineRenderer linha; public float raio = 1.4f, vida = 1.2f;
        float _t;
        void Update()
        {
            _t += Time.deltaTime; float k = _t / vida;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * Mathf.Lerp(0.25f, raio, 1f - (1f - k) * (1f - k));
            var c = new Color(0.85f, 0.96f, 1f, 0.55f * (1f - k)); linha.startColor = linha.endColor = c;
        }
    }
}
