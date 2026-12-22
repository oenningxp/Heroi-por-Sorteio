using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Heroi
{
    /// <summary>Predefinições de gráficos (Leve, Equilibrado, Bonito): SSAO, sombras, distância das árvores/plantas e da grama.</summary>
    public class Graficos : MonoBehaviour
    {
        public ScriptableRendererFeature ssao;
        public Grama grama;
        public int camadaArvore = 9, camadaMiudo = 10;
        public static Graficos Atual { get; private set; }
        public static readonly string[] NOMES = { "Leve", "Equilibrado", "Bonito" };
        public static int Nivel { get; private set; } = 1;
        /// <summary>0..1: quantos figurantes nascem nas vilas (Leve tem menos).</summary>
        public static float QualidadeGente => Nivel == 0 ? 0f : Nivel == 1 ? 0.6f : 1f;
        public static float FatorParticulas => Nivel == 0 ? 0.35f : Nivel == 1 ? 0.7f : 1f;
        /// <summary>Até que distância as coisas fazem sombra neste nível.</summary>
        public static float DistSombra { get; private set; } = 45f;

        System.Collections.Generic.List<Light> _lampadas;   // as que fazem sombra

        void Awake() { Atual = this; }
        void Start() { Aplicar(PlayerPrefs.GetInt("Heroi.Graficos", 1)); AplicarLimite(); }

        // ------------------------------------------------------------ tela e limite de quadros

        public static readonly string[] LIMITES = { "FPS: até 60", "FPS: igual à tela", "FPS: sem limite" };

        /// <summary>Quantos quadros por segundo o jogo pode desenhar. Por padrão acompanha a tela (sem cortes na imagem e o PC esquenta menos).</summary>
        public static int Limite
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Heroi.LimiteFps", 1), 0, 2);
            set { PlayerPrefs.SetInt("Heroi.LimiteFps", Mathf.Clamp(value, 0, 2)); AplicarLimite(); }
        }

        public static void AplicarLimite()
        {
            QualitySettings.vSyncCount = Limite == 1 ? 1 : 0;
            Application.targetFrameRate = Limite == 0 ? 60 : -1;
        }

        public static bool TelaCheia
        {
            get => Screen.fullScreen;
            set
            {
                var t = Screen.currentResolution;
                if (value) Screen.SetResolution(t.width, t.height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(Mathf.RoundToInt(t.width * 0.75f), Mathf.RoundToInt(t.height * 0.75f), FullScreenMode.Windowed);
            }
        }

        public void Aplicar(int n, bool guardar = true)
        {
            Nivel = Mathf.Clamp(n, 0, 2);
            if (guardar) PlayerPrefs.SetInt("Heroi.Graficos", Nivel);
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            DistSombra = new[] { 30f, 45f, 65f }[Nivel];
            if (urp)
            {
                urp.shadowDistance = DistSombra;
                urp.shadowCascadeCount = new[] { 1, 2, 3 }[Nivel];
                urp.renderScale = new[] { 0.85f, 1f, 1f }[Nivel];
            }
            if (ssao) ssao.SetActive(Nivel == 2);
            // Leve: texturas na metade do tamanho, sombra do sol sem suavizar e lâmpadas sem sombra (é o que mais alivia placa fraca)
            QualitySettings.globalTextureMipmapLimit = Nivel == 0 ? 1 : 0;
            var sol = RenderSettings.sun;
            if (sol)
            {
                sol.shadows = Nivel == 0 ? LightShadows.Hard : LightShadows.Soft;
                sol.GetUniversalAdditionalLightData().softShadowQuality = Nivel == 2 ? SoftShadowQuality.High : SoftShadowQuality.Medium;
            }
            if (_lampadas == null)
            {
                _lampadas = new System.Collections.Generic.List<Light>();
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.type != LightType.Directional && l.shadows != LightShadows.None) _lampadas.Add(l);
            }
            foreach (var l in _lampadas) if (l) l.shadows = Nivel == 0 ? LightShadows.None : LightShadows.Soft;
            var cam = Camera.main;
            if (cam)
            {
                var dadosCam = cam.GetUniversalAdditionalCameraData();
                dadosCam.antialiasing = Nivel == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                dadosCam.antialiasingQuality = AntialiasingQuality.Medium;
                var c = new float[32];
                c[camadaArvore] = new[] { 130f, 175f, 240f }[Nivel];
                c[camadaMiudo] = new[] { 35f, 50f, 75f }[Nivel];
                cam.layerCullDistances = c;
                cam.farClipPlane = new[] { 320f, 420f, 520f }[Nivel];
            }
            RenderSettings.fogEndDistance = Mathf.Min(RenderSettings.fogEndDistance, new[] { 220f, 290f, 380f }[Nivel]);
            Floresta.DistArvore = new[] { 130f, 175f, 240f }[Nivel];
            Floresta.DistMiudo = new[] { 35f, 50f, 75f }[Nivel];
            if (grama) { grama.distancia = new[] { 35f, 50f, 65f }[Nivel]; grama.qualidade = new[] { 0.6f, 0.85f, 1f }[Nivel]; }
        }
    }
}
