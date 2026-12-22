#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heroi.Editor
{
    /// <summary>
    /// Tudo por dentro: oito tipos de casa (cada porta do mundo leva sempre para o mesmo), loja, pousada, cartório e palácio.
    /// Paredes, portas e janelas do kit da vila, assoalho de peças, forro de tábuas e móveis do kit e do Blender
    /// (Arte/Blender/Interiores). O que não se mexe fica em "Fixo nome" e vira poucas malhas no fim da montagem.
    /// </summary>
    public static partial class MontarFatia
    {
        const float ALT_PAREDE = 3.12f;

        class Estilo
        {
            public string parede = "Plaster", piso = "Floor_WoodDark", forro = "Floor_WoodLight";
            public Color reboco = new(1f, 0.95f, 0.86f), pano = new(0.75f, 0.32f, 0.3f), luz = new(1f, 0.86f, 0.66f);
            public float forca = 2.2f;
            public bool cortinas = true, vigas = true;
        }

        /// <summary>Sala em construção: tudo é posto em coordenadas dela (origem no meio do chão, porta de saída em +Z).</summary>
        class SalaNova
        {
            public Transform raiz, fixo, luzes;
            public Vector3 c; public float w, d, h; public Estilo e;
        }

        // ================================================================== paredes, piso e forro

        /// <summary>
        /// Cada parede é um texto, uma letra por peça de 2 m, sempre lido no sentido de x ou z crescente:
        /// '-' lisa, 'J' janela larga, 'j' janela estreita, 'P' porta interna (fechada), 'E' porta no andar de cima (fim da
        /// escada). A saída fica no meio da parede da frente.
        /// </summary>
        static SalaNova NovaSala(Transform pai, string nome, Vector3 c, float w, float d, float h, Estilo e, string fundo, string esq, string dir, string frente)
        {
            var s = new SalaNova { c = c, w = w, d = d, h = h, e = e };
            s.raiz = new GameObject("Sala " + nome).transform; s.raiz.SetParent(pai); s.raiz.position = c;
            s.fixo = new GameObject("Fixo " + nome).transform; s.fixo.SetParent(s.raiz, false);
            s.luzes = new GameObject("Luzes").transform; s.luzes.SetParent(s.raiz, false);
            var viva = s.raiz.gameObject.AddComponent<SalaViva>(); viva.luzes = s.luzes.gameObject; viva.raio = Mathf.Max(w, d) * 0.5f + 18f;

            // colisão simples: chão, teto e quatro paredes
            void Bloco(Vector3 p, Vector3 t) { var g = new GameObject("Colisao"); g.transform.SetParent(s.raiz, false); g.transform.localPosition = p; g.AddComponent<BoxCollider>().size = t; }
            Bloco(new Vector3(0, -0.25f, 0), new Vector3(w, 0.5f, d)); Bloco(new Vector3(0, h + 0.25f, 0), new Vector3(w, 0.5f, d));
            Bloco(new Vector3(0, h / 2f, -d / 2f), new Vector3(w, h, 0.5f)); Bloco(new Vector3(0, h / 2f, d / 2f), new Vector3(w, h, 0.5f));
            Bloco(new Vector3(-w / 2f, h / 2f, 0), new Vector3(0.5f, h, d)); Bloco(new Vector3(w / 2f, h / 2f, 0), new Vector3(0.5f, h, d));

            int nx = Mathf.RoundToInt(w / 2f), nz = Mathf.RoundToInt(d / 2f);
            // piso e forro de peças de 2 x 2 m
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    var p = new Vector3(-w / 2f + 1f + 2f * ix, 0f, -d / 2f + 1f + 2f * iz);
                    if (e.piso != "") Peca2(s, e.piso, p, (ix + iz) % 2 == 0 ? 0f : 180f);
                    if (e.forro != "") { var f = Peca2(s, e.forro, p + Vector3.up * h, 0f); if (f) f.transform.localRotation = Quaternion.Euler(180f, 0, 0); }
                }
            // atrás das paredes e por cima do forro: caixa escura, para nenhuma fresta mostrar o céu
            var escuro = MaterialMiolo();
            Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, h + 0.12f, 0), new Vector3(w + 1.6f, 0.1f, d + 1.6f), escuro);   // também faz a sombra do sol
            Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, -0.08f, 0), new Vector3(w + 1.6f, 0.1f, d + 1.6f), escuro).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Lado(s, fundo, i => new Vector3(-w / 2f + 1f + 2f * i, 0, -d / 2f + 0.15f), 0f, nx, false);
            Lado(s, frente, i => new Vector3(-w / 2f + 1f + 2f * i, 0, d / 2f - 0.15f), 180f, nx, true);
            Lado(s, esq, i => new Vector3(-w / 2f + 0.15f, 0, -d / 2f + 1f + 2f * i), 90f, nz, false);
            Lado(s, dir, i => new Vector3(w / 2f - 0.15f, 0, -d / 2f + 1f + 2f * i), -90f, nz, false);
            int andares = Mathf.CeilToInt(h / ALT_PAREDE);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) for (int a = 0; a < andares; a++)
                        Kit("Vila", "Corner_Exterior_Wood", s.fixo, new Vector3(x * (w / 2f - 0.15f), a * ALT_PAREDE, z * (d / 2f - 0.15f)), 0f);
            if (e.vigas)
            {
                var viga = NovoToon("Sala_Viga", new Color(0.36f, 0.24f, 0.15f), null); viga.SetFloat("_OutlineWidth", 0f); viga = Salvar(viga, MATS + "/Sala_Viga.mat");
                for (float x = -w / 2f + 2f; x < w / 2f - 0.5f; x += 2f)
                    Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(x, h - 0.13f, 0), new Vector3(0.24f, 0.26f, d - 0.3f), viga);
                foreach (float z in new[] { -1f, 1f })
                    Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, h - 0.32f, z * (d / 2f - 0.36f)), new Vector3(w - 0.3f, 0.2f, 0.16f), viga);
            }
            // luz geral da sala
            LuzSala(s, new Vector3(0, h - 1f, 0), e.luz, Mathf.Max(w, d) * 1.15f, e.forca, true);
            return s;
        }

        static void LuzSala(SalaNova s, Vector3 p, Color cor, float alcance, float forca, bool sombra = false)
        {
            var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(s.luzes, false); l.transform.localPosition = p;
            l.type = LightType.Point; l.range = alcance; l.intensity = forca; l.color = cor; l.shadows = sombra ? LightShadows.Soft : LightShadows.None;
            if (sombra) l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>().additionalLightsShadowResolutionTier = 1;   // média: as 6 faces cabem no atlas
        }

        static GameObject Peca2(SalaNova s, string nome, Vector3 p, float yaw) => Kit("Vila", nome, s.fixo, p, yaw);

        static void Lado(SalaNova s, string desenho, System.Func<int, Vector3> pos, float yaw, int n, bool saida)
        {
            int andares = Mathf.CeilToInt(s.h / ALT_PAREDE), meio = n / 2, luzes = 0;
            var giro = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < n; i++)
                for (int a = 0; a < andares; a++)
                {
                    char d = i < desenho.Length ? desenho[i] : '-';
                    char t = a == 1 && d == 'E' ? 'P' : a > 0 || d == 'E' ? '-' : saida && i == meio ? 'S' : d;
                    string mat = a > 0 ? "Plaster" : s.e.parede;
                    var p = pos(i) + Vector3.up * a * ALT_PAREDE;
                    string nome = t == 'S' || t == 'P' ? $"Wall_{mat}_Door_Round" : t == 'J' ? $"Wall_{mat}_Window_Wide_Round" : t == 'j' ? $"Wall_{mat}_Window_Thin_Round" : $"Wall_{mat}_Straight";
                    var pc = Kit("Vila", nome, s.fixo, p, yaw);
                    Tingir(pc, "plaster", s.e.reboco);
                    if (t == 'S' || t == 'P')
                    {
                        Kit("Vila", "DoorFrame_Round_WoodDark", s.fixo, p, yaw);
                        Kit("Vila", t == 'S' ? "Door_1_Round" : "Door_4_Round", s.fixo, p + giro * new Vector3(0.55f, 0, 0), yaw);
                        var tras = Primitiva(PrimitiveType.Cube, s.fixo, p + giro * new Vector3(0, 1.3f, -0.5f), new Vector3(1.9f, 2.9f, 0.06f), MaterialMiolo()); tras.transform.localRotation = giro;
                    }
                    if (t == 'J' || t == 'j')
                    {
                        bool larga = t == 'J';
                        if (!larga) Kit("Vila", "Window_Thin_Round1", s.fixo, p, yaw);
                        // o dia lá fora: painel de céu com um pouco de brilho logo atrás
                        var painel = Primitiva(PrimitiveType.Cube, s.fixo, p + giro * new Vector3(0, 1.75f, -0.62f), new Vector3(larga ? 2.2f : 1.3f, 2.5f, 0.05f), MaterialCeuJanela());
                        painel.transform.localRotation = giro; painel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                        if (larga && s.e.cortinas)
                        {
                            var cor = Movel(s, "Cortina", p + giro * new Vector3(0, 0.78f, 0.16f), yaw, 1f, false); Tingir(cor, "", s.e.pano);
                        }
                        if (luzes++ < 2) LuzSala(s, p + giro * new Vector3(0, 1.9f, 1.3f), new Color(0.82f, 0.92f, 1f), 6f, 1f);
                    }
                }
        }

        static Material _ceuJanela;
        /// <summary>Céu visto pela janela: azul claro em cima, mais claro embaixo, com colinas ao longe.</summary>
        static Material MaterialCeuJanela()
        {
            if (_ceuJanela) return _ceuJanela;
            string pt = GERADO + "/Ceu_Janela.png";
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(pt))
            {
                const int T = 128; var tex = new Texture2D(T, T, TextureFormat.RGBA32, true);
                for (int y = 0; y < T; y++) for (int x = 0; x < T; x++)
                    {
                        float v = y / (T - 1f), u = x / (T - 1f);
                        var c = Color.Lerp(new Color(0.86f, 0.94f, 1f), new Color(0.5f, 0.74f, 0.98f), Mathf.SmoothStep(0f, 1f, (v - 0.35f) / 0.65f));
                        float nuvem = Mathf.PerlinNoise(u * 3.2f + 5f, v * 6f + 2f); if (v > 0.5f && nuvem > 0.62f) c = Color.Lerp(c, Color.white, (nuvem - 0.62f) * 3f);
                        float m1 = 0.36f + 0.07f * Mathf.Sin(u * 7f + 1f), m2 = 0.25f + 0.05f * Mathf.Sin(u * 5f + 3f);
                        if (v < m1) c = new Color(0.62f, 0.78f, 0.72f); if (v < m2) c = new Color(0.5f, 0.72f, 0.42f);
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply(); File.WriteAllBytes(pt, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(pt);
            }
            var mt = NovoToon("Janela_Ceu", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(pt));
            mt.SetFloat("_OutlineWidth", 0f); mt.SetFloat("_RimForca", 0f); mt.SetFloat("_Emissao", 1f); mt.SetFloat("_EmissaoTex", 1f); mt.SetColor("_EmissaoCor", new Color(0.62f, 0.62f, 0.62f)); mt.SetFloat("_NoiteEscurece", 1f);
            _ceuJanela = Salvar(mt, MATS + "/Janela_Ceu.mat");
            return _ceuJanela;
        }

        // ================================================================== móveis

        /// <summary>Móvel do Blender (Gerado/Interiores) ou do kit Props, em coordenadas da sala.</summary>
        static GameObject Movel(SalaNova s, string nome, Vector3 p, float yaw, float esc = 1f, bool colisor = true)
        {
            GameObject g;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{GERADO}/Interiores/{nome}.prefab");
            if (pf)
            {
                g = (GameObject)PrefabUtility.InstantiatePrefab(pf, s.fixo);
                g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * esc;
            }
            else g = Kit("Props", nome, s.fixo, p, yaw, esc, "prop");
            if (g && colisor && LimitesLocais(g, out var b) && p.y < 0.2f && b.size.y * esc > 0.4f) ColisorPelosLimites(g, 0.95f);
            return g;
        }

        static void Moveis(SalaNova s, params (string nome, float x, float y, float z, float yaw, float esc)[] l)
        {
            foreach (var m in l) Movel(s, m.nome, new Vector3(m.x, m.y, m.z), m.yaw, m.esc);
        }

        /// <summary>Tinge os materiais da peça cujo nome contém o texto (vazio: todos). A cópia tingida fica guardada.</summary>
        static void Tingir(GameObject g, string contem, Color cor)
        {
            if (!g) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials; bool mudou = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i] || (contem != "" && !ms[i].name.ToLowerInvariant().Contains(contem))) continue;
                    string p = $"{MATS}/Toon/{Limpo(ms[i].name)}_{ColorUtility.ToHtmlStringRGB(cor)}.mat";
                    if (!_tingidos.TryGetValue(p, out var t) || !t)
                    {
                        t = new Material(ms[i]); t.SetColor("_BaseColor", cor); t = Salvar(t, p); _tingidos[p] = t;
                    }
                    ms[i] = t; mudou = true;
                }
                if (mudou) r.sharedMaterials = ms;
            }
        }
        static readonly Dictionary<string, Material> _tingidos = new();

        static void Tapete(SalaNova s, float x, float z, float yaw, float esc, Color cor, bool redondo = false)
        {
            var t = Movel(s, redondo ? "TapeteRedondo" : "Tapete", new Vector3(x, 0.012f, z), yaw, esc, false);
            Tingir(t, "", cor);
        }

        /// <summary>Lareira de pedra encostada na parede, com fogo de verdade.</summary>
        static void PorLareira(SalaNova s, Vector3 p, float yaw, float esc = 1f)
        {
            Movel(s, "Lareira", p, yaw, esc);
            Fogo(s, p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.34f, 0.34f) * esc, yaw, 0.85f * esc, 8f, 2.6f);
        }

        static void Fogo(SalaNova s, Vector3 p, float yaw, float tam, float alcance, float forca, Color? cor = null, bool chamas = true)
        {
            var g = new GameObject("Fogo"); g.transform.SetParent(s.raiz, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var f = g.AddComponent<FogoVivo>(); f.tamanho = tam; f.alcance = alcance; f.forca = forca; f.chamas = chamas; if (cor.HasValue) f.cor = cor.Value;
        }

        static System.Random _rngLivros = new(7);   // separado: não muda o sorteio de árvores e casas do mundo

        /// <summary>Enche a estante (Bookcase_2) de livros; na casa simples, louça e potes no meio deles.</summary>
        static void Prateleiras(SalaNova s, float x, float z, float yaw, float esc, bool soLivros = true)
        {
            var g = Quaternion.Euler(0, yaw, 0); var o = new Vector3(x, 0, z);
            void Em(string nome, float dx, float y, float giro, float e) => Movel(s, nome, o + g * new Vector3(dx * esc, y * esc + 0.004f, 0.03f * esc), yaw + giro, e * esc, false);
            float[] alturas = { 0.765f, 1.165f, 1.545f, 1.925f };
            for (int k = 0; k < alturas.Length; k++)
            {
                float y = alturas[k]; int sorte = _rngLivros.Next(100);
                if (soLivros || k % 2 == 1)
                {
                    float lado = sorte % 2 == 0 ? -1f : 1f;
                    if (sorte < 78) { Em("BookGroup_Medium_" + (1 + sorte % 3), -0.1f * lado, y, 0f, 1f); if (sorte < 60) Em("BookGroup_Small_" + (1 + sorte % 3), 0.53f * lado, y, 0f, 0.95f); }
                    else { Em("BookGroup_Small_1", -0.42f * lado, y, 0f, 1f); Em("Book_Stack_" + (1 + sorte % 2), 0.05f, y, sorte * 3f, 1.05f); Em("BookGroup_Small_3", 0.45f * lado, y, 0f, 1f); }
                }
                else if (k == 0) { Em("Vase_4", -0.38f, y, 0f, 0.8f); Em("Mug", 0.02f, y, 40f, 0.95f); Em("Mug", 0.3f, y, 100f, 0.95f); }
                else { Em("Bottle_1", -0.42f, y, 0f, 0.85f); Em("Table_Plate", 0.1f, y, 0f, 0.9f); Em("Mug", 0.45f, y, 20f, 0.95f); }
            }
        }

        /// <summary>Mesa posta com cadeiras dos dois lados.</summary>
        static void MesaPosta(SalaNova s, float x, float z, float yaw, bool cadeiras = true, bool comida = true)
        {
            var g = Quaternion.Euler(0, yaw, 0); var o = new Vector3(x, 0, z);
            Movel(s, "Table_Large", o, yaw);
            if (cadeiras)
                foreach (float a in new[] { -0.75f, 0.75f })
                { Movel(s, "Chair_1", o + g * new Vector3(a, 0, 0.95f), yaw + 180f); Movel(s, "Chair_1", o + g * new Vector3(a, 0, -0.95f), yaw); }
            if (!comida) return;
            foreach (float a in new[] { -0.75f, 0.75f }) foreach (float b in new[] { -0.3f, 0.3f })
                {
                    Movel(s, "Table_Plate", o + g * new Vector3(a, 0.82f, b), yaw, 1f, false);
                    Movel(s, "Mug", o + g * new Vector3(a + 0.24f, 0.82f, b * 0.8f), yaw + a * 90f, 0.9f, false);
                }
            Movel(s, "Pot_1_Lid", o + g * new Vector3(0f, 0.82f, 0f), yaw, 0.9f, false);
            Movel(s, "CandleStick", o + g * new Vector3(0.36f, 0.82f, 0.02f), yaw, 1f, false);
        }

        /// <summary>Escada que sobe até o forro (dá a ideia de um andar de cima).</summary>
        static void Escada(SalaNova s, Vector3 p, float yaw)
        {
            var e = Kit("Vila", "Stair_Interior_Solid", s.fixo, p, yaw); if (e) ColisorPelosLimites(e, 0.98f);
        }

        static Portal SaidaDinamica(SalaNova s, string id)
        {
            var p = Porta(s.raiz, id, s.c + new Vector3(0, 0, s.d / 2f - 0.8f), Vector3.zero, 0f, "Sair"); p.voltaDinamica = true;
            return p;
        }

        // ================================================================== casas, loja e pousada

        class SalaInfo { public Vector3 entrada; public float yaw; }
        static readonly Dictionary<string, SalaInfo> _salas = new();
        static readonly Dictionary<string, int> _casasPorReino = new();
        static readonly List<(Vector3 porta, float yaw, string tipo)> _portasPedraluz = new();

        /// <summary>Tipos de casa de cada reino (a primeira porta usa o primeiro, e assim por diante): vizinhos nunca são iguais.</summary>
        static readonly Dictionary<string, string[]> TIPOS_DE_CASA = new()
        {
            ["pedraluz"] = new[] { "familia", "estudioso", "ferreiro", "rica", "fazenda", "alquimista" },
            ["brumavale"] = new[] { "pescador", "familia", "alquimista", "fazenda" },
            ["ferrovento"] = new[] { "fazenda", "estudioso", "familia", "ferreiro" },
            ["mares"] = new[] { "pescador", "familia", "rica", "estudioso" },
            ["solcaldo"] = new[] { "familia", "alquimista", "rica", "ferreiro" },
            ["bosque"] = new[] { "alquimista", "ferreiro", "familia", "fazenda" },
            ["picos"] = new[] { "inverno", "ferreiro", "estudioso", "familia" },
            ["gelo"] = new[] { "inverno", "familia", "estudioso", "pescador" },
            ["rubro"] = new[] { "ferreiro", "alquimista", "familia", "rica" },
            ["crepusculo"] = new[] { "rica", "estudioso", "alquimista", "familia" },
        };

        static void SalasCompartilhadas(Transform mundo)
        {
            var raiz = new GameObject("Salas").transform; raiz.SetParent(mundo);
            _salas.Clear(); _casasPorReino.Clear(); _tingidos.Clear(); _ceuJanela = null; _miolo = null; _rngLivros = new System.Random(7);
            int n = 0;
            void Casa(string tipo, float w, float d, float h, Estilo e, string fundo, string esq, string dir, string frente, Vector4[] gente, System.Action<SalaNova> mobilia, params (string quem, string texto)[] falas)
            {
                var c = new Vector3(Terreno.INTERIOR_X + 200f, 0, 30f + 60f * n++);
                var s = NovaSala(raiz, tipo, c, w, d, h, e, fundo, esq, dir, frente);
                mobilia(s);
                var sc = s.raiz.gameObject.AddComponent<SalaCompartilhada>(); sc.tipo = "casa_" + tipo;
                sc.lugares = gente.Select(g => new Vector4(c.x + g.x, 0.02f, c.z + g.z, g.w)).ToList();
                sc.falas = falas.Select(f => new Fala(f.quem, f.texto)).ToList();
                SaidaDinamica(s, "saida_" + tipo);
                _salas["casa_" + tipo] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, d / 2f - 2.8f), yaw = 180f };
            }
            Color creme = new(1f, 0.95f, 0.86f), vermelho = new(0.8f, 0.34f, 0.3f), azul = new(0.36f, 0.55f, 0.8f), verde = new(0.42f, 0.64f, 0.42f), roxo = new(0.6f, 0.42f, 0.78f), dourado = new(0.95f, 0.76f, 0.38f);

            // ---------------- família: cozinha, mesa posta e duas camas
            Casa("familia", 10f, 10f, 4f, new Estilo { reboco = creme, pano = vermelho }, "-J-J-", "-J-P-", "-J---", "J---J",
                new[] { new Vector4(-0.4f, 0, 0.6f, 0f), new Vector4(2.7f, 0, -2.9f, 200f) }, s =>
                {
                    Tapete(s, 1.7f, -0.4f, 0f, 1.15f, vermelho); MesaPosta(s, 1.7f, -0.4f, 0f);
                    Moveis(s, ("Fogao", 0.1f, 0, -4.72f, 0, 1), ("Shelf_Simple", 2.05f, 1.75f, -4.76f, 0, 1.1f), ("Cabinet", 2.1f, 0, -4.5f, 0, 1), ("Pot_1", 2.0f, 1.86f, -4.55f, 0, 0.8f), ("Vase_4", 2.45f, 1.0f, -4.5f, 0, 0.9f), ("Mug", 1.7f, 1.0f, -4.45f, 40, 1),
                        ("Bed_Twin1", -3.75f, 0, -3.3f, 0, 1), ("Nightstand_Shelf", -2.35f, 0, -4.5f, 0, 0.8f), ("Bed_Twin2", -3.5f, 0, 1.2f, 90, 1), ("Chest_Wood", -3.75f, 0, -1.55f, 180, 0.9f),
                        ("QuadroMontanha", -4.74f, 1.95f, 0.1f, 90, 0.8f), ("VasoPlanta", 4.2f, 0, 4.1f, 0, 0.9f), ("Barrel", -4.2f, 0, 4.1f, 0, 1), ("Bucket_Wooden_1", -3.5f, 0, 4.2f, 30, 1), ("Bookcase_2", 4.5f, 0, 1.2f, -90, 0.85f)); Prateleiras(s, 4.5f, 1.2f, -90f, 0.85f, false);
                    PorLareira(s, new Vector3(4.72f, 0, -2.6f), -90f, 0.85f); Movel(s, "PilhaLenha", new Vector3(4.4f, 0, -4.2f), -90f, 0.7f);
                },
                ("Morador", "Visita! Tira o sapato. Não, pode deixar, o chão já viu coisa pior."), ("Moradora", "Fica pra janta? Hoje é sopa de nabo. Ontem também. Amanhã também."),
                ("Morador", "Você é o herói do sorteio? Meu primo também concorreu. Ele torceu pra perder."), ("Moradora", "Se veio cobrar o imposto do Rei, ele já levou até a panela boa."),
                ("Morador", "Pode olhar à vontade. Só não abre o baú. Nem eu sei o que tem lá."), ("Moradora", "Herói, se achar uma meia azul por aí, é minha. Some uma por semana."));

            // ---------------- pescador
            Casa("pescador", 10f, 10f, 4f, new Estilo { reboco = new Color(0.82f, 0.92f, 1f), piso = "Floor_WoodLight", pano = azul }, "-J---", "-J-J-", "--J--", "J---J",
                new[] { new Vector4(0.6f, 0, 0.9f, 10f), new Vector4(-2.6f, 0, 2.6f, 120f) }, s =>
                {
                    Movel(s, "RedePesca", new Vector3(2.3f, 0.75f, -4.74f), 0f, 1.25f, false); Tapete(s, 0f, 0.4f, 0f, 0.9f, azul, true);
                    MesaPosta(s, 2.2f, -1.4f, 90f, true, false);
                    Moveis(s, ("Barrel_Holder", 4.2f, 0, 1.6f, -90, 1), ("Barrel", 4.2f, 0, 3.1f, 0, 1), ("Barrel", 3.4f, 0, 4.1f, 60, 1), ("Crate_Wooden", -4.1f, 0, 4.0f, 12, 1), ("Crate_Wooden", -4.1f, 0.88f, 4.0f, -18, 0.8f), ("Cage_Small", -3.1f, 0, 4.2f, 20, 1),
                        ("Rope_1", 3.5f, 0.02f, 2.9f, 0, 1), ("Rope_3", -2.6f, 0.02f, 3.4f, 30, 0.9f), ("Bucket_Metal", 2.1f, 0.82f, -1.9f, 0, 0.8f), ("Bucket_Metal", 1.2f, 0, -4.2f, 0, 1), ("Table_Knife", 2.4f, 0.83f, -1.0f, 40, 1),
                        ("Bed_Twin1", -3.4f, 0, -2.9f, 90, 1), ("Nightstand_Shelf", -4.5f, 0, -1.4f, 90, 0.8f), ("Fogao", -1.3f, 0, -4.72f, 0, 0.85f), ("Bench", -4.4f, 0, 1.2f, 90, 0.8f), ("Shield_Wooden", 0.2f, 2.2f, -4.7f, 0, 0.9f), ("VasoPlanta", 4.3f, 0, -4.2f, 0, 0.7f), ("Mug", 2.1f, 0.82f, -0.7f, 0, 1));
                },
                ("Pescador", "O maior peixe da minha vida era deste tamanho. Fugiu. Todos fogem. Igual ao porco."), ("Pescadora", "Não pisa na rede. Ela pega mais gente do que peixe."),
                ("Pescador", "Cheiro de peixe? Que cheiro de peixe?"), ("Pescadora", "Meu marido saiu pra pescar em abril. De que ano, eu não lembro."), ("Pescador", "Quer comprar um peixe? É fresco. Morreu de velho hoje cedo."));

            // ---------------- estudioso
            Casa("estudioso", 10f, 10f, 4.2f, new Estilo { reboco = new Color(0.9f, 0.96f, 0.86f), pano = verde }, "-----", "-J-J-", "-J---", "J---J",
                new[] { new Vector4(-0.6f, 0, -0.9f, 20f) }, s =>
                {
                    foreach (float x in new[] { -4.1f, -2.5f, 2.5f, 4.1f }) { Movel(s, "Bookcase_2", new Vector3(x, 0, -4.5f), 0f, 1.04f); Prateleiras(s, x, -4.5f, 0f, 1.04f); }
                    Movel(s, "Relogio", new Vector3(0f, 0.55f, -4.74f), 0f, 1.25f, false); Movel(s, "Bookcase_2", new Vector3(4.5f, 0, 2.6f), -90f, 0.95f); Prateleiras(s, 4.5f, 2.6f, -90f, 0.95f);
                    Tapete(s, 0f, -1.9f, 0f, 1.25f, verde); Movel(s, "MesaEscriba", new Vector3(0f, 0, -2.3f), 0f, 1f); Movel(s, "Chair_1", new Vector3(0f, 0, -3.2f), 0f);
                    Moveis(s, ("BookStand", 2.3f, 0, -1.0f, 200, 1), ("Candelabro", -1.9f, 0, -2.9f, 0, 0.9f), ("Bed_Twin2", -3.4f, 0, 2.9f, 90, 1), ("Nightstand_Shelf", -4.5f, 0, 1.4f, 90, 0.8f), ("Vase_2", 4.2f, 0, -3.4f, 0, 0.8f),
                        ("Book_Stack_1", 1.7f, 0.02f, 0.6f, 20, 1.6f), ("Book_Stack_2", 2.2f, 0.02f, 0.9f, -40, 1.6f), ("Book_Stack_1", -2.6f, 0.02f, -0.7f, 70, 1.5f), ("BookGroup_Medium_1", 3.4f, 0.02f, 0.3f, 15, 1.2f), ("Book_7", 0.9f, 0.02f, 1.2f, 50, 1.4f), ("Book_5", 1.3f, 0.02f, 1.9f, -20, 1.4f),
                        ("PilhaPapeis", 3.5f, 0, 1.0f, 0, 0.7f), ("QuadroPorco", -4.74f, 1.7f, 3.9f, 90, 0.8f), ("VasoPlanta", 4.2f, 0, 4.2f, 0, 0.9f), ("Chalice", -0.55f, 0.84f, -2.1f, 0, 1));
                    LuzSala(s, new Vector3(-1.9f, 2.1f, -2.4f), new Color(1f, 0.75f, 0.45f), 5f, 1.4f);
                },
                ("Estudioso", "Li todos os livros desta casa. Não aprendi nada, mas li todos."), ("Bibliotecária", "Shhh! ...Desculpa, é o costume. Aqui nem é biblioteca."),
                ("Estudioso", "Estou escrevendo a história do porco. Já são nove volumes. Ele ainda não foi pego."), ("Bibliotecária", "Devolveu o livro? Não? Então a multa está em quatrocentas moedas."),
                ("Estudioso", "Segundo meus cálculos, a sorte do herói do sorteio é estatisticamente ofensiva."));

            // ---------------- ferreiro
            Casa("ferreiro", 10f, 10f, 4.2f, new Estilo { parede = "UnevenBrick", piso = "Floor_Brick", pano = new Color(0.6f, 0.38f, 0.26f), reboco = new Color(0.95f, 0.88f, 0.8f), luz = new Color(1f, 0.74f, 0.5f), cortinas = false }, "-----", "-J---", "---J-", "J---J",
                new[] { new Vector4(0.2f, 0, -0.4f, 0f) }, s =>
                {
                    PorLareira(s, new Vector3(0f, 0, -4.72f), 0f, 1.05f);
                    Moveis(s, ("Anvil_Log", 1.7f, 0, -1.5f, 30, 1.1f), ("Workbench", 4.1f, 0, -1.2f, -90, 1.05f), ("Workbench_Drawers", 4.1f, 0, -1.2f, -90, 1.05f), ("WeaponStand", -4.0f, 0, -1.2f, 90, 1.1f), ("Whetstone", 3.8f, 0, 1.9f, -110, 1), ("Crate_Metal", 4.1f, 0, 4.0f, 8, 1), ("Crate_Metal", 3.1f, 0, 4.2f, -14, 0.8f),
                        ("Chain_Coil", 2.6f, 0.02f, 2.9f, 0, 1), ("Bucket_Metal", 1.0f, 0, -2.2f, 0, 1.1f), ("Barrel", -4.2f, 0, -4.0f, 0, 1.1f), ("Peg_Rack", 4.74f, 1.95f, -1.2f, -90, 1.2f), ("Shield_Wooden", -4.72f, 2.0f, -4.0f, 90, 1.1f), ("Shield_Wooden", -4.72f, 2.0f, 0.2f, 90, 1.1f), ("PilhaLenha", 2.6f, 0, -4.55f, 0, 0.9f),
                        ("Bed_Twin1", -3.4f, 0, 2.9f, 90, 1), ("Dummy", 2.7f, 0, -3.1f, 200, 1), ("Bench", -2.6f, 0, -4.3f, 0, 0.7f), ("QuadroMontanha", 2.9f, 1.9f, -4.74f, 0, 0.85f));
                    foreach (var (x, z, y) in new[] { (4.62f, -1.6f, 2.0f), (4.62f, -0.8f, 2.0f) }) { var esp = Movel(s, x > 0 && z < -1.2f ? "Sword_Bronze" : "Axe_Bronze", new Vector3(x, y, z), 90f, 0.9f, false); if (esp) esp.transform.localRotation = Quaternion.Euler(180f, 90f, 0f); }
                    var espada = Movel(s, "Sword_Bronze", new Vector3(4.0f, 0.98f, -1.5f), 0f, 0.9f, false); if (espada) espada.transform.localRotation = Quaternion.Euler(90f, 20f, 0f);
                },
                ("Ferreiro", "Faço espada, faço panela. A panela vende mais."), ("Ferreira", "Não encosta na bigorna. Ela tem mais personalidade que o meu marido."),
                ("Ferreiro", "Essa sua espada aí... foi feita ou foi achada?"), ("Ferreira", "O último herói pediu fiado. O último herói. Entendeu, né?"), ("Ferreiro", "Bati o martelo no dedo tantas vezes que ele já nem reclama. O dedo, digo."));

            // ---------------- alquimista
            Casa("alquimista", 10f, 10f, 4.2f, new Estilo { reboco = new Color(0.88f, 0.84f, 1f), pano = roxo, luz = new Color(0.95f, 0.84f, 1f) }, "-j-j-", "-J---", "---J-", "J---J",
                new[] { new Vector4(-0.7f, 0, -1.6f, 30f) }, s =>
                {
                    Tapete(s, 0.6f, -0.6f, 0f, 1.35f, roxo, true); Movel(s, "Cauldron", new Vector3(0.6f, 0.12f, -0.6f), 0f, 1.25f);
                    Fogo(s, new Vector3(0.6f, 0.05f, -0.6f), 0f, 0.7f, 6f, 2.2f, new Color(0.65f, 1f, 0.6f));
                    foreach (var (x, y) in new[] { (-3.4f, 1.5f), (0f, 1.5f), (3.4f, 1.5f), (0f, 2.4f) }) Movel(s, "Shelf_Small_Bottles", new Vector3(x, y, -4.76f), 0f, 1.15f, false);
                    Moveis(s, ("Cabinet", 0f, 0, -4.5f, 0, 1.1f), ("Potion_1", -0.4f, 1.1f, -4.5f, 0, 1.6f), ("Potion_2", 0f, 1.1f, -4.5f, 0, 1.5f), ("Potion_4", 0.4f, 1.1f, -4.5f, 0, 1.6f), ("Workbench", 4.1f, 0, -2.2f, -90, 1), ("SmallBottles_1", 4.1f, 0.9f, -2.6f, 0, 1.8f), ("Potion_2", 4.0f, 0.9f, -1.8f, 0, 1.4f), ("Bottle_1", 4.2f, 0.9f, -2.1f, 0, 1.2f),
                        ("BookStand", 2.4f, 0, -2.6f, 200, 1), ("Vase_2", -4.1f, 0, -4.0f, 0, 1), ("Vase_4", -3.3f, 0, -4.2f, 0, 1.1f), ("Vase_Rubble_Medium", -4.0f, 0.02f, -2.9f, 0, 0.9f), ("Cage_Small", 4.1f, 0, 0.2f, 15, 1), ("VasoPlanta", 4.1f, 0, 4.1f, 0, 1.1f), ("VasoPlanta", 3.0f, 0, 4.3f, 80, 0.8f), ("VasoPlanta", -4.2f, 0, 0.3f, 40, 0.9f),
                        ("Bed_Twin2", -3.4f, 0, 2.9f, 90, 1), ("Candelabro", -1.7f, 0, 1.0f, 0, 0.85f), ("Book_Stack_2", 1.9f, 0.02f, 0.9f, 25, 1.6f), ("QuadroPorco", 4.74f, 1.7f, 0.1f, -90, 0.8f));
                },
                ("Alquimista", "Não bebe o verde. O último que bebeu o verde agora é o vizinho. O vizinho é um sapo."), ("Alquimista", "Tem gosto de pé, mas cura quase tudo. Menos o gosto de pé."),
                ("Alquimista", "Se o caldeirão espirrar, corre. Se ele falar, corre mais."), ("Alquimista", "Meia dúzia de cogumelos, uma pitada de lua e muita, muita esperança."));

            // ---------------- casa rica
            Casa("rica", 14f, 10f, 4.6f, new Estilo { reboco = new Color(1f, 0.9f, 0.78f), piso = "Floor_WoodLight", pano = dourado, luz = new Color(1f, 0.9f, 0.72f), forca = 2.6f }, "-J---J-", "-J---", "-J-P-", "J-J-J-J",
                new[] { new Vector4(-1.2f, 0, -1.2f, 20f), new Vector4(3.6f, 0, 1.4f, 210f) }, s =>
                {
                    Tapete(s, 0f, -0.4f, 0f, 1.7f, new Color(0.78f, 0.28f, 0.34f)); Movel(s, "Chandelier", new Vector3(0, 4.5f, -0.4f), 0f, 1.15f, false); LuzSala(s, new Vector3(0, 3.1f, -0.4f), new Color(1f, 0.82f, 0.52f), 8f, 1.6f);
                    PorLareira(s, new Vector3(0f, 0, -4.72f), 0f, 1.08f); Movel(s, "QuadroPorco", new Vector3(0f, 2.45f, -4.05f), 0f, 0.95f, false);
                    MesaPosta(s, 3.8f, -1.6f, 90f); Movel(s, "Chalice", new Vector3(3.8f, 0.82f, -2.6f), 0f, 1.2f, false); Prateleiras(s, 5.6f, -4.5f, 0f, 1f);
                    Moveis(s, ("Bed_Twin2", -5.4f, 0, -3.3f, 0, 1.1f), ("Nightstand_Shelf", -4.0f, 0, -4.5f, 0, 0.9f), ("Chest_Wood", -5.4f, 0, -1.35f, 180, 1), ("Coin_Pile", -4.6f, 0.02f, -1.1f, 0, 2f), ("Coin_Pile_2", -4.3f, 0.02f, -1.5f, 0, 2f), ("Candelabro", -2.0f, 0, -4.1f, 0, 1), ("Candelabro", 2.0f, 0, -4.1f, 0, 1),
                        ("Bookcase_2", 5.6f, 0, -4.5f, 0, 1.0f), ("Relogio", -6.74f, 0.5f, 3.0f, 90, 1.2f), ("QuadroMontanha", 6.74f, 1.95f, 0.1f, -90, 0.95f), ("VasoPlanta", -6.2f, 0, 4.2f, 0, 1.15f), ("VasoPlanta", 6.2f, 0, 4.2f, 60, 1.15f), ("Vase_2", 6.2f, 0, -3.4f, 0, 1), ("Bench", -6.3f, 0, 0.9f, 90, 0.85f), ("Armadura", -2.6f, 0, 4.2f, 180, 0.95f), ("Armadura", 2.6f, 0, 4.2f, 180, 0.95f));
                },
                ("Barão", "Cuidado com o tapete. Ele vale mais que o seu cavalo. Você nem tem cavalo? Então vale mais que você."), ("Baronesa", "O retrato? É o porco. Todo mundo de bom gosto tem um retrato do porco."),
                ("Barão", "Heróis entram sempre pela porta da frente? Que progresso."), ("Baronesa", "Aceita um chá? É de folhas de ouro. Não, não pode levar as folhas."), ("Barão", "Meu dinheiro é antigo. A dívida também."));

            // ---------------- fazenda
            Casa("fazenda", 10f, 10f, 4f, new Estilo { reboco = new Color(1f, 0.93f, 0.74f), pano = new Color(0.86f, 0.62f, 0.3f) }, "-J-J-", "-J-J-", "---J-", "J---J",
                new[] { new Vector4(0.3f, 0, 0.7f, 0f), new Vector4(-2.4f, 0, -1.4f, 60f) }, s =>
                {
                    Tapete(s, 0.8f, -1.2f, 0f, 1.05f, new Color(0.86f, 0.62f, 0.3f)); MesaPosta(s, 0.8f, -1.2f, 0f, true, false);
                    Moveis(s, ("FarmCrate_Apple", 0.2f, 0.82f, -1.2f, 10, 1), ("Table_Plate", 1.5f, 0.82f, -1.0f, 0, 1), ("Mug", 1.2f, 0.82f, -1.5f, 0, 1), ("Fogao", 3.2f, 0, -4.72f, 0, 1), ("FarmCrate_Carrot", -4.1f, 0, 0.6f, 90, 1.2f), ("FarmCrate_Apple", -4.1f, 0, 1.6f, 90, 1.2f), ("FarmCrate_Empty", -4.1f, 0.26f, 1.6f, 70, 1.1f), ("Barrel_Apples", 4.2f, 0, 0.4f, 0, 1.1f), ("Barrel_Apples", 4.2f, 0, 1.5f, 50, 1),
                        ("Bag", 4.1f, 0, 3.9f, 0, 1.2f), ("Bag", 3.2f, 0, 4.2f, 90, 1.1f), ("Bag", 3.8f, 0, 3.0f, 200, 1), ("Bucket_Wooden_1", -2.9f, 0, 4.2f, 0, 1.2f), ("Bed_Twin1", -3.75f, 0, -3.3f, 0, 1), ("Cabinet", 0.6f, 0, -4.5f, 0, 1), ("Carrot", 0.4f, 1.05f, -4.4f, 80, 1), ("Pot_1", 0.9f, 1.0f, -4.5f, 0, 1),
                        ("Shelf_Arch", 0.6f, 2.1f, -4.76f, 0, 1), ("PilhaLenha", 4.4f, 0, -2.6f, -90, 0.8f), ("VasoPlanta", -4.2f, 0, 4.2f, 0, 0.9f), ("Bench", 4.4f, 0, -1.0f, 90, 0.7f), ("QuadroMontanha", -4.74f, 1.95f, 0f, 90, 0.8f));
                },
                ("Lavrador", "Os javalis comeram a horta, o espantalho e o meu chapéu. Nessa ordem."), ("Lavradora", "Leva um nabo. Leva dois. Por favor, leva todos."),
                ("Lavrador", "Acordo com o galo. O galo acorda comigo. Ninguém sabe quem começou."), ("Lavradora", "Cenoura faz bem pra vista. Come uma e vê se acha o porco."));

            // ---------------- inverno
            Casa("inverno", 10f, 10f, 4f, new Estilo { parede = "UnevenBrick", reboco = new Color(0.9f, 0.94f, 1f), pano = new Color(0.7f, 0.24f, 0.26f), luz = new Color(1f, 0.78f, 0.55f) }, "J---J", "-J---", "---J-", "J---J",
                new[] { new Vector4(1.5f, 0, -1.4f, 200f), new Vector4(-1.7f, 0, -1.3f, 160f) }, s =>
                {
                    Prateleiras(s, -4.5f, 1.3f, 90f, 0.9f, false); PorLareira(s, new Vector3(0f, 0, -4.72f), 0f, 1.08f); Tapete(s, 0f, -2.1f, 0f, 1.2f, new Color(0.75f, 0.26f, 0.28f)); Tapete(s, 0.2f, 2.0f, 0f, 1f, new Color(0.86f, 0.82f, 0.76f), true);
                    Moveis(s, ("PilhaLenha", -2.3f, 0, -4.5f, 0, 0.95f), ("PilhaLenha", 2.4f, 0, -4.5f, 0, 1), ("Bed_Twin2", -3.75f, 0, -1.8f, 90, 1), ("Bed_Twin1", 3.4f, 0, -1.8f, -90, 1), ("Bench", 0f, 0, -0.9f, 0, 0.8f), ("Barrel", -4.2f, 0, 4.1f, 0, 1.1f), ("Barrel", -3.3f, 0, 4.3f, 50, 1), ("Chest_Wood", 4.2f, 0, 0.3f, -90, 1),
                        ("Cabinet", 4.5f, 0, 2.2f, -90, 1), ("Mug", 4.5f, 1.0f, 2.0f, 0, 1), ("Pot_1_Lid", 4.5f, 1.0f, 2.5f, 0, 1), ("Bookcase_2", -4.5f, 0, 1.3f, 90, 0.9f), ("Table_Large", 1.9f, 0, 3.6f, 0, 0.9f), ("Stool", 1.2f, 0, 2.7f, 0, 1), ("Stool", 2.6f, 0, 2.7f, 0, 1), ("CandleStick_Triple", 1.9f, 0.74f, 3.6f, 0, 1), ("VasoPlanta", 4.3f, 0, 4.3f, 0, 0.8f), ("QuadroMontanha", 4.74f, 1.95f, 0.2f, -90, 0.85f));
                },
                ("Morador", "Fecha a porta! ...Tarde demais. Agora a sala também é lá fora."), ("Moradora", "Aqui a gente não toma sopa. A gente mastiga."), ("Morador", "O fogo é da família há três gerações. Ninguém nunca deixou apagar. Pressão."),
                ("Moradora", "Senta perto da lareira. Mais perto. Mais. Agora sai, que a gente também quer."), ("Morador", "Minha barba congelou em novembro. Descobri que eu não tinha barba em março."));

            SalaLoja(raiz); SalaPousada(raiz);
        }

        static void SalaLoja(Transform raiz)
        {
            var c = new Vector3(Terreno.INTERIOR_X, 0, 100);
            var e = new Estilo { reboco = new Color(0.9f, 0.98f, 0.86f), pano = new Color(0.36f, 0.62f, 0.42f), forca = 2.5f };
            var s = NovaSala(raiz, "loja", c, 14f, 10f, 4.4f, e, "-------", "-J-J-", "-J---", "J-J-J-J");
            Tapete(s, 0f, 1.0f, 0f, 1.5f, new Color(0.36f, 0.62f, 0.42f));
            foreach (float x in new[] { -4.6f, -1.55f, 1.55f, 4.6f }) Movel(s, "EstanteLoja", new Vector3(x, 0, -4.73f), 0f, 1.08f);
            Movel(s, "Balcao", new Vector3(0f, 0, -2.1f), 0f, 1.05f); Movel(s, "BalcaoLiso", new Vector3(3.15f, 0, -2.1f), 0f, 1f);
            Moveis(s, ("Potion_1", 2.2f, 1.08f, -1.7f, 0, 1.6f), ("Potion_2", 2.6f, 1.08f, -1.6f, 0, 1.4f), ("Potion_4", 3.0f, 1.08f, -1.75f, 0, 1.6f), ("SmallBottles_1", 3.5f, 1.08f, -1.6f, 20, 1.8f), ("Coin_Pile", 0.1f, 1.12f, -1.7f, 0, 1.2f), ("CandleStick_Triple", 4.2f, 1.08f, -1.8f, 0, 1),
                ("Barrel_Apples", -6.1f, 0, 3.9f, 0, 1.1f), ("Crate_Wooden", 6.1f, 0, 4.0f, 20, 1), ("Crate_Wooden", 6.1f, 0.88f, 4.0f, -6, 0.85f), ("Bag", 5.0f, 0, 4.1f, 0, 1.1f), ("FarmCrate_Carrot", -5.0f, 0, 4.1f, 0, 1.2f), ("FarmCrate_Apple", -4.0f, 0, 4.1f, 0, 1.2f),
                ("VasoPlanta", -6.3f, 0, -3.4f, 0, 0.9f), ("Relogio", -6.74f, 0.6f, 0f, 90, 1.1f), ("QuadroAvisos", 6.74f, 1.2f, 2.6f, -90, 0.8f), ("Vase_2", 6.2f, 0, -4.0f, 0, 0.9f));
            // canto da forja (o lojista também melhora equipamento)
            Moveis(s, ("Anvil_Log", 5.2f, 0, 0.6f, -60, 1), ("WeaponStand", 6.0f, 0, -0.9f, -90, 0.95f), ("Shield_Wooden", 6.72f, 2.0f, -0.3f, -90, 1.1f), ("Whetstone", -5.6f, 0, 1.9f, 110, 0.9f));
            var espada = Movel(s, "Sword_Bronze", new Vector3(6.66f, 2.6f, 1.0f), 0f, 1f, false); if (espada) espada.transform.localRotation = Quaternion.Euler(0f, 90f, 140f);
            var lojista = MoradorBase("NpcFeirante", 3, c + new Vector3(0, 0, -3f), 0f, "Lojista", s.raiz);
            lojista.gameObject.AddComponent<Loja>();
            SaidaDinamica(s, "saida_loja");
            _salas["loja"] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, 2.2f), yaw = 180f };
        }

        static void SalaPousada(Transform raiz)
        {
            var c = new Vector3(Terreno.INTERIOR_X, 0, 200);
            var e = new Estilo { reboco = new Color(1f, 0.88f, 0.7f), pano = new Color(0.78f, 0.36f, 0.26f), luz = new Color(1f, 0.8f, 0.54f), forca = 2.4f };
            var s = NovaSala(raiz, "pousada", c, 18f, 14f, 6.2f, e, "-J------E", "-J-J---", "-----J-", "J-J---J-J");
            // bar
            foreach (float x in new[] { -5.5f, -2.35f }) Movel(s, "BalcaoLiso", new Vector3(x, 0, -4.1f), 0f, 1.05f);
            foreach (float x in new[] { -5.2f, -2.6f }) { Movel(s, "Shelf_Small_Bottles", new Vector3(x, 1.55f, -6.76f), 0f, 1.4f, false); Movel(s, "Shelf_Small_Bottles", new Vector3(x, 2.5f, -6.76f), 0f, 1.4f, false); }
            Moveis(s, ("Barrel_Holder", -3.9f, 0, -6.4f, 0, 1), ("Barrel", -8.2f, 0, -6.2f, 0, 1.1f), ("Barrel", -7.2f, 0, -6.4f, 40, 1), ("Mug", -5.9f, 1.13f, -3.5f, 0, 1), ("Mug", -5.4f, 1.13f, -3.6f, 90, 1), ("Mug", -2.0f, 1.13f, -3.5f, 30, 1), ("Bottle_1", -3.0f, 1.13f, -3.7f, 0, 1), ("CandleStick_Triple", -4.2f, 1.13f, -3.75f, 0, 1),
                ("Stool", -6.2f, 0, -2.4f, 0, 1), ("Stool", -4.9f, 0, -2.4f, 0, 1), ("Stool", -3.6f, 0, -2.4f, 0, 1), ("Stool", -2.3f, 0, -2.4f, 0, 1));
            // salão: mesas, tapete, lustres, escada para os quartos
            Tapete(s, 1.6f, 1.4f, 0f, 2.2f, new Color(0.78f, 0.36f, 0.26f));
            foreach (var (x, z, y) in new[] { (-5.4f, 1.6f, 0f), (4.4f, 0.4f, 90f), (-4.4f, 4.6f, 0f), (4.6f, 4.4f, 0f) }) MesaPosta(s, x, z, y);
            foreach (float x in new[] { -4.4f, 4.4f }) { Movel(s, "Chandelier", new Vector3(x, 6.1f, 1.4f), 0f, 1.5f, false); LuzSala(s, new Vector3(x, 3.6f, 1.4f), new Color(1f, 0.78f, 0.46f), 8f, 1.5f); }
            Escada(s, new Vector3(7.85f, 0, -2.0f), 0f);
            PorLareira(s, new Vector3(1.9f, 0, -6.72f), 0f, 1.15f);
            Moveis(s, ("PilhaLenha", 4.0f, 0, -6.45f, 0, 1), ("Bench", 1.9f, 0, -3.4f, 0, 0.9f), ("QuadroPorco", -8.74f, 1.7f, 2.0f, 90, 1), ("QuadroMontanha", 8.74f, 1.95f, 2.2f, -90, 1.1f), ("Relogio", -0.7f, 0.6f, -6.74f, 0, 1.15f), ("VasoPlanta", -8.2f, 0, 6.2f, 0, 1.1f), ("VasoPlanta", 8.2f, 0, 6.2f, 70, 1.1f), ("Bag", 8.2f, 0, 4.9f, 0, 1), ("QuadroAvisos", -8.74f, 1.2f, -2.0f, 90, 0.75f));
            var dono = MoradorBase("NpcLavrador", 5, c + new Vector3(-4f, 0, -4.95f), 0f, "Estalajadeiro", s.raiz);
            dono.gameObject.AddComponent<Pousada>();
            var sala = s.raiz.gameObject.AddComponent<SalaCompartilhada>(); sala.tipo = "pousada";
            sala.lugares = new List<Vector4> { new(c.x + 2.9f, 0.02f, c.z - 3.0f, 200f), new(c.x - 7.2f, 0.02f, c.z + 1.6f, 90f), new(c.x + 5.9f, 0.02f, c.z + 0.4f, -90f) };
            sala.falas = new List<Fala> { new("Viajante", "Dizem que o Rei Demônio odeia segunda-feira. Faz sentido."), new("Bardo", "Estou compondo a balada do herói sorteado. Rima com... azarado?"), new("Mercenária", "Trabalho por moedas. A Celestina trabalha por moedas e por juros."),
                new("Viajante", "A cama range, o vizinho ronca e a sopa olha de volta. Cinco estrelas."), new("Bardo", "Minha última música teve um ouvinte. Ele dormiu. Era a Hilda.") };
            SaidaDinamica(s, "saida_pousada");
            _salas["pousada"] = new SalaInfo { entrada = c + new Vector3(0, 0.1f, 4.2f), yaw = 180f };
        }

        /// <summary>Porta de casa do mundo: leva para a sala do tipo dela e guarda onde voltar.</summary>
        static void PortaDeCasa(Transform pai, Vector3 porta, float yawPorta, string tipo)
        {
            if (tipo == "casa")
            {
                var r = Terreno.RegiaoDe(porta.x, porta.z); string id = r != null ? r.id : "pedraluz";
                if (!TIPOS_DE_CASA.TryGetValue(id, out var lista)) lista = TIPOS_DE_CASA["pedraluz"];
                _casasPorReino.TryGetValue(id, out int k); _casasPorReino[id] = k + 1;
                tipo = "casa_" + lista[k % lista.Length];
            }
            if (!_salas.TryGetValue(tipo, out var s)) return;
            var fora = porta; fora.y = Altura(porta.x, porta.z) + 0.15f;
            var p = Porta(pai, tipo, fora, s.entrada, s.yaw, tipo == "loja" ? "Entrar na loja" : tipo == "pousada" ? "Entrar na pousada" : "Entrar");
            p.marcaRetorno = true; p.tipoInterior = tipo;
            p.retorno = fora + Quaternion.Euler(0, yawPorta, 0) * Vector3.forward * 1.2f; p.yawRetorno = yawPorta;
            p.raio = 2.2f;
        }

        static Portal Porta(Transform pai, string id, Vector3 pos, Vector3 destino, float yawDestino, string acao)
        {
            var go = new GameObject("Porta " + id); go.transform.SetParent(pai); go.transform.position = pos;
            var p = go.AddComponent<Portal>(); p.id = id; p.destino = destino; p.yawDestino = yawDestino; p.acao = acao;
            return p;
        }

        // ================================================================== cartório e palácio

        class Interior { public Conversavel escriva, rei; public List<GameObject> multidao = new(); public Portal saidaCartorio, saidaPalacio; }

        static Interior Interiores(Transform mundo, Portas portas, out Portal entraCartorio, out Portal entraPalacio)
        {
            var raiz = new GameObject("Interiores").transform; raiz.SetParent(mundo);
            var res = new Interior();
            SalaCartorio(raiz, res, portas, out entraCartorio);
            SalaPalacio(raiz, res, portas, out entraPalacio);
            return res;
        }

        static void SalaCartorio(Transform raiz, Interior res, Portas portas, out Portal entra)
        {
            var c = new Vector3(Terreno.INTERIOR_X, 0, 400);
            var e = new Estilo { reboco = new Color(1f, 0.9f, 0.72f), pano = new Color(0.3f, 0.5f, 0.42f), luz = new Color(1f, 0.88f, 0.68f), forca = 2.6f };
            var s = NovaSala(raiz, "cartorio", c, 14f, 14f, 5f, e, "-------", "--J-J--", "--J-J--", "J-J-J-J");
            // balcão de ponta a ponta com o guichê no meio (a janela 1 fica bem na frente da Escrivã)
            const float Z = -2.4f;
            Movel(s, "Guiche", new Vector3(-0.725f, 0, Z), 0f, 1f);
            foreach (float x in new[] { 2.32f, 5.32f, -3.77f }) Movel(s, "BalcaoLiso", new Vector3(x, 0, Z), 0f, 1f);
            Moveis(s, ("PilhaPapeis", 1.6f, 1.06f, Z + 0.4f, 10, 0.62f), ("PilhaPapeis", 5.9f, 1.06f, Z + 0.4f, 70, 0.7f), ("PilhaPapeis", -4.6f, 1.06f, Z + 0.4f, 40, 0.55f), ("Book_Stack_1", 3.0f, 1.06f, Z + 0.4f, 20, 1.4f), ("Book_Stack_2", 4.2f, 1.06f, Z + 0.35f, -30, 1.4f), ("CandleStick_Triple", 2.4f, 1.06f, Z + 0.4f, 0, 1));
            var senha = Movel(s, "PlacaSenha", new Vector3(2.9f, 3.15f, Z + 0.35f), 0f, 1.1f, false);
            if (senha) foreach (float x in new[] { -0.93f, 0.93f }) Primitiva(PrimitiveType.Cylinder, s.fixo, new Vector3(2.9f + x, 4.9f, Z + 0.35f), new Vector3(0.03f, 0.35f, 0.03f), MaterialMiolo());
            // atrás do balcão: estantes, escriturários e torres de formulário
            foreach (float x in new[] { -6.0f, -4.4f, -2.8f, 2.8f, 4.4f, 6.0f }) { Movel(s, "Bookcase_2", new Vector3(x, 0, -6.5f), 0f, 1.15f); Prateleiras(s, x, -6.5f, 0f, 1.15f); }
            Moveis(s, ("Relogio", 0f, 0.9f, -6.74f, 0, 1.5f), ("MesaEscriba", 3.9f, 0, -4.7f, 0, 1), ("MesaEscriba", -3.7f, 0, -4.7f, 0, 1), ("PilhaPapeis", 1.6f, 0, -5.9f, 0, 1.25f), ("PilhaPapeis", -1.5f, 0, -6.1f, 80, 1.1f), ("PilhaPapeis", 6.2f, 0, -3.7f, 30, 1.2f), ("PilhaPapeis", 2.2f, 0, -5.2f, 50, 0.9f), ("PilhaPapeis", -1.7f, 0, -5.2f, 200, 0.8f), ("Chest_Wood", -6.2f, 0, -4.9f, 90, 1),
                ("MesaEscriba", -5.98f, 0, -1.95f, 0, 0.78f), ("PilhaPapeis", -5.7f, 0.66f, -1.95f, 0, 0.6f));   // a mesa do "reconhecimento de firma", sem ninguém atendendo
            foreach (var (x, frase) in new[] { (3.9f, "Falta a via azul."), (-3.7f, "Carimbo é só às terças. Hoje é terça? Então é às quartas.") })
            {
                var esc = MoradorEm("escriturario", c + new Vector3(x, 0, -5.55f), 0f, "Idle_Loop", "Escriturário", s.raiz);
                esc.falas = new List<Fala> { new("Escriturário", frase) }; esc.girar = false;
            }
            // sala de espera
            Tapete(s, 1.4f, 1.6f, 0f, 1.7f, new Color(0.42f, 0.62f, 0.52f));
            foreach (var (x, z) in new[] { (2.6f, 2.2f), (2.6f, 3.7f), (5.2f, 2.2f), (5.2f, 3.7f) }) Movel(s, "Bench", new Vector3(x, 0, z), 180f, 0.85f);
            Moveis(s, ("QuadroAvisos", 6.74f, 1.15f, 0.2f, -90, 1), ("QuadroPorco", -6.74f, 1.7f, 0.0f, 90, 1), ("VasoPlanta", 6.2f, 0, 6.1f, 0, 1.2f), ("VasoPlanta", 6.3f, 0, -0.9f, 60, 0.9f), ("VasoPlanta", -2.9f, 0, 6.2f, 90, 1.1f), ("PilhaPapeis", 3.9f, 0, 6.2f, 20, 1), ("QuadroMontanha", 3.0f, 3.3f, 6.74f, 180, 1));
            // corda da fila (postes de latão e corda vermelha)
            var latao = NovoToon("Latao", new Color(0.93f, 0.74f, 0.32f), null); latao = Salvar(latao, MATS + "/Latao.mat");
            var corda = NovoToon("Corda_Fila", new Color(0.72f, 0.18f, 0.22f), null); corda = Salvar(corda, MATS + "/Corda_Fila.mat");
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(-4.45f, 0, -0.9f + i * 1.45f);
                Primitiva(PrimitiveType.Cylinder, s.fixo, p + Vector3.up * 0.48f, new Vector3(0.06f, 0.48f, 0.06f), latao); Primitiva(PrimitiveType.Cylinder, s.fixo, p + Vector3.up * 0.03f, new Vector3(0.32f, 0.03f, 0.32f), latao); Primitiva(PrimitiveType.Sphere, s.fixo, p + Vector3.up * 1.0f, Vector3.one * 0.13f, latao);
                if (i < 4) for (int k = 0; k < 6; k++)
                    {
                        float a = k / 6f, b = (k + 1) / 6f; float H(float u) => 0.9f - 0.28f * 4f * u * (1f - u);
                        Vector3 pa = p + new Vector3(0, H(a), a * 1.45f), pb = p + new Vector3(0, H(b), b * 1.45f);
                        var cr = Primitiva(PrimitiveType.Cylinder, s.fixo, (pa + pb) / 2f, new Vector3(0.05f, (pb - pa).magnitude / 2f, 0.05f), corda); cr.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pb - pa);
                    }
            }
            var escriva = MoradorEm("npc_m1", c + new Vector3(0, 0, -3.1f), 0f, "Idle_Loop", "Escrivã", s.raiz); escriva.raio = 3f;
            res.escriva = escriva;
            FilaCartorio(s.raiz, c + new Vector3(0, 0, 1.6f));
            res.saidaCartorio = Porta(s.raiz, "saida_cartorio", c + new Vector3(0, 0, 6.2f), portas.cartorio + new Vector3(-1.5f, 0.2f, 0), -90f, "Sair");
            entra = Porta(raiz, "cartorio", portas.cartorio, c + new Vector3(0, 0.1f, 4.2f), 180f, "Entrar no Cartório");
        }

        static void SalaPalacio(Transform raiz, Interior res, Portas portas, out Portal entra)
        {
            var t = new Vector3(Terreno.INTERIOR_X, 0, 600);
            var e = new Estilo { parede = "UnevenBrick", piso = "", reboco = new Color(0.86f, 0.8f, 1f), forro = "Floor_WoodDark", luz = new Color(1f, 0.92f, 0.86f), forca = 2.4f, cortinas = false };
            var s = NovaSala(raiz, "palacio", t, 22f, 30f, 7.2f, e, "-----------", "---------------", "---------------", "-----------");
            // piso de mármore quadriculado
            var marmore = NovoToon("Marmore", Color.white, TexturaXadrez()); marmore.SetTextureScale("_BaseMap", new Vector2(22f / 4f, 30f / 4f)); marmore.SetFloat("_OutlineWidth", 0f); marmore = Salvar(marmore, MATS + "/Marmore.mat");
            Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, -0.02f, 0), new Vector3(22f, 0.04f, 30f), marmore);
            var latao = NovoToon("Latao", new Color(0.93f, 0.74f, 0.32f), null); latao = Salvar(latao, MATS + "/Latao.mat");
            var tapete = NovoToon("Tapete_Real", new Color(0.72f, 0.16f, 0.24f), null); tapete.SetFloat("_OutlineWidth", 0f); tapete = Salvar(tapete, MATS + "/Tapete_Real.mat");
            // tapete com barra dourada, subindo os degraus até o trono
            Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, 0.012f, 2.7f), new Vector3(3.9f, 0.02f, 23.4f), latao); Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, 0.018f, 2.7f), new Vector3(3.5f, 0.024f, 23.4f), tapete);
            var pedra = NovoToon("Palacio_Pedra", new Color(0.86f, 0.83f, 0.92f), null); pedra = Salvar(pedra, MATS + "/Palacio_Pedra.mat");
            for (int k = 0; k < 3; k++)
            {
                float h = 0.2f * (k + 1), ini = -14.6f, fim = -8.9f - k * 0.4f;
                var d = Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, h / 2f, (ini + fim) / 2f), new Vector3(9.6f - k * 0.7f, h, fim - ini), pedra); d.AddComponent<BoxCollider>();
                Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, h + 0.006f, fim - (k < 2 ? 0.2f : 1.6f)), new Vector3(3.5f, 0.016f, k < 2 ? 0.4f : 3.2f), tapete);
                Primitiva(PrimitiveType.Cube, s.fixo, new Vector3(0, h - 0.1f, fim + 0.006f), new Vector3(3.5f, 0.2f, 0.016f), tapete);
            }
            // colunas
            foreach (float x in new[] { -6.5f, 6.5f }) foreach (float z in new[] { -8f, -2f, 4f, 10f })
                    if (!Movel(s, "ColunaPalacio", new Vector3(x, 0, z), 0f, 1.02f)) { var cl = Primitiva(PrimitiveType.Cylinder, s.fixo, new Vector3(x, 3.5f, z), new Vector3(1.2f, 3.5f, 1.2f), pedra); cl.AddComponent<CapsuleCollider>(); }
            // vitrais com luz colorida, estandartes e armaduras
            void VitralEm(Vector3 p, float yaw, Color cor)
            {
                var v = Movel(s, "Vitral", p, yaw, 1.06f, false); if (v) foreach (var r in v.GetComponentsInChildren<Renderer>()) r.sharedMaterial = MaterialVitral(r.sharedMaterial);
                LuzSala(s, p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 2.4f, 2.2f), cor, 8f, 1.3f);
            }
            VitralEm(new Vector3(-5.6f, 1.1f, -14.72f), 0f, new Color(0.8f, 0.7f, 1f)); VitralEm(new Vector3(5.6f, 1.1f, -14.72f), 0f, new Color(1f, 0.75f, 0.8f));
            int kv = 0; var coresV = new[] { new Color(0.7f, 0.82f, 1f), new Color(1f, 0.86f, 0.6f), new Color(0.78f, 1f, 0.84f) };
            foreach (float z in new[] { -5f, 1f, 7f }) { VitralEm(new Vector3(-10.72f, 1.0f, z), 90f, coresV[kv]); VitralEm(new Vector3(10.72f, 1.0f, z), -90f, coresV[(kv + 1) % 3]); kv++; }
            foreach (float z in new[] { -8f, -2f, 4f, 10f }) foreach (float l in new[] { -1f, 1f })
                { var es = Movel(s, "Estandarte", new Vector3(l * 10.7f, 1.9f, z), -90f * l, 1f, false); Tingir(es, "", new Color(0.62f, 0.4f, 0.85f)); }
            { var es = Movel(s, "Estandarte", new Vector3(0f, 2.6f, -14.7f), 0f, 1.05f, false); Tingir(es, "", new Color(0.9f, 0.35f, 0.42f)); }
            foreach (float z in new[] { -11f, 13.2f }) foreach (float l in new[] { -1f, 1f }) Movel(s, "Armadura", new Vector3(l * 9.8f, 0, z), -90f * l, 1.1f);
            foreach (float z in new[] { 1f, 7f }) foreach (float l in new[] { -1f, 1f }) Movel(s, "VasoPlanta", new Vector3(l * 9.7f, 0, z), z * 40f, 1.3f);
            // candelabros acesos e lustres
            foreach (var (x, z, luz) in new[] { (-3.2f, -8.3f, true), (3.2f, -8.3f, true), (-2.9f, 0.6f, false), (2.9f, 0.6f, false), (-2.9f, 7f, false), (2.9f, 7f, false) })
            { Movel(s, "Candelabro", new Vector3(x, 0, z), x * 20f, 1.15f); if (luz) LuzSala(s, new Vector3(x, 2.5f, z + 0.3f), new Color(1f, 0.72f, 0.4f), 6f, 1.5f); }
            foreach (float z in new[] { -6f, 2f, 9.5f }) { Movel(s, "Chandelier", new Vector3(0, 7.1f, z), z * 13f, 1.7f, false); LuzSala(s, new Vector3(0, 4.6f, z), new Color(1f, 0.84f, 0.58f), 10f, 1.5f); }
            // o Rei trabalha demais: papelada e chá ao lado do trono
            Moveis(s, ("PilhaPapeis", 2.6f, 0.6f, -12.8f, 0, 1.1f), ("PilhaPapeis", 3.3f, 0.6f, -12.2f, 60, 0.85f), ("PilhaPapeis", -2.7f, 0.6f, -13.0f, 30, 0.95f), ("Stool", -2.1f, 0.6f, -11.9f, 0, 1), ("Mug", -2.1f, 1.19f, -11.9f, 0, 1.3f), ("QuadroPorco", -7.4f, 2.0f, 14.74f, 180, 1.3f), ("QuadroMontanha", 7.4f, 2.0f, 14.74f, 180, 1.5f), ("Bench", -8.6f, 0, 14.2f, 180, 0.9f), ("Bench", 8.6f, 0, 14.2f, 180, 0.9f));
            var tronoPf = AssetDatabase.LoadAssetAtPath<GameObject>(RAIZ + "/Resources/Cenarios/Trono.prefab");
            float assento = 0.6f + 1.275f * 0.6f;
            if (tronoPf)
            {
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(tronoPf, s.fixo);
                tr.name = "Trono"; tr.transform.localPosition = new Vector3(0, 0.6f, -12.4f); tr.transform.localScale = Vector3.one * 0.6f;
                ColisorPelosLimites(tr, 0.9f);
            }
            // o Rei sentado (a pose sentada tem o quadril ~0,45 m acima dos pés)
            res.rei = MoradorEm("rei", t + new Vector3(0, assento - 0.48f, -12.0f), 0f, "Sitting_Idle_Loop", "Rei Aldemar III", s.raiz);
            res.rei.girar = false; res.rei.raio = 4.2f;
            foreach (float l in new[] { -1f, 1f })
            {
                var g = MoradorEm("guarda", t + new Vector3(l * 5.6f, 0, -9.6f), 0f, "Idle_FoldArms_Loop", "Guarda Real", s.raiz);
                g.falas = new List<Fala> { new("Guarda Real", l < 0 ? "Não se aproxime do trono. Quer dizer, pode. Mas com postura." : "O Rei não dorme. Eu também não. Só que eu reclamo.") };
            }
            string[] figurantes = { "npc_h1", "npc_h2", "npc_m1" };
            int kf = 0;
            foreach (float x in new[] { -5f, -3.6f, -2.2f, 2.2f, 3.6f, 5f })
                foreach (float z in new[] { -5.5f, -3f })
                {
                    var m = MoradorEm(figurantes[kf++ % 3], t + new Vector3(x + (float)(_rng.NextDouble() * 0.6 - 0.3), 0, z), 180f, "Idle_Loop", "", s.raiz);
                    var fig = m.gameObject;
                    Object.DestroyImmediate(m);   // figurante não conversa
                    res.multidao.Add(fig);
                }
            res.saidaPalacio = Porta(s.raiz, "saida_palacio", t + new Vector3(0, 0, 14.0f), portas.palacio + new Vector3(0, 0.2f, 1.5f), 0f, "Sair");
            entra = Porta(raiz, "palacio", portas.palacio, t + new Vector3(0, 0.1f, 11.2f), 180f, "Entrar no Palácio");
        }

        static Material _vitral;
        /// <summary>O vidro do vitral brilha com as próprias cores (o dia bate do outro lado).</summary>
        static Material MaterialVitral(Material baseM)
        {
            if (_vitral) return _vitral;
            if (!baseM) return null;
            var m = new Material(baseM) { name = "Vitral_Aceso" };
            m.SetFloat("_Emissao", 1f); m.SetFloat("_EmissaoTex", 1f); m.SetColor("_EmissaoCor", new Color(0.85f, 0.85f, 0.85f));
            _vitral = Salvar(m, MATS + "/Vitral_Aceso.mat");
            return _vitral;
        }

        /// <summary>Mármore em xadrez de 1 m (claro e lilás), com veios e junta fina.</summary>
        static Texture2D TexturaXadrez()
        {
            string p = GERADO + "/Marmore_Xadrez.png";
            var ja = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (ja) return ja;
            const int T = 512, N = 4; var tex = new Texture2D(T, T, TextureFormat.RGBA32, true);
            float lado = T / (float)N;
            for (int y = 0; y < T; y++) for (int x = 0; x < T; x++)
                {
                    int ix = (int)(x / lado), iy = (int)(y / lado); bool claro = (ix + iy) % 2 == 0;
                    float fx = x - ix * lado, fy = y - iy * lado;
                    float veio = Mathf.Abs(Mathf.PerlinNoise(x * 0.021f + ix * 7.7f, y * 0.021f + iy * 3.3f) - 0.5f);
                    float v = 0.96f - 0.12f * Mathf.Clamp01(1f - veio * 22f) + 0.03f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    var c = (claro ? new Color(0.97f, 0.95f, 1f) : new Color(0.64f, 0.57f, 0.78f)) * v;
                    if (fx < 2f || fy < 2f || fx > lado - 2f || fy > lado - 2f) c *= 0.78f;
                    c.a = 1f; tex.SetPixel(x, y, c);
                }
            tex.Apply(); File.WriteAllBytes(p, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p); var imp = (TextureImporter)AssetImporter.GetAtPath(p); imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
    }
}
#endif
