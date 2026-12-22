#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    /// <summary>
    /// O reino inteiro: chão em pedaços, os 8 reinos novos (vilas com casas do Tripo, praça, barracas, estátua de viagem,
    /// moradores com missões, gente andando, ninhos de monstros e marcos de cada bioma), casas entráveis
    /// (salas compartilhadas) e os figurantes com variações de cor.
    /// </summary>
    public static partial class MontarFatia
    {
        // a frente (porta) das casas do Tripo: +Z do modelo
        const float FRENTE_TRIPO = 1f;

        // ================================================================== chão em pedaços

        static MeshCollider ChaoMundo()
        {
            const float PASSO = 4f, PEDACO = Terreno.PEDACO_CHAO;
            var raiz = new GameObject("Chao");
            var mat = NovoToon("Chao", Color.white, null);
            mat.SetFloat("_UsarVertCor", 1f);
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetColor("_ShadeColor", new Color(0.66f, 0.70f, 0.86f));
            mat.SetFloat("_RimForca", 0f);
            mat.SetFloat("_Faixa", -0.05f);
            mat.mainTexture = TexturaRuido();
            mat = Salvar(mat, MATS + "/Chao.mat");
            string pasta = GERADO + "/Chao";
            if (AssetDatabase.IsValidFolder(pasta)) AssetDatabase.DeleteAsset(pasta);
            AssetDatabase.CreateFolder(GERADO, "Chao");
            MeshCollider meio = null;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (float px = Terreno.X0; px < Terreno.X1 + 400f; px += PEDACO)
                    for (float pz = Terreno.Z0; pz < Terreno.Z1; pz += PEDACO)
                    {
                        // mar aberto a leste: só água (sem chão) depois da borda
                        if (px > Terreno.X1) continue;
                        // pedaços com rio, lago ou praia usam vértices a cada 2 m: com 4 m a margem furava a água em pontas
                        float passo = Terreno.PassoChao(px + PEDACO * 0.5f, pz + PEDACO * 0.5f);
                        int n = Mathf.RoundToInt(PEDACO / passo) + 1, fino = Mathf.RoundToInt(PASSO / passo);
                        var v = new Vector3[n * n]; var c = new Color[n * n]; var uv = new Vector2[n * n];
                        for (int iz = 0; iz < n; iz++)
                            for (int ix = 0; ix < n; ix++)
                            {
                                float x = px + ix * passo, z = pz + iz * passo;
                                float h = Terreno.Altura(x, z);
                                // na borda, segue a grade de 4 m para encaixar sem fresta no pedaço vizinho
                                if ((ix == 0 || ix == n - 1) && iz % fino != 0) h = (Terreno.Altura(x, z - passo) + Terreno.Altura(x, z + passo)) * 0.5f;
                                else if ((iz == 0 || iz == n - 1) && ix % fino != 0) h = (Terreno.Altura(x - passo, z) + Terreno.Altura(x + passo, z)) * 0.5f;
                                int i = iz * n + ix;
                                v[i] = new Vector3(x - px, h, z - pz);
                                uv[i] = new Vector2(x, z) * 0.25f;
                                c[i] = Terreno.Cor(x, z, h);
                            }
                        var t = new int[(n - 1) * (n - 1) * 6]; int k = 0;
                        for (int iz = 0; iz < n - 1; iz++)
                            for (int ix = 0; ix < n - 1; ix++)
                            {
                                int a = iz * n + ix, b = a + 1, d = a + n, e = d + 1;
                                t[k++] = a; t[k++] = d; t[k++] = b; t[k++] = b; t[k++] = d; t[k++] = e;
                            }
                        var m = new Mesh { name = $"Chao_{px}_{pz}", indexFormat = IndexFormat.UInt32 };
                        m.vertices = v; m.colors = c; m.uv = uv; m.triangles = t;
                        m.RecalculateNormals();
                        m = Enxuta(m, true);
                        AssetDatabase.CreateAsset(m, $"{pasta}/Chao_{(int)px}_{(int)pz}.asset");
                        var go = new GameObject(m.name); go.transform.SetParent(raiz.transform);
                        go.transform.position = new Vector3(px, 0, pz);
                        go.AddComponent<MeshFilter>().sharedMesh = m;
                        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                        var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
                        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                        if (px <= 0 && px + PEDACO > 0 && pz <= 0 && pz + PEDACO > 0) meio = mc;
                    }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return meio;
        }

        // ================================================================== peças do Tripo

        /// <summary>Dois modelos têm a porta na lateral: giram para ela ficar de frente para a praça (o "Entrar" aparecia diante de uma janela).</summary>
        static float GiroDaPorta(string nome) => nome == "CasaDeserto" ? -90f : nome == "CasaComercio" ? 90f : 0f;

        /// <summary>Peça de cenário do Tripo (casa, poço, barraca...) com a largura (ou altura) pedida. Colisor na caixa local.</summary>
        static GameObject Peca(string nome, Transform pai, Vector3 pos, float yaw, float largura, float altura = 0f, bool colisor = true)
        {
            var pf = TripoModelos.Cenario(nome);
            if (pf == null) return null;
            yaw += GiroDaPorta(nome);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
            go.transform.position = pos; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float esc = altura > 0f ? altura / Mathf.Max(0.01f, b.size.y) : largura / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
            if (colisor)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(b.size.x * 0.86f, b.size.y, b.size.z * 0.86f);
            }
            if (nome.StartsWith("Casa") && nome != "CasaBosque")
            {
                // por dentro: divisórias escuras (as janelas do modelo são furadas) e, na casa de neve, o frontão de trás fechado com tábuas
                void Dentro(string rotulo, Mesh malha, Material mat)
                {
                    if (!malha) return;
                    var m = new GameObject(rotulo); m.transform.SetParent(go.transform, false);
                    m.AddComponent<MeshFilter>().sharedMesh = malha;
                    var mr = m.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                }
                Dentro("Miolo", Divisorias(nome, pf), MaterialMiolo());
                if (nome == "CasaNeve" || nome == "CasaComercio") Dentro("Frontao", Frontao(nome, pf), MaterialFrontao());
            }
            if (nome == "CasaBosque" || nome == "CasaVento" || nome == "CasaComercio")
            {
                if (!_semGramado.TryGetValue(nome, out var g)) { var mal = SemGramado(nome, pf, out float alt); _semGramado[nome] = g = (mal, alt); }
                var mf = go.GetComponentInChildren<MeshFilter>(); if (g.malha && mf && mf.name != "Miolo") mf.sharedMesh = g.malha;
                if (g.altura > 0f) go.transform.position += Vector3.down * (g.altura * esc + 0.02f);
            }
            if (colisor && nome.StartsWith("Casa"))
            {
                float chao = b.min.y - pos.y + (_semGramado.TryGetValue(nome, out var sg) ? sg.altura : 0f);   // b foi medido antes de afundar o gramado
                AjustarColisaoDaCasa(nome, go, chao, esc);
            }
            go.transform.localScale = Vector3.one * esc;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (nome == "CasaBosque" && _semGramado.TryGetValue(nome, out var gb)) Montinho(go, pai, gb.altura);
            Estatico(go);
            return go;
        }

        /// <summary>
        /// A parede invisível acompanha a parede que se vê, medida na altura do corpo. A árvore-casa é redonda (antes uma
        /// caixa estreita deixava o herói e a câmera entrarem até 1 m no tronco): ganha um casco no formato do tronco.
        /// Nas outras, a caixa só cresce onde a parede passava dela. chao e a saída são na escala 1 do modelo.
        /// </summary>
        static void AjustarColisaoDaCasa(string nome, GameObject go, float chao, float esc)
        {
            var bc = go.GetComponent<BoxCollider>(); if (!bc) return;
            var pts = new List<Vector2>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (!m || mf.name == "Miolo" || mf.name == "Frontao") continue;
                var mtx = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var copia = Legivel(m);   // o modelo importado não se deixa ler direto
                var v = copia.vertices; for (int i = 0; i < v.Length; i++) v[i] = mtx.MultiplyPoint3x4(v[i]);
                var t = copia.triangles; Object.DestroyImmediate(copia);
                foreach (float metros in new[] { 0.45f, 1f, 1.6f })
                {
                    float h = chao + metros / esc;
                    for (int i = 0; i < t.Length; i += 3)
                        for (int e = 0; e < 3; e++)
                        {
                            Vector3 a = v[t[i + e]], c = v[t[i + (e + 1) % 3]];
                            if ((a.y - h) * (c.y - h) >= 0f) continue;
                            var p = Vector3.Lerp(a, c, (h - a.y) / (c.y - a.y));
                            pts.Add(new Vector2(p.x, p.z));
                        }
                }
            }
            if (pts.Count < 12) { Debug.LogWarning("[Heroi] Sem parede para medir: " + nome); return; }
            var meio = new Vector2(bc.center.x, bc.center.z);
            if (nome != "CasaBosque")
            {
                float mx = 0f, mz = 0f;
                foreach (var p in pts) { mx = Mathf.Max(mx, Mathf.Abs(p.x - meio.x)); mz = Mathf.Max(mz, Mathf.Abs(p.y - meio.y)); }
                bc.size = new Vector3(Mathf.Max(bc.size.x, mx * 2f), bc.size.y, Mathf.Max(bc.size.z, mz * 2f));
                return;
            }
            const int N = 32;
            var raio = new float[N];
            foreach (var p in pts)
            {
                var d = p - meio; int s = (int)((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (2f * Mathf.PI) * N) % N;
                raio[s] = Mathf.Max(raio[s], d.magnitude);
            }
            var ordem = raio.Where(r => r > 0f).OrderBy(r => r).ToList();
            float mediana = ordem[ordem.Count / 2], teto = ordem[(int)(ordem.Count * 0.85f)];   // raiz ou galho solto não vira parede
            var vert = new Vector3[N * 2]; var tri = new List<int>();
            float y0 = chao - 0.6f / esc, y1 = chao + 4f / esc;
            for (int i = 0; i < N; i++)
            {
                float r = raio[i] <= 0f ? mediana : Mathf.Clamp(raio[i], mediana * 0.8f, teto);
                float ang = (i + 0.5f) / N * 2f * Mathf.PI - Mathf.PI;
                float x = meio.x + Mathf.Cos(ang) * r, z = meio.y + Mathf.Sin(ang) * r;
                vert[i] = new Vector3(x, y0, z); vert[N + i] = new Vector3(x, y1, z);
                int j = (i + 1) % N;
                tri.AddRange(new[] { i, N + i, j, j, N + i, N + j });
                if (i > 0 && i < N - 1) tri.AddRange(new[] { 0, i, i + 1, N, N + i + 1, N + i });
            }
            var casco = new Mesh { name = "Colisao_" + nome, vertices = vert, triangles = tri.ToArray() };
            casco.RecalculateBounds();
            if (!AssetDatabase.IsValidFolder(GERADO + "/Colisao")) AssetDatabase.CreateFolder(GERADO, "Colisao");
            casco = Salvar(casco, $"{GERADO}/Colisao/{nome}.asset");
            Object.DestroyImmediate(bc);
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = casco; mc.convex = true;
        }

        // ---- medir o modelo por dentro com raios (o modelo vai para longe, ganha um colisor de malha e some no fim)
        static readonly Vector3 LONGE = new(0, 4000f, 0);

        /// <summary>Cópia que o colisor consegue ler (os modelos são importados sem cópia na memória).</summary>
        static Mesh Legivel(Mesh m)
        {
            using var dados = MeshUtility.AcquireReadOnlyMeshData(m); var d = dados[0];
            var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
            var t = new List<int>();
            for (int s = 0; s < d.subMeshCount; s++) { var i = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(i, s); foreach (int k in i) t.Add(k); i.Dispose(); }
            var c = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; c.SetVertices(v); c.SetTriangles(t, 0); v.Dispose(); return c;
        }

        static T ComModeloLonge<T>(GameObject pf, System.Func<Bounds, T> medir)
        {
            var go = (GameObject)Object.Instantiate(pf, LONGE, Quaternion.identity); go.transform.localScale = Vector3.one;
            bool antes = Physics.queriesHitBackfaces;
            try
            {
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = Legivel(mf.sharedMesh);
                Physics.queriesHitBackfaces = true; Physics.SyncTransforms();
                var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                return medir(b);
            }
            finally { Physics.queriesHitBackfaces = antes; Object.DestroyImmediate(go); }
        }

        /// <summary>Anda de dentro para fora contando faces: devolve a distância até a casca, sem parar em viga ou móvel (-1: saiu por uma abertura).</summary>
        static float AteACasca(Vector3 de, Vector3 dir, float max, float folga)
        {
            int dentro = 1; float d = 0f;
            for (int i = 0; i < 40 && Physics.Raycast(de + dir * d, dir, out var hit, max - d); i++)
            {
                d += hit.distance; dentro += Vector3.Dot(hit.normal, dir) > 0f ? -1 : 1;
                if (dentro <= 0) return Mathf.Max(0f, d - max * folga);
                d += 0.003f;
            }
            return -1f;
        }

        /// <summary>Folha recortada pela casca: em cada linha mede quanto cabe para os dois lados. Linha fora do telhado (ao lado da chaminé) não entra.</summary>
        static void Folha(List<Vector3> v, List<int> t, Bounds b, System.Func<float, Vector3> ponto, Vector3 dir, float meio, int n, float ini, float fim, float folga)
        {
            var a = new float[n]; var z = new float[n]; var fora = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var p = ponto(Mathf.Lerp(ini, fim, i / (n - 1f)));
                if (!Physics.Raycast(p, Vector3.up, b.size.y * 1.2f)) { fora[i] = true; continue; }
                a[i] = AteACasca(p, -dir, meio * 1.1f, folga); z[i] = AteACasca(p, dir, meio * 1.1f, folga);
            }
            // onde o raio saiu por porta, janela ou frontão vale a menor medida dos vizinhos
            foreach (var l in new[] { a, z })
            {
                var copia = (float[])l.Clone();
                for (int i = 0; i < n; i++)
                {
                    if (copia[i] >= 0f) continue;
                    float m = float.MaxValue;
                    for (int k = 1; k < n && m == float.MaxValue; k++)
                    {
                        if (i - k >= 0 && !fora[i - k] && copia[i - k] >= 0f) m = Mathf.Min(m, copia[i - k]);
                        if (i + k < n && !fora[i + k] && copia[i + k] >= 0f) m = Mathf.Min(m, copia[i + k]);
                    }
                    l[i] = m < float.MaxValue ? m : 0f;
                }
            }
            for (int i = 0; i + 1 < n; i++)
            {
                if (fora[i] || fora[i + 1] || a[i] + z[i] < 0.01f || a[i + 1] + z[i + 1] < 0.01f) continue;
                Vector3 p0 = ponto(Mathf.Lerp(ini, fim, i / (n - 1f))) - LONGE, p1 = ponto(Mathf.Lerp(ini, fim, (i + 1) / (n - 1f))) - LONGE; int k = v.Count;
                v.Add(p0 - dir * a[i]); v.Add(p0 + dir * z[i]); v.Add(p1 + dir * z[i + 1]); v.Add(p1 - dir * a[i + 1]);
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
        }

        static Mesh MalhaDe(string nome, List<Vector3> v, List<int> t)
        {
            if (v.Count < 8) return null;
            var m = new Mesh { name = nome }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Divisórias internas (duas em pé, cruzadas, e um forro) recortadas pela parte de dentro da casca: quem olha pela janela vê um interior escuro, e não o outro lado da rua.</summary>
        static Mesh Divisorias(string nome, GameObject pf)
        {
            string cam = ARTE + "/Gerado/Dentro_" + nome + ".asset"; var feita = AssetDatabase.LoadAssetAtPath<Mesh>(cam); if (feita) return feita;
            var malha = ComModeloLonge(pf, b =>
            {
                var v = new List<Vector3>(); var t = new List<int>(); var c = b.center;
                float y0 = b.min.y + b.size.y * 0.03f, y1 = b.min.y + b.size.y * 0.97f;
                Folha(v, t, b, y => new Vector3(c.x, y, c.z), Vector3.right, b.extents.x, 34, y0, y1, 0.03f);
                Folha(v, t, b, y => new Vector3(c.x, y, c.z), Vector3.forward, b.extents.z, 34, y0, y1, 0.03f);
                Folha(v, t, b, z => new Vector3(c.x, b.min.y + b.size.y * 0.4f, z), Vector3.right, b.extents.x, 16, c.z - b.extents.z * 0.6f, c.z + b.extents.z * 0.6f, 0.03f);
                return MalhaDe("Dentro_" + nome, v, t);
            });
            Debug.Log($"[Heroi] Divisórias de {nome}: {(malha ? malha.vertexCount : 0)} vértices");
            return malha ? Salvar(malha, cam) : null;
        }

        /// <summary>Fecha os frontões que o modelo trouxe abertos: um painel de tábuas logo atrás da parede, do meio da altura até dentro da espessura do telhado.</summary>
        static Mesh Frontao(string nome, GameObject pf)
        {
            string cam = ARTE + "/Gerado/Frontao_" + nome + ".asset"; var feito = AssetDatabase.LoadAssetAtPath<Mesh>(cam); if (feito) return feito;
            var malha = ComModeloLonge(pf, b =>
            {
                const int N = 44; var v = new List<Vector3>(); var t = new List<int>(); var c = b.center; float y0 = b.min.y + b.size.y * 0.3f;
                float Parede(Vector3 de, Vector3 dir, float max) => Physics.Raycast(de, dir, out var h, max) ? h.distance : -1f;
                foreach (float lado in new[] { -1f, 1f })
                {
                    // onde fica a parede deste lado e quanto cabe entre as laterais
                    float d = -1f; foreach (float k in new[] { 0.12f, -0.12f, 0.2f, -0.2f }) d = Mathf.Max(d, Parede(new Vector3(c.x + b.extents.x * k, y0, c.z), Vector3.forward * lado, b.extents.z * 1.05f));
                    if (d <= 0f) continue;
                    float z = c.z + lado * (d - b.size.z * 0.004f);
                    // meia largura: de fora para dentro, a medida que mais se repete em várias alturas e nos dois lados (bandeira alonga, janela encurta)
                    var medidas = new List<float>(); float longe = b.extents.x * 1.05f;
                    foreach (float k in new[] { 0.16f, 0.2f, 0.24f, 0.28f, 0.32f, 0.36f }) foreach (float s in new[] { -1f, 1f }) { float m = Parede(new Vector3(c.x + s * longe, b.min.y + b.size.y * k, z), Vector3.left * s, longe); if (m > 0f) medidas.Add(longe - m - b.size.x * 0.012f); }
                    if (medidas.Count == 0) continue;
                    float larg = 0f; int votos = 0; foreach (float m in medidas) { int n = medidas.Count(o => Mathf.Abs(o - m) < b.size.x * 0.03f); if (n > votos || n == votos && m > larg) { votos = n; larg = m; } }
                    float esq = larg, dir = larg; int ini = v.Count;
                    for (int i = 0; i < N; i++)
                    {
                        float x = c.x + Mathf.Lerp(-esq, dir, i / (N - 1f)); float topo = y0;
                        // (a primeira face de cima para baixo é o telhado)
                        if (Physics.Raycast(new Vector3(x, b.max.y + 1f, z), Vector3.down, out var h, b.size.y + 1f)) topo = Mathf.Max(y0, h.point.y - b.size.y * 0.028f);
                        v.Add(new Vector3(x, y0, z) - LONGE); v.Add(new Vector3(x, topo, z) - LONGE);
                        if (i > 0) { int k = ini + i * 2; t.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 }); }
                    }
                }
                return MalhaDe("Frontao_" + nome, v, t);
            });
            Debug.Log($"[Heroi] Frontão de {nome}: {(malha ? malha.vertexCount : 0)} vértices");
            return malha ? Salvar(malha, cam) : null;
        }

        /// <summary>
        /// Três modelos vieram com um pedaço de gramado próprio embaixo, de um verde que não é o de reino nenhum. A tampa desce para baixo da terra e a casa
        /// entra afundada na altura dela. Na árvore-casa o bloco sai inteiro (sobe até 1 m atrás do tronco): no lugar vai um Montinho com a grama do bosque.
        /// </summary>
        static Mesh SemGramado(string nome, GameObject pf, out float altura)
        {
            altura = 0f; var mf0 = pf.GetComponentInChildren<MeshFilter>(); if (!mf0) return null;
            string cam = ARTE + "/Gerado/SemGramado_" + nome + ".asset";
            using var dados = MeshUtility.AcquireReadOnlyMeshData(mf0.sharedMesh); var d = dados[0]; int nv = d.vertexCount;
            var pv = new Unity.Collections.NativeArray<Vector3>(nv, Unity.Collections.Allocator.Temp); d.GetVertices(pv);
            var pn = new Unity.Collections.NativeArray<Vector3>(nv, Unity.Collections.Allocator.Temp); d.GetNormals(pn);
            var pu = new Unity.Collections.NativeArray<Vector2>(nv, Unity.Collections.Allocator.Temp); d.GetUVs(0, pu);
            var ix = new Unity.Collections.NativeArray<int>(d.GetSubMesh(0).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, 0);
            var tex = new Texture2D(2, 2); string arq = $"{ARTE}/Tripo/Cenario/{nome}/{nome}_tex.jpg"; if (System.IO.File.Exists(arq)) tex.LoadImage(System.IO.File.ReadAllBytes(arq));
            var M = mf0.transform.localToWorldMatrix; var w = new Vector3[nv]; Vector3 mn = Vector3.one * 1e9f, mx = -mn;
            for (int i = 0; i < nv; i++) { w[i] = M.MultiplyPoint3x4(pv[i]); mn = Vector3.Min(mn, w[i]); mx = Vector3.Max(mx, w[i]); }
            var tam = mx - mn; float H = tam.y;
            Vector3Int Chave(Vector3 p) => Vector3Int.RoundToInt(p * 2000f);
            var descer = new HashSet<Vector3Int>(); var alturas = new List<float>(); int achou = 0; var ficam = new List<int>(ix.Length); bool bosque = nome == "CasaBosque"; if (bosque) _tampaBosque.Clear();
            float Matiz(int i, out float s) { var u = (pu[ix[i]] + pu[ix[i + 1]] + pu[ix[i + 2]]) / 3f; Color.RGBToHSV(tex.GetPixelBilinear(u.x, u.y), out float h, out s, out _); return h * 360f; }
            // retângulo do bloco: sai das faces grandes de cima
            float bx0 = 9f, bx1 = -9f, bz0 = 9f, bz1 = -9f;
            for (int i = 0; bosque && i < ix.Length; i += 3)
            {
                Vector3 a = w[ix[i]], b = w[ix[i + 1]], c = w[ix[i + 2]]; if ((Mathf.Max(a.y, b.y, c.y) - mn.y) / H > 0.24f) continue;
                var cruz = Vector3.Cross(b - a, c - a); if (cruz.magnitude < 0.008f || cruz.normalized.y < 0.85f) continue; float h = Matiz(i, out _); if (h < 48f || h > 82f) continue;
                bx0 = Mathf.Min(bx0, a.x, b.x, c.x); bx1 = Mathf.Max(bx1, a.x, b.x, c.x); bz0 = Mathf.Min(bz0, a.z, b.z, c.z); bz1 = Mathf.Max(bz1, a.z, b.z, c.z);
            }
            for (int i = 0; i < ix.Length; i += 3)
            {
                Vector3 a = w[ix[i]], b = w[ix[i + 1]], c = w[ix[i + 2]]; float alto = (Mathf.Max(a.y, b.y, c.y) - mn.y) / H, baixo = (Mathf.Min(a.y, b.y, c.y) - mn.y) / H; ficam.Add(ix[i]); ficam.Add(ix[i + 1]); ficam.Add(ix[i + 2]); if (alto > (bosque ? 0.24f : 0.0925f)) continue;
                var cruz = Vector3.Cross(b - a, c - a); float area = cruz.magnitude * 0.5f; float ny = area > 1e-9f ? cruz.y / (area * 2f) : 0f, h = Matiz(i, out float s); bool grama;
                if (bosque)
                {
                    var g = (a + b + c) / 3f; bool tampa = ny > 0.85f && area > 0.0012f, beira = g.x > bx1 - 0.012f || g.x < bx0 + 0.012f || g.z < bz0 + 0.012f || g.z > bz1 - 0.012f;
                    grama = h > 48f && h < 82f && (tampa || baixo < 0.02f || beira && Mathf.Abs(ny) < 0.5f && area > 0.0008f);
                    if (grama) { ficam.RemoveRange(ficam.Count - 3, 3); if (tampa) _tampaBosque.Add((a - Vector3.up * mn.y, b - Vector3.up * mn.y, c - Vector3.up * mn.y)); }
                }
                else if (nome == "CasaVento") grama = ny > 0.85f && h > 66f && h < 105f && alto < 0.075f && area > tam.x * tam.z * 0.0004f;
                else grama = h > 54f && h < 80f && s > 0.5f && alto < 0.07f;
                if (!grama) continue;
                achou++; if (!bosque) { descer.Add(Chave(a)); descer.Add(Chave(b)); descer.Add(Chave(c)); } if (ny > 0.995f && alto < 0.0925f && area > tam.x * tam.z * 0.001f) alturas.Add((a.y + b.y + c.y) / 3f - mn.y);
            }
            alturas.Sort(); altura = nome == "CasaVento" || alturas.Count == 0 ? 0f : alturas[alturas.Count / 2];
            var inv = M.inverse; var nv2 = new Vector3[nv]; int mexidos = 0;
            for (int i = 0; i < nv; i++)
            {
                var p = w[i];
                if (descer.Contains(Chave(p))) { p.y -= 0.1f; mexidos++; }
                nv2[i] = inv.MultiplyPoint3x4(p);
            }
            var m = new Mesh { name = "SemGramado_" + nome, indexFormat = IndexFormat.UInt32 }; m.vertices = nv2; m.normals = pn.ToArray(); m.uv = pu.ToArray(); m.triangles = ficam.ToArray(); m.RecalculateBounds();
            pv.Dispose(); pn.Dispose(); pu.Dispose(); ix.Dispose(); Object.DestroyImmediate(tex);
            Debug.Log($"[Heroi] Gramado de {nome}: {achou} faces, {mexidos} vértices para baixo, altura {altura:0.000}");
            return Salvar(m, cam);
        }
        static readonly Dictionary<string, (Mesh malha, float altura)> _semGramado = new();
        static readonly List<(Vector3 a, Vector3 b, Vector3 c)> _tampaBosque = new();   // o alto do bloco de grama original (dá a forma do montinho)

        /// <summary>Montinho de terra e grama atrás da árvore-casa, com a cor do próprio chão: a forma é a do bloco original, descendo suave até o gramado.</summary>
        static void Montinho(GameObject casa, Transform pai, float altura)
        {
            if (_tampaBosque.Count == 0) return;
            float x0 = 9f, x1 = -9f, z0 = 9f, z1 = -9f; foreach (var f in _tampaBosque) foreach (var q in new[] { f.a, f.b, f.c }) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.z); z1 = Mathf.Max(z1, q.z); }
            float Alto(float x, float z)
            {
                float m = altura;
                foreach (var f in _tampaBosque)
                {
                    float det = (f.b.z - f.c.z) * (f.a.x - f.c.x) + (f.c.x - f.b.x) * (f.a.z - f.c.z); if (Mathf.Abs(det) < 1e-9f) continue;
                    float u = ((f.b.z - f.c.z) * (x - f.c.x) + (f.c.x - f.b.x) * (z - f.c.z)) / det, w = ((f.c.z - f.a.z) * (x - f.c.x) + (f.a.x - f.c.x) * (z - f.c.z)) / det;
                    if (u < -0.02f || w < -0.02f || u + w > 1.02f) continue;
                    m = Mathf.Max(m, u * f.a.y + w * f.b.y + (1f - u - w) * f.c.y);
                }
                return m;
            }
            const int N = 34; const float MEIA = 0.8f, SAIA = 0.3f; float esc = casa.transform.localScale.x; var centro = casa.transform.position; var giro = casa.transform.rotation;
            var v = new Vector3[N * N]; var cor = new Color[N * N]; var uv = new Vector2[N * N]; var alto = new float[N * N];
            for (int iz = 0; iz < N; iz++)
                for (int ix = 0; ix < N; ix++)
                {
                    float x = Mathf.Lerp(-MEIA, MEIA, ix / (N - 1f)), z = Mathf.Lerp(-MEIA, MEIA, iz / (N - 1f)); float px = Mathf.Clamp(x, x0 + 0.01f, x1 - 0.01f), pz = Mathf.Clamp(z, z0 + 0.01f, z1 - 0.01f);
                    float k = 1f - Mathf.SmoothStep(0f, 1f, new Vector2(x - px, z - pz).magnitude / SAIA); int i = iz * N + ix;
                    alto[i] = (Alto(px, pz) - altura) * k * esc - 0.09f;
                    var p = centro + giro * new Vector3(x * esc, 0f, z * esc); float h = Altura(p.x, p.z) + alto[i];
                    v[i] = new Vector3(p.x - centro.x, h, p.z - centro.z); cor[i] = Terreno.Cor(p.x, p.z, h); uv[i] = new Vector2(p.x, p.z) * 0.25f;
                }
            var t = new List<int>();
            for (int iz = 0; iz + 1 < N; iz++)
                for (int ix = 0; ix + 1 < N; ix++)
                {
                    int a = iz * N + ix, b = a + 1, d = a + N, e = d + 1; if (alto[a] < -0.08f && alto[b] < -0.08f && alto[d] < -0.08f && alto[e] < -0.08f) continue;
                    t.AddRange(new[] { a, d, b, b, d, e });
                }
            if (t.Count == 0) return;
            var m = new Mesh { name = "Montinho" }; m.vertices = v; m.colors = cor; m.uv = uv; m.triangles = t.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("Montinho"); go.transform.SetParent(pai); go.transform.position = new Vector3(centro.x, 0f, centro.z);
            go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Chao.mat"); mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = m; Estatico(go);
        }

        /// <summary>Metade da profundidade (em metros, já na escala) da peça: para achar a porta.</summary>
        static float MeiaProfundidade(GameObject go)
        {
            var bc = go.GetComponent<BoxCollider>();
            var casco = go.GetComponent<MeshCollider>();
            if (go.name.StartsWith("CasaBosque")) return casco && casco.sharedMesh ? casco.sharedMesh.bounds.extents.z * go.transform.localScale.z : 3f;   // a porta fica no tronco, não na beira do gramado
            if (bc && GiroDaPorta(go.name.Replace("(Clone)", "")) != 0f) return bc.size.x * 0.5f / 0.86f * go.transform.localScale.x;
            return bc ? bc.size.z * 0.5f / 0.86f * go.transform.localScale.z : 4f;
        }

        // ================================================================== figurantes

        static List<Povo.Base> _basesPovo;

        static AnimatorController ControladorFigurante()
        {
            string p = ARTE + "/Animadores/Figurante.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(p)) AssetDatabase.DeleteAsset(p);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
            ac.AddParameter("Vel", AnimatorControllerParameterType.Float);
            ac.AddParameter("Conversa", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomocao", out var arvore, 0);
            arvore.blendParameter = "Vel"; arvore.useAutomaticThresholds = false;
            arvore.AddChild(Clipe("Idle_Loop"), 0f);
            arvore.AddChild(Clipe("Walk_Loop"), 1.6f);
            sm.defaultState = loco;
            var conv = sm.AddState("Conversa"); conv.motion = Clipe("Idle_Talking_Loop");
            var t1 = loco.AddTransition(conv); t1.hasExitTime = false; t1.duration = 0.3f; t1.AddCondition(AnimatorConditionMode.If, 0, "Conversa");
            var t2 = conv.AddTransition(loco); t2.hasExitTime = false; t2.duration = 0.3f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Conversa");
            return ac;
        }

        /// <summary>Prefabs dos figurantes (um por NPC base do Tripo) e as 10 variações de cor de cada um.</summary>
        static List<Povo.Base> BasesPovo()
        {
            if (_basesPovo != null) return _basesPovo;
            _basesPovo = new List<Povo.Base>();
            var ac = ControladorFigurante();
            string pasta = ARTE + "/Prefabs/Figurantes";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(ARTE + "/Prefabs", "Figurantes");
            foreach (var nome in TripoModelos.NomesNpc())
            {
                var pf = TripoModelos.Npc(nome);
                if (pf == null) continue;
                var raiz = new GameObject("Figurante " + nome);
                raiz.layer = _camadaPersonagem;
                var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform);
                m.name = "Modelo";
                foreach (var t in m.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
                var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
                a.runtimeAnimatorController = ac; a.applyRootMotion = false;
                var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.6f; cap.radius = 0.28f; cap.center = new Vector3(0, 0.8f, 0);
                var f = raiz.AddComponent<Figurante>(); f.anim = a; f.corpo = m.GetComponentsInChildren<Renderer>();
                var conv = raiz.AddComponent<Conversavel>(); conv.nome = "Morador"; conv.raio = 2.2f; conv.anim = a;
                var salvo = PrefabUtility.SaveAsPrefabAsset(raiz, $"{pasta}/{nome}.prefab");
                Object.DestroyImmediate(raiz);
                var b = new Povo.Base { prefab = salvo, variantes = TripoModelos.Variantes(nome, 10) };
                _basesPovo.Add(b);
            }
            Debug.Log($"[Heroi] Figurantes: {_basesPovo.Count} bases, {_basesPovo.Sum(b => b.variantes.Count)} variações.");
            return _basesPovo;
        }

        static Povo PovoEm(Transform pai, string regiao, Vector3 centro, float raioRua, float raioPraca, int qtd, List<Fala> falas, List<Vector3> pontos)
        {
            var bases = BasesPovo();
            if (bases.Count == 0) return null;
            var go = new GameObject("Povo " + regiao); go.transform.SetParent(pai);
            go.transform.position = NoChao(centro.x, centro.z);
            var p = go.AddComponent<Povo>();
            p.bases = bases; p.regiao = regiao; p.raioRua = raioRua; p.raioPraca = raioPraca; p.quantidade = qtd;
            p.falas = falas; p.pontosParados = pontos ?? new List<Vector3>();
            return p;
        }

        /// <summary>Morador com nome (missão, loja, pousada): modelo base do Tripo com uma cor escolhida.</summary>
        static Conversavel MoradorBase(string baseNome, int variante, Vector3 pos, float yaw, string nome, Transform pai, string clipe = "Idle_Loop")
        {
            var raiz = new GameObject(nome); raiz.transform.SetParent(pai);
            raiz.transform.position = Terreno.EhInterior(pos) ? pos : NoChao(pos.x, pos.z, pos.y);
            raiz.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var pf = TripoModelos.Npc(baseNome);
            GameObject m = pf ? (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform) : Vrm("npc_h1", raiz.transform);
            m.name = "Modelo";
            foreach (var t in m.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
            if (pf)
            {
                var vs = TripoModelos.Variantes(baseNome, 10);
                if (vs.Count > 0) foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = vs[variante % vs.Count];
            }
            var a = m.GetComponent<Animator>(); if (!a) a = m.AddComponent<Animator>();
            a.runtimeAnimatorController = ControladorParado(clipe); a.applyRootMotion = false;
            var cap = raiz.AddComponent<CapsuleCollider>(); cap.height = 1.7f; cap.radius = 0.3f; cap.center = new Vector3(0, 0.85f, 0);
            var conv = raiz.AddComponent<Conversavel>(); conv.nome = nome; conv.raio = 2.6f; conv.anim = a;
            return conv;
        }

        // ================================================================== os reinos

        class Missao
        {
            public string id, quem, baseNpc, titulo, texto, alvo, item; public Secundaria.Tipo tipo; public int qtd, moedas, xp;
            public string[] pedido; public string entrega; public float ang, dist;
        }

        class Reino
        {
            public string id;
            public string[] casas;          // peças do Tripo (cenário) para as casas
            public string[] mobs;           // ids do bestiário
            public int nivel;
            public string[] arvores;        // nomes do kit Natureza ou "T:Peca" do Tripo
            public Missao[] missoes;
            public string[] falas;          // o que o povo diz
        }

        static Missao M(string id, string quem, string baseNpc, Secundaria.Tipo tipo, string alvo, int qtd, string titulo, string texto, string entrega, float ang, float dist, params string[] pedido)
            => new Missao { id = id, quem = quem, baseNpc = baseNpc, tipo = tipo, alvo = alvo, item = alvo, qtd = qtd, titulo = titulo, texto = texto, entrega = entrega, ang = ang, dist = dist, pedido = pedido };

        static readonly Dictionary<string, (string quem, string texto)> REACOES = new()
        {
            ["paes"] = ("Dario", "Pão com perna. Eu já vi de tudo nesse emprego."),
            ["gato"] = ("Hilda", "Um gato que dorme na taverna. Respeito."),
            ["lanternas"] = ("Celestina", "Lanterna perdida é lanterna sem dono. Só comentando."),
            ["espiritos"] = ("Dario", "Roubar meia do varal. Até os fantasmas daqui são burocratas."),
            ["moinho"] = ("Hilda", "Meditar sentado perto de um moinho? Eles estão é cochilando. Conheço o estilo."),
            ["catavento"] = ("Dario", "Cinco cata-ventos, uma moeda da sorte. Pela primeira vez, o pagamento combina comigo."),
            ["copias"] = ("Celestina", "Se forem iguais ao mago, cada cópia deve uma consulta. Vou cobrar todas."),
            ["morcegos_celeiro"] = ("Lira", "(faz mímica de morcego dançando, depois tapa os ouvidos)"),
            ["caranguejos"] = ("Dario", "Pedágio em beliscões. Já paguei imposto pior."),
            ["garrafas"] = ("Celestina", "Se alguma tiver um mapa do tesouro, a gente racha. Setenta, trinta. Pra mim."),
            ["piratas"] = ("Hilda", "Pirata com medo de sal. Igual eu com medo de acordar cedo."),
            ["conchas"] = ("Lira", "(encosta uma concha imaginária no ouvido e sorri)"),
            ["cantaros"] = ("Celestina", "Água no deserto. Eu cobraria o triplo. Ela cobra nada. Amadora."),
            ["mumias"] = ("Hilda", "Pôr alguém pra dormir? Finalmente uma missão na minha especialidade."),
            ["escorpioes"] = ("Dario", "Desconto pequeno. Do tamanho da minha vontade."),
            ["oasis"] = ("Lira", "(abana as mãos como quem diz: miragem, miragem!)"),
            ["cogumelos"] = ("Lira", "(aponta para os cogumelos e faz cara de quem ouve eles falando)"),
            ["lobos"] = ("Dario", "Lobos no bosque. Que surpresa. Próxima missão: peixes no rio."),
            ["balao"] = ("Celestina", "Um balão preso na árvore. O dono do balão paga quanto?"),
            ["ninhos"] = ("Hilda", "Ninho é só uma cama de galho. Os passarinhos entendem de descanso."),
            ["golems_trilha"] = ("Dario", "Golems de novo. Eles não têm casa, não?"),
            ["cristais"] = ("Celestina", "Cristais que brilham. Diz que é pra pesquisa. É pra mim. Pesquisa minha."),
            ["lobos_neve"] = ("Hilda", "Lobo de neve é só um cobertor que morde."),
            ["cume"] = ("Dario", "Subir o pico mais alto. Tem elevador? Não? Imaginei."),
            ["bonecos"] = ("Lira", "(faz um boneco de neve imaginário e coloca um chapéu nele)"),
            ["lenha"] = ("Hilda", "Lenha, fogo, cobertor, soneca. A ordem natural das coisas."),
            ["lobos_gelo"] = ("Celestina", "Pele de lobo do gelo vale ouro. Brincadeira. Ou não."),
            ["pesca"] = ("Dario", "Pescar no gelo. Finalmente uma missão sentado."),
            ["salamandras"] = ("Hilda", "Elas são quentinhas? Dá pra levar uma pra dormir?"),
            ["carvao"] = ("Celestina", "Carvão sujo, preço limpo. Vamos negociar depois."),
            ["diabretes"] = ("Dario", "Diabretes pregando peça. Eu sou o herói por sorteio. A peça já foi pregada em mim."),
            ["morcegos_brasa"] = ("Lira", "(faz mímica de morcego pegando fogo e corre em círculos)"),
            ["sombras"] = ("Hilda", "Sombras não dormem? Que vida triste."),
            ["vagalumes"] = ("Lira", "(junta as mãos como quem segura uma luzinha, encantada)"),
            ["mortos"] = ("Celestina", "Os mortos-vivos têm sindicato agora. Vão querer hora extra."),
            ["relogio"] = ("Dario", "Um relógio parado no fim da tarde. Pelo menos aqui nunca é segunda de manhã."),
        };

        const Secundaria.Tipo CACA = Secundaria.Tipo.Caca, COLETA = Secundaria.Tipo.Coleta, VISITA = Secundaria.Tipo.Visita;

        static readonly Reino[] REINOS =
        {
            new Reino { id = "pedraluz", casas = new[] { "CasaPedraluz", "CasaComercio" }, mobs = new string[0], nivel = 0,
                missoes = new[] {
                    M("paes", "Padeira Rosquinha", "NpcFeirante", COLETA, "pão fugitivo", 5, "Os pães fugiram", "Recolha 5 pães fugitivos nos Campos de Trigo.", "Voltaram todos! Um tentou se esconder num ninho de passarinho. Toma, pelo trabalho.", 0, 0,
                        "Herói! Assei tanto pão que eles criaram perna e fugiram pros Campos de Trigo.", "Traz de volta? Eles são lentos. Massa, né.") ,
                    M("gato", "Dona Filó", "NpcIdosa", VISITA, "Bigode, o gato", 1, "O gato Bigode", "Procure o gato Bigode perto da Taverna do Javali Bêbado.", "Ah, meu Bigode! Estava na taverna de novo, né? Puxou o avô.", 0, 0,
                        "Meu gato Bigode sumiu de novo. Toda noite ele vai pros lados da taverna.", "Dá uma olhadinha lá pra velha, herói?") } ,
                falas = new[] { "Dizem que o herói do sorteio nem queria ser herói. Igual a todo mundo.", "Comprei um bilhete da loteria do herói. Ainda bem que não ganhei!", "O palácio tá sempre fechado de noite. O Rei deve dormir cedo.", "Fila no cartório? Minha avó entrou nela em 1990.", "Cuidado com o porco da praça. Ele tem advogado.", "Olha o herói! Dá um autógrafo? Não? Tá bom." } },
            new Reino { id = "brumavale", casas = new[] { "CasaPedraluz", "CasaComercio" }, mobs = new[] { "sapo", "espirito", "burocrata" }, nivel = 1,
                missoes = new[] {
                    M("lanternas", "Pescador Neblino", "NpcMarinheiro", COLETA, "lanterna perdida", 4, "Lanternas na névoa", "Ache 4 lanternas perdidas no pântano (leste de Brumavale).", "Agora dá pra ver o próprio pé de novo. Obrigado, herói!", 200, 70,
                        "Perdi minhas lanternas no pântano. Sem elas, pesco de olho fechado.", "Elas brilham, dá pra achar. Se a névoa deixar.") ,
                    M("espiritos", "Monge Orvalho", "NpcMonge", CACA, "espirito", 3, "Espíritos do brejo", "Afaste 3 espíritos travessos a oeste de Brumavale.", "Paz no brejo. Ou quase. O sapo continua reclamando.", 20, 90,
                        "Espíritos travessos andam roubando as meias do varal.", "Afaste três deles, por favor. Com carinho. Ou com a espada.") } ,
                falas = new[] { "Névoa de novo? Aqui o sol só aparece com protocolo.", "A ponte reabriu? Preciso preencher um formulário pra comemorar?", "Meu sapo de estimação tem mais documentos que eu.", "Se sentir cheiro de brejo, é só a sopa.", "O Sir Protocolo ainda manda carta reclamando de você." } },
            new Reino { id = "ferrovento", casas = new[] { "CasaVento", "CasaPedraluz" }, mobs = new[] { "golem", "copia", "lobo", "morcego" }, nivel = 2,
                arvores = new[] { "Birch_1", "Birch_2", "Birch_3", "Birch_4", "Birch_5", "CommonTree_2", "CommonTree_4" },
                missoes = new[] {
                    M("moinho", "Moleira Brisa", "NpcLavrador", CACA, "golem", 3, "Golems no moinho", "Tire 3 golems de pedra que sentaram perto do moinho.", "As pás voltaram a girar! O pão da semana que vem agradece.", 30, 110,
                        "Uns golems de pedra sentaram em volta do moinho e não saem mais.", "Eles dizem que estão 'meditando'. Eu digo que estão atrapalhando.") ,
                    M("catavento", "Menino Zéfiro", "NpcCrianca", COLETA, "cata-vento", 5, "Cata-ventos voadores", "Ache 5 cata-ventos que o vento levou.", "Todos os cinco! Você é o herói mais rápido do vento.", 150, 120,
                        "O vento levou meus cata-ventos! Todos os cinco!", "Eles caíram pelos morros. Me ajuda? Eu te dou minha moeda da sorte.") ,
                    M("copias", "Professor Rajada", "NpcMonge", CACA, "copia", 4, "Cópias fugitivas", "Derrote 4 cópias mágicas soltas pelos campos.", "Ótimo. Agora só sobrou a original. E ela não sabe usar magia.", 260, 130,
                        "Um mago daqui fez cópias de si mesmo e elas fugiram.", "Nenhuma sabe magia, mas todas sabem dar cajadada. Cuidado.") ,
                    M("morcegos_celeiro", "Fazendeira Ventania", "NpcLavrador", CACA, "morcego", 4, "Morcegos no celeiro", "Espante 4 morcegos que tomaram o celeiro.", "O feno é das vacas de novo! Os morcegos foram pendurados em outro lugar.", 200, 120,
                        "Morcegos fizeram festa no meu celeiro. Dormem de dia e dançam de noite.", "Espanta quatro? As vacas não aguentam mais a música.") } ,
                falas = new[] { "Aqui venta tanto que o chapéu tem passaporte.", "O Mestre Bordão ensina magia sem magia. É mais barato.", "Segura o cabelo, herói! Lá vem rajada!", "Nosso moinho moeu até uma carta do Rei por engano.", "Ferrovento: o vento é de graça, o resto é caro." } },
            new Reino { id = "mares", casas = new[] { "CasaMares", "CasaComercio" }, mobs = new[] { "caranguejo", "pirata" }, nivel = 2,
                arvores = new[] { "T:Palmeira", "T:Palmeira", "CommonTree_1", "Bush_Large" },
                missoes = new[] {
                    M("caranguejos", "Capitão Sal", "NpcMarinheiro", CACA, "caranguejo", 4, "Caranguejos no cais", "Espante 4 caranguejos bravos da praia.", "O cais é nosso de novo! Ou dos peixes. Mas não dos caranguejos.", 300, 90,
                        "Os caranguejos tomaram a praia e cobram pedágio em beliscões.", "Quatro deles já bastam pra assustar o resto.") ,
                    M("garrafas", "Marola do Farol", "NpcNobre", COLETA, "garrafa com mensagem", 4, "Mensagens na areia", "Junte 4 garrafas com mensagem na beira do mar.", "Uma diz 'socorro', outra 'me esqueci do que ia escrever'. Obrigada!", 60, 110,
                        "O mar trouxe garrafas com mensagens. Eu coleciono!", "Estão espalhadas pela areia. Me traz quatro?") ,
                    M("piratas", "Guarda Maré", "NpcSoldado", CACA, "pirata", 3, "Piratas de água doce", "Derrote 3 piratas de água doce a leste do porto.", "Eles juraram vingança. Em água doce. Vamos ficar bem.", 200, 150,
                        "Piratas de água doce estão assaltando os barcos do rio.", "Nunca viram o mar. Têm medo de sal. Mas batem forte.") ,
                    M("conchas", "Marisco", "NpcCrianca", COLETA, "concha cantante", 5, "Conchas cantantes", "Junte 5 conchas cantantes na praia.", "Escuta! Cada uma canta uma música diferente. Uma só sabe o hino.", 120, 120,
                        "As conchas cantantes aparecem quando a maré baixa!", "Pega cinco pra mim? Vou montar um coral.") } ,
                falas = new[] { "Peixe fresco! Fresco de ontem, mas fresco.", "O Almirante Maresia enjoa até olhando copo d'água.", "Cheiro de maresia é o perfume oficial do reino.", "Se um caranguejo te cumprimentar, não aperta a mão dele.", "O farol pisca em código. Diz: 'traz um lanche'." } },
            new Reino { id = "solcaldo", casas = new[] { "CasaDeserto" }, mobs = new[] { "escorpiao", "mumia" }, nivel = 3,
                arvores = new[] { "T:Cacto", "T:Palmeira", "DeadTree_1", "DeadTree_3" },
                missoes = new[] {
                    M("cantaros", "Aguadeira Duna", "NpcFeirante", COLETA, "cântaro d'água", 4, "Água para Solcaldo", "Recolha 4 cântaros d'água perto do oásis.", "Água! Hoje o banho é de balde inteiro. Toma, herói.", 340, 120,
                        "Uma tempestade de areia espalhou nossos cântaros d'água.", "Sem eles, a vila bebe areia. Me ajuda?") ,
                    M("mumias", "Vovó Areia", "NpcIdosa", CACA, "mumia", 3, "Hora de dormir", "Ponha 3 múmias sonolentas para dormir de novo.", "Silêncio de novo. Elas ressonam, mas pelo menos não andam.", 120, 140,
                        "As múmias acordaram com o barulho da feira e agora andam por aí bocejando.", "Ponha três delas pra dormir. Uma cantiga não resolveu.") ,
                    M("escorpioes", "Mercador Miragem", "NpcMonge", CACA, "escorpiao", 4, "Escorpiões na estrada", "Derrote 4 escorpiões das dunas na estrada.", "A estrada está livre. Agora o perigo é só o preço das minhas especiarias.", 220, 130,
                        "Os escorpiões fecharam a estrada da caravana.", "Quatro deles e a caravana passa. Te dou desconto. Pequeno.") ,
                    M("oasis", "Sultão Mormaço", "NpcNobre", VISITA, "oásis escondido", 1, "O oásis escondido", "Encontre o oásis escondido nas dunas a oeste de Solcaldo.", "Existe mesmo! Meu avô dizia que era miragem. Meu avô dizia muita coisa.", 30, 170,
                        "Dizem que existe um oásis escondido nas dunas. Ninguém volta pra contar.", "Porque ninguém acha o caminho de volta. Leva um mapa, herói.") } ,
                falas = new[] { "Faz tanto calor que o ovo frita antes de sair da galinha.", "Ouvi um espirro nas dunas que derrubou três barracas. Saúde pra quem foi.", "Água aqui vale mais que ouro. Ouro não mata a sede.", "Não olha muito pro horizonte. Tem miragem de sorveteria.", "Areia no sapato é sorte. Aqui todo mundo é sortudo." } },
            new Reino { id = "bosque", casas = new[] { "CasaBosque" }, mobs = new[] { "lobo", "javali", "espirito", "morcego" }, nivel = 3,
                arvores = new[] { "GiantPine_1", "GiantPine_2", "GiantPine_3", "TallThick_1", "TallThick_2", "Pine_1", "Pine_3" },
                missoes = new[] {
                    M("cogumelos", "Colhedora Musgo", "NpcLavrador", COLETA, "cogumelo dourado", 6, "Cogumelos dourados", "Colha 6 cogumelos dourados no bosque.", "Seis! Vou fazer uma sopa que cura até preguiça.", 300, 110,
                        "Os cogumelos dourados só brotam uma vez por ano. Hoje é o dia!", "Colhe seis pra mim? Os lobos não me deixam ir.") ,
                    M("lobos", "Guarda Carvalho", "NpcSoldado", CACA, "lobo", 4, "Lobos famintos", "Afugente 4 lobos famintos da trilha.", "Trilha limpa. Os lobos foram uivar em outra freguesia.", 30, 140,
                        "Lobos famintos estão rondando a trilha das carroças.", "Quatro deles e o bando aprende. Vai lá, herói.") ,
                    M("balao", "Broto", "NpcCrianca", VISITA, "balão da Broto", 1, "O balão preso", "Ache o balão da Broto preso numa árvore no fundo do bosque.", "Meu balão! Ele estava fugindo pra virar nuvem.", 200, 160,
                        "Meu balão subiu e enroscou numa árvore lá no fundo do bosque!", "Você é alto. Mais ou menos. Me ajuda?") ,
                    M("ninhos", "Vó Pinha", "NpcIdosa", COLETA, "ninho caído", 4, "Ninhos caídos", "Recolha 4 ninhos que o vento derrubou das árvores.", "Os passarinhos agradecem. E eu também, que não subo mais em árvore.", 90, 130,
                        "O vento derrubou os ninhos dos passarinhos.", "Recolhe quatro? Eu ponho de volta com a escada. Ou você põe.") } ,
                falas = new[] { "Aqui as árvores são tão altas que o sol pede licença.", "Vi a Mirabel três vezes hoje. Ou vi três Mirabéis. Não perguntei.", "Se ouvir um uivo, é lobo. Se ouvir dois, é eco. Se ouvir três, corre.", "Cogumelo vermelho não se come. Aprendi do jeito difícil.", "No bosque, todo caminho leva pra outra árvore." } },
            new Reino { id = "picos", casas = new[] { "CasaVento", "CasaNeve" }, mobs = new[] { "golem", "lobo_neve", "soldado" }, nivel = 5,
                arvores = new[] { "Pine_1", "Pine_2", "Pine_4", "Pine_5", "GiantPine_4", "T:PinheiroNeve" },
                missoes = new[] {
                    M("golems_trilha", "Guia Penhasco", "NpcSoldado", CACA, "golem", 3, "Pedra no caminho", "Derrote 3 golems que bloqueiam a trilha da montanha.", "Trilha aberta! Agora só falta coragem pra subir.", 60, 120,
                        "Três golems resolveram virar ponte na trilha. Ninguém passa.", "Tira eles dali? Com jeito. Ou sem jeito mesmo.") ,
                    M("cristais", "Monge Eco", "NpcMonge", COLETA, "cristal do eco", 5, "Cristais do eco", "Junte 5 cristais do eco nas encostas.", "Ouça... eco... eco... Perfeito. Obrigado... obrigado...", 240, 130,
                        "Os cristais do eco guardam as vozes da montanha.", "Traga cinco. Eles gritam seu nome quando você chega perto.") ,
                    M("lobos_neve", "Pastora Nuvem", "NpcLavrador", CACA, "lobo_neve", 3, "Lobos nas pedras", "Afaste 3 lobos da neve do pasto alto.", "As ovelhas desceram! Bem, só as que não fugiram de medo.", 150, 140,
                        "Lobos da neve desceram até o pasto alto.", "Minhas ovelhas estão escondidas em cima das outras ovelhas.") ,
                    M("cume", "Alpinista Zênite", "NpcSoldado", VISITA, "bandeira do cume", 1, "Bandeira no cume", "Finque a bandeira no pico mais alto perto da vila.", "Você subiu! Agora todo mundo vai ver a bandeira. Ela é de cabeça pra baixo, mas tudo bem.", 330, 170,
                        "Ninguém nunca fincou bandeira no cume. Eu tentei, mas tenho medo de altura.", "Leva essa? Lá de cima dá pra ver até o Crepúsculo.") } ,
                falas = new[] { "Aqui em cima o ar é tão puro que dá tontura.", "A Condessa dá baile toda semana e nunca serve suco de tomate. Estranho, né?", "Não grita na montanha. A avalanche escuta.", "Subir é fácil. Descer é que é rápido demais.", "Vendo agasalho! Herói tem desconto de 0%." } },
            new Reino { id = "gelo", casas = new[] { "CasaNeve" }, mobs = new[] { "lobo_neve", "boneco_neve" }, nivel = 6,
                arvores = new[] { "T:PinheiroNeve", "T:PinheiroNeve", "Pine_1", "DeadTree_2", "DeadTree_4" },
                missoes = new[] {
                    M("bonecos", "Floco", "NpcCrianca", CACA, "boneco_neve", 3, "Bonecos rebeldes", "Derrote 3 bonecos de neve que ganharam vida.", "Meu cachecol! Ele estava no boneco do meio, né? Sempre é o do meio.", 90, 110,
                        "Os bonecos de neve que eu fiz ganharam vida e roubaram meu cachecol!", "Três deles. Bate devagar, eles têm cenoura no nariz.") ,
                    M("lenha", "Vovó Geada", "NpcIdosa", COLETA, "lenha seca", 6, "Lenha pro inverno", "Junte 6 feixes de lenha seca pela floresta gelada.", "Agora sim! Lareira acesa e meia de lã. Que felicidade.", 210, 120,
                        "A lenha acabou e o inverno não. Me ajuda, querido?", "Seis feixes de lenha seca. E não pisa no gelo fino.") ,
                    M("lobos_gelo", "Caçador Inverno", "NpcMarinheiro", CACA, "lobo_neve", 4, "Uivos no gelo", "Afaste 4 lobos da neve das trilhas.", "Silêncio na tundra. Bom trabalho, herói do sorteio.", 320, 150,
                        "Os lobos da neve estão cada vez mais perto da vila.", "Quatro deles. Os outros vão entender o recado.") ,
                    M("pesca", "Pescador Granizo", "NpcMarinheiro", COLETA, "peixe congelado", 5, "Pesca no gelo", "Junte 5 peixes congelados pelos lagos gelados.", "Peixe-picolé! A vila janta bem hoje.", 30, 130,
                        "O frio congelou os peixes pulando. Viraram estátua!", "Pega cinco? Eles derretem bonitinho na panela.") } ,
                falas = new[] { "Brrr! Aqui até o fogo usa casaco.", "A Madame Ponteira prometeu acabar com o inverno em março. De que ano, ela não disse.", "Escorregou? Bem-vindo ao Gelo-Eterno!", "Sopa quente e cobertor. É tudo que a gente pede.", "Neve é só chuva que penteou o cabelo." } },
            new Reino { id = "rubro", casas = new[] { "CasaRubro" }, mobs = new[] { "salamandra", "diabrete", "morcego_rubro" }, nivel = 7,
                arvores = new[] { "T:ArvoreRubra", "T:ArvoreRubra", "DeadTree_1", "DeadTree_5", "TwistedTree_2" },
                missoes = new[] {
                    M("salamandras", "Ferreira Brasa", "NpcFeirante", CACA, "salamandra", 4, "Salamandras na forja", "Expulse 4 salamandras que invadiram as forjas.", "A forja é minha de novo! Elas gostavam do calor. Eu também.", 120, 120,
                        "Salamandras invadiram as forjas e não deixam ninguém trabalhar.", "Quatro delas. Leva água. Muita água.") ,
                    M("carvao", "Mineiro Fuligem", "NpcLavrador", COLETA, "carvão rubro", 5, "Carvão rubro", "Junte 5 pedras de carvão rubro perto do vulcão.", "Carvão bom! Esse aqui aquece até coração gelado.", 220, 140,
                        "O carvão rubro só aparece perto do vulcão. E eu tenho medo do vulcão.", "Cinco pedras, herói. Não encosta na lava.") ,
                    M("diabretes", "Dama Escarlate", "NpcNobre", CACA, "diabrete", 3, "Diabretes no jardim", "Derrote 3 diabretes que rondam a vila.", "Meu jardim de pimentas está salvo. Elas eram pra ser picantes, não os diabretes.", 20, 130,
                        "Diabretes estão roubando as pimentas do meu jardim.", "Três deles. Eles riem enquanto fogem. Que falta de educação.") ,
                    M("morcegos_brasa", "Ermitão Chama", "NpcMonge", CACA, "morcego_rubro", 4, "Morcegos de brasa", "Derrote 4 morcegos de brasa perto das cavernas.", "Silêncio na caverna. Agora posso meditar sem chamuscar a barba.", 270, 130,
                        "Morcegos de brasa queimam minha barba toda noite.", "Quatro deles. Eu ofereceria ajuda, mas estou meditando.") } ,
                falas = new[] { "Aqui o chão é quente. Ande rápido e não pare pra pensar.", "O vulcão espirra todo dia às três. Pontualíssimo.", "Vulcão gripado é assim: em vez de lava, solta lenço.", "Cinza no cabelo é moda nos Picos de Cinza.", "Quer comprar uma pedra quente? Serve de aquecedor e de arma." } },
            new Reino { id = "crepusculo", casas = new[] { "CasaCrepusculo" }, mobs = new[] { "servo", "morto_vivo", "sombra" }, nivel = 8,
                arvores = new[] { "T:ArvoreCristal", "TwistedTree_1", "TwistedTree_3", "TwistedTree_5", "CherryBlossom_2" },
                missoes = new[] {
                    M("sombras", "Vigia Lusco", "NpcSoldado", CACA, "sombra", 4, "Sombras soltas", "Derrote 4 sombras que fogem da luz.", "Agora a vila tem sombra só embaixo das árvores. Como deve ser.", 60, 120,
                        "As sombras andam sozinhas por aqui. Sem dono nenhum.", "Derrota quatro? Elas detestam lanterna e herói.") ,
                    M("vagalumes", "Fusco", "NpcCrianca", COLETA, "vaga-lume estelar", 6, "Vaga-lumes estelares", "Pegue 6 vaga-lumes estelares para iluminar a vila.", "Agora o crepúsculo tem estrelas de bolso! Valeu!", 200, 130,
                        "Os vaga-lumes estelares fugiram do pote.", "Pega seis pra mim? Eles fazem cócegas.") ,
                    M("mortos", "Coveiro Sereno", "NpcMonge", CACA, "morto_vivo", 4, "Mortos-vivos teimosos", "Mande 4 mortos-vivos de volta ao descanso.", "Descansem em paz. E dessa vez de verdade, por favor.", 300, 150,
                        "Os mortos-vivos se recusam a descansar. Dizem que a cova é desconfortável.", "Quatro deles. Eu já troquei os travesseiros, não resolveu.") ,
                    M("relogio", "Relojoeira Ocaso", "NpcIdosa", VISITA, "o relógio parado", 1, "O relógio do crepúsculo", "Ache o grande relógio parado nas colinas do Crepúsculo.", "Ele marca cinco e meia desde sempre. Faz sentido. Aqui é sempre fim de tarde.", 200, 160,
                        "Existe um relógio gigante nas colinas. Parou quando o Rei Demônio chegou.", "Vai lá ver se ele ainda marca a hora. Eu fico daqui, torcendo.") } ,
                falas = new[] { "Aqui é sempre fim de tarde. O almoço nunca chega.", "As estrelas daqui piscam de propósito.", "Dizem que o Rei Demônio passeia por aqui de noite. Toda noite.", "Não segue a própria sombra. Ela erra o caminho.", "O crepúsculo é bonito. Só é meio longo." } },
        };

        static Dictionary<string, GameObject> _pfReinos;

        static void Reinos(Transform mundo, Dictionary<string, GameObject> pf)
        {
            _pfReinos = pf; _ocupados.Clear();
            var raiz = new GameObject("Reinos").transform; raiz.SetParent(mundo);
            foreach (var d in REINOS)
            {
                var r = Terreno.RegiaoPorId(d.id);
                if (r == null) continue;
                var reino = new GameObject(r.nome).transform; reino.SetParent(raiz);
                if (d.id == "pedraluz") { PedraluzViva(reino, d); continue; }
                if (d.id == "brumavale") { BrumavaleViva(reino, d); continue; }
                Vila(reino, r, d);
                Marcos(reino, r);
                NinhosReino(reino, r, d);
            }
        }

        /// <summary>Uma vila de reino: praça calçada, poço, barracas, dois anéis de casas (todas entráveis), estátua, missões e povo.</summary>
        static void Vila(Transform raiz, Terreno.Regiao r, Reino d)
        {
            var c = NoChao(r.centro.x, r.centro.z);
            var rng = new System.Random(d.id.GetHashCode());
            PracaDisco(raiz, c, 14f, d.id);
            // poço no meio
            if (!Peca("Poco", raiz, c, 0f, 3.2f)) { var p = Kit("Props", "Barrel", raiz, c, 0f, 1.5f, "prop"); if (p) ColisorPelosLimites(p); }
            // barracas da feira
            int bi = 0;
            foreach (float a in new[] { 40f, 140f, 220f, 320f })
            {
                var p = c + Dir(a) * 10.5f; p.y = Altura(p.x, p.z);
                float yaw = YawPara(p, c);
                if (!Peca("Barraca", raiz, p, yaw, 3.6f))
                {
                    var st = Kit("Props", bi % 2 == 0 ? "Stall_Empty" : "Stall_Cart_Empty", raiz, p, yaw, 1f, "prop");
                    if (st) ColisorPelosLimites(st, 0.85f);
                }
                bi++;
            }
            // lampiões
            foreach (float a in new[] { 0f, 90f, 180f, 270f })
            {
                var p = c + Dir(a + 20f) * 15.5f; p.y = Altura(p.x, p.z);
                var t = Kit("Props", "Torch_Metal", raiz, p, a, 1.4f, "prop");
                if (t) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(t.transform, false); l.transform.localPosition = new Vector3(0, 1.6f, 0); l.type = LightType.Point; l.range = 7f; l.intensity = 1.2f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None; }
            }
            // casas em dois anéis (portas para a praça); a primeira livre é a loja, a segunda a pousada
            int nCasa = 0;
            foreach (var (raio, qtd, larg) in new[] { (24f, 8, 9f), (43f, 13, 10f) })
                for (int i = 0; i < qtd; i++)
                {
                    float a = (i + (raio > 30f ? 0.5f : 0.25f)) * 360f / qtd;
                    var p = c + Dir(a) * raio; p.y = Altura(p.x, p.z) - 0.05f;
                    if (Terreno.DistEstrada(p.x, p.z) < 8.5f || Terreno.NaAgua(p.x, p.z) || Terreno.DistAgua(p.x, p.z) < 6f) continue;
                    string nome = d.casas[rng.Next(d.casas.Length)];
                    float yawFrente = YawPara(p, c);                     // a porta olha para a praça
                    float yawModelo = FRENTE_TRIPO > 0 ? yawFrente : yawFrente + 180f;
                    var casa = Peca(nome, raiz, p, yawModelo, larg * (0.9f + (float)rng.NextDouble() * 0.25f));
                    if (casa == null) { CasaU(raiz, p, yawFrente, 6, 6, 2, 900 + nCasa); }
                    float meia = casa ? MeiaProfundidade(casa) : 3f;
                    var porta = p + Quaternion.Euler(0, yawFrente, 0) * Vector3.forward * (meia + 0.9f);
                    string tipo = nCasa == 0 ? "loja" : nCasa == 1 ? "pousada" : "casa";
                    PortaDeCasa(raiz, porta, yawFrente, tipo);
                    if (tipo != "casa") NomeLugar(raiz, (tipo == "loja" ? "Loja " : "Pousada ") + r.De, porta, 5f);
                    nCasa++;
                }
            // estátua de viagem (uma por reino) na beira da praça
            EstatuaEm(raiz, d.id, r.nome, r.De, c + Dir(250f) * 7.5f, YawPara(c + Dir(250f) * 7.5f, c) + 180f);
            NomeLugar(raiz, r.nome, c, r.raio);
            // quem pede missão: perto da praça
            Missoes(raiz, r, d, c);
            // gente andando
            var falas = d.falas.Select(t => new Fala("Morador " + r.De, t)).ToList();
            { var g1 = LugarVago(c, 90f, 9f, 3.4f); _ocupados.Add(g1); var g2 = LugarVago(c, 200f, 9f, 3.4f); _ocupados.Add(g2); PovoEm(raiz, d.id, c, 33.5f, 12f, 16, falas, new List<Vector3> { g1, g2 }); }
        }

        static Vector3 Dir(float graus) => new(Mathf.Cos(graus * Mathf.Deg2Rad), 0, Mathf.Sin(graus * Mathf.Deg2Rad));

        /// <summary>Calçamento redondo da praça (malha) com o material das ruas.</summary>
        static void PracaDisco(Transform pai, Vector3 c, float raio, string id)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int seg = 48; float[] raios = { 0f, raio * 0.33f, raio * 0.66f, raio };
            for (int ri = 0; ri < raios.Length - 1; ri++)
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    var q = new[] { P(raios[ri], a0), P(raios[ri], a1), P(raios[ri + 1], a1), P(raios[ri + 1], a0) };
                    int i0 = v.Count;
                    foreach (var p in q) { v.Add(new Vector3(p.x, Altura(c.x + p.x, c.z + p.z) - c.y + 0.04f, p.z)); uv.Add(new Vector2(p.x, p.z) * 0.3f); }
                    t.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                }
            Vector3 P(float rr, float aa) => new(Mathf.Cos(aa) * rr, 0, Mathf.Sin(aa) * rr);
            var m = new Mesh { name = "Praca_" + id };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            m = Salvar(m, $"{GERADO}/Praca_{id}.asset");
            var go = new GameObject("Praca"); go.transform.SetParent(pai); go.transform.position = c;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Calcamento.mat"); mr.shadowCastingMode = ShadowCastingMode.Off;
            Estatico(go);
        }

        // onde ficam os personagens dos capítulos (criados em jogo): ninguém nasce em cima deles
        static readonly Vector3[] GENTE_DOS_CAPITULOS =
        {
            new(713, 0, -757), new(720, 0, -752), new(763, 0, -794), new(1050, 0, 248), new(1060, 0, 246), new(1218, 0, 264), new(820, 0, 1111), new(829, 0, 1122),
            new(-855, 0, 125), new(-900, 0, 164), new(-903, 0, 156), new(-60, 0, -1165), new(-67, 0, -1084), new(-53, 0, -1084), new(-872, 0, 1124), new(-880, 0, 1116),
            new(-872, 0, -817), new(-880, 0, -826), new(-25, 0, 1470), new(3, 0, 466), new(-8, 0, 474), new(8, 0, 473), new(3.2f, 0, 539.4f),
            new(-9, 0, -7), new(-12, 0, -1), new(-9.4f, 0, 3.4f), new(8, 0, 9),
        };
        static readonly List<Vector3> _ocupados = new();

        /// <summary>Um ponto em volta da praça perto do ângulo pedido, longe de outras pessoas e de objetos (dois juntos confundiam o "F Falar").</summary>
        static Vector3 LugarVago(Vector3 c, float ang, float raio, float folga)
        {
            Physics.SyncTransforms();
            foreach (float r in new[] { raio, raio + 1.6f, raio + 3.2f })
                foreach (float da in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f })
                {
                    var p = c + Dir(ang + da) * r; p.y = 0f; bool ok = true;
                    foreach (var o in GENTE_DOS_CAPITULOS) if (new Vector2(o.x - p.x, o.z - p.z).magnitude < folga) { ok = false; break; }
                    if (ok) foreach (var o in _ocupados) if (new Vector2(o.x - p.x, o.z - p.z).magnitude < folga) { ok = false; break; }
                    if (ok && Physics.CheckSphere(new Vector3(p.x, Altura(p.x, p.z) + 1f, p.z), 0.6f, ~0, QueryTriggerInteraction.Ignore)) ok = false;
                    if (ok) return p;
                }
            return c + Dir(ang) * raio;
        }

        static void Missoes(Transform raiz, Terreno.Regiao r, Reino d, Vector3 c)
        {
            if (d.missoes == null) return;
            int k = 0;
            foreach (var ms in d.missoes)
            {
                float a = 30f + k * (360f / d.missoes.Length) + 60f;
                var pos = LugarVago(c, a, 6.5f, 3.8f); pos.y = 0f;   // quem pede missão pisa no chão (a altura do terreno entra dentro do MoradorBase)
                _ocupados.Add(pos);
                var conv = MoradorBase(ms.baseNpc, 7 + k * 3, pos, YawPara(pos, c) + 180f, ms.quem, raiz, k % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop");
                var s = conv.gameObject.AddComponent<Secundaria>();
                s.id = d.id + "_" + ms.id; s.titulo = ms.titulo; s.texto = ms.texto; s.tipo = ms.tipo; s.quantidade = ms.qtd;
                s.item = ms.item; s.nivelExtra = d.nivel;
                s.moedas = 60 + 25 * d.nivel + (ms.tipo == CACA ? 20 : 0); s.xp = 50 + 30 * d.nivel;
                if (ms.tipo == CACA && _pfReinos.TryGetValue(ms.alvo, out var pf)) s.inimigo = pf;
                s.area = AreaLivre(r.centro, ms.ang, ms.dist, d.id == "pedraluz" ? ms.id : null);
                s.raioArea = ms.tipo == VISITA ? 2f : 16f;
                s.corItem = ms.tipo == VISITA ? new Color(1f, 0.7f, 0.9f) : new Color(1f, 0.86f, 0.4f);
                // IDs das falas para as vozes: SEC_<reino>_<missão>_<P1,P2,R,L,E,D>
                string vid = ("SEC_" + d.id + "_" + ms.id + "_").ToUpperInvariant();
                int np = 0;
                s.pedido = ms.pedido.Select(t => new Fala(ms.quem, t, vid + "P" + (++np))).ToList();
                if (REACOES.TryGetValue(ms.id, out var re)) s.pedido.Add(new Fala(re.quem, re.texto, re.quem == "Lira" ? "" : vid + "R"));
                s.lembrete = new List<Fala> { new(ms.quem, ms.texto, vid + "L") };
                s.entrega = new List<Fala> { new(ms.quem, ms.entrega, vid + "E") };
                s.depois = new List<Fala> { new(ms.quem, "Valeu de novo, herói! Volte sempre que quiser.", vid + "D") };
                k++;
            }
        }

        /// <summary>Ponto em terra firme na direção pedida a partir do centro do reino (para áreas de missão e ninhos).</summary>
        static Vector3 AreaLivre(Vector3 centro, float ang, float dist, string especial = null)
        {
            if (especial == "paes") return Terreno.CAMPO;
            if (especial == "gato") return Terreno.TAVERNA + new Vector3(-12f, 0, -14f);
            for (int tent = 0; tent < 24; tent++)
            {
                float a = ang + tent * 37f, dd = dist + (tent % 3) * 15f;
                var p = centro + Dir(a) * dd;
                float h = Altura(p.x, p.z);
                if (Terreno.NaAgua(p.x, p.z) || Terreno.DistAgua(p.x, p.z) < 6f || h > 45f || p.x < Terreno.X0 + 140f || p.x > Terreno.X1 - 140f || p.z < Terreno.Z0 + 140f || p.z > Terreno.Z1 - 140f) continue;
                if (Terreno.NoPalco(p.x, p.z, 9f) || Terreno.DistEstrada(p.x, p.z) < 4.5f) continue;   // fora dos palcos das missões e da estrada
                p.y = h;
                return p;
            }
            return centro + Dir(ang) * 60f;
        }

        static void NinhosReino(Transform raiz, Terreno.Regiao r, Reino d)
        {
            if (d.mobs == null || d.mobs.Length == 0) return;
            var rng = new System.Random(d.id.GetHashCode() ^ 77);
            for (int i = 0; i < 7; i++)
            {
                float ang = i * 51.4f + (float)rng.NextDouble() * 20f, dist = 110f + (float)rng.NextDouble() * 170f;
                var p = AreaLivre(r.centro, ang, dist);
                if (new Vector2(p.x - r.centro.x, p.z - r.centro.z).magnitude < 90f) continue;
                var go = new GameObject("Ninho " + d.id); go.transform.SetParent(raiz); go.transform.position = p;
                var n = go.AddComponent<Ninho>();
                var tipos = new List<GameObject>();
                foreach (var m in new[] { d.mobs[i % d.mobs.Length], d.mobs[(i + 1) % d.mobs.Length] }) if (_pfReinos.TryGetValue(m, out var x)) tipos.Add(x);
                n.tipos = tipos.ToArray(); n.quantidade = 3 + (i % 3 == 0 ? 1 : 0); n.etapaMinima = 13; n.nivelExtra = d.nivel;
            }
        }

        // ================================================================== Pedraluz e Brumavale com vida

        static void PedraluzViva(Transform raiz, Reino d)
        {
            var c = Terreno.PRACA;
            var falas = d.falas.Select(t => new Fala("Morador de Pedraluz", t)).ToList();
            PovoEm(raiz, "pedraluz", c, 31f, 13.5f, 24, falas, new List<Vector3> { new(-12f, 0, 4f), new(12f, 0, -9f), new(-4f, 0, 15.5f) });
            // casas da cidade e as do prólogo: todas entráveis
            int i = 0;
            foreach (var (porta, yaw, tipo) in _portasPedraluz) { PortaDeCasa(raiz, porta, yaw, i == 3 ? "loja" : tipo); i++; }
            // taverna do Javali Bêbado (por dentro: a pousada)
            var tav = Terreno.TAVERNA;
            PortaDeCasa(raiz, tav + Quaternion.Euler(0, 90f, 0) * Vector3.forward * 5.3f, 90f, "pousada");
            Missoes(raiz, Terreno.REGIOES[0], d, c + new Vector3(0, 0, 0.5f));
            // mais gente no prólogo: campos e quartel
            PovoEm(raiz, "campos", Terreno.CAMPO, 18f, 6f, 6, new List<Fala> { new("Lavrador", "Os javalis comeram a plantação de novo. Vou plantar javali pra ver se nasce trigo.") , new("Lavradora", "Herói, pisa só na terra, a couve tá com medo.") }, null);
        }

        static void BrumavaleViva(Transform raiz, Reino d)
        {
            var c = Terreno.BRUMAVALE; c.y = Altura(c.x, c.z);
            var rng = new System.Random(4242);
            // segundo anel de casas (mais vila)
            int n = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * 30f;
                var p = c + Dir(a) * 33f; p.y = Altura(p.x, p.z) - 0.05f;
                if (Terreno.DistEstrada(p.x, p.z) < 8f || Terreno.DistAgua(p.x, p.z) < 6f || new Vector2(p.x - Terreno.PANTANO.x, p.z - Terreno.PANTANO.z).magnitude < 30f) continue;
                float yawFrente = YawPara(p, c);
                var casa = Peca(d.casas[rng.Next(d.casas.Length)], raiz, p, FRENTE_TRIPO > 0 ? yawFrente : yawFrente + 180f, 8.5f);
                if (casa == null) continue;
                var porta = p + Quaternion.Euler(0, yawFrente, 0) * Vector3.forward * (MeiaProfundidade(casa) + 0.9f);
                PortaDeCasa(raiz, porta, yawFrente, n == 0 ? "loja" : n == 1 ? "pousada" : "casa");
                n++;
            }
            var falas = d.falas.Select(t => new Fala("Morador de Brumavale", t)).ToList();
            PovoEm(raiz, "brumavale", c, 26f, 11f, 14, falas, new List<Vector3> { c + new Vector3(-6f, 0, -8f) });
            Missoes(raiz, Terreno.RegiaoPorId("brumavale"), d, c + new Vector3(0, 0, -2f));
            NinhosReino(raiz, Terreno.RegiaoPorId("brumavale"), d);
        }

        // ================================================================== marcos de cada bioma

        static void Marcos(Transform raiz, Terreno.Regiao r)
        {
            var c = NoChao(r.centro.x, r.centro.z);
            var rng = new System.Random(r.id.GetHashCode() ^ 991);
            switch (r.bioma)
            {
                case Terreno.Bioma.Vento:
                    for (int i = 0; i < 4; i++)
                    {
                        var p = AreaLivre(r.centro, 20f + i * 90f, 75f + i * 6f);
                        if (!Peca("Moinho", raiz, p, (float)rng.NextDouble() * 360f, 0f, 16f)) TorreSimples(raiz, p, 14f, new Color(0.9f, 0.86f, 0.78f));
                    }
                    NomeLugar(raiz, "Campos dos Moinhos", AreaLivre(r.centro, 20f, 75f), 30f);
                    break;
                case Terreno.Bioma.Costa:
                {
                    // píer para o mar e o farol
                    var tabua = AssetDatabase.LoadAssetAtPath<Material>(MATS + "/Tabua.mat");
                    var pier = new GameObject("Pier do Porto"); pier.transform.SetParent(raiz);
                    float x0 = Terreno.MAR_X - 20f;
                    for (int i = 0; i < 26; i++)
                    {
                        var p = new Vector3(x0 + i * 1.6f, 0.35f, r.centro.z + 18f);
                        var t = Primitiva(PrimitiveType.Cube, pier.transform, p, new Vector3(1.5f, 0.2f, 4f), tabua); t.AddComponent<BoxCollider>();
                        if (i % 3 == 0) foreach (float s in new[] { -1.8f, 1.8f }) Primitiva(PrimitiveType.Cylinder, pier.transform, p + new Vector3(0, -1f, s), new Vector3(0.3f, 1.4f, 0.3f), tabua);
                    }
                    var f = new Vector3(Terreno.MAR_X + 10f, 0, r.centro.z - 60f); f.y = Mathf.Max(Altura(f.x, f.z), 0.2f);
                    if (!Peca("Farol", raiz, f, 0f, 0f, 22f)) TorreSimples(raiz, f, 20f, new Color(0.95f, 0.95f, 0.95f));
                    NomeLugar(raiz, "Farol do Porto", f, 25f);
                    break;
                }
                case Terreno.Bioma.Deserto:
                {
                    var areia = NaMedida(NovoToon("Piramide", new Color(1f, 0.86f, 0.6f), null), "blocos", 7f); areia = Salvar(areia, MATS + "/Piramide.mat");
                    foreach (var (ang, dist, tam) in new[] { (60f, 150f, 34f), (85f, 190f, 22f), (40f, 200f, 18f) })
                    {
                        var p = AreaLivre(r.centro, ang, dist);
                        Piramide(raiz, p, tam, areia);
                    }
                    NomeLugar(raiz, "Pirâmides do Sono", AreaLivre(r.centro, 60f, 150f), 50f);
                    break;
                }
                case Terreno.Bioma.Floresta:
                {
                    var p = AreaLivre(r.centro, 200f, 150f);
                    var g = Kit("Natureza", "GiantPine_2", raiz, p, 0f, 5f, "arvore");
                    if (g) { var cc = g.AddComponent<CapsuleCollider>(); cc.radius = 1.2f; cc.height = 20f; cc.center = new Vector3(0, 10f, 0); }
                    NomeLugar(raiz, "Árvore Anciã", p, 25f);
                    break;
                }
                case Terreno.Bioma.Neve:
                case Terreno.Bioma.Crepusculo:
                {
                    bool neve = r.bioma == Terreno.Bioma.Neve;
                    var cor = neve ? new Color(0.7f, 0.9f, 1f) : new Color(0.75f, 0.5f, 1f);
                    var m = NovoToon(neve ? "Cristal_Gelo" : "Cristal_Crepusculo", cor, null);
                    m.SetFloat("_Emissao", 1f); m.SetColor("_EmissaoCor", cor * 0.35f); m.SetFloat("_RimForca", 0.6f);
                    m = Salvar(m, MATS + (neve ? "/Cristal_Gelo.mat" : "/Cristal_Crepusculo.mat"));
                    for (int i = 0; i < 9; i++)
                    {
                        var p = AreaLivre(r.centro, i * 40f + 15f, 80f + (float)rng.NextDouble() * 70f);
                        float tam = 0.8f + (float)rng.NextDouble() * 0.7f, giro = (float)rng.NextDouble() * 360f;
                        var cr = Cenario("CristalGrande", raiz, p - Vector3.up * 0.15f, giro, tam);
                        if (cr)
                        {
                            foreach (var rd in cr.GetComponentsInChildren<Renderer>())
                            {
                                var mc = m.name.EndsWith("_Moita") ? m : new Material(rd.sharedMaterial) { name = m.name + "_Moita" };
                                if (mc != m) { mc.SetColor("_BaseColor", cor); mc.SetFloat("_Emissao", 1f); mc.SetFloat("_EmissaoTex", 1f); mc.SetColor("_EmissaoCor", new Color(0.55f, 0.55f, 0.55f)); mc.SetFloat("_RimForca", 0.6f); m = Salvar(mc, MATS + "/" + mc.name + ".mat"); }
                                rd.sharedMaterial = m;
                            }
                            var cc = cr.AddComponent<CapsuleCollider>(); cc.radius = 1.5f; cc.height = 6f; cc.center = new Vector3(0, 3f, 0);
                        }
                        else
                        {
                            cr = Primitiva(PrimitiveType.Cube, raiz, p + Vector3.up * 2.5f, new Vector3(1.6f, 6f, 1.6f), m); cr.AddComponent<BoxCollider>();
                        }
                        if (!neve && i % 3 == 0) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(raiz); l.transform.position = p + Vector3.up * 2.6f; l.type = LightType.Point; l.range = 14f; l.intensity = 2f; l.color = cor; l.shadows = LightShadows.None; }
                    }
                    NomeLugar(raiz, neve ? "Campo de Cristais de Gelo" : "Jardim dos Cristais", AreaLivre(r.centro, 15f, 100f), 60f);
                    break;
                }
                case Terreno.Bioma.Vulcao:
                {
                    var v = Terreno.VULCAO; v.y = Altura(v.x, v.z);
                    var lava = NaMedida(NovoToon("Lava", Color.white, null), "lava", 11f); lava.SetFloat("_Emissao", 1f); lava.SetFloat("_EmissaoTex", 1f); lava.SetColor("_EmissaoCor", new Color(2.6f, 1.5f, 1f)); lava.SetFloat("_OutlineWidth", 0f); lava.SetFloat("_RimForca", 0f);
                    lava = Salvar(lava, MATS + "/Lava.mat");
                    Primitiva(PrimitiveType.Cylinder, raiz, v + Vector3.up * 1.5f, new Vector3(34f, 0.3f, 34f), lava);
                    var l = new GameObject("Luz da Lava").AddComponent<Light>(); l.transform.SetParent(raiz); l.transform.position = v + Vector3.up * 14f;
                    l.type = LightType.Point; l.range = 70f; l.intensity = 5f; l.color = new Color(1f, 0.45f, 0.2f); l.shadows = LightShadows.None;
                    NomeLugar(raiz, "Vulcão Rubro", v, 80f);
                    break;
                }
                case Terreno.Bioma.Montanha:
                    NomeLugar(raiz, "Mirante dos Picos", AreaLivre(r.centro, 270f, 120f), 30f);
                    break;
            }
        }

        static void TorreSimples(Transform pai, Vector3 p, float alt, Color cor)
        {
            var m = NovoToon("Torre_" + ColorUtility.ToHtmlStringRGB(cor), cor, null);
            var t = Primitiva(PrimitiveType.Cylinder, pai, p + Vector3.up * alt / 2f, new Vector3(4f, alt / 2f, 4f), m); t.AddComponent<CapsuleCollider>();
            var telh = NovoToon("Telhado_Torre", new Color(0.7f, 0.3f, 0.25f), null);
            Primitiva(PrimitiveType.Cylinder, pai, p + Vector3.up * (alt + 0.6f), new Vector3(5f, 0.6f, 5f), telh);
        }

        static void Piramide(Transform pai, Vector3 c, float tam, Material mat)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float h = tam * 0.75f, s = tam / 2f;
            var topo = new Vector3(0, h, 0);
            var b = new[] { new Vector3(-s, 0, -s), new Vector3(s, 0, -s), new Vector3(s, 0, s), new Vector3(-s, 0, s) };
            for (int i = 0; i < 4; i++)
            {
                int i0 = v.Count; v.Add(b[i]); v.Add(topo); v.Add(b[(i + 1) % 4]);
                t.AddRange(new[] { i0, i0 + 1, i0 + 2 });
            }
            var m = new Mesh { name = "Piramide" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("Pirâmide"); go.transform.SetParent(pai); go.transform.position = c - Vector3.up * 1f;
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
            m = Salvar(m, $"{GERADO}/Piramide_{(int)c.x}_{(int)c.z}.asset");
            Estatico(go);
        }

        // ================================================================== fila do cartório

        /// <summary>A "fila ao lado" que a escrivã cita: gente esperando para reconhecer firma.</summary>
        static void FilaCartorio(Transform pai, Vector3 cartorio)
        {
            var bases = BasesPovo();
            if (bases.Count == 0) return;
            var fila = new GameObject("Fila do Reconhecimento de Firma"); fila.transform.SetParent(pai);
            string[] falas =
            {
                "Estou nesta fila desde a primavera passada.", "Vim reconhecer firma. A minha firma nem me reconhece mais.",
                "Não fura a fila, herói. Nem com espada.", "Dizem que no fim da fila tem um carimbo. Ninguém nunca viu.",
                "Trouxe almoço, janta e um travesseiro.", "Quando eu entrei, o Rei ainda tinha cabelo.", "Senha 4.213. Estão chamando a 12.",
            };
            for (int i = 0; i < 7; i++)
            {
                var b = bases[i % bases.Count];
                var p = cartorio + new Vector3(-5.6f, 0.05f, -2.4f + i * 0.95f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(b.prefab, fila.transform);
                go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, 180f, 0);
                var f = go.GetComponent<Figurante>(); f.parado = true; f.clipeParado = i % 3 == 1 ? "Idle_Talking_Loop" : "";
                if (b.variantes.Count > 0) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = b.variantes[(i * 3 + 2) % b.variantes.Count];
                var conv = go.GetComponent<Conversavel>(); conv.nome = "Na fila"; conv.falas = new List<Fala> { new("Na fila", falas[i]) };
            }
            var pl = Cenario("PlacaFila", fila.transform, cartorio + new Vector3(-6.35f, 0f, -3.25f), 38f); if (pl) Caixa(pl, new Vector3(0.4f, 2.6f, 0.4f), new Vector3(0, 1.3f, 0));
        }

        // ================================================================== generais dos capítulos 2–10 e o final

        /// <summary>
        /// Prefabs dos generais (e do Rei) para os capítulos: modelo do Tripo + controlador de chefe, sem o script.
        /// O capítulo põe a IA certa (MestreBordao, Ouraxes...) com AddComponent na hora da luta.
        /// </summary>
        static GameObject[] GeneraisPrefabs()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ARTE + "/Animadores/Chefe.controller");
            var lista = new List<GameObject>();
            var dados = new (string chave, float escala, float altura, float raio)[]
            {
                ("sirprotocolo", 1.3f, 2.1f, 0.5f), ("mestrebordao", 1.3f, 2.1f, 0.5f), ("almirantemaresia", 1.3f, 2.1f, 0.5f),
                ("ouraxes", 1.5f, 3.6f, 1.6f), ("mirabel", 1.25f, 2f, 0.5f), ("gorgo", 1.9f, 6f, 1.8f),
                ("ignatius", 1.35f, 2.2f, 0.55f), ("madameponteira", 1.3f, 2.1f, 0.5f), ("condessavaleria", 1.3f, 2.1f, 0.5f),
                ("mortimer", 1.3f, 2.1f, 0.5f), ("reidemonio", 1.3f, 2.6f, 0.6f), ("rei", 1f, 1.8f, 0.4f),
            };
            foreach (var (chave, escala, altura, raio) in dados)
            {
                if (TripoModelos.Prefab(chave) == null && chave != "rei") { Debug.LogWarning("[Heroi] General sem modelo do Tripo: " + chave); }
                var go = new GameObject(chave);
                go.layer = _camadaPersonagem;
                var cc = go.AddComponent<CharacterController>();
                cc.height = altura; cc.radius = raio; cc.center = new Vector3(0, altura / 2f + 0.02f, 0); cc.stepOffset = 0.4f;
                var m = Vrm(chave, go.transform);
                m.transform.localScale *= escala;
                var a = m.GetComponent<Animator>();
                bool humano = a && a.avatar && a.avatar.isHuman;
                if (humano && ac) { a.runtimeAnimatorController = ac; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                else if (a) Object.DestroyImmediate(a);
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = _camadaPersonagem;
                if (!AssetDatabase.IsValidFolder(ARTE + "/Prefabs/Generais")) AssetDatabase.CreateFolder(ARTE + "/Prefabs", "Generais");
                var pref = PrefabUtility.SaveAsPrefabAsset(go, ARTE + "/Prefabs/Generais/" + chave + ".prefab");
                Object.DestroyImmediate(go);
                lista.Add(pref);
            }
            return lista.ToArray();
        }
    }
}
#endif
