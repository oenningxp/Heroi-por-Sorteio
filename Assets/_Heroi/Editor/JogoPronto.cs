#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Heroi.Editor
{
    /// <summary>
    /// Deixa o jogo com cara de pronto: ícone, versão, tela cheia na resolução do monitor, cena de abertura com a arte e a
    /// barra de carregamento, e a build do Windows. (O nome interno e a empresa não mudam: é por eles que o save é achado.)
    /// </summary>
    public static class JogoPronto
    {
        const string RAIZ = "Assets/_Heroi", ABERTURA = RAIZ + "/Cenas/Abertura.unity", MUNDO = RAIZ + "/Cenas/Fatia.unity", TELAS = RAIZ + "/Arte/Telas";

        [MenuItem("Heroi/Jogo pronto/Configurar (ícone, versão, abertura)")]
        public static void Configurar()
        {
            PlayerSettings.bundleVersion = "1.0.0-alpha";
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.bakeCollisionMeshes = true;
            // medido na RTX 2050 (22/12): com D3D11 o jogo roda de 5 a 35% mais rápido e bem mais liso que com D3D12
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11, UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 });
            // no Editor, cada Play começa do zero (sem isso o segundo Play herdava o estado do primeiro: sem controles, sem tela inicial...)
            EditorSettings.enterPlayModeOptionsEnabled = false; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None;
            PlayerSettings.SplashScreen.show = false;   // a abertura do jogo faz esse papel
            var icone = Textura(TELAS + "/icone.png", 1024);
            if (icone) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icone }, IconKind.Any);
            else Debug.LogWarning("[Heroi] Falta a arte do ícone: " + TELAS + "/icone.png");
            CenaAbertura();
            AssetDatabase.SaveAssets();
            Debug.Log("[Heroi] Jogo pronto configurado (versão " + PlayerSettings.bundleVersion + ").");
        }

        static Texture2D Textura(string p, int max)
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (!imp) return null;
            if (imp.mipmapEnabled || imp.maxTextureSize != max || imp.textureCompression != TextureImporterCompression.CompressedHQ || imp.npotScale != TextureImporterNPOTScale.None)
            { imp.mipmapEnabled = false; imp.maxTextureSize = max; imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.npotScale = TextureImporterNPOTScale.None; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static Font Fonte(params string[] partes)
        {
            foreach (var g in AssetDatabase.FindAssets("t:Font", new[] { RAIZ }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g), n = Path.GetFileName(p).ToLowerInvariant();
                if (partes.All(n.Contains)) return AssetDatabase.LoadAssetAtPath<Font>(p);
            }
            return null;
        }

        static void CenaAbertura()
        {
            var antes = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(cena);
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f); cam.cullingMask = 0; cam.tag = "MainCamera";
            var a = new GameObject("Abertura").AddComponent<Heroi.Abertura>();
            a.fundo = Textura(TELAS + "/abertura.png", 2048);
            a.fonteTitulo = Fonte("philosopher", "bold") ?? Fonte("philosopher"); a.fonteTexto = Fonte("zenmaru") ?? Fonte("zen");
            EditorSceneManager.SaveScene(cena, ABERTURA);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(antes);
            EditorSceneManager.CloseScene(cena, true);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(MUNDO, true) };
        }

        [MenuItem("Heroi/Jogo pronto/Gerar build do Windows")]
        public static void BuildWindows() => Build(BuildOptions.None);

        /// <summary>Gera a build em Builds/Windows (só Windows, como o Everaldo pediu).</summary>
        public static BuildReport Build(BuildOptions opcoes)
        {
            var o = new BuildPlayerOptions { scenes = new[] { ABERTURA, MUNDO }, locationPathName = "Builds/Windows/HeroiPorSorteio.exe", target = BuildTarget.StandaloneWindows64, options = opcoes };
            var r = BuildPipeline.BuildPlayer(o);
            Debug.Log($"[Heroi] Build {r.summary.result}: {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} erros, {r.summary.totalTime.TotalMinutes:0.0} min");
            return r;
        }
    }
}
#endif
