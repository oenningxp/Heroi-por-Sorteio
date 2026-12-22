using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Heroi
{
    /// <summary>
    /// Ferramenta de teste do jogo pronto. Só existe quando o jogo é aberto com -medir na linha de comando:
    /// passa pelos dez reinos e entra numa casa de cada um pelo mesmo caminho do jogador, e grava num arquivo
    /// quanto tempo a tela ficou escura e como ficou o FPS nos segundos seguintes. Usa um save só dela (save_medir.json).
    ///   HeroiPorSorteio.exe -medir -save medir [-medirsaida C:\pasta\medicao.txt] [-medirnivel 0..2]
    /// </summary>
    public class Medidor : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Ligar()
        {
            if (Application.isEditor || Progresso.Argumento("-medir") == null) return;
            if (Progresso.NomeDoSave == "save0.json") { Debug.LogWarning("[Medidor] precisa de -save outro_nome"); return; }
            Hud.TituloPassou = true;
            // save próprio com o mundo aberto e os capítulos feitos: nenhuma cena começa no meio da medida
            var fl = new StringBuilder("\"final_feito\",\"epilogo_visto\"");
            for (int c = 2; c <= 10; c++) fl.Append($",\"cap{c}_feito\"");
            File.WriteAllText(Path.Combine(Application.persistentDataPath, Progresso.NomeDoSave),
                "{\"etapa\":20,\"moedas\":500,\"xp\":0,\"nivel\":12,\"pocoes\":3,\"vida\":-1,\"temPos\":false,\"hora\":10,\"flags\":[" + fl + "],\"estatuas\":[\"praca\"],\"missoes\":[],\"mochila\":[],\"explorado\":\"\"}");
            var go = new GameObject("Medidor"); DontDestroyOnLoad(go);
            go.AddComponent<Medidor>();
        }

        readonly StringBuilder _sb = new();
        readonly List<float> _quadros = new(4096);
        bool _gravando;
        string _saida;

        void Linha(string s) { _sb.AppendLine(s); Debug.Log("[Medidor] " + s); try { File.WriteAllText(_saida, _sb.ToString()); } catch { } }

        int _gc; readonly List<string> _lentos = new();
        void Update()
        {
            int gc = System.GC.CollectionCount(0);
            if (_gravando)
            {
                float ms = Time.unscaledDeltaTime * 1000f; _quadros.Add(ms);
                // quadro lento: onde foi e o que estava acontecendo
                if (ms > 45f && _lentos.Count < 40) _lentos.Add($"{ms:0} ms em {(Dario.Atual ? Dario.Atual.transform.position.ToString("0") : "-")}, lixo {(gc != _gc ? "sim" : "não")}, fila {AosPoucos.Pendentes} (tarefa mais pesada {_pesada:0.0} ms), quadro {_quadros.Count}");
            }
            _gc = gc; _pesada = AosPoucos.MaisPesada;
        }
        double _pesada;

        IEnumerator Start()
        {
            _saida = Progresso.Argumento("-medirsaida");
            if (string.IsNullOrEmpty(_saida)) _saida = Path.Combine(Application.persistentDataPath, "medicao.txt");
            float abriu = Time.realtimeSinceStartup;
            Linha($"{SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | {Screen.width}x{Screen.height} | {SystemInfo.processorType} | RAM {SystemInfo.systemMemorySize} MB");
            while (Dario.Atual == null || Troca.Atual == null) yield return null;
            foreach (var e in Estatua.Todas) Progresso.Estatuas.Add(e.id);
            string nv = Progresso.Argumento("-medirnivel");
            if (int.TryParse(nv, out int n)) Graficos.Atual?.Aplicar(n, false);   // sem mexer na escolha do jogador
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            while (!Aquecer.Pronto && Time.realtimeSinceStartup < 90f) yield return null;
            Linha($"abrir o jogo até poder jogar: {Time.realtimeSinceStartup - abriu:0.0} s | gráficos {Graficos.NOMES[Graficos.Nivel]}");
            Linha(Memoria());
            yield return new WaitForSecondsRealtime(3f);

            Linha("lugar | tela escura (s) | FPS médio | FPS 1% pior | quadros > 33 ms | > 50 ms | > 100 ms | pior quadro (ms)");
            var regioes = new List<Terreno.Regiao>(Terreno.REGIOES);
            foreach (var r in regioes)
            {
                Estatua est = null; float md = 1e9f;
                foreach (var e in Estatua.Todas) { float d = Vector3.Distance(e.transform.position, r.centro); if (d < md) { md = d; est = e; } }
                if (est == null) continue;
                yield return Passo(r.nome, () => est.ViajarAqui(), true);
                // entra numa casa e sai
                Portal casa = null; md = 1e9f;
                foreach (var p in FindObjectsByType<Portal>())
                    if (p.marcaRetorno) { float d = Vector3.Distance(p.transform.position, r.centro); if (d < md) { md = d; casa = p; } }
                if (casa == null) continue;
                yield return Passo("  casa (" + casa.tipoInterior + ")", () => casa.Usar(), false);
                Portal saida = null; md = 1e9f;
                foreach (var p in FindObjectsByType<Portal>())
                    if (p.voltaDinamica) { float d = Vector3.Distance(p.transform.position, Dario.Atual.transform.position); if (d < md) { md = d; saida = p; } }
                if (saida != null) yield return Passo("  de volta à rua", () => saida.Usar(), true);
            }
            // correndo pela estrada: 600 m a 12 m/s (carregamento contínuo de grama, gente e monstros)
            Viajar.Levar(new Vector3(0, Terreno.Altura(0, 640) + 0.3f, 640), 180f);
            yield return Viajar.EsperarEstabilizar();
            _quadros.Clear(); _gravando = true;
            var estrada = Terreno.ESTRADAS[0];
            for (int i = 11; i < estrada.Length; i++)
            {
                Vector3 a = new(estrada[i - 1].x, 0, estrada[i - 1].y), b = new(estrada[i].x, 0, estrada[i].y);
                float len = Vector3.Distance(a, b);
                for (float s = 0; s < len; s += 12f * Time.deltaTime)
                {
                    var p = Vector3.Lerp(a, b, s / len); p.y = Terreno.Altura(p.x, p.z) + 0.1f;
                    float yaw = Quaternion.LookRotation(b - a).eulerAngles.y;
                    Dario.Atual.Teleportar(p, yaw); Dario.Atual.cam.Olhar(yaw);
                    yield return null;
                }
                if (i >= 14) break;
            }
            _gravando = false;
            Linha(Resumo("correndo pela estrada do sul", 0f));
            Linha(Memoria());
            foreach (var l in _lentos) Linha("   lento: " + l);
            Linha("FIM");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        /// <summary>Faz a viagem e mede os 5 segundos depois que a tela clareia (girando a câmera devagar).</summary>
        IEnumerator Passo(string nome, System.Action ir, bool girar)
        {
            while (Jogo.EmCena || Jogo.EmDialogo) yield return null;
            float t0 = Time.realtimeSinceStartup;
            ir();
            yield return null;
            while (Jogo.EmCena && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            float escuro = Time.realtimeSinceStartup - t0;
            _quadros.Clear(); _gravando = true;
            float yaw = Dario.Atual ? Dario.Atual.cam.Yaw : 0f;
            for (float t = 0; t < 5f; t += Time.unscaledDeltaTime)
            {
                if (girar && Dario.Atual) Dario.Atual.cam.Olhar(yaw + t * 72f);
                yield return null;
            }
            _gravando = false;
            Linha(Resumo(nome, escuro));
        }

        static string Memoria()
        {
            const float MB = 1048576f; var p = System.Diagnostics.Process.GetCurrentProcess();
            return $"memória: processo {p.PrivateMemorySize64 / MB:0} MB (na RAM {p.WorkingSet64 / MB:0} MB) | Unity {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / MB:0} MB usados, {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / MB:0} MB reservados | C# {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / MB:0} MB";
        }

        string Resumo(string nome, float escuro)
        {
            if (_quadros.Count == 0) return nome + " | sem quadros";
            float soma = 0, pior = 0; int a = 0, b = 0, c = 0;
            foreach (var q in _quadros) { soma += q; pior = Mathf.Max(pior, q); if (q > 33.4f) a++; if (q > 50f) b++; if (q > 100f) c++; }
            var ord = new List<float>(_quadros); ord.Sort();
            float p99 = ord[Mathf.Clamp(Mathf.FloorToInt(ord.Count * 0.99f), 0, ord.Count - 1)];
            return $"{nome} | {escuro:0.00} | {1000f * _quadros.Count / soma:0} | {1000f / p99:0} | {a} | {b} | {c} | {pior:0}";
        }
    }
}
