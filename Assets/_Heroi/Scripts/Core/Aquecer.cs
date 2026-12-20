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

        IEnumerator Start()
        {
            yield return null;
            var mats = new HashSet<Material>();
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
                if (r && r.gameObject.scene.IsValid()) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
            foreach (var pasta in new[] { "Cenarios", "Baus", "Mats" })
            {
                foreach (var go in Resources.LoadAll<GameObject>(pasta))
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
                foreach (var m in Resources.LoadAll<Material>(pasta)) if (m) mats.Add(m);
            }

            // câmera escondida, olhando para uma fileira de quadradinhos longe de tudo
            var raiz = new GameObject("Aquecer shaders");
            raiz.transform.position = new Vector3(0f, -500f, 0f);
            var camGo = new GameObject("CamAquecer"); camGo.transform.SetParent(raiz.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f; cam.fieldOfView = 60f;
            var rt = new RenderTexture(256, 256, 24); cam.targetTexture = rt;
            const int POR_VEZ = 24;
            var quads = new List<MeshRenderer>();
            for (int i = 0; i < POR_VEZ; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(raiz.transform, false);
                q.transform.localPosition = new Vector3((i % 6 - 2.5f) * 1.1f, (i / 6 - 1.5f) * 1.1f, 6f);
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
                try { cam.Render(); } catch (System.Exception) { }
                yield return null;
            }
            cam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(raiz);
            Pronto = true;
            Debug.Log($"[Heroi] Shaders aquecidos: {lista.Count} materiais.");
        }
    }
}
