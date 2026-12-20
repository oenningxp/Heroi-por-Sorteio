# Cenários dos capítulos (Herói por Sorteio): navios, escora de mina, torres, portão, trono e coluna.
# Mesmo estilo dos outros modelos: formas macias, cor pintada por degradê (atributo t) e textura assada.
# Convenção: origem no chão (ou no convés, no navio), frente para -Y (vira +Z na Unity).
import bpy, bmesh, math, random
from mathutils import Vector
import heroi_blender as H


def tijolo(nome, c1, c2, argamassa="#3a3532", escala=1.2):
    """Pedra em blocos (Brick Texture em coordenadas do objeto) com degradê de altura por cima."""
    m = H.material(nome, [(0, c2), (1, c1)], 0.18, escala=4)
    nt = m.node_tree; n = nt.nodes; l = nt.links
    bsdf = n["Principled BSDF"]
    ant = bsdf.inputs["Base Color"].links[0].from_node
    tc = n.new("ShaderNodeTexCoord")
    tb = n.new("ShaderNodeTexBrick")
    tb.inputs["Scale"].default_value = escala
    tb.inputs["Mortar Size"].default_value = 0.025
    tb.inputs["Color1"].default_value = (1, 1, 1, 1); tb.inputs["Color2"].default_value = (0.82, 0.82, 0.82, 1)
    tb.inputs["Mortar"].default_value = H.hexrgb(argamassa)
    mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1.0, 1.0, 1.6)
    l.new(tc.outputs["Object"], mp.inputs["Vector"])
    # tijolos nas paredes: usa x+y no "u" e z no "v"
    sep = n.new("ShaderNodeSeparateXYZ"); com = n.new("ShaderNodeCombineXYZ")
    add = n.new("ShaderNodeMath"); add.operation = "ADD"
    l.new(mp.outputs["Vector"], sep.inputs["Vector"])
    l.new(sep.outputs["X"], add.inputs[0]); l.new(sep.outputs["Y"], add.inputs[1])
    l.new(add.outputs["Value"], com.inputs["X"]); l.new(sep.outputs["Z"], com.inputs["Y"])
    l.new(com.outputs["Vector"], tb.inputs["Vector"])
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 1.0
    l.new(ant.outputs[2], mul.inputs[6]); l.new(tb.outputs["Color"], mul.inputs[7])
    l.new(mul.outputs[2], bsdf.inputs["Base Color"])
    return m


def tabuas(nome, clara, escura, escala=1.6):
    m = H.material(nome, [(0, escura), (1, clara)], 0.12, escala=5)
    nt = m.node_tree; n = nt.nodes; l = nt.links
    bsdf = n["Principled BSDF"]
    ant = bsdf.inputs["Base Color"].links[0].from_node
    tc = n.new("ShaderNodeTexCoord")
    onda = n.new("ShaderNodeTexWave"); onda.wave_type = "BANDS"; onda.bands_direction = "X"
    onda.inputs["Scale"].default_value = escala; onda.inputs["Distortion"].default_value = 1.5
    l.new(tc.outputs["Object"], onda.inputs["Vector"])
    r = n.new("ShaderNodeValToRGB"); e = r.color_ramp.elements
    e[0].position = 0.0; e[0].color = (0.5, 0.5, 0.5, 1); e[1].position = 0.1; e[1].color = (1, 1, 1, 1)
    l.new(onda.outputs["Fac"], r.inputs["Fac"])
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 1.0
    l.new(ant.outputs[2], mul.inputs[6]); l.new(r.outputs["Color"], mul.inputs[7])
    l.new(mul.outputs[2], bsdf.inputs["Base Color"])
    return m


def _grade(nome, pontos, mat, fechar_u=False):
    """Malha de uma grade de pontos [linha][coluna] com t = linha/(n-1)."""
    bm = bmesh.new(); tv = []; vs = []
    nl = len(pontos)
    for i, linha in enumerate(pontos):
        row = []
        for p in linha:
            row.append(bm.verts.new(p)); tv.append(i / (nl - 1))
        vs.append(row)
    nc = len(vs[0])
    for i in range(nl - 1):
        for j in range(nc - (0 if fechar_u else 1)):
            j2 = (j + 1) % nc
            bm.faces.new((vs[i][j], vs[i][j2], vs[i + 1][j2], vs[i + 1][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return H._objeto(nome, bm, mat, tv)


def entregar(obs, nome, res=1024):
    ob = H.juntar(obs, nome)
    img = H.assar(ob, nome, res=res)
    H.exportar([ob], nome, img, subpasta="Cenarios")
    return ob


# ------------------------------------------------------------------ navio

def navio(nome, casco_cor, faixa_cor, vela_cor, vela_faixa, bandeira_cor):
    H.limpar()
    obs = []
    L, W = 26.0, 14.0
    casco = H.material(nome + "_Casco", [(0, "#2b2420"), (0.3, "#3d3029"), (0.36, "#f2efe6"), (0.4, casco_cor), (0.88, casco_cor), (0.92, faixa_cor), (1, faixa_cor)], 0.12, escala=3)
    convés = tabuas(nome + "_Conves", "#c79a62", "#8a6238", 1.2)
    madeira = H.material(nome + "_Madeira", [(0, "#4a3020"), (1, "#7a5232")], 0.15)
    vela = H.material(nome + "_Vela", [(0, vela_cor), (0.45, vela_cor), (0.5, vela_faixa), (0.62, vela_faixa), (0.67, vela_cor), (1, vela_cor)], 0.1, escala=3)
    metal = H.material(nome + "_Metal", [(0, "#a07a2a"), (1, "#f0d070")], 0.1)
    band = H.material(nome + "_Bandeira", [(0, bandeira_cor), (1, bandeira_cor)], 0.1)
    # casco: seções em U de trás (+Y) para a proa (-Y)
    secoes = []
    n = 22
    for i in range(n + 1):
        u = i / n                                   # 0 = popa, 1 = proa
        y = L / 2 - u * L
        largura = W / 2 * (1 - max(0.0, (u - 0.45) / 0.55) ** 2 * 0.93) * (0.94 + 0.06 * math.sin(math.pi * min(u * 2, 1)))
        fundo = 3.4 * (1 - max(0.0, (u - 0.7) / 0.3) ** 2 * 0.7) * (1 - max(0.0, (0.1 - u) / 0.1) * 0.3)
        topo = 1.0 + 1.2 * max(0.0, (0.18 - u) / 0.18) + 0.8 * max(0.0, (u - 0.85) / 0.15)
        linha = [(largura, y, topo)]
        for k in range(1, 12):
            a = math.pi * k / 12                     # 0 → π passando pelo fundo
            linha.append((largura * math.cos(a), y, -fundo * math.sin(a)))
        linha.append((-largura, y, topo))
        secoes.append(linha)
    # transposta: t pelo perfil (fundo→borda) fica melhor para o degradê do casco
    pts = []
    m = len(secoes[0])
    for j in range(m):
        pts.append([secoes[i][j] for i in range(n + 1)])
    # reordena para t crescer do fundo até a borda: lados descem e sobem; usamos a altura no atributo depois
    c = _grade("casco", pts, casco)
    zs = [v.co.z for v in c.data.vertices]; z0, z1 = min(zs), max(zs)
    c.data.attributes["t"].data.foreach_set("value", [(z - z0) / (z1 - z0) for z in zs])
    md = c.modifiers.new("esp", "SOLIDIFY"); md.thickness = 0.25; H.aplicar_mods(c)
    obs.append(c)
    # tampas da popa e da proa (fecham o casco)
    for idx in (0, n):
        bm = bmesh.new()
        vs = [bm.verts.new(p) for p in secoes[idx]]
        f = bm.faces.new(vs); bmesh.ops.triangulate(bm, faces=[f])
        o = H._objeto("tampa", bm, casco, [0.5] * len(vs)); obs.append(o)
    # convés: segue o contorno do casco por dentro
    bm = bmesh.new(); tv = []
    esq, dir_ = [], []
    for i in range(n + 1):
        x = secoes[i][0][0] * 0.97; y = secoes[i][0][1]
        dir_.append(bm.verts.new((x, y, 0.0))); esq.append(bm.verts.new((-x, y, 0.0))); tv += [0.5, 0.5]
    for i in range(n):
        bm.faces.new((esq[i], dir_[i], dir_[i + 1], esq[i + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    dk = H._objeto("conves", bm, convés, tv)
    for p_ in dk.data.polygons:
        if p_.normal.z < 0: p_.flip()
    md = dk.modifiers.new("esp", "SOLIDIFY"); md.thickness = 0.3; md.offset = -1; H.aplicar_mods(dk)
    obs.append(dk)
    # mastro, vergas e velas
    mx, my = 0.0, 2.0
    obs.append(H.tubo("mastro", [(mx, my, -0.2), (mx, my, 8), (mx, my, 16)], [0.38, 0.3, 0.22], madeira))
    obs.append(H.tubo("mastro2", [(0, -7.5, -0.2), (0, -7.5, 6), (0, -7.5, 11)], [0.3, 0.24, 0.18], madeira))
    for (yy, z, lv) in [(my, 7.0, 10.0), (my, 13.0, 8.0), (-7.5, 5.5, 7.0), (-7.5, 10.0, 5.5)]:
        obs.append(H.tubo("verga", [(-lv / 2, yy - 0.3, z), (lv / 2, yy - 0.3, z)], [0.14, 0.14], madeira, lados=8))
    def velas(yy, zb, zt, lb, lt):
        linhas = []
        for i in range(9):
            v = i / 8
            z = zb + (zt - zb) * v
            meia = (lb + (lt - lb) * v) / 2 * 0.95
            linha = []
            for j in range(9):
                s = j / 8 * 2 - 1
                bojo = 1.3 * (1 - s * s) * math.sin(math.pi * (0.15 + 0.85 * (1 - v)))
                linha.append((s * meia, yy - 0.5 - bojo, z))
            linhas.append(linha)
        o = _grade("vela", linhas, vela)
        md = o.modifiers.new("esp", "SOLIDIFY"); md.thickness = 0.05; H.aplicar_mods(o)
        return o
    obs.append(velas(my, 7.3, 12.7, 9.6, 7.8))
    obs.append(velas(my, 13.2, 15.6, 7.6, 5.0))
    obs.append(velas(-7.5, 5.8, 9.8, 6.6, 5.2))
    # gurupés e bandeira
    obs.append(H.tubo("gurupes", [(0, -L / 2 + 0.5, 1.6), (0, -L / 2 - 5, 3.6)], [0.22, 0.12], madeira, lados=8))
    bf = H.lamina("bandeira", 1.8, 0.55, band, lambda u: 1.0, curva=0.1, dobra=0.0, torcao=0.0, ondas=1.5, seg=10, cols=2, esp=0.02)
    H.por(bf, loc=(0, my, 16.0), rot=(0, 90, 90)); obs.append(bf)
    # amurada: corrimão por cima da borda + balaústres
    for lado in (-1, 1):
        cam = []
        for i in range(n + 1):
            p = secoes[i][0] if lado > 0 else secoes[i][-1]
            cam.append((p[0] * 0.985, p[1], p[2] + 0.15))
        obs.append(H.tubo("corrimao", cam[1:-1], [0.12] * (len(cam) - 2), madeira, lados=6, tampa=True))
    # janelas e lanternas na popa
    vidro = H.material(nome + "_Vidro", [(0, "#ffd27a"), (1, "#fff1c4")], 0.05)
    luzm = H.material(nome + "_Luz", [(0, "#ffb347"), (1, "#fff3b0")], 0.05)
    for x in (-3.5, -1.2, 1.2, 3.5):
        j = H.caixa("janela", (1.2, 0.15, 0.9), metal, chanfro=0.04); H.por(j, loc=(x, L / 2 + 0.05, 0.9)); obs.append(j)
        jj = H.caixa("vidro", (0.9, 0.12, 0.65), vidro); H.por(jj, loc=(x, L / 2 + 0.12, 0.9)); obs.append(jj)
    for x in (-W / 2 + 0.6, W / 2 - 0.6):
        lt = H.bola("lanterna", 0.28, luzm, sub=2); H.por(lt, loc=(x, L / 2 - 0.6, 3.2)); obs.append(lt)
    # barris e caixotes no convés (beiradas)
    rnd = random.Random(3)
    for (x, y) in [(-5.4, 8.5), (-5.2, 7.3), (5.3, -4.0), (5.4, 9.5), (-5.3, -9.0)]:
        b = H.torno("barril", [(0.0, 0), (0.42, 0), (0.5, 0.45), (0.42, 0.9), (0.0, 0.9)], madeira, lados=12)
        H.por(b, loc=(x, y, 0)); obs.append(b)
    return entregar(obs, nome, res=2048)


# ------------------------------------------------------------------ escora de mina

def rocha_facetada(nome, raio, mat, semente, achatar=0.8):
    """Rocha estilizada com faces retas (não bolha): icosfera baixa, vértices puxados ao acaso e cortes planos."""
    rnd = random.Random(semente)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=raio)
    esc = Vector((rnd.uniform(0.85, 1.3), rnd.uniform(0.8, 1.2), achatar * rnd.uniform(0.8, 1.1)))
    for v in bm.verts:
        v.co = Vector((v.co.x * esc.x, v.co.y * esc.y, v.co.z * esc.z)) * rnd.uniform(0.82, 1.12)
    # dois cortes planos dão a cara de pedra lascada
    for _ in range(2):
        n = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.4, 1))).normalized()
        d = raio * rnd.uniform(0.45, 0.7)
        for v in bm.verts:
            k = v.co.dot(n) - d
            if k > 0: v.co -= n * k
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=raio * 0.05)
    tv = []
    zmin = min(v.co.z for v in bm.verts); zmax = max(v.co.z for v in bm.verts)
    for v in bm.verts: tv.append((v.co.z - zmin) / max(0.001, zmax - zmin))
    ob = H._objeto(nome, bm, mat, tv)
    for p in ob.data.polygons: p.use_smooth = False
    return ob


def escora():
    H.limpar()
    obs = []
    tronco = H.material("Escora_Tronco", [(0, "#4b321f"), (0.5, "#6e4a2c"), (1, "#8e6540")], 0.2, escala=8)
    rocha = H.material("Escora_Rocha", [(0, "#4a4440"), (0.55, "#6f6760"), (1, "#a39a90")], 0.25, escala=4)
    luz = H.material("Escora_Luz", [(0, "#ffb347"), (1, "#fff2b0")], 0.05)
    ferro = H.material("Escora_Ferro", [(0, "#2b2b30"), (1, "#5a5a62")], 0.1)
    for x in (-3.0, 3.0):
        obs.append(H.tubo("poste", [(x, 0, 0), (x * 1.02, 0, 2.2), (x, 0, 4.4)], [0.38, 0.34, 0.34], tronco, lados=10))
        obs.append(H.tubo("mao", [(x, 0, 3.2), (x * 0.6, 0, 4.25)], [0.16, 0.16], tronco, lados=8))
    obs.append(H.tubo("viga", [(-3.7, 0, 4.5), (0, 0, 4.55), (3.7, 0, 4.5)], [0.42, 0.42, 0.42], tronco, lados=10))
    rnd = random.Random(9)
    # rochas nas laterais e em cima, dando a ideia de parede da mina
    for i in range(26):
        lado = -1 if i % 2 else 1
        z = rnd.uniform(0, 5.6) if i < 20 else rnd.uniform(4.8, 6.0)
        x = lado * rnd.uniform(3.6, 4.6) if i < 20 else rnd.uniform(-3.5, 3.5)
        b = rocha_facetada("rocha", rnd.uniform(0.7, 1.2), rocha, semente=i, achatar=rnd.uniform(0.6, 0.9))
        H.por(b, loc=(x, rnd.uniform(-1.3, 1.3), z), rot=(0, 0, rnd.uniform(0, 360))); obs.append(b)
    # lanterna pendurada
    obs.append(H.tubo("corrente", [(1.4, -0.3, 4.2), (1.4, -0.3, 3.5)], [0.03, 0.03], ferro, lados=5))
    lt = H.bola("lanterna", 0.22, luz, sub=2); H.por(lt, loc=(1.4, -0.3, 3.3)); obs.append(lt)
    # trilhos
    for x in (-0.75, 0.75):
        tr = H.caixa("trilho", (0.12, 3.2, 0.12), ferro); H.por(tr, loc=(x, 0, 0.12)); obs.append(tr)
    for y in (-1.2, 0.0, 1.2):
        dm = H.caixa("dormente", (2.2, 0.35, 0.12), tronco); H.por(dm, loc=(0, y, 0.05)); obs.append(dm)
    return entregar(obs, "EscoraMina")


# ------------------------------------------------------------------ torres, portão, trono, coluna

def torre_castelo():
    H.limpar()
    obs = []
    pedra = tijolo("TorreC_Pedra", "#8a8296", "#4a4458", "#2a2632", 1.0)
    teto = H.material("TorreC_Teto", [(0, "#3b2350"), (0.7, "#5e3a80"), (1, "#8d64b0")], 0.15, escala=6)
    escuro = H.material("TorreC_Escuro", [(0, "#120e18"), (1, "#2a2236")], 0.05)
    ouro = H.material("TorreC_Ouro", [(0, "#a07a2a"), (1, "#f0d070")], 0.1)
    corpo = H.torno("corpo", [(3.5, 0), (3.25, 1.0), (3.15, 8), (3.1, 13.2), (3.4, 13.6), (3.4, 14.4)], pedra, lados=28)
    obs.append(corpo)
    for k in range(14):
        a = 2 * math.pi * k / 14
        m = H.caixa("ameia", (0.9, 0.7, 1.1), pedra, chanfro=0.05)
        H.por(m, loc=(math.cos(a) * 3.15, math.sin(a) * 3.15, 14.9), rot=(0, 0, math.degrees(a)))
        obs.append(m)
    obs.append(H.torno("teto", [(3.0, 14.6), (3.5, 15.0), (2.4, 17.0), (1.0, 19.5), (0.0, 21.0)], teto, lados=28))
    obs.append(H.tubo("ponta", [(0, 0, 20.8), (0, 0, 22.4)], [0.08, 0.04], ouro, lados=6))
    for z in (4.0, 8.0, 11.5):
        for a in (0, 120, 240):
            r = math.radians(a + z * 20)
            j = H.caixa("janela", (0.5, 0.3, 1.2), escuro, chanfro=0.12)
            H.por(j, loc=(math.cos(r) * 3.1, math.sin(r) * 3.1, z), rot=(0, 0, math.degrees(r) + 90))
            obs.append(j)
    return entregar(obs, "TorreCastelo")


def portao():
    H.limpar()
    obs = []
    pedra = tijolo("Portao_Pedra", "#8a8296", "#4a4458", "#2a2632", 1.0)
    ouro = H.material("Portao_Ouro", [(0, "#a07a2a"), (1, "#f0d070")], 0.1)
    for x in (-4.6, 4.6):
        p = H.caixa("pilar", (1.6, 3.2, 10.5), pedra, chanfro=0.08); H.por(p, loc=(x, 0, 5.25)); obs.append(p)
    # arco: segmentos em semicírculo
    for k in range(13):
        a = math.pi * k / 12
        s = H.caixa("aduela", (1.3, 3.0, 0.9), pedra, chanfro=0.05)
        H.por(s, loc=(math.cos(a) * 4.4, 0, 8.4 + math.sin(a) * 3.0), rot=(0, -math.degrees(a) + 90, 0)); obs.append(s)
    pedra_chave = H.caixa("chave", (1.1, 3.2, 1.4), ouro, chanfro=0.1); H.por(pedra_chave, loc=(0, 0, 11.5)); obs.append(pedra_chave)
    return entregar(obs, "ArcoPortao")


def portas():
    H.limpar()
    obs = []
    mad = tabuas("Portas_Madeira", "#7a4a30", "#3e2418", 2.5)
    ferro = H.material("Portas_Ferro", [(0, "#2b2b30"), (1, "#5d5d66")], 0.1)
    for lado in (-1, 1):
        f = H.caixa("folha", (3.7, 0.5, 8.0), mad, chanfro=0.04); H.por(f, loc=(lado * 1.88, 0, 4.0)); obs.append(f)
        for z in (1.5, 4.0, 6.5):
            b = H.caixa("faixa", (3.75, 0.58, 0.28), ferro, chanfro=0.03); H.por(b, loc=(lado * 1.88, 0, z)); obs.append(b)
            for i in range(4):
                c = H.bola("cravo", 0.09, ferro, sub=1); H.por(c, loc=(lado * (0.5 + i * 0.9), -0.32, z)); obs.append(c)
        ar = H.tubo("argola", [(lado * 0.45, -0.35, 4.3), (lado * 0.45, -0.45, 3.9)], [0.06, 0.06], ferro, lados=6); obs.append(ar)
    return entregar(obs, "PortasPortao")


def trono():
    H.limpar()
    obs = []
    roxo = H.material("Trono_Roxo", [(0, "#2a1636"), (0.6, "#4a2660"), (1, "#7a4a9a")], 0.12)
    ouro = H.material("Trono_Ouro", [(0, "#a07a2a"), (0.7, "#e0b84a"), (1, "#fff0a0")], 0.1)
    almof = H.material("Trono_Almofada", [(0, "#7a1020"), (1, "#d0384a")], 0.1)
    joia = H.material("Trono_Joia", [(0, "#30c0ff"), (1, "#c0f4ff")], 0.05)
    obs.append(H.por(H.caixa("base", (3.4, 2.0, 0.5), roxo, chanfro=0.08), loc=(0, 0, 0.25)))
    obs.append(H.por(H.caixa("assento", (2.6, 1.5, 0.6), roxo, chanfro=0.12), loc=(0, -0.1, 0.8)))
    obs.append(H.por(H.caixa("almofada", (2.2, 1.2, 0.22), almof, chanfro=0.1), loc=(0, -0.15, 1.2)))
    costas = H.caixa("costas", (2.6, 0.45, 3.6), roxo, chanfro=0.12); H.por(costas, loc=(0, 0.55, 2.6)); obs.append(costas)
    for x in (-1.0, 0.0, 1.0):
        alt = 4.9 if x == 0 else 4.4
        ponta = H.torno("ponta", [(0.32, 0), (0.25, 0.4), (0.0, 1.1)], ouro, lados=10); H.por(ponta, loc=(x, 0.55, alt)); obs.append(ponta)
    for x in (-1.45, 1.45):
        obs.append(H.por(H.caixa("braco", (0.4, 1.6, 0.35), ouro, chanfro=0.1), loc=(x, -0.05, 1.45)))
        obs.append(H.por(H.bola("pomo", 0.24, ouro, sub=2), loc=(x, -0.85, 1.55)))
    obs.append(H.por(H.caixa("moldura", (2.9, 0.5, 0.25), ouro, chanfro=0.06), loc=(0, 0.6, 4.4)))
    j = H.bola("joia", 0.32, joia, sub=1); H.por(j, loc=(0, 0.28, 3.6), esc=(1, 0.5, 1.2)); obs.append(j)
    return entregar(obs, "Trono")


def torre_gelo():
    H.limpar()
    obs = []
    pedra = tijolo("TorreG_Pedra", "#c8d6e8", "#7f90a8", "#56606e", 0.9)
    teto = H.material("TorreG_Teto", [(0, "#2a4a78"), (0.7, "#4a7ab0"), (1, "#e8f4ff")], 0.15, escala=6)
    gelo = H.material("TorreG_Gelo", [(0, "#a8e0ff"), (1, "#ffffff")], 0.1)
    escuro = H.material("TorreG_Escuro", [(0, "#101824"), (1, "#24324a")], 0.05)
    obs.append(H.torno("corpo", [(5.3, 0), (4.9, 1.2), (4.8, 12), (4.75, 17.2), (5.2, 17.6), (5.2, 18.4)], pedra, lados=32))
    obs.append(H.torno("teto", [(4.6, 18.3), (5.4, 18.8), (3.6, 21.5), (1.4, 25.5), (0.0, 28.0)], teto, lados=32))
    # pingentes de gelo na beira do telhado
    rnd = random.Random(5)
    for k in range(22):
        a = 2 * math.pi * k / 22
        h = rnd.uniform(0.6, 1.6)
        p = H.torno("pingente", [(0.16, 0), (0.0, -h)], gelo, lados=6)
        H.por(p, loc=(math.cos(a) * 5.3, math.sin(a) * 5.3, 18.75)); obs.append(p)
    for z in (5.0, 9.5):
        for a in (40, 160, 280):
            r = math.radians(a + z * 15)
            j = H.caixa("janela", (0.7, 0.3, 1.6), escuro, chanfro=0.18)
            H.por(j, loc=(math.cos(r) * 4.8, math.sin(r) * 4.8, z), rot=(0, 0, math.degrees(r) + 90)); obs.append(j)
    return entregar(obs, "TorreGelo")


def coluna():
    H.limpar()
    obs = []
    areia = H.material("Coluna_Arenito", [(0, "#9c7a52"), (0.5, "#d8b88a"), (1, "#f2dcb4")], 0.25, escala=7)
    base = H.caixa("base", (2.2, 2.2, 0.45), areia, chanfro=0.08); H.por(base, loc=(0, 0, 0.22)); obs.append(base)
    # fuste com caneluras: torno com ondulação no raio
    bm = bmesh.new(); tv = []
    lados, aneis = 32, 14
    rings = []
    for i in range(aneis + 1):
        z = 0.45 + 5.0 * i / aneis
        ring = []
        for k in range(lados):
            a = 2 * math.pi * k / lados
            r = 0.85 * (1 - 0.08 * i / aneis) * (1 - 0.06 * (0.5 + 0.5 * math.cos(a * 12)))
            ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z))); tv.append(i / aneis)
        rings.append(ring)
    for i in range(aneis):
        for k in range(lados):
            bm.faces.new((rings[i][k], rings[i][(k + 1) % lados], rings[i + 1][(k + 1) % lados], rings[i + 1][k]))
    obs.append(H._objeto("fuste", bm, areia, tv))
    cap = H.torno("capitel", [(0.8, 5.4), (1.05, 5.65), (1.25, 5.85), (1.25, 6.0), (0.0, 6.0)], areia, lados=24); obs.append(cap)
    ab = H.caixa("abaco", (2.4, 2.4, 0.35), areia, chanfro=0.06); H.por(ab, loc=(0, 0, 6.15)); obs.append(ab)
    return entregar(obs, "ColunaAntiga")


# ------------------------------------------------------------------ ponte e carroça

def ponte():
    """Ponte de madeira em arco, 26 m (o jogo estica no comprimento), com cabeceiras de pedra.
    O tabuleiro segue o mesmo arco das tábuas de colisão do jogo: topo = 0,375 + 0,9 * (1 - (y/13)^2)."""
    H.limpar()
    obs = []
    tab = tabuas("Ponte_Tabua", "#c79a62", "#7a5232", 1.4)
    escura = H.material("Ponte_Madeira", [(0, "#3e2a1a"), (1, "#6e4a2c")], 0.15)
    pedra = tijolo("Ponte_Pedra", "#a8a29a", "#6a645e", "#3a3532", 1.0)
    corda = H.material("Ponte_Corda", [(0, "#8a7350"), (1, "#c8ad7a")], 0.1)
    L, A = 13.0, 0.9
    arco = lambda y: A * (1 - (y / L) ** 2)
    # tábuas atravessadas
    y = -L
    i = 0
    while y <= L + 0.01:
        incl = math.degrees(math.atan(-2 * A * y / (L * L)))
        t = H.caixa("tabua", (5.6, 0.42, 0.18), tab, chanfro=0.03)
        H.por(t, loc=((i % 3 - 1) * 0.03, y, 0.28 + arco(y)), rot=(-incl, 0, (i % 2) * 1.2 - 0.6)); obs.append(t)
        y += 0.46; i += 1
    # longarinas embaixo e arcos de sustentação
    for x in (-2.3, 0.0, 2.3):
        pts = [(x, yy, 0.05 + arco(yy)) for yy in [-L + k * (2 * L / 12) for k in range(13)]]
        obs.append(H.tubo("longarina", pts, [0.16] * 13, escura, lados=6))
    for x in (-2.55, 2.55):
        pts = [(x, yy, -1.4 + 1.6 * (1 - (yy / (L - 1)) ** 2)) for yy in [-(L - 1) + k * (2 * (L - 1) / 12) for k in range(13)]]
        obs.append(H.tubo("arco", pts, [0.2] * 13, escura, lados=8))
        for yy in (-8.0, -4.0, 0.0, 4.0, 8.0):
            top = 0.05 + arco(yy); bot = -1.4 + 1.6 * (1 - (yy / (L - 1)) ** 2)
            obs.append(H.tubo("escora", [(x, yy, bot), (x * 0.9, yy, top)], [0.1, 0.1], escura, lados=6))
    # guarda-corpo: postes e corrimão (o jogo tem um corrimão de colisão a 1,85 m)
    for x in (-2.7, 2.7):
        topo = []
        for yy in [-L + 1 + k * 2.0 for k in range(13)]:
            if yy > L - 1 + 0.01: break
            b = 0.37 + arco(yy)
            obs.append(H.tubo("poste", [(x, yy, b), (x, yy, b + 1.45)], [0.1, 0.09], escura, lados=6))
            topo.append((x, yy, b + 1.45))
        obs.append(H.tubo("corrimao", topo, [0.07] * len(topo), escura, lados=6))
        meio = [(p[0], p[1], p[2] - 0.7) for p in topo]
        obs.append(H.tubo("corda", meio, [0.035] * len(meio), corda, lados=5))
    # cabeceiras de pedra nas duas margens
    for s in (-1, 1):
        c = H.caixa("cabeceira", (6.6, 3.0, 2.2), pedra, chanfro=0.15)
        H.por(c, loc=(0, s * (L + 0.6), -0.75)); obs.append(c)
        for x in (-3.0, 3.0):
            p = H.caixa("pilar", (0.7, 0.7, 1.9), pedra, chanfro=0.08); H.por(p, loc=(x, s * (L + 0.2), 0.95)); obs.append(p)
            topo = H.torno("lanterna", [(0.28, 0), (0.3, 0.15), (0.12, 0.5), (0.0, 0.6)], escura, lados=8); H.por(topo, loc=(x, s * (L + 0.2), 1.9)); obs.append(topo)
    return entregar(obs, "Ponte")


def carroca():
    """Carroça de feira (2,4 m de comprimento, frente em -Y): caixa de tábuas, rodas raiadas, lona e caixotes."""
    H.limpar()
    obs = []
    tab = tabuas("Carroca_Tabua", "#c08a52", "#7a5230", 1.8)
    escura = H.material("Carroca_Madeira", [(0, "#3e2a1a"), (1, "#6e4a2c")], 0.15)
    ferro = H.material("Carroca_Ferro", [(0, "#2b2b30"), (1, "#5a5a62")], 0.1)
    lona = H.material("Carroca_Lona", [(0, "#c8b48a"), (0.7, "#eadcb8"), (1, "#fff6dc")], 0.15, escala=3)
    caixote = H.material("Carroca_Caixote", [(0, "#8a6238"), (1, "#c79a62")], 0.15)
    # chassi e caixa
    obs.append(H.por(H.caixa("piso", (1.5, 2.4, 0.12), tab, chanfro=0.02), loc=(0, 0, 0.72)))
    for x in (-0.72, 0.72):
        obs.append(H.por(H.caixa("lado", (0.08, 2.4, 0.5), tab, chanfro=0.02), loc=(x, 0, 1.0)))
    for y in (-1.18, 1.18):
        obs.append(H.por(H.caixa("frente", (1.5, 0.08, 0.5), tab, chanfro=0.02), loc=(0, y, 1.0)))
    for x in (-0.55, 0.55):
        obs.append(H.tubo("viga", [(x, 1.1, 0.6), (x, -1.1, 0.6)], [0.07, 0.07], escura, lados=6))
    # rodas raiadas
    for x in (-0.86, 0.86):
        for y in (-0.75, 0.75):
            aro = H.torno("aro", [(0.44, -0.05), (0.46, 0.0), (0.44, 0.05), (0.38, 0.05), (0.38, -0.05)], escura, lados=20)
            H.por(aro, loc=(x, y, 0.46), rot=(0, 90, 0)); obs.append(aro)
            cubo = H.bola("cubo", 0.09, ferro, sub=1); H.por(cubo, loc=(x, y, 0.46)); obs.append(cubo)
            for k in range(8):
                a = 2 * math.pi * k / 8
                obs.append(H.tubo("raio", [(x, y, 0.46), (x, y + math.cos(a) * 0.38, 0.46 + math.sin(a) * 0.38)], [0.025, 0.025], escura, lados=5))
    obs.append(H.tubo("eixo", [(-0.9, -0.75, 0.46), (0.9, -0.75, 0.46)], [0.04, 0.04], ferro, lados=6))
    obs.append(H.tubo("eixo", [(-0.9, 0.75, 0.46), (0.9, 0.75, 0.46)], [0.04, 0.04], ferro, lados=6))
    # varais na frente
    for x in (-0.4, 0.4):
        obs.append(H.tubo("varal", [(x, -1.2, 0.75), (x * 1.2, -2.6, 0.55)], [0.05, 0.04], escura, lados=6))
    # lona em arco na metade de trás
    for y in (-0.2, 0.45, 1.1):
        pts = [(math.cos(math.radians(a)) * 0.74, y, 1.25 + math.sin(math.radians(a)) * 0.55) for a in range(0, 181, 15)]
        obs.append(H.tubo("arco_lona", pts, [0.03] * len(pts), escura, lados=5))
    bm = bmesh.new(); tv = []; aneis = []
    for j, y in enumerate((-0.2, 0.45, 1.1)):
        ring = []
        for a in range(0, 181, 15):
            r = math.radians(a)
            ring.append(bm.verts.new((math.cos(r) * 0.76, y, 1.25 + math.sin(r) * 0.57))); tv.append(math.sin(r))
        aneis.append(ring)
    for j in range(2):
        for k in range(len(aneis[0]) - 1):
            bm.faces.new((aneis[j][k], aneis[j][k + 1], aneis[j + 1][k + 1], aneis[j + 1][k]))
    lo = H._objeto("Lona", bm, lona, tv)
    sol = lo.modifiers.new("esp", "SOLIDIFY"); sol.thickness = 0.03
    H.aplicar_mods(lo)
    obs.append(lo)
    # carga na frente
    rnd = random.Random(3)
    for (x, y, z, t) in ((-0.3, -0.75, 1.0, 0.5), (0.3, -0.7, 1.0, 0.45), (0.0, -0.8, 1.45, 0.4)):
        c = H.caixa("caixote", (t, t, t), caixote, chanfro=0.03); H.por(c, loc=(x, y, z + t / 2 - 0.2), rot=(0, 0, rnd.uniform(-12, 12))); obs.append(c)
    saco = H.bola("saco", 0.28, lona, sub=2, achatar=0.7); H.por(saco, loc=(0.4, -0.25, 1.05)); obs.append(saco)
    return entregar(obs, "Carroca")
