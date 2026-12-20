#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    /// <summary>Mundo aberto: Pedraluz inteira (muralha, palácio, cartório, interiores), arredores do prólogo, Brumavale, rios, lago e vegetação.</summary>
    public static partial class MontarFatia
    {
        static int _camadaArvore, _camadaMiudo;
        static Vector3 NoChao(float x, float z, float dy = 0f) => new(x, Altura(x, z) + dy, z);

        static void Camada(GameObject go, int camada) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada; }

        /// <summary>Casa do kit na posição Unity, com a porta virada para o yaw (graus). Devolve o ponto em frente à porta.</summary>
        static Vector3 CasaU(Transform pai, Vector3 posU, float yawPorta, int larg, int prof, int andares, int semente, bool grande = false, bool torre = false, bool porta = true)
        {
            float rotG = -(yawPorta + 180f) * Mathf.Deg2Rad;
            CasaVila(pai, G(posU), rotG, larg, prof, andares, semente, grande, torre, porta);
            var dir = Quaternion.Euler(0, yawPorta, 0) * Vector3.forward;
            var p = posU + dir * (prof / 2f + 1.3f);
            p.y = Altura(p.x, p.z);
            if (porta && !grande && !torre) _portasPedraluz.Add((posU + dir * (prof / 2f + 0.9f), yawPorta, "casa"));
            return p;
        }

        static float YawPara(Vector3 de, Vector3 para) => Mathf.Atan2(para.x - de.x, para.z - de.z) * Mathf.Rad2Deg;

        // ================================================================== cidade

        class Portas { public Vector3 cartorio, palacio; }

        static Portas Cidade(Transform mundo)
        {
            var casas = new GameObject("Pedraluz").transform; casas.SetParent(mundo);
            var res = new Portas();
            int sem = 300;
            (int, int)[] tam = { (6, 6), (4, 6), (6, 8), (4, 4), (6, 4), (8, 8), (6, 6), (4, 6) };
            // anel de dentro (em volta da praça)
            int i = 0;
            foreach (float th in new[] { 165f, 135f, 55f, 30f, 325f, 300f, 240f, 215f })
            {
                var p = new Vector3(Mathf.Cos(th * Mathf.Deg2Rad), 0, Mathf.Sin(th * Mathf.Deg2Rad)) * 22f;
                var t = tam[i % tam.Length];
                CasaU(casas, p, YawPara(p, Vector3.zero), t.Item1, t.Item2, 2, sem++);
                i++;
            }
            // cartório (leste da praça)
            res.cartorio = CasaU(casas, Terreno.CARTORIO, -90f, 8, 8, 2, sem++, grande: true);
            Placa(casas, res.cartorio + new Vector3(0, 0, 3.2f), -90f, new Color(0.55f, 0.38f, 0.24f));
            NomeLugar(casas, "Cartório de Aventureiros", Terreno.CARTORIO, 9f);
            // anel de fora
            for (float th = 9f; th < 360f; th += 18f)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(th, 90f)) < 14f || Mathf.Abs(Mathf.DeltaAngle(th, 180f)) < 14f || Mathf.Abs(Mathf.DeltaAngle(th, 270f)) < 34f) continue;
                var p = new Vector3(Mathf.Cos(th * Mathf.Deg2Rad), 0, Mathf.Sin(th * Mathf.Deg2Rad)) * 41f;
                var t = tam[(i * 3) % tam.Length];
                CasaU(casas, p, YawPara(p, Vector3.zero), t.Item1, t.Item2, 2 + ((i % 3 == 0) ? 1 : 0), sem++);
                i++;
            }
            // palácio (norte): corpo central, alas e torres
            var pal = Terreno.PALACIO;
            res.palacio = CasaU(casas, pal, 0f, 8, 10, 3, 101, grande: true);
            foreach (float lado in new[] { -1f, 1f })
            {
                CasaU(casas, pal + new Vector3(lado * 7f, 0, -0.5f), 0f, 6, 8, 2, 102 + (int)lado, porta: false);
                foreach (float z in new[] { 3f, -4f })
                    CasaU(casas, pal + new Vector3(lado * 11f, 0, z), 0f, 4, 4, 4, 110 + (int)(lado * 3 + z), torre: true, porta: false);
            }
            var tapete = NovoToon("Tapete", new Color(0.72f, 0.2f, 0.26f), null); Salvar(tapete, MATS + "/Tapete.mat");
            var degrau = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Casa_Base.mat");
            for (int k = 1; k <= 3; k++)
                Primitiva(PrimitiveType.Cube, casas, new Vector3(0, 0.12f * k, pal.z + 5.5f + (3 - k) * 0.9f), new Vector3(7f, 0.24f * k, 0.9f), degrau);
            foreach (float x in new[] { -2.6f, 2.6f })
                Primitiva(PrimitiveType.Cube, casas, new Vector3(x, 5.2f, pal.z + 5.15f), new Vector3(0.9f, 2.4f, 0.05f), tapete);
            foreach (float x in new[] { -4.4f, 4.4f }) Kit("Props", "Banner_1", casas, new Vector3(x, 0, pal.z + 8.5f), 0f, 1f, "prop");
            NomeLugar(casas, "Palácio Real", pal + new Vector3(0, 0, 8f), 11f);

            Muralha(casas);
            // torres dos portões
            foreach (float x in new[] { -6.5f, 6.5f })
                CasaU(casas, new Vector3(x, 0, Terreno.RAIO_MURALHA), 0f, 4, 4, 3, 200 + (int)x, torre: true, porta: false);
            foreach (float z in new[] { -6.5f, 6.5f })
                CasaU(casas, new Vector3(-Terreno.RAIO_MURALHA, 0, z), -90f, 4, 4, 3, 220 + (int)z, torre: true, porta: false);
            NomeLugar(casas, "Portão Sul", Terreno.PORTAO_SUL, 9f);
            NomeLugar(casas, "Praça de Pedraluz", Terreno.PRACA, 15f);
            NomeLugar(casas, "Portão Oeste", Terreno.PORTAO_OESTE, 9f);
            Ruas(casas);
            // palanque do Arauto e o quadro do edital
            var madeira = NovoToon("Palanque", new Color(0.6f, 0.43f, 0.28f), null); Salvar(madeira, MATS + "/Palanque.mat");
            var pal2 = Primitiva(PrimitiveType.Cube, casas, new Vector3(-9f, 0.4f, -7f), new Vector3(3f, 0.8f, 3f), madeira);
            pal2.AddComponent<BoxCollider>();
            Placa(casas, new Vector3(-6f, 0, -9.8f), 180f, new Color(0.55f, 0.38f, 0.24f));
            return res;
        }

        static void Placa(Transform pai, Vector3 pos, float yaw, Color cor)
        {
            var m = NovoToon("Placa", cor, null);
            var papel = NovoToon("PlacaPapel", new Color(0.98f, 0.95f, 0.85f), null);
            var go = new GameObject("Placa"); go.transform.SetParent(pai); go.transform.position = NoChao(pos.x, pos.z); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, 1.3f, 0), new Vector3(2.2f, 1.4f, 0.15f), m);
            Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, 1.3f, 0.09f), new Vector3(1.8f, 1.05f, 0.02f), papel);
            foreach (float x in new[] { -0.95f, 0.95f }) Primitiva(PrimitiveType.Cube, go.transform, new Vector3(x, 0.6f, 0), new Vector3(0.14f, 1.2f, 0.14f), m);
            Caixa(go, new Vector3(2.2f, 2f, 0.3f), new Vector3(0, 1f, 0));
        }

        static void NomeLugar(Transform pai, string nome, Vector3 pos, float raio)
        {
            var go = new GameObject("Lugar " + nome); go.transform.SetParent(pai); go.transform.position = pos;
            var l = go.AddComponent<Lugar>(); l.nome = nome; l.raio = raio;
        }

        /// <summary>Muralha de pedra em anel (malha única), com ameias e vãos nos portões sul e oeste.</summary>
        static void Muralha(Transform pai)
        {
            float R = Terreno.RAIO_MURALHA, esp = 1.8f, alt = 6.5f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1, float v0, float v1)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u0, v1));
                t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            void Bloco(Vector3 centro, Vector3 eixoX, Vector3 eixoZ, Vector3 tam)
            {
                Vector3 hx = eixoX * tam.x / 2f, hz = eixoZ * tam.z / 2f, hy = Vector3.up * tam.y;
                Vector3 b = centro;
                Vector3 p000 = b - hx - hz, p100 = b + hx - hz, p101 = b + hx + hz, p001 = b - hx + hz;
                float su = tam.x / 3f, sv = tam.y / 3f, sw = tam.z / 3f;
                Quad(p001, p101, p101 + hy, p001 + hy, 0, su, 0, sv);         // frente (+z)
                Quad(p100, p000, p000 + hy, p100 + hy, 0, su, 0, sv);         // trás
                Quad(p000, p001, p001 + hy, p000 + hy, 0, sw, 0, sv);         // lado
                Quad(p101, p100, p100 + hy, p101 + hy, 0, sw, 0, sv);         // lado
                Quad(p001 + hy, p101 + hy, p100 + hy, p000 + hy, 0, su, 0, sw); // topo
            }
            int n = 120;
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.5f) * 360f / n;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 5.5f || Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 5.5f) continue;
                float rad = a * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
                var tang = new Vector3(-dir.z, 0, dir.x);
                var c = dir * R;
                float seg = 2f * Mathf.PI * R / n + 0.08f;
                float y0 = Mathf.Min(Altura(c.x, c.z), Altura(c.x + dir.x, c.z + dir.z)) - 1.2f;
                c.y = y0;
                Bloco(c, tang, dir, new Vector3(seg, alt + 1.2f, esp));
                if (k % 2 == 0) Bloco(c + Vector3.up * (alt + 1.2f) + dir * 0.55f, tang, dir, new Vector3(seg * 0.75f, 0.9f, 0.6f));
            }
            // vergas por cima dos portões
            foreach (float a in new[] { 90f, 180f })
            {
                float rad = a * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad)); var tang = new Vector3(-dir.z, 0, dir.x);
                Bloco(dir * R + Vector3.up * 5.2f, tang, dir, new Vector3(13f, 1.6f, esp));
            }
            var m = new Mesh { name = "Muralha", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Salvar(m, GERADO + "/Muralha.asset");
            var go = new GameObject("Muralha"); go.transform.SetParent(pai);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mat = NovoToon("Muralha", new Color(0.92f, 0.9f, 0.86f), TexturaTijolos());
            mat.SetFloat("_OutlineWidth", 0f);
            Salvar(mat, MATS + "/Muralha.mat");
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = m;
            Estatico(go);
        }

        static Texture2D TexturaTijolos()
        {
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[N * N];
            var rng = new System.Random(5);
            var cores = new Color[64];
            for (int i = 0; i < 64; i++) { float k = 0.85f + (float)rng.NextDouble() * 0.15f; cores[i] = new Color(0.78f * k, 0.74f * k, 0.68f * k); }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int linha = y / 32; int desl = (linha % 2) * 32;
                    int col = (x + desl) / 64;
                    int lx = (x + desl) % 64, ly = y % 32;
                    bool rejunte = lx < 3 || ly < 3;
                    float r = 0.94f + 0.08f * Mathf.PerlinNoise(x * 0.1f, y * 0.1f);
                    px[y * N + x] = rejunte ? new Color(0.5f, 0.47f, 0.44f) : cores[(linha * 7 + col) % 64] * r;
                }
            tex.SetPixels(px); tex.Apply();
            string c = GERADO + "/Tijolos.png";
            File.WriteAllBytes(c, tex.EncodeToPNG()); AssetDatabase.ImportAsset(c);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(c);
        }

        /// <summary>Ruas calçadas: anel entre as duas fileiras de casas e as avenidas até os portões, o palácio e o cartório.</summary>
        static void Ruas(Transform pai)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                foreach (var p in new[] { a, b, c, d }) { v.Add(new Vector3(p.x, Altura(p.x, p.z) + 0.04f, p.z)); uv.Add(new Vector2(p.x, p.z) * 0.3f); }
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            int seg = 96; float r0 = 28.5f, r1 = 34f;
            for (int k = 0; k < seg; k++)
            {
                float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                Vector3 P(float rr, float aa) => new(Mathf.Cos(aa) * rr, 0, Mathf.Sin(aa) * rr);
                Quad(P(r0, a0), P(r0, a1), P(r1, a1), P(r1, a0));
            }
            void Faixa(Vector3 de, Vector3 para, float larg)
            {
                var dir = (para - de); float len = dir.magnitude; dir /= len;
                var lado = new Vector3(dir.z, 0, -dir.x) * larg / 2f;
                for (float s = 0; s < len; s += 2f)
                {
                    var a = de + dir * s; var b = de + dir * Mathf.Min(len, s + 2f);
                    Quad(a - lado, b - lado, b + lado, a + lado);
                }
            }
            Faixa(new Vector3(0, 0, 15.5f), new Vector3(0, 0, Terreno.RAIO_MURALHA + 4f), 6.6f);   // sul
            Faixa(new Vector3(-15.5f, 0, 0), new Vector3(-Terreno.RAIO_MURALHA - 4f, 0, 0), 6.6f); // oeste
            Faixa(new Vector3(0, 0, -15.5f), new Vector3(0, 0, Terreno.PALACIO.z + 6f), 7.4f);    // palácio
            Faixa(new Vector3(15.5f, 0, 0), new Vector3(Terreno.CARTORIO.x - 4.5f, 0, 0), 5f);    // cartório
            var m = new Mesh { name = "Ruas", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Salvar(m, GERADO + "/Ruas.asset");
            var go = new GameObject("Ruas"); go.transform.SetParent(pai);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Calcamento.mat"); mr.shadowCastingMode = ShadowCastingMode.Off;
            Estatico(go);
        }

        // ================================================================== água e pontes

        static void Aguas(Transform mundo)
        {
            var raiz = new GameObject("Aguas").transform; raiz.SetParent(mundo);
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Agua"; go.transform.SetParent(raiz);
            float ax0 = Terreno.X0, ax1 = Terreno.X1 + 1600f, az0 = Terreno.Z0 - 300f, az1 = Terreno.Z1 + 300f;   // o mar continua até o horizonte
            go.transform.position = new Vector3((ax0 + ax1) / 2f, Terreno.AGUA, (az0 + az1) / 2f);
            go.transform.localScale = new Vector3((ax1 - ax0) / 10f, 1, (az1 - az0) / 10f);
            var sh = Shader.Find("Heroi/Agua");
            var mat = new Material(sh) { name = "Agua_Mundo" };
            mat.SetFloat("_Profundidade", 1.8f); mat.SetFloat("_EspumaLargura", 0.35f); mat.SetFloat("_Ondas", 0.9f);
            mat.SetFloat("_Mundo", 1f); mat.SetFloat("_Linhas", 0.6f);
            Salvar(mat, MATS + "/Agua_Mundo.mat");
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            // não deixa o Dario entrar fundo no rio (parede invisível na margem, exceto nas pontes): água rasa vira obstáculo
            Ponte(raiz, Terreno.PONTE_VELHA, 26f, "Ponte Velha");
            Ponte(raiz, Terreno.PONTE_TURVA, 22f, "Ponte Turva");
            Ponte(raiz, Terreno.PONTE_LESTE, 32f, "Ponte do Leste", Terreno.PONTE_LESTE_GIRO);
            NomeLugar(raiz, "Rio Claro", Terreno.PONTE_VELHA, 14f);
            NomeLugar(raiz, "Lago Espelhado", Terreno.LAGO, Terreno.RAIO_LAGO + 8f);
            // píer do lago
            var tabua = NovoToon("Tabua", new Color(0.55f, 0.4f, 0.26f), null); Salvar(tabua, MATS + "/Tabua.mat");
            var pier = new GameObject("Pier"); pier.transform.SetParent(raiz);
            Vector3 ini = Terreno.LAGO + new Vector3(Terreno.RAIO_LAGO - 6f, 0, 0);
            for (int i = 0; i < 9; i++)
            {
                var p = ini + new Vector3(-i * 1.6f, 0, 0);
                var t = Primitiva(PrimitiveType.Cube, pier.transform, new Vector3(p.x, 0.25f, p.z), new Vector3(1.5f, 0.18f, 3f), tabua);
                t.AddComponent<BoxCollider>();
            }
        }

        static void Ponte(Transform pai, Vector3 centro, float compr, string nome, float giro = 0f)
        {
            var tabua = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tabua.mat") ?? NovoToon("Tabua", new Color(0.55f, 0.4f, 0.26f), null);
            if (!AssetDatabase.Contains(tabua)) Salvar(tabua, MATS + "/Tabua.mat");
            var go = new GameObject(nome); go.transform.SetParent(pai); go.transform.position = new Vector3(centro.x, 0, centro.z);
            go.transform.rotation = Quaternion.Euler(0, giro, 0);
            // altura: as pontas do tabuleiro encostam no chão das margens
            var dirP = go.transform.forward * (compr / 2f + 1.5f);
            float hm = (Altura(centro.x + dirP.x, centro.z + dirP.z) + Altura(centro.x - dirP.x, centro.z - dirP.z)) / 2f;
            go.transform.position = new Vector3(centro.x, Mathf.Max(0f, hm - 0.38f), centro.z);
            for (float z = -compr / 2f; z <= compr / 2f; z += 1.7f)
            {
                float arco = 0.9f * (1f - Mathf.Pow(z / (compr / 2f), 2f));
                var t = Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, 0.25f + arco, z), new Vector3(5.6f, 0.25f, 1.65f), tabua);
                t.transform.localRotation = Quaternion.Euler(-Mathf.Atan(-2f * 0.9f * z / Mathf.Pow(compr / 2f, 2f)) * Mathf.Rad2Deg, 0, 0);
                t.AddComponent<BoxCollider>();
                if (Mathf.Abs(z) < compr / 2f - 1f && Mathf.Repeat(z, 5f) < 1.7f)
                    foreach (float x in new[] { -2.7f, 2.7f })
                        Primitiva(PrimitiveType.Cube, go.transform, new Vector3(x, 0.9f + arco, z), new Vector3(0.18f, 1.3f, 0.18f), tabua);
            }
            foreach (float x in new[] { -2.7f, 2.7f })
            {
                var c = Primitiva(PrimitiveType.Cube, go.transform, new Vector3(x, 1.35f + 0.5f, 0), new Vector3(0.14f, 0.12f, compr - 2f), tabua);
                c.AddComponent<BoxCollider>();
            }
            // modelo do Blender por cima: as tábuas simples ficam só para a colisão
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(RAIZ + "/Resources/Cenarios/Ponte.prefab");
            if (pf)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
                var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, go.transform);
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                m.transform.localScale = new Vector3(1f, 1f, compr / 26f);
            }
            Estatico(go);
        }

        // ================================================================== arredores

        class Arred { public GameObject colina, fogueira, barreira; }

        static Arred Arredores(Transform mundo)
        {
            var raiz = new GameObject("Arredores").transform; raiz.SetParent(mundo);
            var r = new Arred();
            int sem = 500;
            // taverna do Javali Bêbado
            var tav = Terreno.TAVERNA;
            CasaU(raiz, tav, 90f, 8, 8, 2, sem++, grande: true);
            Placa(raiz, tav + new Vector3(8f, 0, -6.5f), 90f, new Color(0.55f, 0.38f, 0.24f));
            foreach (var p in new[] { new Vector3(6, 0, 5), new Vector3(6.8f, 0, 5.6f), new Vector3(6, 0, -5) })
            { var b = Kit("Props", "Barrel", raiz, NoChao(tav.x + p.x, tav.z + p.z), (float)_rng.NextDouble() * 360f, 1f, "prop"); if (b) ColisorPelosLimites(b); }
            Kit("Props", "Bench", raiz, NoChao(tav.x + 7.5f, tav.z + 1.5f), 90f, 1f, "prop");
            NomeLugar(raiz, "Taverna do Javali Bêbado", tav, 12f);
            // a colina que a Lira explode
            var col = new GameObject("Colina"); col.transform.SetParent(raiz);
            col.transform.position = Terreno.COLINA + new Vector3(0, Altura(Terreno.COLINA.x, Terreno.COLINA.z) - 5f, 0);
            var gramaMat = NovoToon("Colina", new Color(0.4f, 0.64f, 0.32f), null); gramaMat.SetFloat("_OutlineWidth", 0f); Salvar(gramaMat, MATS + "/Colina.mat");
            var esf = Primitiva(PrimitiveType.Sphere, col.transform, Vector3.zero, new Vector3(36f, 22f, 36f), gramaMat);
            esf.AddComponent<SphereCollider>();
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI * 2f / 6f;
                Kit("Natureza", "CommonTree_" + (1 + k % 5), col.transform, new Vector3(Mathf.Cos(a) * 7f, 9.4f, Mathf.Sin(a) * 7f), k * 60f, 1.1f, "arvore");
            }
            NomeLugar(col.transform, "Colina do Sossego", Terreno.COLINA, 22f);
            r.colina = col;
            // quartel (paliçada e tendas)
            var q = Terreno.QUARTEL;
            var pau = NovoToon("Palicada", new Color(0.55f, 0.38f, 0.24f), null); Salvar(pau, MATS + "/Palicada.mat");
            var lona = NovoToon("Lona", new Color(0.86f, 0.82f, 0.7f), null); Salvar(lona, MATS + "/Lona.mat");
            var quartel = new GameObject("Quartel"); quartel.transform.SetParent(raiz);
            void Muro(Vector3 a, Vector3 b)
            {
                var d = b - a; float len = d.magnitude;
                for (float s = 0; s <= len; s += 0.75f)
                {
                    var p = a + d / len * s;
                    var tronco = Primitiva(PrimitiveType.Cylinder, quartel.transform, NoChao(p.x, p.z, 1.4f), new Vector3(0.6f, 1.5f + (float)_rng.NextDouble() * 0.3f, 0.6f), pau);
                }
                var c = new GameObject("ColisaoMuro"); c.transform.SetParent(quartel.transform);
                c.transform.position = NoChao((a.x + b.x) / 2f, (a.z + b.z) / 2f, 1.5f);
                c.transform.rotation = Quaternion.LookRotation(d);
                c.AddComponent<BoxCollider>().size = new Vector3(0.8f, 3f, len);
            }
            Muro(q + new Vector3(-13, 0, -11), q + new Vector3(13, 0, -11));
            Muro(q + new Vector3(-13, 0, 11), q + new Vector3(13, 0, 11));
            Muro(q + new Vector3(13, 0, -11), q + new Vector3(13, 0, 11));
            Muro(q + new Vector3(-13, 0, -11), q + new Vector3(-13, 0, -3.5f));
            Muro(q + new Vector3(-13, 0, 3.5f), q + new Vector3(-13, 0, 11));
            foreach (var tp in new[] { new Vector3(8, 0, -6), new Vector3(8, 0, 6), new Vector3(0, 0, -7), new Vector3(0, 0, 7) })
            {
                var c = q + tp;
                var tenda = new GameObject("Tenda"); tenda.transform.SetParent(quartel.transform); tenda.transform.position = NoChao(c.x, c.z);
                foreach (float lado in new[] { -1f, 1f })
                {
                    var pano = Primitiva(PrimitiveType.Cube, tenda.transform, new Vector3(lado * 0.95f, 1.2f, 0), new Vector3(0.08f, 2.9f, 4f), lona);
                    pano.transform.localRotation = Quaternion.Euler(0, 0, lado * 38f);
                }
                Caixa(tenda, new Vector3(3.4f, 2.4f, 4f), new Vector3(0, 1.2f, 0));
            }
            foreach (var p in new[] { new Vector3(10, 0, -9), new Vector3(10.9f, 0, -8.4f), new Vector3(-11, 0, 9) })
            { var b = Kit("Props", "Barrel", quartel.transform, NoChao(q.x + p.x, q.z + p.z), (float)_rng.NextDouble() * 360f, 1f, "prop"); if (b) ColisorPelosLimites(b); }
            Kit("Props", "WeaponStand", quartel.transform, NoChao(q.x + 4, q.z - 9.5f), 0f, 1f, "prop");
            Kit("Props", "Dummy", quartel.transform, NoChao(q.x + 4, q.z + 2), 0f, 1.2f, "prop");
            NomeLugar(raiz, "Quartel de Pedraluz", q, 15f);
            // clareira (fogueira)
            var cl = Terreno.CLAREIRA;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Kit("Natureza", "Pebble_Round_" + (1 + k % 5), raiz, NoChao(cl.x + Mathf.Cos(a) * 0.9f, cl.z + Mathf.Sin(a) * 0.9f), k * 40f, 2.2f, "pedra");
            }
            var lenha = NovoToon("Lenha", new Color(0.4f, 0.27f, 0.16f), null); Salvar(lenha, MATS + "/Lenha.mat");
            foreach (float a in new[] { 0f, 60f, 120f })
            {
                var l = Primitiva(PrimitiveType.Cylinder, raiz, NoChao(cl.x, cl.z, 0.12f), new Vector3(0.18f, 0.6f, 0.18f), lenha);
                l.transform.rotation = Quaternion.Euler(90f, a, 0);
            }
            var fog = new GameObject("Fogueira"); fog.transform.SetParent(raiz); fog.transform.position = NoChao(cl.x, cl.z, 0.4f);
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(fog.transform, false); luz.transform.localPosition = Vector3.up * 0.8f;
            luz.type = LightType.Point; luz.range = 12f; luz.intensity = 4f; luz.color = new Color(1f, 0.6f, 0.25f); luz.shadows = LightShadows.Soft;
            var chama = NovoToon("Chama", new Color(1f, 0.6f, 0.2f), null); chama.SetFloat("_Emissao", 1f); chama.SetColor("_EmissaoCor", new Color(1.6f, 0.7f, 0.2f)); chama.SetFloat("_OutlineWidth", 0f);
            Salvar(chama, MATS + "/Chama.mat");
            for (int k = 0; k < 3; k++)
                Primitiva(PrimitiveType.Sphere, fog.transform, new Vector3(Mathf.Cos(k * 2.1f) * 0.15f, 0.25f + k * 0.12f, Mathf.Sin(k * 2.1f) * 0.15f), new Vector3(0.35f - k * 0.06f, 0.7f - k * 0.1f, 0.35f - k * 0.06f), chama);
            r.fogueira = fog;
            Kit("Natureza", "Rock_Medium_2", raiz, NoChao(cl.x - 3.2f, cl.z + 1.6f, -0.2f), 0f, 0.7f, "pedra");
            NomeLugar(raiz, "Clareira da Estrada", cl, 12f);
            // Brumavale (vila da névoa) e o pântano
            var vila = Terreno.BRUMAVALE;
            var bruma = new GameObject("Brumavale"); bruma.transform.SetParent(raiz);
            foreach (float th in new[] { 20f, 55f, 125f, 160f, 200f, 235f, 305f, 340f })
            {
                var p = vila + new Vector3(Mathf.Cos(th * Mathf.Deg2Rad), 0, Mathf.Sin(th * Mathf.Deg2Rad)) * 19f;
                CasaU(bruma.transform, p, YawPara(p, vila), (int)th % 2 == 0 ? 6 : 4, 6, 2, sem++);
            }
            NomeLugar(bruma.transform, "Brumavale", vila, 26f);
            NomeLugar(bruma.transform, "Pântano do Brejo", Terreno.PANTANO, 22f);
            foreach (var n in new[] { "TwistedTree_1", "TwistedTree_2", "DeadTree_1", "DeadTree_2", "DeadTree_3", "TwistedTree_3" })
                for (int k = 0; k < 3; k++)
                {
                    float a = (float)_rng.NextDouble() * Mathf.PI * 2f, d = 14f + (float)_rng.NextDouble() * 14f;
                    float x = Terreno.PANTANO.x + Mathf.Cos(a) * d, z = Terreno.PANTANO.z + Mathf.Sin(a) * d;
                    var tr = Kit("Natureza", n, raiz, NoChao(x, z, -0.2f), (float)_rng.NextDouble() * 360f, 1f, "arvore");
                    if (tr) Camada(tr, _camadaArvore);
                }
            // barreira da Ponte Turva (vistoria)
            var pt = Terreno.PONTE_TURVA;
            var bar = new GameObject("Barreira da Vistoria"); bar.transform.SetParent(raiz); bar.transform.position = new Vector3(pt.x, 0, pt.z - 12f);
            var amarelo = NovoToon("Barreira", new Color(0.95f, 0.85f, 0.3f), null); Salvar(amarelo, MATS + "/Barreira.mat");
            foreach (float x in new[] { -1.7f, 0f, 1.7f }) Primitiva(PrimitiveType.Cube, bar.transform, new Vector3(x, Altura(pt.x, pt.z - 12f) + 0.9f, 0), new Vector3(1.5f, 1.1f, 0.22f), amarelo);
            Placa(bar.transform, new Vector3(pt.x + 3.4f, 0, pt.z - 12.5f), 180f, new Color(0.55f, 0.38f, 0.24f));
            var bc = bar.AddComponent<BoxCollider>(); bc.size = new Vector3(7f, 4f, 0.6f); bc.center = new Vector3(0, Altura(pt.x, pt.z - 12f) + 1.5f, 0);
            r.barreira = bar;
            NomeLugar(raiz, "Colinas do Leste", Terreno.COLINAS_LESTE, 40f);
            NomeLugar(raiz, "Bosque Velho", Terreno.BOSQUE, 50f);
            NomeLugar(raiz, "Campos de Trigo", Terreno.CAMPO, 22f);
            return r;
        }

        // ================================================================== vegetação

        static Floresta _floresta;
        static Transform _colisores;
        static readonly Dictionary<string, int> _tiposVeg = new();
        static readonly Dictionary<string, float> _fatorVeg = new();

        /// <summary>Registra uma planta na Floresta (instanciamento na GPU). Devolve false se o modelo não existe.</summary>
        static bool Vegetal(string nome, Vector3 pos, float yaw, float escala, string categoria, bool miudo, bool colisor)
        {
            string chave = nome + "|" + categoria;
            if (!_tiposVeg.TryGetValue(chave, out int tipo))
            {
                GameObject tmp;
                float fator = 1f;
                if (nome.StartsWith("T:"))
                {
                    // árvore/planta do Tripo: o prefab vem com ~1 unidade; normaliza para a altura de uma árvore do kit
                    var pfT = TripoModelos.Cenario(nome.Substring(2));
                    if (pfT == null) return false;
                    tmp = (GameObject)PrefabUtility.InstantiatePrefab(pfT);
                    var rsT = tmp.GetComponentsInChildren<Renderer>();
                    if (rsT.Length > 0) { var bT = rsT[0].bounds; foreach (var r in rsT) bT.Encapsulate(r.bounds); fator = (nome.Contains("Cacto") ? 3.2f : 8f) / Mathf.Max(0.01f, bT.size.y); }
                }
                else tmp = Kit("Natureza", nome, null, Vector3.zero, 0f, 1f, categoria);
                if (tmp == null) return false;
                tipo = _floresta.tipoMiudo.Count;
                _floresta.tipoMiudo.Add(miudo);
                foreach (var mr in tmp.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                    var mats = mr.sharedMaterials;
                    for (int sIdx = 0; sIdx < mf.sharedMesh.subMeshCount; sIdx++)
                    {
                        var mat = mats[Mathf.Min(sIdx, mats.Length - 1)];
                        if (mat == null) continue;
                        if (!AssetDatabase.Contains(mat)) { mat.enableInstancing = true; Salvar(mat, $"{MATS}/Toon/Veg_{Limpo(nome)}_{Limpo(categoria)}_{sIdx}_{_floresta.partes.Count}.mat"); }
                        mat.enableInstancing = true;
                        _floresta.partes.Add(new Floresta.Parte { mesh = mf.sharedMesh, sub = sIdx, mat = mat, local = mr.localToWorldMatrix, tipo = tipo, sombra = !miudo });
                    }
                }
                Object.DestroyImmediate(tmp);
                _tiposVeg[chave] = tipo;
                _fatorVeg[chave] = fator;
            }
            _floresta.matrizes.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * escala * (_fatorVeg.TryGetValue(chave, out var fv) ? fv : 1f)));
            _floresta.tipos.Add(tipo);
            if (colisor)
            {
                var c = new GameObject("C"); c.transform.SetParent(_colisores); c.transform.position = pos;
                float escT = escala * (_fatorVeg.TryGetValue(chave, out var fvC) ? fvC : 1f);
                if (categoria == "pedra") { var b = c.AddComponent<BoxCollider>(); b.size = Vector3.one * 0.9f * escT; b.center = Vector3.up * 0.35f * escT; }
                else { var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 0.45f; cc.height = 5f; cc.center = new Vector3(0, 2.5f, 0); }
            }
            return true;
        }

        static void NaturezaMundo(Transform mundo)
        {
            var nat = new GameObject("Floresta"); nat.transform.SetParent(mundo);
            _floresta = nat.AddComponent<Floresta>();
            _floresta.camadaArvore = _camadaArvore; _floresta.camadaMiudo = _camadaMiudo;
            _colisores = new GameObject("Colisores").transform; _colisores.SetParent(nat.transform);
            _tiposVeg.Clear(); _fatorVeg.Clear();
            string[] comuns = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "CommonTree_1", "CommonTree_3", "CherryBlossom_1" };
            string[] bosque = { "Pine_1", "Pine_3", "Pine_4", "Pine_5", "CommonTree_4", "CommonTree_5", "Pine_1", "CommonTree_2" };
            string[] brejo = { "TwistedTree_1", "TwistedTree_2", "TwistedTree_4", "DeadTree_2", "CommonTree_2", "Pine_4" };
            string[] arbustos = { "Bush_Common", "Bush_Common_Flowers", "Bush_Large", "Bush_Large_Flowers", "Bush_Long_1" };
            string[] flores = { "Flower_1_Group", "Flower_2_Group", "Flower_3_Group", "Flower_4_Group", "Flower_7_Group", "Clover_1", "Clover_2", "Fern_1", "Plant_1", "Plant_2", "Mushroom_Common", "Grass_Wispy_Tall" };
            string[] pedras = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Rock_Big_1", "Rock_Big_2" };
            // árvores e miúdos de cada bioma (o Campo usa as listas do prólogo)
            var arvBioma = new Dictionary<Terreno.Bioma, string[]>
            {
                { Terreno.Bioma.Vento, new[] { "Birch_1", "Birch_2", "Birch_3", "Birch_4", "Birch_5", "CommonTree_2", "CommonTree_4" } },
                { Terreno.Bioma.Costa, new[] { "T:Palmeira", "T:Palmeira", "T:Palmeira", "CommonTree_1", "CommonTree_3" } },
                { Terreno.Bioma.Deserto, new[] { "T:Cacto", "T:Cacto", "T:Palmeira", "DeadTree_1", "DeadTree_3" } },
                { Terreno.Bioma.Floresta, new[] { "GiantPine_1", "GiantPine_2", "GiantPine_3", "GiantPine_5", "TallThick_1", "TallThick_2", "TallThick_4", "Pine_1", "Pine_3" } },
                { Terreno.Bioma.Montanha, new[] { "Pine_1", "Pine_2", "Pine_4", "Pine_5", "GiantPine_4", "T:PinheiroNeve" } },
                { Terreno.Bioma.Neve, new[] { "T:PinheiroNeve", "T:PinheiroNeve", "T:PinheiroNeve", "Pine_2", "DeadTree_2", "DeadTree_4" } },
                { Terreno.Bioma.Vulcao, new[] { "T:ArvoreRubra", "T:ArvoreRubra", "DeadTree_1", "DeadTree_5", "TwistedTree_2", "TwistedTree_4" } },
                { Terreno.Bioma.Crepusculo, new[] { "T:ArvoreCristal", "T:ArvoreCristal", "TwistedTree_1", "TwistedTree_3", "TwistedTree_5", "CherryBlossom_2", "CherryBlossom_4" } },
            };
            var miudoBioma = new Dictionary<Terreno.Bioma, string[]>
            {
                { Terreno.Bioma.Deserto, new[] { "Rock_Medium_1", "Rock_Medium_3", "Pebble_Round_2", "Plant_6", "DeadTree_4" } },
                { Terreno.Bioma.Neve, new[] { "Rock_Medium_2", "Rock_Big_1", "Pebble_Square_3", "Bush_Common" } },
                { Terreno.Bioma.Vulcao, new[] { "Rock_Medium_1", "Rock_Medium_4", "Rock_Big_2", "Pebble_Round_4", "Plant_5" } },
                { Terreno.Bioma.Floresta, new[] { "Fern_1", "Fern_2", "Mushroom_Common", "Mushroom_RedCap", "Mushroom_Oyster", "Bush_Large", "Plant_7_Big", "Plant_1_Big" } },
                { Terreno.Bioma.Crepusculo, new[] { "Mushroom_RedCap", "Mushroom_Laetiporus", "Flower_6", "Flower_3_Group", "Plant_3", "Fern_2" } },
                { Terreno.Bioma.Montanha, new[] { "Rock_Big_1", "Rock_Big_2", "Rock_Medium_2", "Bush_Common", "Pebble_Square_2" } },
            };
            int arv = 0;
            for (int tent = 0; tent < 90000 && arv < 11000; tent++)
            {
                float x = Mathf.Lerp(Terreno.X0 + 40f, Terreno.X1 - 40f, (float)_rng.NextDouble());
                float z = Mathf.Lerp(Terreno.Z0 + 40f, Terreno.Z1 - 40f, (float)_rng.NextDouble());
                var bio = Terreno.BiomaDe(x, z);
                float dens = 0.18f;
                if (bio == Terreno.Bioma.Campo)
                {
                    float dB = new Vector2(x - Terreno.BOSQUE.x, z - Terreno.BOSQUE.z).magnitude;
                    if (dB < 110f) dens = 0.85f;
                    else if (x < -100f) dens = 0.5f;
                    if (z > 380f && z < 640f) dens = Mathf.Max(dens, 0.45f);
                    if (x > 120f) dens = Mathf.Max(dens, 0.3f);
                }
                else dens = bio == Terreno.Bioma.Floresta ? 0.9f : bio == Terreno.Bioma.Deserto ? 0.07f : bio == Terreno.Bioma.Vulcao ? 0.2f : bio == Terreno.Bioma.Montanha ? 0.32f : bio == Terreno.Bioma.Costa ? 0.25f : 0.35f;
                if (Mathf.PerlinNoise(x * 0.012f + 4f, z * 0.012f) > 0.62f) dens += 0.35f;
                if (_rng.NextDouble() > dens) continue;
                if (Terreno.Ocupado(x, z, 6f)) continue;
                float h = Altura(x, z);
                if (h > 52f) continue;
                string[] lista;
                if (bio != Terreno.Bioma.Campo && arvBioma.TryGetValue(bio, out var lb)) lista = lb;
                else
                {
                    float dB = new Vector2(x - Terreno.BOSQUE.x, z - Terreno.BOSQUE.z).magnitude;
                    lista = dB < 110f || x < -100f ? bosque : (z > 380f && z < 640f) ? brejo : comuns;
                }
                if (Vegetal(lista[_rng.Next(lista.Length)], new Vector3(x, h - 0.15f, z), (float)_rng.NextDouble() * 360f, 0.9f + (float)_rng.NextDouble() * 0.7f, "arvore", false, true)) arv++;
            }
            int mi = 0;
            for (int tent = 0; tent < 60000 && mi < 26000; tent++)
            {
                float x = Mathf.Lerp(Terreno.X0 + 40f, Terreno.X1 - 40f, (float)_rng.NextDouble());
                float z = Mathf.Lerp(Terreno.Z0 + 40f, Terreno.Z1 - 40f, (float)_rng.NextDouble());
                if (Terreno.Ocupado(x, z, 1.5f)) continue;
                float h = Altura(x, z);
                if (h > 40f) continue;
                var bio = Terreno.BiomaDe(x, z);
                string nome;
                if (bio != Terreno.Bioma.Campo && miudoBioma.TryGetValue(bio, out var lm)) nome = lm[_rng.Next(lm.Length)];
                else
                {
                    double rr = _rng.NextDouble();
                    nome = rr < 0.55 ? flores[_rng.Next(flores.Length)] : rr < 0.85 ? arbustos[_rng.Next(arbustos.Length)] : pedras[_rng.Next(pedras.Length)];
                }
                bool pedra = nome.StartsWith("Rock") || nome.StartsWith("Pebble");
                if (Vegetal(nome, new Vector3(x, h - (pedra ? 0.25f : 0.05f), z), (float)_rng.NextDouble() * 360f, pedra ? 0.8f + (float)_rng.NextDouble() : 0.8f + (float)_rng.NextDouble() * 0.6f, pedra ? "pedra" : "folha", !pedra, pedra && nome.StartsWith("Rock"))) mi++;
            }
            Debug.Log($"[Heroi] Floresta: {arv} árvores, {mi} plantas e pedras, {_floresta.partes.Count} partes de malha.");
        }

        // ================================================================== interiores

        class Interior { public Conversavel escriva, rei; public List<GameObject> multidao = new(); public Portal saidaCartorio, saidaPalacio; }

        static void Sala(Transform pai, Vector3 c, float w, float d, float h, Color parede, Color piso)
        {
            var mp = NovoToon("Sala_Parede", parede, null); mp.SetFloat("_OutlineWidth", 0f);
            var mc = NovoToon("Sala_Piso", piso, null); mc.SetFloat("_OutlineWidth", 0f);
            mc.mainTexture = TexturaTabuas(); mc.SetTextureScale("_BaseMap", new Vector2(w / 4f, d / 4f));
            var chao = Primitiva(PrimitiveType.Cube, pai, c + new Vector3(0, -0.1f, 0), new Vector3(w, 0.2f, d), mc); chao.AddComponent<BoxCollider>();
            var teto = Primitiva(PrimitiveType.Cube, pai, c + new Vector3(0, h + 0.1f, 0), new Vector3(w, 0.2f, d), mp); teto.AddComponent<BoxCollider>();
            // paredes de colisão (invisíveis): o que se vê são as peças do kit da vila
            var paredes = new List<GameObject>();
            foreach (var (pos, esc) in new[] { (new Vector3(0, h / 2f, -d / 2f), new Vector3(w, h, 0.3f)), (new Vector3(0, h / 2f, d / 2f), new Vector3(w, h, 0.3f)), (new Vector3(-w / 2f, h / 2f, 0), new Vector3(0.3f, h, d)), (new Vector3(w / 2f, h / 2f, 0), new Vector3(0.3f, h, d)) })
            { var p = Primitiva(PrimitiveType.Cube, pai, c + pos, esc, mp); p.AddComponent<BoxCollider>(); paredes.Add(p); }
            if (!ParedesDoKit(pai, c, w, d, h)) return;   // sem o kit: ficam as paredes lisas de antes
            foreach (var p in paredes) p.GetComponent<Renderer>().enabled = false;
            // vigas no teto
            var viga = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tabua.mat");
            for (float x = -w / 2f + 1.5f; x < w / 2f - 0.5f; x += 2.6f)
                Primitiva(PrimitiveType.Cube, pai, c + new Vector3(x, h - 0.12f, 0), new Vector3(0.28f, 0.24f, d - 0.4f), viga);
            var luz = new GameObject("LuzSala").AddComponent<Light>(); luz.transform.SetParent(pai); luz.transform.position = c + Vector3.up * (h - 0.8f);
            luz.type = LightType.Point; luz.range = Mathf.Max(w, d) * 1.1f; luz.intensity = 2.6f; luz.color = new Color(1f, 0.84f, 0.62f); luz.shadows = LightShadows.Soft;
        }

        /// <summary>
        /// Monta as paredes de dentro com as peças do kit da vila: janelas com luz do dia atrás (um painel que brilha),
        /// porta de verdade no lado da saída (+Z), cantos de madeira. Devolve false se o kit não estiver no projeto.
        /// </summary>
        static bool ParedesDoKit(Transform pai, Vector3 c, float w, float d, float h)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>($"{ARTE}/Kits/Vila/Wall_Plaster_Straight.gltf") && !AssetDatabase.LoadAssetAtPath<GameObject>($"{ARTE}/Kits/Vila/Wall_Plaster_Straight.glb")) return false;
            const float ALT = 3.12f;
            var sala = new GameObject("Paredes da sala").transform; sala.SetParent(pai, false); sala.localPosition = c;
            var dia = NovoToon("Janela_Dia", new Color(1f, 0.96f, 0.85f), null);
            dia.SetFloat("_OutlineWidth", 0f); dia.SetFloat("_Emissao", 1f); dia.SetColor("_EmissaoCor", new Color(1f, 0.92f, 0.75f) * 1.3f);
            if (!AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Janela_Dia.mat")) Salvar(dia, MATS + "/Janela_Dia.mat");
            dia = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Janela_Dia.mat");
            int nx = Mathf.Max(1, Mathf.FloorToInt(w / 2f)), nz = Mathf.Max(1, Mathf.FloorToInt(d / 2f));
            float hx = w / 2f - 0.15f, hz = d / 2f - 0.15f;
            float ox = (w - nx * 2f) / 2f, oz = (d - nz * 2f) / 2f;
            // (origem, direção, giro Godot, peças, é a parede da porta?)  mesmas convenções da CasaVila, mas com a face de fora virada para dentro
            var lados = new (Vector3 origem, Vector3 dir, float yaw, int n, bool porta)[]
            {
                (new Vector3(-hx + ox, 0, -hz), Vector3.right, 0f, nx, false),
                (new Vector3(-hx + ox, 0, hz), Vector3.right, Mathf.PI, nx, true),
                (new Vector3(-hx, 0, -hz + oz), Vector3.forward, Mathf.PI / 2f, nz, false),
                (new Vector3(hx, 0, -hz + oz), Vector3.forward, -Mathf.PI / 2f, nz, false),
            };
            int andares = Mathf.CeilToInt(h / ALT);
            int luzes = 0;
            foreach (var l in lados)
                for (int i = 0; i < l.n; i++)
                    for (int a = 0; a < andares; a++)
                    {
                        var posG = l.origem + l.dir * (1f + 2f * i) + new Vector3(0, a * ALT, 0);
                        bool ehPorta = l.porta && a == 0 && i == (l.n >> 1);
                        bool janela = !ehPorta && !l.porta && a == 0 && i % 2 == 1 && i > 0 && i < l.n - 1;
                        string nome = ehPorta ? "Wall_Plaster_Door_Round" : janela ? "Wall_Plaster_Window_Wide_Round" : "Wall_Plaster_Straight";
                        Kit("Vila", nome, sala, G(posG), GY(l.yaw));
                        if (ehPorta)
                        {
                            Kit("Vila", "DoorFrame_Round_WoodDark", sala, G(posG), GY(l.yaw));
                            Kit("Vila", "Door_1_Round", sala, G(posG + Quaternion.AngleAxis(l.yaw * Mathf.Rad2Deg, Vector3.up) * new Vector3(-0.55f, 0, 0)), GY(l.yaw));
                        }
                        if (janela)
                        {
                            Kit("Vila", "WindowShutters_Wide_Round_Open", sala, G(posG), GY(l.yaw));
                            // luz do dia: painel brilhante logo atrás da janela
                            var fora = Quaternion.AngleAxis(l.yaw * Mathf.Rad2Deg, Vector3.up) * new Vector3(0, 0, -0.7f);
                            var painel = Primitiva(PrimitiveType.Cube, sala, G(posG + fora) + Vector3.up * 1.6f, new Vector3(2.2f, 2.6f, 0.05f), dia);
                            painel.transform.localRotation = Quaternion.Euler(0, GY(l.yaw), 0);
                            painel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                            if (luzes < 4 && (i & 3) == 1)
                            {
                                luzes++;
                                var lz = new GameObject("LuzJanela").AddComponent<Light>(); lz.transform.SetParent(sala, false);
                                lz.transform.localPosition = G(posG - fora * 1.6f) + Vector3.up * 2f;
                                lz.type = LightType.Point; lz.range = 7f; lz.intensity = 1.1f; lz.color = new Color(1f, 0.95f, 0.82f); lz.shadows = LightShadows.None;
                            }
                        }
                    }
            foreach (float cx in new[] { -hx, hx })
                foreach (float cz in new[] { -hz, hz })
                    for (int a = 0; a < andares; a++)
                        Kit("Vila", "Corner_Exterior_Wood", sala, G(new Vector3(cx, a * ALT, cz)), 0f);
            return true;
        }

        /// <summary>Textura de assoalho (tábuas desencontradas), salva uma vez em Gerado.</summary>
        static Texture2D TexturaTabuas()
        {
            string p = GERADO + "/Tabuas_Piso.png";
            var ja = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (ja) return ja;
            const int T = 256, FIL = 8;
            var tex = new Texture2D(T, T, TextureFormat.RGBA32, true);
            var rng = new System.Random(11);
            float alt = T / (float)FIL;
            for (int y = 0; y < T; y++)
            {
                int fil = (int)(y / alt);
                float corte = (float)((fil * 0.37 % 1.0) * T);
                for (int x = 0; x < T; x++)
                {
                    float fy = y - fil * alt;
                    float dx = Mathf.Abs(((x - corte) % T + T) % T);
                    float v = 0.86f + 0.1f * Mathf.PerlinNoise(x * 0.02f + fil * 3.1f, y * 0.35f);   // veio da madeira
                    v *= 0.92f + 0.08f * Mathf.Sin(fil * 1.7f);
                    if (fy < 1.5f || fy > alt - 1.5f) v = 0.5f;                                        // fresta entre tábuas
                    else if (dx < 1.5f || T - dx < 1.5f) v = 0.58f;                                    // emenda
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static Portal Porta(Transform pai, string id, Vector3 pos, Vector3 destino, float yawDestino, string acao)
        {
            var go = new GameObject("Porta " + id); go.transform.SetParent(pai); go.transform.position = pos;
            var p = go.AddComponent<Portal>(); p.id = id; p.destino = destino; p.yawDestino = yawDestino; p.acao = acao;
            return p;
        }

        static Interior Interiores(Transform mundo, Portas portas, out Portal entraCartorio, out Portal entraPalacio)
        {
            var raiz = new GameObject("Interiores").transform; raiz.SetParent(mundo);
            var res = new Interior();
            // cartório
            var c = new Vector3(Terreno.INTERIOR_X, 0, 400);
            Sala(raiz, c, 14f, 12f, 5f, new Color(0.82f, 0.68f, 0.5f), new Color(0.55f, 0.38f, 0.27f));
            var mesa = NovoToon("Mesa", new Color(0.48f, 0.32f, 0.22f), null);
            var balcao = Primitiva(PrimitiveType.Cube, raiz, c + new Vector3(0, 0.45f, -2f), new Vector3(9f, 0.9f, 1f), mesa); balcao.AddComponent<BoxCollider>();
            foreach (float x in new[] { -5.5f, -3.5f, 3.5f, 5.5f }) Kit("Props", "Bookcase_2", raiz, c + new Vector3(x, 0, -5.6f), 0f, 1.15f, "prop");
            Kit("Props", "Book_Stack_1", raiz, c + new Vector3(-1.8f, 0.9f, -2f), 20f, 1f, "prop");
            Kit("Props", "Book_Stack_2", raiz, c + new Vector3(2.6f, 0.9f, -2.1f), -30f, 1f, "prop");
            Kit("Props", "CandleStick_Triple", raiz, c + new Vector3(1.2f, 0.9f, -2.2f), 0f, 1f, "prop");
            Kit("Props", "Coin_Pile_2", raiz, c + new Vector3(3.6f, 0.9f, -1.9f), 0f, 1f, "prop");
            Kit("Props", "Chest_Wood", raiz, c + new Vector3(6f, 0, 1.5f), -90f, 1f, "prop");
            foreach (float x in new[] { -4.5f, 4.5f }) Kit("Props", "Bench", raiz, c + new Vector3(x, 0, 3f), 90f, 0.8f, "prop");
            var escriva = MoradorEm("npc_m1", c + new Vector3(0, 0, -3.2f), 0f, "Idle_Loop", "Escrivã", raiz);
            res.escriva = escriva;
            FilaCartorio(raiz, c);
            res.saidaCartorio = Porta(raiz, "saida_cartorio", c + new Vector3(0, 0, 5.4f), portas.cartorio + new Vector3(-1.5f, 0.2f, 0), -90f, "Sair");
            entraCartorio = Porta(raiz, "cartorio", portas.cartorio, c + new Vector3(0, 0.1f, 4.2f), 180f, "Entrar no Cartório");
            // sala do trono
            var t = new Vector3(Terreno.INTERIOR_X, 0, 600);
            Sala(raiz, t, 22f, 30f, 7f, new Color(0.62f, 0.5f, 0.72f), new Color(0.6f, 0.56f, 0.64f));
            var tapete = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tapete.mat");
            Primitiva(PrimitiveType.Cube, raiz, t + new Vector3(0, 0.01f, 2f), new Vector3(4f, 0.02f, 25f), tapete);
            var coluna = NovoToon("Coluna", new Color(0.88f, 0.86f, 0.92f), null);
            foreach (float x in new[] { -6.5f, 6.5f }) foreach (float z in new[] { -8f, -2f, 4f, 10f })
                { var col = Primitiva(PrimitiveType.Cylinder, raiz, t + new Vector3(x, 3.5f, z), new Vector3(1.2f, 3.5f, 1.2f), coluna); col.AddComponent<CapsuleCollider>(); }
            var ouro = NovoToon("Ouro", new Color(0.95f, 0.75f, 0.3f), null);
            var plat = Primitiva(PrimitiveType.Cube, raiz, t + new Vector3(0, 0.3f, -11.5f), new Vector3(8f, 0.6f, 4f), coluna); plat.AddComponent<BoxCollider>();
            // trono do Blender (o mesmo modelo do capítulo 10, menor); sem ele, a caixa dourada de antes
            var tronoPf = AssetDatabase.LoadAssetAtPath<GameObject>(RAIZ + "/Resources/Cenarios/Trono.prefab");
            float assento = 1.1f;
            if (tronoPf)
            {
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(tronoPf, raiz);
                tr.name = "Trono"; tr.transform.position = t + new Vector3(0, 0.6f, -12.4f); tr.transform.localScale = Vector3.one * 0.6f;
                assento = 0.6f + 1.275f * 0.6f;
            }
            else
            {
                Primitiva(PrimitiveType.Cube, raiz, t + new Vector3(0, 2.1f, -13.2f), new Vector3(2.4f, 3f, 0.6f), ouro);
                Primitiva(PrimitiveType.Cube, raiz, t + new Vector3(0, 0.85f, -12.5f), new Vector3(1.8f, 0.5f, 1.2f), tapete);
            }
            Kit("Props", "Chandelier", raiz, t + new Vector3(0, 6.2f, -2f), 0f, 1.3f, "prop");
            // o Rei sentado no trono (almofada a 1,1 m; a pose sentada tem o quadril ~0,45 m acima dos pés)
            res.rei = MoradorEm("rei", t + new Vector3(0, assento - 0.48f, -12.0f), 0f, "Sitting_Idle_Loop", "Rei Aldemar III", raiz);
            res.rei.girar = false;
            string[] figurantes = { "npc_h1", "npc_h2", "npc_m1" };
            int k = 0;
            foreach (float x in new[] { -5f, -3.6f, -2.2f, 2.2f, 3.6f, 5f })
                foreach (float z in new[] { -5.5f, -3f })
                {
                    var m = MoradorEm(figurantes[k++ % 3], t + new Vector3(x + (float)(_rng.NextDouble() * 0.6 - 0.3), 0, z), 180f, "Idle_Loop", "", raiz);
                    var fig = m.gameObject;
                    Object.DestroyImmediate(m);   // figurante não conversa
                    res.multidao.Add(fig);
                }
            res.saidaPalacio = Porta(raiz, "saida_palacio", t + new Vector3(0, 0, 14.4f), portas.palacio + new Vector3(0, 0.2f, 1.5f), 0f, "Sair");
            entraPalacio = Porta(raiz, "palacio", portas.palacio, t + new Vector3(0, 0.1f, 12.5f), 180f, "Entrar no Palácio");
            return res;
        }

        /// <summary>Morador VRM parado (com animação em loop) que conversa (Conversavel).</summary>
        static Conversavel MoradorEm(string vrm, Vector3 pos, float yaw, string clipe, string nome, Transform pai)
        {
            var raiz = new GameObject(string.IsNullOrEmpty(nome) ? "Figurante" : nome);
            raiz.transform.SetParent(pai);
            raiz.transform.position = Terreno.EhInterior(pos) ? pos : NoChao(pos.x, pos.z, pos.y);
            raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var m = Vrm(vrm, raiz.transform);
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ControladorParado(clipe);
            a.applyRootMotion = false;
            var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.7f; cap.radius = 0.3f; cap.center = new Vector3(0, 0.85f, 0);
            var conv = raiz.AddComponent<Conversavel>(); conv.nome = nome; conv.raio = 2.6f; conv.anim = a;
            return conv;
        }

        // ================================================================== moradores do mundo

        class Gente { public Conversavel arauto, guarda, prefeita, curandeira, cozinheiro, escriturario; }

        static Gente MoradoresMundo(Transform mundo)
        {
            var raiz = new GameObject("Moradores").transform; raiz.SetParent(mundo);
            var g = new Gente();
            Fala F(string q, string t) => new(q, t);
            g.arauto = MoradorEm("npc_h2", new Vector3(-9f, 0.8f, -7f), 60f, "Idle_Talking_Loop", "Arauto", raiz);
            g.arauto.transform.position = new Vector3(-9f, 0.8f, -7f);
            g.guarda = MoradorEm("guarda", Terreno.PALACIO + new Vector3(5.2f, 0, 9f), 0f, "Idle_FoldArms_Loop", "Guarda", raiz);
            var padeiro = MoradorEm("npc_h1", new Vector3(-10f, 0, 8f), 135f, "Idle_Loop", "Padeiro", raiz);
            padeiro.falas = new List<Fala> { F("Padeiro", "Ninguém quer ser herói. O último candidato se fingiu de batata pra fugir do alistamento.") };
            var senhora = MoradorEm("npc_m1", new Vector3(8f, 0, 9f), -135f, "Idle_Loop", "Senhora", raiz);
            senhora.falas = new List<Fala> { F("Senhora", "Rapaz, da próxima vez que for pegar um porco, confira se é um porco.") };
            var ferreiro = MoradorEm("npc_h2", new Vector3(-12f, 0, -1f), 90f, "Idle_FoldArms_Loop", "Ferreiro", raiz);
            ferreiro.falas = new List<Fala> { F("Ferreiro", "Loteria do Herói... No meu tempo, herói se candidatava. Hoje é no sorteio.") };
            var portao = MoradorEm("npc_h1", Terreno.PORTAO_SUL + new Vector3(4.5f, 0, -3f), 180f, "Idle_FoldArms_Loop", "Guarda do Portão", raiz);
            portao.falas = new List<Fala> { F("Guarda do Portão", "Lá fora é campo, taverna e quartel. Mais pro sul, a estrada desce até Brumavale."), F("Guarda do Portão", "A oeste tem o Bosque Velho e o Lago Espelhado. Cuidado com os lobos.") };
            var taverneiro = MoradorEm("npc_h2", Terreno.TAVERNA + new Vector3(7f, 0, 3f), 90f, "Idle_Loop", "Taverneiro", raiz);
            taverneiro.falas = new List<Fala> { F("Taverneiro", "Bem-vindo ao Javali Bêbado! O javali não bebe. A gente que bebe pra esquecer o javali.") };
            var v = Terreno.BRUMAVALE;
            g.prefeita = MoradorEm("prefeita", v + new Vector3(3f, 0, -4f), 180f, "Idle_Talking_Loop", "Prefeita Garoa", raiz);
            g.prefeita.falas = new List<Fala> { F("Prefeita Garoa", "Brumavale agradece, Herói. A névoa continua, mas a ponte não.") };
            g.curandeira = MoradorEm("curandeira", v + new Vector3(-8f, 0, 4f), 90f, "Idle_Loop", "Erva-Doce", raiz);
            g.curandeira.falas = new List<Fala> { F("Erva-Doce", "Ervas do brejo curam quase tudo. Menos azar. Azar é com a sua amiga de branco.") };
            g.cozinheiro = MoradorEm("npc_h1", v + new Vector3(8f, 0, 3f), -90f, "Idle_Loop", "Cozinheiro Brejo", raiz);
            g.cozinheiro.falas = new List<Fala> { F("Cozinheiro Brejo", "Sem ponte, sem comida. É sopa de névoa todo dia.") };
            g.escriturario = MoradorEm("escriturario", Terreno.PONTE_TURVA + new Vector3(3.2f, 0, -14f), 180f, "Idle_FoldArms_Loop", "Escriturário", raiz);
            g.escriturario.falas = new List<Fala> { F("Escriturário", "Ponte interditada para vistoria. Prazo: indeterminado.") };
            return g;
        }

        // ================================================================== estátuas, ninhos e o porco

        static Material _pedraEstatua;

        static void Estatuas(Transform mundo)
        {
            var raiz = new GameObject("Estatuas").transform; raiz.SetParent(mundo);
            _pedraEstatua = NovoToon("Estatua_Pedra", new Color(0.8f, 0.78f, 0.74f), null); Salvar(_pedraEstatua, MATS + "/Estatua_Pedra.mat");
            // uma por reino: Pedraluz e Brumavale aqui; as dos outros reinos nascem com as vilas (MontarRegioes)
            EstatuaEm(raiz, "praca", "Pedraluz", new Vector3(6f, 0, -11f), 180f);
            EstatuaEm(raiz, "brumavale", "Brumavale", Terreno.BRUMAVALE + new Vector3(6f, 0, -30f), 0f);
        }

        static void EstatuaEm(Transform pai, string id, string nome, Vector3 p, float yaw)
        {
            if (_pedraEstatua == null) _pedraEstatua = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Estatua_Pedra.mat");
            var pedra = _pedraEstatua;
            var go = new GameObject("Estatua " + nome); go.transform.SetParent(pai);
            go.transform.position = NoChao(p.x, p.z); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var tripo = Peca("EstatuaViagem", go.transform, go.transform.position, yaw, 0f, 4.2f, false);
            if (tripo == null)
            {
                Primitiva(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.3f, 1.8f), pedra);
                Primitiva(PrimitiveType.Cylinder, go.transform, new Vector3(0, 1.3f, 0), new Vector3(0.6f, 0.8f, 0.6f), pedra);
            }
            var cr = NovoToon("Estatua_Cristal_" + id, new Color(0.6f, 0.85f, 1f), null); cr.SetFloat("_Emissao", 1f); cr.SetColor("_EmissaoCor", new Color(0.05f, 0.05f, 0.08f));
            Salvar(cr, MATS + "/Toon/Estatua_" + id + ".mat");
            var cristal = Primitiva(PrimitiveType.Cube, go.transform, new Vector3(0, tripo ? 4.9f : 2.75f, 0), new Vector3(0.6f, 0.9f, 0.6f), cr);
            cristal.transform.localRotation = Quaternion.Euler(45, 0, 45);
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up * (tripo ? 5f : 2.8f);
            luz.type = LightType.Point; luz.range = 7f; luz.shadows = LightShadows.None;
            Caixa(go, new Vector3(1.8f, 2.4f, 1.8f), new Vector3(0, 1.2f, 0));
            var e = go.AddComponent<Estatua>(); e.id = id; e.nome = nome; e.luz = luz; e.cristal = cristal.GetComponent<Renderer>();
            NomeLugar(go.transform, "Estátua de " + nome, go.transform.position, 6f);
        }

        static void Ninhos(Transform mundo, Dictionary<string, GameObject> pf)
        {
            var raiz = new GameObject("Ninhos").transform; raiz.SetParent(mundo);
            void N(Vector3 p, int qtd, int etapa, int nivel, params string[] tipos)
            {
                var go = new GameObject("Ninho " + string.Join("+", tipos)); go.transform.SetParent(raiz); go.transform.position = NoChao(p.x, p.z);
                var n = go.AddComponent<Ninho>();
                var l = new List<GameObject>(); foreach (var t in tipos) if (pf.TryGetValue(t, out var x)) l.Add(x);
                n.tipos = l.ToArray(); n.quantidade = qtd; n.etapaMinima = etapa; n.nivelExtra = nivel;
            }
            N(Terreno.CAMPO + new Vector3(10, 0, 30), 3, 6, 0, "javali");
            N(new Vector3(60, 0, 125), 3, 9, 0, "lobo");
            N(new Vector3(-60, 0, 170), 3, 9, 0, "lobo", "javali");
            N(new Vector3(-150, 0, 170), 4, 10, 1, "lobo", "morcego");
            N(new Vector3(-210, 0, 250), 4, 10, 1, "lobo", "lobo", "morcego");
            N(new Vector3(-200, 0, 100), 3, 10, 1, "caranguejo");
            N(new Vector3(-250, 0, 20), 3, 10, 1, "caranguejo", "sapo");
            N(new Vector3(40, 0, 285), 3, 10, 1, "sapo");
            N(new Vector3(-40, 0, 330), 3, 10, 1, "sapo", "javali");
            N(new Vector3(190, 0, 150), 2, 10, 2, "golem", "javali");
            N(new Vector3(230, 0, 260), 3, 10, 2, "escorpiao", "javali");
            N(new Vector3(120, 0, 60), 3, 10, 1, "javali");
            N(new Vector3(60, 0, 420), 3, 12, 2, "sapo", "espirito");
            N(new Vector3(-90, 0, 520), 3, 20, 2, "sapo_gigante", "sapo");
            N(new Vector3(0, 0, 600), 4, 20, 3, "burocrata", "soldado");
        }

        static GameObject PrefabPorco()
        {
            var raiz = new GameObject("Porco");
            raiz.layer = _camadaPersonagem;
            var cc = raiz.AddComponent<CharacterController>(); cc.height = 0.7f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.37f, 0);
            var pig = Kit("Monstros", "Pig", raiz.transform, Vector3.zero, 0f, 1f, "monstro");
            var p = raiz.AddComponent<Porco>();
            if (pig)
            {
                var b = new Bounds(pig.transform.position, Vector3.zero); bool tem = false;
                foreach (var r in pig.GetComponentsInChildren<Renderer>()) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
                if (b.size.y > 0.01f) pig.transform.localScale = Vector3.one * (0.6f / b.size.y);
                p.anim = pig.GetComponentInChildren<Animation>();
                if (p.anim)
                {
                    foreach (AnimationState s in p.anim)
                    {
                        string n = s.name.ToLowerInvariant();
                        if (n.Contains("run") || n.Contains("gallop")) p.animCorrer = s.name;
                        else if (n.Contains("walk") && p.animCorrer == "") p.animCorrer = s.name;
                        else if (n.Contains("idle") && p.animParado == "") p.animParado = s.name;
                    }
                    p.anim.playAutomatically = true;
                }
                Camada(pig, _camadaPersonagem);
            }
            var pref = PrefabUtility.SaveAsPrefabAsset(raiz, ARTE + "/Prefabs/Porco.prefab");
            Object.DestroyImmediate(raiz);
            return pref;
        }
    }
}
#endif
#if UNITY_EDITOR
namespace Heroi.Editor
{
    public static partial class MontarFatia
    {
        /// <summary>
        /// Junta as malhas estáticas por material em blocos de "celula" metros (uma casa do kit tem ~80 peças; cada árvore é um objeto).
        /// Mantém colisores, luzes e scripts; só os MeshRenderer/MeshFilter viram malhas combinadas.
        /// </summary>
        /// <summary>
        /// Rede de segurança: árvores e pedras grandes postas pelo kit (fora da Floresta) que ficaram sem colisão
        /// ganham uma cápsula no tronco ou uma caixa. Mato, flores e pedrinhas continuam atravessáveis.
        /// </summary>
        static void GarantirColisores(Transform mundo)
        {
            string[] sim = { "tree", "pine", "birch", "palm", "palmeira", "cact", "rock", "stump", "log", "arvore", "pinheiro", "boulder", "cliff", "rocha" };
            string[] nao = { "pebble", "grass", "flower", "bush", "fern", "plant", "mushroom", "clover", "petal", "leaf", "folha", "pedrinha" };
            int n = 0;
            var feitos = new HashSet<Transform>();
            foreach (var mr in mundo.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                string nome = (mf.sharedMesh.name + " " + mr.name + " " + (mr.transform.parent ? mr.transform.parent.name : "")).ToLowerInvariant();
                if (!sim.Any(nome.Contains) || nao.Any(nome.Contains)) continue;
                // a raiz da peça: sobe enquanto o pai também for parte do mesmo modelo
                var raiz = mr.transform;
                while (raiz.parent && raiz.parent != mundo && raiz.parent.GetComponentsInChildren<MeshRenderer>(true).Length <= 6 && raiz.parent.childCount <= 6) raiz = raiz.parent;
                if (feitos.Contains(raiz)) continue;
                feitos.Add(raiz);
                if (raiz.GetComponentInChildren<Collider>(true) || raiz.GetComponentInParent<Collider>(true)) continue;
                var b = new Bounds(mr.bounds.center, Vector3.zero);
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
                if (b.size.y < 1.2f && Mathf.Max(b.size.x, b.size.z) < 1.5f) continue;   // pequeno demais para bloquear
                var c = new GameObject("C"); c.transform.SetParent(raiz, true); c.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                bool pedra = nome.Contains("rock") || nome.Contains("boulder") || nome.Contains("cliff") || nome.Contains("rocha");
                if (pedra) { var bx = c.AddComponent<BoxCollider>(); bx.size = new Vector3(b.size.x * 0.8f, b.size.y * 0.85f, b.size.z * 0.8f); bx.center = Vector3.up * b.size.y * 0.42f; }
                else { var cp = c.AddComponent<CapsuleCollider>(); cp.radius = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.12f, 0.25f, 1.2f); cp.height = Mathf.Max(b.size.y, 2f); cp.center = Vector3.up * cp.height * 0.5f; }
                n++;
            }
            Debug.Log($"[Heroi] Colisão garantida em {n} árvores/pedras soltas.");
        }

        static void Combinar(UnityEngine.Transform raiz, float celula, params string[] excluir)
        {
            foreach (var t in raiz.GetComponentsInChildren<UnityEngine.Transform>(true))
                if (t && UnityEditor.PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                    UnityEditor.PrefabUtility.UnpackPrefabInstance(t.gameObject, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            var grupos = new System.Collections.Generic.Dictionary<(UnityEngine.Material, int, UnityEngine.Rendering.ShadowCastingMode, UnityEngine.Vector2Int), System.Collections.Generic.List<UnityEngine.CombineInstance>>();
            var contagem = new System.Collections.Generic.Dictionary<(UnityEngine.Material, int, UnityEngine.Rendering.ShadowCastingMode, UnityEngine.Vector2Int), int>();
            var remover = new System.Collections.Generic.List<UnityEngine.MeshRenderer>();
            foreach (var mr in raiz.GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
            {
                bool fora = false;
                for (var p = mr.transform; p != null && p != raiz; p = p.parent)
                    foreach (var e in excluir) if (p.name.StartsWith(e)) fora = true;
                if (fora || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<UnityEngine.MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                var mesh = mf.sharedMesh; var mats = mr.sharedMaterials;
                var c = mr.bounds.center;
                var cel = new UnityEngine.Vector2Int(UnityEngine.Mathf.FloorToInt(c.x / celula), UnityEngine.Mathf.FloorToInt(c.z / celula));
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = mats.Length == 0 ? null : mats[UnityEngine.Mathf.Min(s, mats.Length - 1)];
                    if (mat == null) continue;
                    var k = (mat, mr.gameObject.layer, mr.shadowCastingMode, cel);
                    if (!grupos.TryGetValue(k, out var l)) { l = new System.Collections.Generic.List<UnityEngine.CombineInstance>(); grupos[k] = l; contagem[k] = 0; }
                    l.Add(new UnityEngine.CombineInstance { mesh = mesh, subMeshIndex = s, transform = mr.localToWorldMatrix });
                }
                remover.Add(mr);
            }
            var pasta = GERADO + "/Combinado";
            if (!UnityEditor.AssetDatabase.IsValidFolder(pasta)) UnityEditor.AssetDatabase.CreateFolder(GERADO, "Combinado");
            var destino = new UnityEngine.GameObject("Combinado " + raiz.name).transform; destino.SetParent(raiz, false);
            int n = 0;
            UnityEditor.AssetDatabase.StartAssetEditing();
            try {
            foreach (var kv in grupos)
            {
                var m = new UnityEngine.Mesh { name = "Comb_" + raiz.name + "_" + n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                m.tangents = new UnityEngine.Vector4[0];   // o toon não usa tangente: malha menor
                UnityEditor.AssetDatabase.CreateAsset(m, $"{pasta}/{Limpo(raiz.name)}_{n}.asset");
                var go = new UnityEngine.GameObject(m.name); go.transform.SetParent(destino, false);
                go.layer = kv.Key.Item2;
                go.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = kv.Key.Item1; r.shadowCastingMode = kv.Key.Item3;
                n++;
            }
            } finally { UnityEditor.AssetDatabase.StopAssetEditing(); }
            foreach (var mr in remover)
            {
                if (!mr) continue;
                var mf = mr.GetComponent<UnityEngine.MeshFilter>();
                UnityEngine.Object.DestroyImmediate(mr);
                if (mf) UnityEngine.Object.DestroyImmediate(mf);
            }
            UnityEngine.Debug.Log($"[Heroi] {raiz.name}: {remover.Count} objetos viraram {n} malhas combinadas.");
        }
    }
}
#endif
