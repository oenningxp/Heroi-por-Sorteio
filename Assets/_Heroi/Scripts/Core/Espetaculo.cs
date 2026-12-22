using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>O espetáculo das habilidades: meias-luas dos cortes, colunas de luz, disparos, salto, travesseiro, escudo e moedas.</summary>
    public static class Espetaculo
    {
        static Material _luz;
        /// <summary>Luz somada, sem textura: quem manda na cor e no desbotado são os vértices.</summary>
        public static Material Luz()
        {
            if (_luz) return _luz;
            _luz = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            _luz.SetFloat("_Surface", 1f); _luz.SetFloat("_Blend", 2f); _luz.SetFloat("_Cull", 0f);
            _luz.SetOverrideTag("RenderType", "Transparent");
            _luz.renderQueue = 3000;
            _luz.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _luz.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _luz.SetInt("_ZWrite", 0);
            _luz.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); _luz.EnableKeyword("_BLENDMODE_ADD");
            return _luz;
        }

        static FxMalha Malha(string nome, Vector3 pos, Quaternion giro, float vida)
        {
            var go = new GameObject(nome);
            go.transform.SetPositionAndRotation(pos, giro);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Luz(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var fx = go.AddComponent<FxMalha>();
            fx.vida = vida;
            return fx;
        }

        /// <summary>Meia-lua de um golpe: varre o arco e apaga. inclina: graus de tombo; sentido: 1 ou -1.</summary>
        public static void Corte(Vector3 centro, float yaw, float raio, Color cor, float arco = 210f, float inclina = 0f, float sentido = 1f, float vida = 0.28f)
        {
            var fx = Malha("Corte", centro, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, inclina), vida);
            const int N = 28;
            var v = new Vector3[(N + 1) * 3]; var c = new Color[v.Length]; var t = new int[N * 12];
            for (int i = 0; i < N; i++)
            {
                int a = i * 3, b = a + 3, o = i * 12;
                t[o] = a; t[o + 1] = b; t[o + 2] = a + 1; t[o + 3] = a + 1; t[o + 4] = b; t[o + 5] = b + 1;
                t[o + 6] = a + 1; t[o + 7] = b + 1; t[o + 8] = a + 2; t[o + 9] = a + 2; t[o + 10] = b + 1; t[o + 11] = b + 2;
            }
            fx.atualizar = (m, k) =>
            {
                float frente = Mathf.Clamp01(k / 0.45f), some = 1f - Mathf.Clamp01((k - 0.35f) / 0.65f);
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N, ang = (-arco * 0.5f + arco * u * frente) * sentido * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                    v[i * 3] = d * raio * 0.55f; v[i * 3 + 1] = d * raio * 0.9f; v[i * 3 + 2] = d * raio * 1.05f;
                    float forca = u * u * some;   // a ponta que vai na frente é a mais forte
                    c[i * 3] = Cor(cor, 0f); c[i * 3 + 1] = Cor(cor, forca); c[i * 3 + 2] = Cor(Color.white, forca * 0.55f);
                }
                m.Clear(); m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateBounds();
            };
        }

        static Color Cor(Color c, float a) { c.a = a; return c; }

        /// <summary>Coluna de luz que sobe do chão e se desfaz.</summary>
        public static void Coluna(Vector3 pos, Color cor, float raio, float altura, float vida = 0.9f)
        {
            var fx = Malha("Coluna", pos, Quaternion.identity, vida);
            const int N = 24;
            var v = new Vector3[(N + 1) * 2]; var c = new Color[v.Length]; var t = new int[N * 6];
            for (int i = 0; i < N; i++) { int a = i * 2, o = i * 6; t[o] = a; t[o + 1] = a + 1; t[o + 2] = a + 2; t[o + 3] = a + 2; t[o + 4] = a + 1; t[o + 5] = a + 3; }
            fx.atualizar = (m, k) =>
            {
                float sobe = 1f - (1f - Mathf.Clamp01(k / 0.3f)) * (1f - Mathf.Clamp01(k / 0.3f));
                float some = 1f - Mathf.Clamp01((k - 0.3f) / 0.7f);
                float r = raio * (0.6f + 0.4f * sobe);
                for (int i = 0; i <= N; i++)
                {
                    float ang = i * Mathf.PI * 2f / N;
                    var d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    v[i * 2] = d * r; v[i * 2 + 1] = d * r * 0.8f + Vector3.up * altura * sobe;
                    c[i * 2] = Cor(cor, 0.55f * some); c[i * 2 + 1] = Cor(cor, 0f);
                }
                m.Clear(); m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateBounds();
            };
        }

        /// <summary>Uma bola ou flecha de luz que vai de um ponto ao outro, deixando rastro.</summary>
        public static void Disparo(Vector3 de, Vector3 ate, Color cor, float tamanho, float dur, bool comprido = false)
        {
            var go = Bolinha("Disparo", de, tamanho, cor);
            if (comprido) { go.transform.localScale = new Vector3(tamanho * 0.45f, tamanho * 0.45f, tamanho * 4f); if ((ate - de).sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(ate - de); }
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Luz(); tr.time = 0.22f; tr.minVertexDistance = 0.1f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, tamanho * 1.1f), new Keyframe(1, 0f));
            tr.startColor = Cor(cor, 0.9f); tr.endColor = Cor(cor, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FxVoo>().Ir(de, ate, dur);
        }

        /// <summary>Orbe que cresce na mão enquanto a magia se junta.</summary>
        public static void Carga(Transform mao, Vector3 reserva, Color cor, float tamanho, float dur)
        {
            var go = Bolinha("Carga", mao ? mao.position : reserva, 0.02f, cor);
            var fx = go.AddComponent<FxSegue>(); fx.alvo = mao; fx.tamanho = tamanho; fx.vida = dur; fx.cor = cor;
        }

        static GameObject Bolinha(string nome, Vector3 pos, float tam, Color cor)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nome; Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos; go.transform.localScale = Vector3.one * tam;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Efeitos.MaterialBrilho(cor); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>O herói salta só no desenho (o corpo da física fica no chão). Para se o Tab trocar o modelo.</summary>
        public static IEnumerator Salto(Dario d, float altura, float dur)
        {
            var m = d.modelo;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                if (!m || d.modelo != m || d.Nadando || d.Morto) break;
                float k = t / dur;
                m.localPosition = new Vector3(0, 4f * altura * k * (1f - k), 0);
                yield return null;
            }
            if (m && !d.Nadando) m.localPosition = Vector3.zero;
        }

        /// <summary>O travesseiro da Hilda varrendo à frente.</summary>
        public static void Travesseiro(Vector3 centro, float yaw)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Travesseiro"; Object.Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(1.5f, 0.45f, 0.95f);
            var mat = new Material(Shader.Find("Heroi/Toon"));
            mat.SetColor("_BaseColor", new Color(1f, 0.97f, 0.92f)); mat.SetFloat("_OutlineWidth", 0.8f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var fx = go.AddComponent<FxVarrida>(); fx.centro = centro; fx.yaw = yaw; fx.raio = 1.7f; fx.vida = 0.3f;
            Object.Destroy(mat, 1f);
        }

        /// <summary>Placas de escudo girando em volta de quem protege.</summary>
        public static void Escudo(Transform dono, Color cor, float dur)
        {
            var fx = Malha("Escudo", dono.position, Quaternion.identity, dur);
            fx.segue = dono;
            const int N = 7;
            var v = new Vector3[N * 6]; var c = new Color[v.Length]; var t = new int[N * 12];
            for (int i = 0; i < N; i++)
            {
                int a = i * 6, o = i * 12;
                for (int k = 0; k < 4; k++) { t[o + k * 3] = a; t[o + k * 3 + 1] = a + 1 + k; t[o + k * 3 + 2] = a + 2 + k; }
            }
            fx.atualizar = (m, k) =>
            {
                float forca = Mathf.Clamp01(k * dur / 0.25f) * Mathf.Clamp01((1f - k) * dur / 0.6f);
                for (int i = 0; i < N; i++)
                {
                    float ang = i * Mathf.PI * 2f / N + k * dur * 1.4f;
                    var fora = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    var lado = new Vector3(-fora.z, 0f, fora.x);
                    var meio = fora * 0.75f + Vector3.up * 0.78f;   // cobre dos pés à cabeça
                    for (int q = 0; q < 6; q++)
                    {
                        float h = q * Mathf.PI / 3f + Mathf.PI / 2f;
                        v[i * 6 + q] = meio + lado * Mathf.Cos(h) * 0.25f + Vector3.up * Mathf.Sin(h) * 0.76f;
                        c[i * 6 + q] = Cor(cor, (q == 0 ? 0.34f : 0.13f) * forca);
                    }
                }
                m.Clear(); m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateBounds();
            };
        }

        /// <summary>Moedas pulando e caindo.</summary>
        public static void Moedas(Vector3 pos, int qtd)
        {
            var ouro = new Color(1f, 0.8f, 0.25f);
            for (int i = 0; i < qtd; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "MoedaFx"; Object.Destroy(go.GetComponent<Collider>());
                go.transform.position = pos; go.transform.localScale = new Vector3(0.2f, 0.02f, 0.2f);
                var r = go.GetComponent<Renderer>(); r.sharedMaterial = Efeitos.MaterialBrilho(ouro); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var f = go.AddComponent<FxMoeda>();
                f.vel = new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(3f, 5.5f), Random.Range(-2.2f, 2.2f));
            }
        }
    }

    public class FxMalha : MonoBehaviour
    {
        public float vida = 0.3f;
        public Transform segue;
        public System.Action<Mesh, float> atualizar;
        Mesh _m; float _t;
        void Start() { _m = new Mesh(); _m.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = _m; LateUpdate(); }
        void LateUpdate()
        {
            _t += Time.deltaTime;
            if (_t >= vida) { Destroy(gameObject); return; }
            if (segue) transform.position = segue.position;
            atualizar?.Invoke(_m, _t / vida);
        }
        void OnDestroy() { if (_m) Destroy(_m); }
    }

    public class FxVoo : MonoBehaviour
    {
        Vector3 _de, _ate; float _dur, _t;
        public void Ir(Vector3 de, Vector3 ate, float dur) { _de = de; _ate = ate; _dur = Mathf.Max(0.02f, dur); }
        void Update()
        {
            _t += Time.deltaTime;
            transform.position = Vector3.Lerp(_de, _ate, _t / _dur);
            if (_t >= _dur) { var r = GetComponent<Renderer>(); if (r) r.enabled = false; Destroy(gameObject, 0.25f); enabled = false; }
        }
    }

    public class FxSegue : MonoBehaviour
    {
        public Transform alvo; public float tamanho = 0.4f, vida = 0.3f; public Color cor; float _t, _tFaisca;
        void LateUpdate()
        {
            _t += Time.deltaTime; _tFaisca -= Time.deltaTime;
            if (_t >= vida) { Destroy(gameObject); return; }
            if (alvo) transform.position = alvo.position;
            transform.localScale = Vector3.one * tamanho * Mathf.Sqrt(_t / vida);
            if (_tFaisca <= 0f) { _tFaisca = 0.09f; Efeitos.Brilho(transform.position, cor * 0.5f); }
        }
    }

    public class FxVarrida : MonoBehaviour
    {
        public Vector3 centro; public float yaw, raio = 1.6f, vida = 0.3f; float _t;
        void Update()
        {
            _t += Time.deltaTime; float k = Mathf.Clamp01(_t / vida);
            float ang = yaw + Mathf.Lerp(-110f, 80f, k * k * (3f - 2f * k));
            transform.position = centro + Quaternion.Euler(0, ang, 0) * Vector3.forward * raio + Vector3.up * (1.1f - 0.4f * k);
            transform.rotation = Quaternion.Euler(0, ang + 90f, 25f * (1f - k));
            if (_t >= vida + 0.08f) Destroy(gameObject);
        }
    }

    public class FxMoeda : MonoBehaviour
    {
        public Vector3 vel; float _t;
        void Update()
        {
            float dt = Time.deltaTime; _t += dt;
            vel.y -= 14f * dt;
            transform.position += vel * dt;
            transform.Rotate(540f * dt, 220f * dt, 0f);
            if (_t > 0.9f) Destroy(gameObject);
        }
    }
}
