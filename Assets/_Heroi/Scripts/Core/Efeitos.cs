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

        public static void Faisca(Vector3 pos, bool critico)
        {
            Novo("Faisca", pos, critico ? new Color(1f, 0.8f, 0.35f) * 2.5f : new Color(1f, 0.95f, 0.8f) * 1.8f, critico ? 26 : 14, critico ? 9f : 6f, 0.22f, 0.3f, 0.6f);
        }

        public static void Brilho(Vector3 pos, Color cor) => Novo("Brilho", pos, cor * 2f, 20, 3f, 0.3f, 0.5f);

        public static void Poeira(Vector3 pos) => Novo("Poeira", pos, new Color(0.85f, 0.8f, 0.7f, 0.8f), 18, 2.5f, 0.6f, 0.8f, -0.05f);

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
}
