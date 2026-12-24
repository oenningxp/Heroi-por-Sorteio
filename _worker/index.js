// Herói por Sorteio: página e link fixo de download + envio de novas versões.
// O segredo SENHA_ENVIO é criado no painel da Cloudflare (nunca fica no Git).

const ATUAL = "atual.json";
const NOME_OK = /^HeroiPorSorteio_[A-Za-z0-9.\-]{1,40}_Setup\.exe$/;

export default {
  async fetch(req, env) {
    const url = new URL(req.url);
    try {
      if (url.pathname.startsWith("/envio/")) return await envio(req, env, url);
      if (req.method !== "GET" && req.method !== "HEAD") return texto("Método não permitido", 405);
      if (url.pathname === "/download") return await baixar(req, env);
      if (url.pathname === "/versao") {
        const v = await atual(env);
        return v ? Response.json(v, { headers: { "cache-control": "no-store" } }) : texto("Nenhuma versão publicada", 404);
      }
      if (url.pathname === "/") return pagina(await atual(env));
      return texto("Não encontrado", 404);
    } catch (e) {
      console.error(e);
      return texto("Erro no servidor", 500);
    }
  },
};

const texto = (t, status = 200) =>
  new Response(t, { status, headers: { "content-type": "text/plain; charset=utf-8" } });

async function atual(env) {
  const o = await env.ARQUIVOS.get(ATUAL);
  return o ? await o.json() : null;
}

async function baixar(req, env) {
  const v = await atual(env);
  if (!v) return texto("Nenhuma versão publicada ainda", 404);

  const soCabecalho = req.method === "HEAD";
  const o = soCabecalho
    ? await env.ARQUIVOS.head(v.arquivo)
    : await env.ARQUIVOS.get(v.arquivo, { range: req.headers });
  if (!o) return texto("Arquivo não encontrado", 404);

  const h = new Headers({
    "content-type": "application/octet-stream",
    "content-disposition": `attachment; filename="${v.arquivo}"`,
    "accept-ranges": "bytes",
    "cache-control": "no-store",
    etag: o.httpEtag,
  });

  // download retomado (o navegador pede só um pedaço)
  if (!soCabecalho && req.headers.has("range") && o.range) {
    const inicio = o.range.suffix !== undefined ? o.size - o.range.suffix : o.range.offset ?? 0;
    const tamanho = o.range.suffix ?? o.range.length ?? o.size - inicio;
    h.set("content-range", `bytes ${inicio}-${inicio + tamanho - 1}/${o.size}`);
    h.set("content-length", String(tamanho));
    return new Response(o.body, { status: 206, headers: h });
  }
  h.set("content-length", String(o.size));
  return new Response(soCabecalho ? null : o.body, { headers: h });
}

async function autorizado(req, env) {
  const enc = new TextEncoder();
  const dado = (req.headers.get("authorization") || "").replace(/^Bearer /, "");
  const [a, b] = await Promise.all(
    [dado, env.SENHA_ENVIO].map((s) => crypto.subtle.digest("SHA-256", enc.encode(s)))
  );
  return crypto.subtle.timingSafeEqual(a, b);
}

// Envio em partes (o instalador é grande demais para um pedido só)
async function envio(req, env, url) {
  if (!env.SENHA_ENVIO) return texto("Falta criar o segredo SENHA_ENVIO no painel", 503);
  if (!(await autorizado(req, env))) return texto("Senha errada", 401);

  const arquivo = url.searchParams.get("arquivo") || "";
  if (!NOME_OK.test(arquivo)) return texto("Nome de arquivo inválido", 400);
  const id = url.searchParams.get("id") || "";

  if (req.method === "POST" && url.pathname === "/envio/iniciar") {
    const up = await env.ARQUIVOS.createMultipartUpload(arquivo);
    return Response.json({ id: up.uploadId });
  }
  if (!id) return texto("Falta o id do envio", 400);
  const up = env.ARQUIVOS.resumeMultipartUpload(arquivo, id);

  if (req.method === "PUT" && url.pathname === "/envio/parte") {
    const n = Number(url.searchParams.get("n"));
    if (!Number.isInteger(n) || n < 1 || n > 10000 || !req.body) return texto("Parte inválida", 400);
    const p = await up.uploadPart(n, req.body);
    return Response.json({ partNumber: p.partNumber, etag: p.etag });
  }
  if (req.method === "POST" && url.pathname === "/envio/concluir") {
    const { partes, versao, tamanho } = await req.json();
    const o = await up.complete(partes);
    if (o.size !== tamanho) return texto(`Tamanho diferente: chegou ${o.size}, esperado ${tamanho}`, 409);
    const v = { versao: String(versao).slice(0, 40), arquivo, tamanho: o.size, data: new Date().toISOString() };
    await env.ARQUIVOS.put(ATUAL, JSON.stringify(v));
    return Response.json(v);
  }
  return texto("Não encontrado", 404);
}

function pagina(v) {
  const esc = (s) => String(s).replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);
  const corpo = v
    ? `<p>Versão ${esc(v.versao)} · Windows · ${Math.round(v.tamanho / 1048576)} MB</p>
       <a href="/download">Baixar o jogo</a>`
    : "<p>Nenhuma versão publicada ainda.</p>";
  return new Response(
    `<!doctype html><html lang="pt-BR"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1"><title>Herói por Sorteio</title>
<style>body{margin:0;min-height:100vh;display:grid;place-content:center;text-align:center;
font-family:system-ui,sans-serif;background:#141a2b;color:#f4efe4}h1{margin:0 16px}
a{display:inline-block;margin:8px auto;padding:14px 28px;border-radius:12px;background:#f2b441;
color:#141a2b;font-weight:700;text-decoration:none}</style>
<h1>Herói por Sorteio</h1>${corpo}</html>`,
    { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } }
  );
}
