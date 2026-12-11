"""Gera docs/falas_para_dublar.md: todas as falas com ID, por personagem e por capítulo."""
import re, glob, os, collections
raiz = "/home/claude/heroi-por-sorteio/scripts"
padrao = re.compile(r'L\(\s*"([^"]*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*,\s*"([A-Z]{3}_[A-Z0-9]+_\d{3})"\s*\)')
rapida = re.compile(r'fala_rapida\(\s*"([^"]*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*,\s*"([A-Z]{3}_[A-Z0-9]+_\d{3})"')
falas = {}
for f in sorted(glob.glob(raiz + "/**/*.gd", recursive=True)):
    txt = open(f, encoding="utf-8").read()
    for m in list(padrao.finditer(txt)) + list(rapida.finditer(txt)):
        quem, texto, id_ = m.group(1), m.group(2).replace('\\"', '"'), m.group(3)
        falas.setdefault(id_, (quem, texto, os.path.basename(f)))
ordem_cap = {"P": 0}
def cap_de(id_):
    p = id_.split("_")[1]
    if p == "P": return "Prólogo"
    if p == "FN": return "Final"
    if p == "EP": return "Epílogo"
    return "Capítulo " + p[1:]
por_quem = collections.defaultdict(list)
for id_, (quem, texto, arq) in falas.items():
    por_quem[quem].append((id_, texto))
def chave_id(i):
    pre, parte, n = i.split("_")
    p = {"P": -1, "FN": 99, "EP": 100}.get(parte, int(parte[1:]) if parte[1:].isdigit() else 50)
    return (p, pre, int(n))
linhas = ["# Herói por Sorteio — Falas para dublar", "",
          "Cada fala tem um ID. Grave cada uma num arquivo com o nome do ID (por exemplo `DAR_P_001.ogg`) e coloque em `audio/falas/`. O jogo toca sozinho quando o arquivo existe. Aceita .ogg, .mp3 ou .wav.", "",
          "Total: **%d falas** com voz." % len(falas), "", "| Personagem | Falas |", "| --- | --- |"]
for quem in sorted(por_quem, key=lambda q: -len(por_quem[q])):
    linhas.append("| %s | %d |" % (quem, len(por_quem[quem])))
for quem in sorted(por_quem, key=lambda q: -len(por_quem[q])):
    linhas += ["", "## " + quem, ""]
    atual = None
    for id_, texto in sorted(por_quem[quem], key=lambda x: chave_id(x[0])):
        c = cap_de(id_)
        if c != atual:
            linhas += ["", "**" + c + "**", ""]
            atual = c
        linhas.append("- `%s` — %s" % (id_, texto))
open("/home/claude/heroi-por-sorteio/docs/falas_para_dublar.md", "w", encoding="utf-8").write("\n".join(linhas) + "\n")
print(len(falas), "falas;", len(por_quem), "personagens")
for q in sorted(por_quem, key=lambda q: -len(por_quem[q]))[:8]: print(" ", q, len(por_quem[q]))
