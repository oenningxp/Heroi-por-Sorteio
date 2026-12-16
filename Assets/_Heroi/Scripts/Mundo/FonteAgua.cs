using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi
{
    /// <summary>
    /// Água que se mexe na fonte da praça: jato que sobe da bola do topo, guarda-chuva que cai na bacia de cima,
    /// cortina que escorre da bacia de cima para a de baixo e respingos. Tudo gerado ao iniciar (malha + partículas).
    /// </summary>
    public class FonteAgua : MonoBehaviour
    {
        public Material agua;          // Heroi/AguaCaindo
        public Material respingo;      // partícula (URP Particles/Unlit)
        public float topoBola = 3.0f;  // onde nasce o jato
        public float alturaJato = 0.75f;
        public float raioBaciaCima = 1.08f, yBaciaCima = 2.37f;
        public float raioQuedaBaixo = 1.55f, yBaciaBaixo = 0.57f;

        void Start()
        {
            if (!agua) return;
            // jato: tubo fino subindo
            Tubo("Jato", t => new Vector2(Mathf.Lerp(0.09f, 0.05f, t), topoBola + alturaJato * t), 10, true);
            // guarda-chuva: do topo do jato abrindo e caindo na bacia de cima (parábola)
            Tubo("Guarda-chuva", t => new Vector2(Mathf.Lerp(0.06f, 0.85f, Mathf.Sqrt(t)),
                topoBola + alturaJato - (topoBola + alturaJato - yBaciaCima) * t * t), 14, false);
            // cortina: da borda da bacia de cima até a de baixo, abrindo um pouco
            Tubo("Cortina", t => new Vector2(raioBaciaCima + (raioQuedaBaixo - raioBaciaCima) * t * t,
                Mathf.Lerp(yBaciaCima - 0.05f, yBaciaBaixo, t)), 14, false);
            Respingos(new Vector3(0, yBaciaBaixo + 0.02f, 0), raioQuedaBaixo, 60f);
            Respingos(new Vector3(0, yBaciaCima + 0.02f, 0), 0.8f, 25f);
        }

        delegate Vector2 Perfil(float t);

        void Tubo(string nome, Perfil perfil, int aneis, bool subindo)
        {
            const int lados = 40;
            var m = new Mesh { name = nome };
            var vs = new Vector3[(lados + 1) * (aneis + 1)];
            var uv = new Vector2[vs.Length];
            for (int j = 0; j <= aneis; j++)
            {
                float t = j / (float)aneis;
                var p = perfil(t);
                for (int i = 0; i <= lados; i++)
                {
                    float a = i / (float)lados * Mathf.PI * 2f;
                    int k = j * (lados + 1) + i;
                    vs[k] = new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    uv[k] = new Vector2(i / (float)lados, subindo ? 1f - t : t);
                }
            }
            var tri = new int[lados * aneis * 6]; int n = 0;
            for (int j = 0; j < aneis; j++)
                for (int i = 0; i < lados; i++)
                {
                    int a = j * (lados + 1) + i, b = a + 1, c = a + lados + 1, d = c + 1;
                    tri[n++] = a; tri[n++] = c; tri[n++] = b;
                    tri[n++] = b; tri[n++] = c; tri[n++] = d;
                }
            m.vertices = vs; m.uv = uv; m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject(nome);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = agua; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Respingos(Vector3 centro, float raio, float taxa)
        {
            var go = new GameObject("Respingos");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = centro;
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new Color(0.9f, 0.97f, 1f, 0.85f);
            main.gravityModifier = 1.2f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = taxa;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = raio; sh.radiusThickness = 0.05f; sh.arc = 360f;
            var vel = ps.velocityOverLifetime; vel.enabled = false;
            var cor = ps.colorOverLifetime; cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) });
            cor.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (respingo) r.sharedMaterial = respingo;
            var sp = respingo ? null : Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sp)
            {
                var mat = new Material(sp);
                mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3100;
                mat.SetColor("_BaseColor", Color.white);
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
        }
    }
}
