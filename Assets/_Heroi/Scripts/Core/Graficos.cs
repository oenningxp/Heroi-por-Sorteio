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

        void Awake() { Atual = this; }
        void Start() { Aplicar(PlayerPrefs.GetInt("Heroi.Graficos", 1)); }

        public void Aplicar(int n)
        {
            Nivel = Mathf.Clamp(n, 0, 2);
            PlayerPrefs.SetInt("Heroi.Graficos", Nivel);
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp)
            {
                urp.shadowDistance = new[] { 30f, 45f, 65f }[Nivel];
                urp.shadowCascadeCount = new[] { 1, 2, 3 }[Nivel];
                urp.renderScale = new[] { 0.85f, 1f, 1f }[Nivel];
            }
            if (ssao) ssao.SetActive(Nivel == 2);
            var cam = Camera.main;
            if (cam)
            {
                var c = new float[32];
                c[camadaArvore] = new[] { 130f, 175f, 240f }[Nivel];
                c[camadaMiudo] = new[] { 35f, 50f, 75f }[Nivel];
                cam.layerCullDistances = c; cam.layerCullSpherical = true;
                cam.farClipPlane = new[] { 320f, 420f, 520f }[Nivel];
            }
            RenderSettings.fogEndDistance = Mathf.Min(RenderSettings.fogEndDistance, new[] { 220f, 290f, 380f }[Nivel]);
            Floresta.DistArvore = new[] { 130f, 175f, 240f }[Nivel];
            Floresta.DistMiudo = new[] { 35f, 50f, 75f }[Nivel];
            if (grama) { grama.distancia = new[] { 35f, 50f, 65f }[Nivel]; grama.qualidade = new[] { 0.6f, 0.85f, 1f }[Nivel]; }
        }
    }
}
