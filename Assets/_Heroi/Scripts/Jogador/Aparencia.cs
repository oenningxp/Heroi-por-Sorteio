using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Personalização do Dario sobre o próprio VRM: cabelo, olhos, pele, casaco e calça.
    /// "Original" usa a textura do VRoid; as outras cores pintam uma versão em tons de cinza da textura
    /// (gerada pelo montador), então até um castanho vira loiro ou prata. Salva entre sessões.
    /// </summary>
    public class Aparencia : MonoBehaviour
    {
        public enum Parte { Cabelo, Olhos, Pele, Casaco, Calca }

        [System.Serializable] public class TexturaCinza { public string material; public Texture2D textura; }
        [System.Serializable] public class Opcao { public string nome; public Color cor; }

        public List<TexturaCinza> cinzas = new();
        public Renderer[] renderers;

        public static readonly string[] NOMES_PARTE = { "Cabelo", "Olhos", "Pele", "Casaco", "Calça" };

        public static readonly Opcao[][] OPCOES =
        {
            new[] { O("Original"), O("Preto-azulado", .22f, .24f, .34f), O("Loiro", 1f, .86f, .52f), O("Ruivo", .92f, .42f, .25f), O("Prata", .86f, .88f, .94f), O("Rosa", 1f, .62f, .78f), O("Verde-água", .45f, .86f, .8f), O("Roxo", .62f, .48f, .9f) },
            new[] { O("Original"), O("Azul", .35f, .62f, 1f), O("Verde", .38f, .82f, .5f), O("Âmbar", 1f, .72f, .3f), O("Roxo", .7f, .45f, 1f), O("Vermelho", .95f, .3f, .32f), O("Cinza", .72f, .76f, .8f) },
            new[] { O("Original"), O("Clara", 1.04f, 1f, 1f), O("Morena", .9f, .78f, .68f), O("Bronzeada", .82f, .66f, .52f), O("Escura", .6f, .46f, .38f) },
            new[] { O("Original"), O("Azul-marinho", .3f, .38f, .62f), O("Vermelho", .82f, .3f, .3f), O("Verde-musgo", .45f, .58f, .38f), O("Preto", .26f, .26f, .3f), O("Branco", .96f, .95f, .92f), O("Vinho", .55f, .25f, .35f) },
            new[] { O("Original"), O("Preta", .25f, .25f, .28f), O("Marrom", .5f, .38f, .28f), O("Bege", .85f, .78f, .64f), O("Azul", .32f, .42f, .62f) },
        };

        static Opcao O(string n, float r = 1, float g = 1, float b = 1) => new() { nome = n, cor = new Color(r, g, b) };

        public int[] escolha = new int[5];

        class Mat { public Material m; public Parte parte; public Texture orig; public Color cor, sombra; public Texture cinza; }
        readonly List<Mat> _mats = new();
        const string CHAVE = "Heroi.Aparencia";

        void Awake()
        {
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                foreach (var m in r.materials)   // cópias próprias (não mexe no VRM importado)
                {
                    var parte = ParteDe(m.name);
                    if (parte == null) continue;
                    var cz = cinzas.Find(c => m.name.StartsWith(c.material));
                    _mats.Add(new Mat
                    {
                        m = m, parte = parte.Value, orig = m.GetTexture("_MainTex"),
                        cor = m.GetColor("_Color"), sombra = m.HasProperty("_ShadeColor") ? m.GetColor("_ShadeColor") : Color.gray,
                        cinza = cz?.textura,
                    });
                }
            Carregar();
            AplicarTudo();
        }

        static Parte? ParteDe(string n)
        {
            if (n.Contains("_HAIR") || n.Contains("FaceBrow")) return Parte.Cabelo;
            if (n.Contains("EyeIris")) return Parte.Olhos;
            if (n.Contains("_SKIN")) return Parte.Pele;
            if (n.Contains("Tops")) return Parte.Casaco;
            if (n.Contains("Bottoms")) return Parte.Calca;
            return null;
        }

        public string NomeEscolha(Parte p) => OPCOES[(int)p][escolha[(int)p]].nome;

        public void Mudar(Parte p, int passo)
        {
            int n = OPCOES[(int)p].Length;
            escolha[(int)p] = ((escolha[(int)p] + passo) % n + n) % n;
            Aplicar(p);
            Salvar();
        }

        void AplicarTudo() { for (int i = 0; i < 5; i++) Aplicar((Parte)i); }

        void Aplicar(Parte p)
        {
            var op = OPCOES[(int)p][escolha[(int)p]];
            bool original = escolha[(int)p] == 0;
            foreach (var x in _mats)
            {
                if (x.parte != p) continue;
                if (original || (x.cinza == null && p != Parte.Pele))
                {
                    x.m.SetTexture("_MainTex", x.orig);
                    x.m.SetColor("_Color", x.cor);
                    if (x.m.HasProperty("_ShadeColor")) x.m.SetColor("_ShadeColor", x.sombra);
                    if (!original && x.cinza == null) x.m.SetColor("_Color", x.cor * op.cor);
                    continue;
                }
                if (p == Parte.Pele)
                {
                    // pele: só tinge a textura original (mantém as bochechas e detalhes)
                    x.m.SetTexture("_MainTex", x.orig);
                    x.m.SetColor("_Color", x.cor * op.cor);
                    if (x.m.HasProperty("_ShadeColor")) x.m.SetColor("_ShadeColor", x.sombra * op.cor);
                    continue;
                }
                x.m.SetTexture("_MainTex", x.cinza);
                var c = op.cor * 1.12f; c.a = x.cor.a;
                x.m.SetColor("_Color", c);
                // sombra: a mesma cor, mais escura e puxando para o lilás (igual ao resto do jogo)
                if (x.m.HasProperty("_ShadeColor")) x.m.SetColor("_ShadeColor", Color.Lerp(op.cor * 0.62f, new Color(0.55f, 0.5f, 0.75f), 0.25f));
            }
        }

        void Salvar() => PlayerPrefs.SetString(CHAVE, string.Join(",", escolha));

        void Carregar()
        {
            var s = PlayerPrefs.GetString(CHAVE, "");
            var partes = s.Split(',');
            for (int i = 0; i < 5 && i < partes.Length; i++)
                if (int.TryParse(partes[i], out int v)) escolha[i] = Mathf.Clamp(v, 0, OPCOES[i].Length - 1);
        }
    }
}
