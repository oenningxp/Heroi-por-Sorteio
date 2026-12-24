#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Heroi.Editor
{
    /// <summary>Envia o instalador mais novo para o Worker da Cloudflare (que guarda no R2).</summary>
    public static class PublicarCloudflare
    {
        const string Site = "https://heroi-por-sorteio.8rc845p6gg.workers.dev";
        const int TamanhoParte = 50 * 1024 * 1024;

        [Serializable] class Inicio { public string id; }
        [Serializable] class Parte { public int partNumber; public string etag; }
        [Serializable] class Fim { public Parte[] partes; public string versao; public long tamanho; }

        // fica fora do projeto e do Git
        static string ArquivoSenha => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".heroi-envio.txt");

        [MenuItem("Heroi/Jogo pronto/Publicar na Cloudflare")]
        public static void Publicar()
        {
            try
            {
                if (!File.Exists(ArquivoSenha)) { Debug.LogError("[Heroi] Publicar: falta o arquivo de senha " + ArquivoSenha); return; }
                var senha = File.ReadAllText(ArquivoSenha).Trim();

                var pasta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "Instalador");
                var exe = Directory.Exists(pasta)
                    ? new DirectoryInfo(pasta).GetFiles("HeroiPorSorteio_*_Setup.exe").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()
                    : null;
                if (exe == null) { Debug.LogError("[Heroi] Publicar: nenhum instalador em " + pasta); return; }

                var versao = exe.Name.Replace("HeroiPorSorteio_", "").Replace("_Setup.exe", "");
                var alvo = "arquivo=" + Uri.EscapeDataString(exe.Name);
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                var id = JsonUtility.FromJson<Inicio>(Pedir("POST", "/envio/iniciar?" + alvo, senha, null, 0)).id;
                var partes = new List<Parte>();
                var total = (int)((exe.Length + TamanhoParte - 1) / TamanhoParte);
                var buffer = new byte[TamanhoParte];
                using (var arquivo = exe.OpenRead())
                {
                    for (var n = 1; n <= total; n++)
                    {
                        EditorUtility.DisplayProgressBar("Publicando " + versao, "Parte " + n + " de " + total, (n - 1f) / total);
                        var lido = 0;
                        int r;
                        while (lido < TamanhoParte && (r = arquivo.Read(buffer, lido, TamanhoParte - lido)) > 0) lido += r;
                        var url = "/envio/parte?" + alvo + "&id=" + Uri.EscapeDataString(id) + "&n=" + n;
                        partes.Add(JsonUtility.FromJson<Parte>(ComRepeticao(() => Pedir("PUT", url, senha, buffer, lido))));
                        Debug.Log("[Heroi] Publicar: parte " + n + "/" + total + " enviada");
                    }
                }

                var fim = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Fim { partes = partes.ToArray(), versao = versao, tamanho = exe.Length }));
                Pedir("POST", "/envio/concluir?" + alvo + "&id=" + Uri.EscapeDataString(id), senha, fim, fim.Length);
                Debug.Log("[Heroi] Publicado " + versao + ": " + Site + "/download");
            }
            catch (WebException e)
            {
                var corpo = e.Response != null ? new StreamReader(e.Response.GetResponseStream()).ReadToEnd() : "";
                Debug.LogError("[Heroi] Publicar falhou: " + e.Message + " " + corpo);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static string ComRepeticao(Func<string> envio)
        {
            for (var tentativa = 1; ; tentativa++)
            {
                try { return envio(); }
                catch (WebException) when (tentativa < 3) { System.Threading.Thread.Sleep(3000); }
            }
        }

        static string Pedir(string metodo, string caminho, string senha, byte[] corpo, int tamanho)
        {
            var req = (HttpWebRequest)WebRequest.Create(Site + caminho);
            req.Method = metodo;
            req.Headers["Authorization"] = "Bearer " + senha;
            req.Timeout = 15 * 60 * 1000;
            req.ReadWriteTimeout = 15 * 60 * 1000;
            req.ContentLength = tamanho;
            if (corpo != null)
                using (var s = req.GetRequestStream()) s.Write(corpo, 0, tamanho);
            using (var resposta = req.GetResponse())
            using (var leitor = new StreamReader(resposta.GetResponseStream()))
                return leitor.ReadToEnd();
        }
    }
}
#endif
