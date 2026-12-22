using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Aquece os shaders no começo: desenha uma vez, fora da tela, cada material do jogo (o que está na cena,
    /// mesmo desligado, e o que vem de Resources). Assim a placa de vídeo já compilou tudo antes de o jogador
    /// chegar num lugar novo, e não há o tranco de uns segundos na primeira vez.
    /// </summary>
    public class Aquecer : MonoBehaviour
    {
        public static bool Pronto { get; private set; }
        bool _falhou;

        IEnumerator Start()
        {
            yield return null;
            foreach (var pasta in new[] { "Cenarios", "Baus", "Mats" }) Resources.LoadAll(pasta);   // traz para a memória o que as missões usam
            yield return null;
            // tudo o que está carregado: a cena, os monstros e os efeitos que só nascem depois
            var mats = new HashSet<Material>();
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (Serve(m)) mats.Add(m);

            // câmera escondida, olhando para uma fileira de quadradinhos longe de tudo
            var raiz = new GameObject("Aquecer shaders");
            raiz.transform.position = new Vector3(0f, -500f, 0f);
            var camGo = new GameObject("CamAquecer"); camGo.transform.SetParent(raiz.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f; cam.fieldOfView = 60f;
            var rt = new RenderTexture(256, 256, 24); cam.targetTexture = rt;
            // segunda luz: dentro das casas há uma lâmpada com sombra, que é outra versão de cada shader
            var luz = new GameObject("LuzAquecer").AddComponent<Light>(); luz.transform.SetParent(raiz.transform, false); luz.transform.localPosition = new Vector3(0, 0, 2f);
            luz.type = LightType.Spot; luz.spotAngle = 120f; luz.range = 14f; luz.intensity = 1f; luz.shadows = LightShadows.Soft; luz.enabled = false;   // foco: um mapa de sombra em vez de seis
            const int POR_VEZ = 48;
            var quads = new List<MeshRenderer>();
            for (int i = 0; i < POR_VEZ; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(raiz.transform, false);
                q.transform.localPosition = new Vector3((i % 8 - 3.5f) * 0.8f, (i / 8 - 2.5f) * 0.8f, 6f); q.transform.localScale = Vector3.one * 0.7f;
                q.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                quads.Add(q.GetComponent<MeshRenderer>());
            }
            var lista = new List<Material>(mats);
            for (int i = 0; i < lista.Count; i += POR_VEZ)
            {
                for (int k = 0; k < POR_VEZ; k++)
                {
                    var r = quads[k];
                    bool tem = i + k < lista.Count;
                    r.enabled = tem;
                    if (tem) r.sharedMaterial = lista[i + k];
                }
                foreach (bool comLuz in new[] { false, true })
                {
                    luz.enabled = comLuz;
                    try { cam.Render(); }
                    catch (System.Exception e) { if (!_falhou) { _falhou = true; Debug.LogWarning("[Aquecer] um material não pôde ser preparado antes da hora: " + e.Message); } }
                }
                yield return null;
            }
            cam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(raiz);
            Pronto = true;
            Debug.Log($"[Heroi] Shaders aquecidos: {lista.Count} materiais.");
        }

        static bool Serve(Material m)
        {
            if (!m || !m.shader || !m.shader.isSupported) return false;
            string n = m.shader.name;
            foreach (var fora in new[] { "Hidden/", "UI/", "GUI/", "Sprites/", "Skybox/", "TextMeshPro/", "Heroi/Ceu" }) if (n.StartsWith(fora)) return false;
            return true;
        }
    }
}
