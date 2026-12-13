using System.Collections.Generic;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Prefabs de efeito do pacote grátis "Magic Effects FREE" (Hovl Studio), ligados pelo montador da cena.
    /// Os efeitos do pacote são em loop: aqui eles tocam por um tempo, param de emitir e somem sozinhos.
    /// </summary>
    public class BibliotecaEfeitos : MonoBehaviour
    {
        [System.Serializable] public struct Item { public string nome; public GameObject prefab; }
        public List<Item> itens = new();
        public static BibliotecaEfeitos Atual { get; private set; }
        Dictionary<string, GameObject> _mapa;

        void Awake() { Atual = this; _mapa = new(); foreach (var i in itens) if (i.prefab) _mapa[i.nome] = i.prefab; }

        public static bool Tem(string nome) => Atual != null && Atual._mapa != null && Atual._mapa.ContainsKey(nome);

        /// <summary>Toca um efeito: emite por "emitir" segundos, some depois de "vida" segundos.</summary>
        public static GameObject Tocar(string nome, Vector3 pos, float escala = 1f, float emitir = 0.25f, float vida = 2f, Transform pai = null)
        {
            if (!Tem(nome)) return null;
            var go = Instantiate(Atual._mapa[nome], pos, Quaternion.identity, pai);
            go.transform.localScale *= escala;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (emitir > 0f) Atual.StartCoroutine(Parar(go, emitir));
            if (vida > 0f) Destroy(go, vida);
            return go;
        }

        static System.Collections.IEnumerator Parar(GameObject go, float s)
        {
            yield return new WaitForSeconds(s);
            if (!go) yield break;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
