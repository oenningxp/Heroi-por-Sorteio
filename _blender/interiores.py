# Móveis e enfeites dos interiores (Herói por Sorteio): casas, lojas, pousada, cartório e palácio.
# Mesmo estilo dos outros modelos feitos aqui: formas macias, cor por degradê (atributo t) e textura assada.
# Convenção: origem no chão, frente para -Y (vira +Z na Unity). O que vai na parede tem as costas em y = 0.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix
import heroi_blender as H
import cenarios as C


# ------------------------------------------------------------------ ajudantes

def entregar(obs, nome, res=1024):
    """Junta, assa a textura e exporta para Arte/Blender/Interiores/<nome>."""
    ob = H.juntar(obs, nome)
    img = H.assar(ob, nome, res=res)
    H.exportar([ob], nome, img, subpasta="Interiores")
    return ob


def reto(o):
    """Faces planas (sem suavizar), para tábuas finas, papéis e letras."""
    for p in o.data.polygons: p.use_smooth = False
    return o


def cx(obs, tam, mat, loc, rot=(0, 0, 0), chanfro=0.02, nome="cx", t_eixo=2):
    """Caixa com quinas macias já posicionada."""
    ch = min(chanfro, min(tam) * 0.45)
    o = H.caixa(nome, tam, mat, chanfro=ch, t_eixo=t_eixo)
    if ch < 0.012: reto(o)
    H.por(o, loc=loc, rot=rot); obs.append(o); return o


def tb(obs, pts, r, mat, lados=8, nome="tb"):
    raios = [r] * len(pts) if isinstance(r, (int, float)) else r
    o = H.tubo(nome, pts, raios, mat, lados=lados); obs.append(o); return o


def bl(obs, raio, mat, loc, esc=(1, 1, 1), sub=2, nome="bl"):
    o = H.bola(nome, raio, mat, sub=sub); H.por(o, loc=loc, esc=esc); obs.append(o); return o


def tn(obs, perfil, mat, loc=(0, 0, 0), rot=(0, 0, 0), lados=16, nome="tn"):
    o = H.torno(nome, perfil, mat, lados=lados); H.por(o, loc=loc, rot=rot); obs.append(o); return o


def disco(obs, raio, esp, mat, loc, rot=(90, 0, 0), lados=28, nome="disco"):
    """Moeda deitada (ou em pé, com rot 90 em X): fecha a tampa da frente."""
    return tn(obs, [(0.0, 0), (raio, 0), (raio, esp), (0.0, esp)], mat, loc=loc, rot=rot, lados=lados, nome=nome)


def texto(obs, s, tam, mat, loc, extrude=0.012, alinhar="CENTER"):
    """Letras em relevo, viradas para -Y."""
    cu = bpy.data.curves.new("texto", "FONT")
    cu.body = s; cu.size = tam; cu.extrude = extrude; cu.align_x = alinhar; cu.align_y = "CENTER"
    cu.resolution_u = 2
    tmp = bpy.data.objects.new("texto_tmp", cu); bpy.context.collection.objects.link(tmp)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg), depsgraph=dg)
    bpy.data.objects.remove(tmp, do_unlink=True)
    a = me.attributes.new("t", "FLOAT", "POINT"); a.data.foreach_set("value", [0.5] * len(me.vertices))
    me.materials.clear(); me.materials.append(mat)
    o = bpy.data.objects.new("texto", me); bpy.context.collection.objects.link(o)
    reto(o)
    H.por(o, loc=loc, rot=(90, 0, 0)); obs.append(o); return o


def plano(obs, contorno, mat, y=0.0, esp=0.02, t=None, nome="plano"):
    """Recorte chato virado para -Y: contorno = [(x, z)] no sentido que for."""
    bm = bmesh.new()
    vs = [bm.verts.new((x, y, z)) for x, z in contorno]
    f = bm.faces.new(vs)
    bmesh.ops.triangulate(bm, faces=[f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    zs = [z for _, z in contorno]; z0, z1 = min(zs), max(zs)
    tv = [t if t is not None else (z - z0) / max(1e-5, z1 - z0) for _, z in contorno]
    o = H._objeto(nome, bm, mat, tv)
    md = o.modifiers.new("esp", "SOLIDIFY"); md.thickness = esp; md.offset = 0; H.aplicar_mods(o)
    reto(o); obs.append(o); return o


MADEIRA = [(0, "#4a3020"), (0.5, "#6e4a2c"), (1, "#8e6540")]
MADEIRA_ESC = [(0, "#2e1d12"), (1, "#54361f")]
OURO = [(0, "#a07a2a"), (0.7, "#e0b84a"), (1, "#fff0a0")]
FERRO = [(0, "#26262b"), (1, "#5a5a62")]
PAPEL = [(0, "#d8ccb0"), (1, "#fbf4e2")]


# ------------------------------------------------------------------ casas

def lareira():
    """Lareira de pedra com boca em arco, viga de madeira e chaminé. A chama entra na Unity (y = -0.28, z = 0.35)."""
    H.limpar(); obs = []
    pedra = C.tijolo("Lar_Pedra", "#b3aca2", "#6f6860", "#3a3532", 2.2)
    escuro = H.material("Lar_Fuligem", [(0, "#120c09"), (0.7, "#1d1410"), (1, "#3a2a20")], 0.1)
    viga = C.tabuas("Lar_Viga", "#8a5f38", "#553620", 3.0)
    lenha = H.material("Lar_Lenha", [(0, "#3a2416"), (1, "#7a5230")], 0.25, escala=10)
    brasa = H.material("Lar_Brasa", [(0, "#ff7a1a"), (1, "#ffd060")], 0.2, escala=12)
    barro = H.material("Lar_Vaso", [(0, "#8a4a34"), (1, "#d0866a")], 0.1)
    vela = H.material("Lar_Vela", [(0, "#efe2c0"), (0.85, "#fff6dc"), (1, "#ffb340")], 0.05)
    # base, pernas e testa em arco
    cx(obs, (2.6, 1.0, 0.16), pedra, (0, -0.5, 0.08), chanfro=0.04)
    for x in (-0.98, 0.98):
        cx(obs, (0.56, 0.72, 1.5), pedra, (x, -0.36, 0.85), chanfro=0.05)
    for k in range(9):
        a = math.pi * k / 8
        cx(obs, (0.3, 0.7, 0.3), pedra, (math.cos(a) * 0.74, -0.36, 1.05 + math.sin(a) * 0.5), rot=(0, -math.degrees(a) + 90, 0), chanfro=0.04)
    cx(obs, (2.52, 0.72, 0.36), pedra, (0, -0.36, 1.68), chanfro=0.04)
    cx(obs, (1.6, 0.06, 1.6), escuro, (0, -0.03, 0.9), chanfro=0.0)       # fundo
    cx(obs, (1.5, 0.64, 0.05), escuro, (0, -0.34, 0.18), chanfro=0.0)     # chão da boca
    # consolo de madeira
    cx(obs, (2.9, 0.95, 0.16), viga, (0, -0.42, 1.94), chanfro=0.04)
    # chaminé que afina
    for i, (z, l, p) in enumerate(((2.2, 2.1, 0.62), (2.62, 1.86, 0.58), (3.04, 1.66, 0.54), (3.46, 1.5, 0.5), (3.88, 1.42, 0.48))):
        cx(obs, (l, p, 0.44), pedra, (0, -p / 2, z), chanfro=0.04)
    # lenha e brasas
    for x, y, r in ((-0.22, -0.3, 8), (0.2, -0.36, -10), (0.0, -0.3, 3)):
        o = H.tubo("tora", [(-0.42, 0, 0), (0.42, 0, 0)], [0.075, 0.085], lenha, lados=9)
        H.por(o, loc=(x * 0.4, y, 0.28 + (0.14 if x == 0.0 else 0)), rot=(0, 0, r * 3)); obs.append(o)
    rnd = random.Random(4)
    for _ in range(14):
        bl(obs, 0.05, brasa, (rnd.uniform(-0.45, 0.45), rnd.uniform(-0.5, -0.16), 0.22), sub=1)
    # enfeites no consolo
    tn(obs, [(0.0, 0), (0.09, 0), (0.15, 0.1), (0.13, 0.22), (0.07, 0.3), (0.1, 0.36), (0.0, 0.36)], barro, loc=(-1.0, -0.42, 2.02))
    for x, h in ((0.75, 0.24), (0.95, 0.16), (1.12, 0.2)):
        tn(obs, [(0.0, 0), (0.045, 0), (0.045, h), (0.012, h), (0.0, h + 0.07)], vela, loc=(x, -0.42, 2.02), lados=10)
    return entregar(obs, "Lareira", res=1024)


def cortina():
    """Par de cortinas abertas num varão (2,3 m de largura, 1,9 m de altura). Cor clara: a Unity tinge."""
    H.limpar(); obs = []
    pano = H.material("Cort_Pano", [(0, "#c9c2b4"), (0.12, "#f4efe4"), (1, "#e4ddd0")], 0.12, escala=5)
    fita = H.material("Cort_Fita", [(0, "#c8a24a"), (1, "#f0d070")], 0.1)
    vara = H.material("Cort_Vara", MADEIRA_ESC, 0.12)
    for lado in (-1, 1):
        linhas = []
        for i in range(17):
            v = i / 16                                      # 0 embaixo, 1 no varão
            z = 0.02 + 1.86 * v
            aperto = 1 - 0.52 * math.exp(-((v - 0.42) / 0.16) ** 2)   # presa pela fita no meio
            linha = []
            for j in range(33):
                s = j / 32
                x = lado * (1.12 - s * 0.66 * aperto)
                y = -0.10 - 0.045 * math.sin(s * math.pi * 9) * (0.6 + 0.4 * aperto)
                linha.append((x, y, z))
            linhas.append(linha)
        o = C._grade("pano", linhas, pano)
        md = o.modifiers.new("esp", "SOLIDIFY"); md.thickness = 0.018; H.aplicar_mods(o); obs.append(o)
        cx(obs, (0.4, 0.17, 0.07), fita, (lado * 0.95, -0.10, 0.82), chanfro=0.02)
    tb(obs, [(-1.24, -0.1, 1.9), (1.24, -0.1, 1.9)], 0.028, vara)
    for x in (-1.27, 1.27): bl(obs, 0.06, vara, (x, -0.1, 1.9))
    for k in range(9):
        for lado in (-1, 1):
            tn(obs, [(0.036, -0.008), (0.044, 0), (0.036, 0.008)], fita, loc=(lado * (1.1 - k * 0.08), -0.1, 1.89), rot=(0, 90, 0), lados=10)
    return entregar(obs, "Cortina", res=512)


def tapete_ret():
    """Tapete com barrado, losangos e franja (3,0 x 1,9 m). Cor clara: a Unity tinge."""
    H.limpar(); obs = []
    base = H.material("Tap_Base", [(0, "#d8d0c4"), (1, "#d8d0c4")], 0.2, escala=20)
    faixa = H.material("Tap_Faixa", [(0, "#8c8478"), (1, "#8c8478")], 0.15, escala=20)
    claro = H.material("Tap_Claro", [(0, "#fffaf0"), (1, "#fffaf0")], 0.1, escala=20)
    franja = H.material("Tap_Franja", [(0, "#efe6d2"), (1, "#fffaf0")], 0.1)
    cx(obs, (3.0, 1.9, 0.024), base, (0, 0, 0.012), chanfro=0.008)
    for (l, p, e, m) in ((2.8, 1.7, 0.030, faixa), (2.62, 1.52, 0.034, base), (2.5, 1.4, 0.037, claro), (2.42, 1.32, 0.040, base)):
        cx(obs, (l, p, e), m, (0, 0, e / 2), chanfro=0.004)
    for x in (-0.8, 0.0, 0.8):
        cx(obs, (0.62, 0.62, 0.044), faixa, (x, 0, 0.022), rot=(0, 0, 45), chanfro=0.004)
        cx(obs, (0.42, 0.42, 0.048), claro, (x, 0, 0.024), rot=(0, 0, 45), chanfro=0.004)
        cx(obs, (0.2, 0.2, 0.052), faixa, (x, 0, 0.026), rot=(0, 0, 45), chanfro=0.004)
    for lado in (-1, 1):
        for k in range(31):
            y = -0.92 + k * 1.84 / 30
            cx(obs, (0.16, 0.024, 0.014), franja, (lado * 1.57, y, 0.008), rot=(0, 0, (k % 3 - 1) * 7), chanfro=0.004)
    return entregar(obs, "Tapete", res=1024)


def tapete_redondo():
    H.limpar(); obs = []
    cores = ["#8c8478", "#fffaf0", "#c4bcae", "#fffaf0", "#8c8478", "#d8d0c4"]
    r = 1.35
    for i, c in enumerate(cores):
        m = H.material("TapR_%d" % i, [(0, c), (1, c)], 0.18, escala=18)
        e = 0.024 + i * 0.004
        tn(obs, [(0.0, 0), (r, 0), (r, e * 0.7), (r - 0.012, e), (0.0, e)], m, lados=44)
        r -= 0.22
    return entregar(obs, "TapeteRedondo", res=512)


def _moldura(obs, l, a, mat, prof=0.07, larg=0.1):
    for z in (larg / 2, a - larg / 2):
        cx(obs, (l, prof, larg), mat, (0, -prof / 2, z), chanfro=0.02)
    for x in (-l / 2 + larg / 2, l / 2 - larg / 2):
        cx(obs, (larg, prof, a), mat, (x, -prof / 2, a / 2), chanfro=0.02)


def quadro_montanha():
    H.limpar(); obs = []
    mold = H.material("QM_Moldura", OURO, 0.15)
    ceu = H.material("QM_Ceu", [(0, "#ffd9a0"), (0.5, "#f7a98a"), (1, "#6f8fd0")], 0.12, escala=5)
    longe = H.material("QM_Longe", [(0, "#8d86b8"), (1, "#c8c0e4")], 0.15)
    perto = H.material("QM_Perto", [(0, "#3f6a4a"), (1, "#7fae5e")], 0.2)
    lago = H.material("QM_Lago", [(0, "#5fa8c8"), (1, "#c8ecf4")], 0.15)
    sol = H.material("QM_Sol", [(0, "#ffe38a"), (1, "#fff6cc")], 0.02)
    _moldura(obs, 1.5, 1.05, mold)
    cx(obs, (1.36, 0.02, 0.9), ceu, (0, -0.012, 0.525), chanfro=0)
    disco(obs, 0.13, 0.012, sol, (0.3, -0.022, 0.68))
    plano(obs, [(-0.68, 0.3), (-0.45, 0.62), (-0.28, 0.5), (-0.05, 0.78), (0.2, 0.5), (0.4, 0.6), (0.68, 0.36), (0.68, 0.2), (-0.68, 0.2)], longe, y=-0.034, esp=0.012)
    plano(obs, [(-0.68, 0.26), (0.68, 0.26), (0.68, 0.08), (-0.68, 0.08)], lago, y=-0.042, esp=0.01)
    plano(obs, [(-0.68, 0.34), (-0.5, 0.36), (-0.3, 0.27), (-0.1, 0.2), (0.15, 0.14), (0.68, 0.18), (0.68, 0.08), (-0.68, 0.08)], perto, y=-0.052, esp=0.012)
    return entregar(obs, "QuadroMontanha", res=512)


def quadro_porco():
    """Retrato oficial do porco (o que nunca foi pego), com moldura de gente importante."""
    H.limpar(); obs = []
    mold = H.material("QP_Moldura", OURO, 0.15)
    fundo = H.material("QP_Fundo", [(0, "#2f4a3c"), (1, "#5f8a6a")], 0.2, escala=5)
    rosa = H.material("QP_Rosa", [(0, "#d98a8c"), (0.5, "#f3b0ae"), (1, "#ffd2cc")], 0.08)
    foc = H.material("QP_Focinho", [(0, "#c9686c"), (1, "#ee9a9a")], 0.05)
    preto = H.material("QP_Preto", [(0, "#1a1414"), (1, "#33262a")], 0.02)
    branco = H.material("QP_Branco", [(0, "#ffffff"), (1, "#ffffff")], 0.0)
    gola = H.material("QP_Gola", [(0, "#e8e2d4"), (1, "#ffffff")], 0.05)
    casaca = H.material("QP_Casaca", [(0, "#5a1f2c"), (1, "#a03648")], 0.12)
    _moldura(obs, 1.0, 1.25, mold, prof=0.09, larg=0.11)
    cx(obs, (0.84, 0.02, 1.08), fundo, (0, -0.012, 0.625), chanfro=0)
    plano(obs, [(-0.4, 0.1), (0.4, 0.1), (0.36, 0.3), (0.2, 0.42), (-0.2, 0.42), (-0.36, 0.3)], casaca, y=-0.035, esp=0.025)
    for k in range(7):
        disco(obs, 0.055, 0.02, gola, (-0.21 + k * 0.07, -0.05, 0.42 - 0.02 * math.sin(k / 6 * math.pi)), lados=12)
    bl(obs, 0.25, rosa, (0, -0.045, 0.68), esc=(1, 0.18, 0.94), sub=3)
    for x in (-0.17, 0.17):
        plano(obs, [(x - 0.075, 0.83), (x + 0.075, 0.83), (x * 1.35, 0.99)], rosa, y=-0.05, esp=0.03)
        bl(obs, 0.032, branco, (x * 0.55, -0.095, 0.74), esc=(1, 0.4, 1.2)); bl(obs, 0.018, preto, (x * 0.55, -0.108, 0.738), esc=(1, 0.4, 1.2))
    bl(obs, 0.1, foc, (0, -0.095, 0.62), esc=(1.15, 0.35, 0.8), sub=3)
    for x in (-0.035, 0.035): bl(obs, 0.018, preto, (x, -0.13, 0.62), esc=(0.8, 0.4, 1.2))
    # monóculo e a plaquinha
    tn(obs, [(0.052, -0.005), (0.06, 0), (0.052, 0.005)], mold, loc=(0.094, -0.12, 0.74), rot=(90, 0, 0), lados=20)
    cx(obs, (0.4, 0.03, 0.07), mold, (0, -0.1, 0.055), chanfro=0.01)
    return entregar(obs, "QuadroPorco", res=512)


def fogao():
    """Fogão a lenha com chapa, panelas e forno."""
    H.limpar(); obs = []
    tij = C.tijolo("Fog_Tijolo", "#c98a6a", "#8f5440", "#5a4438", 3.0)
    ferro = H.material("Fog_Ferro", FERRO, 0.12)
    fogo = H.material("Fog_Fogo", [(0, "#ff5a10"), (1, "#ffd050")], 0.2, escala=9)
    cobre = H.material("Fog_Cobre", [(0, "#7a3f22"), (0.6, "#c8703c"), (1, "#f0b080")], 0.12)
    sopa = H.material("Fog_Sopa", [(0, "#d88a3a"), (1, "#f2b45a")], 0.2, escala=14)
    cx(obs, (1.8, 0.8, 0.9), tij, (0, -0.4, 0.45), chanfro=0.04)
    cx(obs, (1.92, 0.9, 0.07), ferro, (0, -0.42, 0.935), chanfro=0.02)
    cx(obs, (0.62, 0.05, 0.42), ferro, (-0.42, -0.81, 0.45), chanfro=0.03)
    cx(obs, (0.46, 0.04, 0.24), fogo, (-0.42, -0.835, 0.42), chanfro=0.02)
    for x in (-0.56, -0.42, -0.28): cx(obs, (0.03, 0.03, 0.3), ferro, (x, -0.86, 0.43), chanfro=0.005)
    cx(obs, (0.66, 0.05, 0.5), ferro, (0.45, -0.81, 0.45), chanfro=0.04)
    tb(obs, [(0.22, -0.87, 0.6), (0.68, -0.87, 0.6)], 0.022, cobre)
    # chaminé e panelas
    tb(obs, [(0.68, -0.18, 0.95), (0.68, -0.18, 2.4), (0.68, -0.1, 3.6)], 0.11, ferro, lados=12)
    tn(obs, [(0.0, 0), (0.24, 0), (0.29, 0.08), (0.29, 0.3), (0.31, 0.32), (0.27, 0.32), (0.27, 0.27), (0.0, 0.27)], cobre, loc=(-0.45, -0.42, 0.97), lados=20)
    disco(obs, 0.265, 0.01, sopa, (-0.45, -0.42, 1.235), rot=(0, 0, 0))
    tn(obs, [(0.0, 0), (0.17, 0), (0.2, 0.05), (0.2, 0.2), (0.0, 0.2)], ferro, loc=(0.18, -0.45, 0.97), lados=18)
    tn(obs, [(0.0, 0), (0.21, 0), (0.2, 0.04), (0.05, 0.08), (0.03, 0.12), (0.0, 0.12)], ferro, loc=(0.18, -0.45, 1.17), lados=18)
    tb(obs, [(-0.3, -0.55, 1.15), (-0.12, -0.72, 1.52)], 0.018, cobre)
    return entregar(obs, "Fogao", res=1024)


def pilha_lenha():
    H.limpar(); obs = []
    casca = H.material("PL_Casca", [(0, "#4a3020"), (1, "#7a5638")], 0.3, escala=10)
    corte = H.material("PL_Corte", [(0, "#c89a62"), (1, "#ecc890")], 0.2, escala=12)
    rnd = random.Random(2)
    n = 5
    for fila in range(5):
        for k in range(n):
            x = (k - (n - 1) / 2) * 0.21 + (0.1 if fila % 2 else 0)
            z = 0.1 + fila * 0.18
            r = rnd.uniform(0.085, 0.1)
            L = rnd.uniform(0.27, 0.31)
            tb(obs, [(x, -0.33 - L, z), (x, -0.33 + L, z)], r, casca, lados=9)
            disco(obs, r * 0.86, 0.01, corte, (x, -0.33 - L - 0.002, z), lados=9)
        if fila % 2: n -= 1
    return entregar(obs, "PilhaLenha", res=512)


def vaso_planta():
    H.limpar(); obs = []
    barro = H.material("VP_Barro", [(0, "#8a4a34"), (0.75, "#c4785a"), (1, "#e09a78")], 0.12)
    terra = H.material("VP_Terra", [(0, "#3a2618"), (1, "#5a3c26")], 0.3, escala=16)
    folha = H.material("VP_Folha", [(0, "#2f5a34"), (0.6, "#5a9a4a"), (1, "#a8d070")], 0.12)
    tn(obs, [(0.0, 0), (0.2, 0), (0.28, 0.32), (0.32, 0.34), (0.32, 0.42), (0.27, 0.42), (0.25, 0.36), (0.0, 0.36)], barro, lados=20)
    disco(obs, 0.25, 0.01, terra, (0, 0, 0.36), rot=(0, 0, 0))
    rnd = random.Random(8)
    for k in range(13):
        a = k * 137.5
        f = H.lamina("folha", rnd.uniform(0.6, 1.0), 0.13, folha, lambda u: math.sin(math.pi * min(1, u * 0.95 + 0.05)) ** 0.7, curva=rnd.uniform(0.35, 0.8), dobra=0.25, seg=10, cols=4)
        H.por(f, loc=(0, 0, 0.36), rot=(rnd.uniform(-22, -4), 0, a)); obs.append(f)
    return entregar(obs, "VasoPlanta", res=512)


def rede_pesca():
    """Rede na parede com peixes, boias e um remo."""
    H.limpar(); obs = []
    corda = H.material("RP_Corda", [(0, "#a08a5e"), (1, "#d8c48e")], 0.15)
    peixe = H.material("RP_Peixe", [(0, "#dfe8ee"), (0.5, "#7fa6bf"), (1, "#3f6a8a")], 0.1)
    boia = H.material("RP_Boia", [(0, "#c8342e"), (0.45, "#c8342e"), (0.5, "#fff6e8"), (1, "#fff6e8")], 0.05)
    pau = H.material("RP_Pau", MADEIRA, 0.15)
    olho = H.material("RP_Olho", [(0, "#15181c"), (1, "#15181c")], 0)
    tb(obs, [(-1.1, -0.08, 1.7), (1.1, -0.08, 1.7)], 0.035, pau)
    def P(u, v):          # u,v em 0..1: rede com barriga
        return (-1.0 + 2.0 * u, -0.07 - 0.05 * math.sin(math.pi * u), 1.7 - 1.35 * v * (0.72 + 0.28 * math.sin(math.pi * u)))
    for k in range(-6, 13):
        for s in (1, -1):
            pts = []
            for i in range(13):
                v = i / 12; u = k / 12 * 1.0 + (v * 0.62 if s > 0 else 0.62 - v * 0.62)
                if 0 <= u <= 1: pts.append(P(u, v))
            if len(pts) > 2: tb(obs, pts, 0.008, corda, lados=4)
    for (x, z, r, e) in ((-0.45, 0.95, 25, 1.0), (0.35, 1.15, -30, 0.85), (0.1, 0.62, 10, 1.15)):
        o = H.bola("corpo", 0.17 * e, peixe, sub=2); H.por(o, esc=(1.6, 0.4, 0.72))
        cauda = H.caixa("cauda", (0.13 * e, 0.03, 0.2 * e), peixe, chanfro=0.02); H.por(cauda, loc=(-0.31 * e, 0, 0), rot=(0, 25, 0))
        ol = H.bola("olho", 0.02 * e, olho, sub=1); H.por(ol, loc=(0.18 * e, -0.055, 0.035))
        for q in (o, cauda, ol): H.por(q, loc=(x, -0.17, z), rot=(0, r, 0)); obs.append(q)
    for x, z in ((-0.85, 1.05), (0.82, 0.85), (-0.1, 1.42)): bl(obs, 0.09, boia, (x, -0.16, z))
    tb(obs, [(1.28, -0.1, 0.05), (1.28, -0.1, 1.55)], 0.03, pau)
    cx(obs, (0.2, 0.04, 0.55), pau, (1.28, -0.1, 1.75), chanfro=0.02)
    return entregar(obs, "RedePesca", res=512)


# ------------------------------------------------------------------ loja

def estante_loja():
    """Estante cheia: potes, pães, tecidos, poções e queijo."""
    H.limpar(); obs = []
    mad = C.tabuas("EL_Madeira", "#a87a48", "#6a4628", 2.4)
    vidro = [H.material("EL_Pote%d" % i, [(0, a), (1, b)], 0.1) for i, (a, b) in enumerate((("#8a2f3a", "#e07a80"), ("#2f5a8a", "#8abce8"), ("#4a7a3a", "#a8d880"), ("#8a6a1f", "#f0cc6a")))]
    tampa = H.material("EL_Tampa", [(0, "#c8a878"), (1, "#f0d8a8")], 0.1)
    pao = H.material("EL_Pao", [(0, "#a8642a"), (1, "#f0b868")], 0.15, escala=9)
    queijo = H.material("EL_Queijo", [(0, "#e0a83a"), (1, "#ffe08a")], 0.1)
    panos = [H.material("EL_Pano%d" % i, [(0, a), (1, b)], 0.1) for i, (a, b) in enumerate((("#7a2f4a", "#c05a7a"), ("#2f4a7a", "#6a90d0"), ("#c8a050", "#f0d898")))]
    L, P, Ht = 2.6, 0.5, 2.5
    for x in (-L / 2, L / 2): cx(obs, (0.09, P, Ht), mad, (x, -P / 2, Ht / 2), chanfro=0.02)
    cx(obs, (L, 0.04, Ht), mad, (0, -0.02, Ht / 2), chanfro=0)
    alturas = (0.12, 0.72, 1.32, 1.92, Ht)
    for z in alturas: cx(obs, (L + 0.05, P, 0.06), mad, (0, -P / 2, z), chanfro=0.015)
    rnd = random.Random(6)
    def pote(x, z, e, m):
        tn(obs, [(0.0, 0), (0.09 * e, 0), (0.12 * e, 0.06 * e), (0.12 * e, 0.24 * e), (0.075 * e, 0.3 * e), (0.0, 0.3 * e)], m, loc=(x, -0.27, z), lados=14)
        tn(obs, [(0.0, 0), (0.085 * e, 0), (0.085 * e, 0.05 * e), (0.0, 0.07 * e)], tampa, loc=(x, -0.27, z + 0.3 * e), lados=12)
    for i in range(8): pote(-1.12 + i * 0.32, 1.95, rnd.uniform(0.85, 1.15), vidro[i % 4])
    for i in range(5): pote(-1.12 + i * 0.27, 1.35, rnd.uniform(0.9, 1.25), vidro[(i + 2) % 4])
    for i in range(4):
        bl(obs, 0.14, pao, (0.42 + i * 0.25, -0.27, 1.45), esc=(0.8, 1.3, 0.7))
    for i in range(3):
        for k in range(3 - i % 2):
            tb(obs, [(-1.05 + i * 0.36, -0.46, 0.86 + k * 0.15), (-1.05 + i * 0.36, -0.06, 0.86 + k * 0.15)], 0.075, panos[(i + k) % 3], lados=12)
    tn(obs, [(0.0, 0), (0.2, 0), (0.2, 0.15), (0.0, 0.15)], queijo, loc=(0.35, -0.26, 0.75), lados=20)
    tn(obs, [(0.0, 0), (0.17, 0), (0.17, 0.13), (0.0, 0.13)], queijo, loc=(0.35, -0.26, 0.9), lados=20)
    pote(0.8, 0.75, 1.3, vidro[1]); pote(1.1, 0.75, 1.1, vidro[3])
    for i in range(3): cx(obs, (0.62, 0.38, 0.4), tampa, (-0.86 + i * 0.86, -0.27, 0.36), chanfro=0.03)
    return entregar(obs, "EstanteLoja", res=1024)


def balcao(nome="Balcao", papelada=False):
    """Balcão de madeira (3 m) com painéis e tampo; na loja leva balança e pano, no cartório vira guichê."""
    H.limpar(); obs = []
    mad = C.tabuas(nome + "_Mad", "#9a6a3c", "#5e3c22", 2.0)
    tampo = H.material(nome + "_Tampo", [(0, "#4a2e1a"), (1, "#7c5230")], 0.18, escala=8)
    friso = H.material(nome + "_Friso", MADEIRA_ESC, 0.12)
    ouro = H.material(nome + "_Latao", OURO, 0.1)
    cx(obs, (3.0, 0.7, 0.98), mad, (0, -0.35, 0.49), chanfro=0.03)
    cx(obs, (3.12, 0.86, 0.08), tampo, (0, -0.37, 1.02), chanfro=0.03)
    cx(obs, (3.06, 0.78, 0.1), friso, (0, -0.37, 0.05), chanfro=0.02)
    for x in (-1.0, 0.0, 1.0):
        _painel(obs, x, 0.82, 0.62, friso)
    if not papelada:
        pano = H.material(nome + "_Pano", [(0, "#8a2f3a"), (1, "#d0606a")], 0.12)
        cx(obs, (0.7, 0.9, 0.02), pano, (-0.8, -0.38, 1.07), chanfro=0.005)
        cx(obs, (0.7, 0.02, 0.35), pano, (-0.8, -0.815, 0.9), chanfro=0.005)
        # balança de dois pratos
        tn(obs, [(0.0, 0), (0.14, 0), (0.12, 0.04), (0.03, 0.06), (0.025, 0.5), (0.0, 0.52)], ouro, loc=(0.75, -0.36, 1.06), lados=14)
        tb(obs, [(0.45, -0.36, 1.52), (0.75, -0.36, 1.56), (1.05, -0.36, 1.52)], 0.015, ouro, lados=6)
        for x in (0.45, 1.05):
            tn(obs, [(0.0, 0), (0.08, 0.005), (0.13, 0.04), (0.12, 0.045), (0.0, 0.02)], ouro, loc=(x, -0.36, 1.26), lados=16)
            for d in (-0.1, 0.1): tb(obs, [(x, -0.36, 1.52), (x + d, -0.36, 1.3)], 0.004, ouro, lados=4)
    return entregar(obs, nome, res=1024)


def _painel(obs, x, l, a, mat):
    """Moldura em relevo na frente do balcão."""
    z = 0.5; y = -0.715
    for dz in (-a / 2, a / 2): cx(obs, (l, 0.035, 0.05), mat, (x, y, z + dz), chanfro=0.01)
    for dx in (-l / 2, l / 2): cx(obs, (0.05, 0.035, a), mat, (x + dx, y, z), chanfro=0.01)


# ------------------------------------------------------------------ cartório

def guiche():
    """Guichê do cartório: balcão com armação, grade, plaquinha 'VOLTO JÁ' e carimbo."""
    H.limpar(); obs = []
    mad = C.tabuas("Gu_Mad", "#9a6a3c", "#5e3c22", 2.0)
    friso = H.material("Gu_Friso", MADEIRA_ESC, 0.12)
    tampo = H.material("Gu_Tampo", [(0, "#4a2e1a"), (1, "#7c5230")], 0.18, escala=8)
    ouro = H.material("Gu_Latao", OURO, 0.1)
    papel = H.material("Gu_Papel", PAPEL, 0.06)
    letra = H.material("Gu_Letra", [(0, "#3a2418"), (1, "#3a2418")], 0)
    placa = H.material("Gu_Placa", [(0, "#234a3a"), (1, "#3a7058")], 0.08)
    clara = H.material("Gu_Clara", [(0, "#fff4d0"), (1, "#fff4d0")], 0)
    verm = H.material("Gu_Carimbo", [(0, "#7a1a20"), (1, "#c8404a")], 0.08)
    cx(obs, (3.0, 0.8, 0.98), mad, (0, -0.4, 0.49), chanfro=0.03)
    cx(obs, (3.1, 0.98, 0.08), tampo, (0, -0.42, 1.02), chanfro=0.03)
    cx(obs, (3.06, 0.86, 0.1), friso, (0, -0.42, 0.05), chanfro=0.02)
    for x in (-1.0, 0.0, 1.0):
        z = 0.5
        for dz in (-0.31, 0.31): cx(obs, (0.82, 0.035, 0.05), friso, (x, -0.815, z + dz), chanfro=0.01)
        for dx in (-0.41, 0.41): cx(obs, (0.05, 0.035, 0.62), friso, (x + dx, -0.815, z), chanfro=0.01)
    # armação e grade de latão
    for x in (-1.45, 0.0, 1.45): cx(obs, (0.12, 0.14, 1.5), mad, (x, -0.4, 1.8), chanfro=0.02)
    cx(obs, (3.1, 0.2, 0.42), mad, (0, -0.4, 2.62), chanfro=0.03)
    cx(obs, (3.2, 0.28, 0.08), friso, (0, -0.4, 2.86), chanfro=0.02)
    for m in (-0.725, 0.725):
        for k in range(8):
            x = m - 0.56 + k * 0.16
            zb = 1.42 if 2 <= k <= 5 else 1.06
            tb(obs, [(x, -0.4, zb), (x, -0.4, 2.42)], 0.012, ouro, lados=6)
        tb(obs, [(m - 0.27, -0.4, 1.42), (m + 0.27, -0.4, 1.42)], 0.016, ouro, lados=6)
        tb(obs, [(m - 0.64, -0.4, 1.95), (m + 0.64, -0.4, 1.95)], 0.012, ouro, lados=6)
    texto(obs, "GUICHÊ 1", 0.22, clara, (-0.725, -0.51, 2.62)); texto(obs, "GUICHÊ 2", 0.22, clara, (0.725, -0.51, 2.62))
    # plaquinha VOLTO JÁ no guichê 2
    cx(obs, (0.52, 0.03, 0.24), placa, (0.725, -0.46, 1.62), rot=(0, 4, 0), chanfro=0.02)
    texto(obs, "VOLTO JÁ", 0.1, clara, (0.725, -0.485, 1.62))
    # papelada, carimbo e tinteiro no tampo
    rnd = random.Random(3)
    for i in range(7): cx(obs, (0.3, 0.22, 0.012), papel, (-1.15, -0.62, 1.068 + i * 0.013), rot=(0, 0, rnd.uniform(-9, 9)), chanfro=0.002)
    for i in range(12): cx(obs, (0.3, 0.22, 0.014), papel, (1.2, -0.6, 1.068 + i * 0.015), rot=(0, 0, rnd.uniform(-7, 7)), chanfro=0.002)
    tn(obs, [(0.0, 0), (0.06, 0), (0.06, 0.03), (0.02, 0.05), (0.018, 0.11), (0.035, 0.14), (0.0, 0.17)], verm, loc=(-0.62, -0.68, 1.06), lados=12)
    tn(obs, [(0.0, 0), (0.05, 0), (0.055, 0.05), (0.03, 0.08), (0.0, 0.08)], letra, loc=(-0.45, -0.7, 1.06), lados=12)
    tb(obs, [(-0.45, -0.7, 1.12), (-0.38, -0.66, 1.38)], [0.006, 0.02], papel, lados=5)
    return entregar(obs, "Guiche", res=1024)


def placa_senha():
    """Placa de senha pendurada por correntes: SENHA ATUAL 0003 / SUA SENHA 4872."""
    H.limpar(); obs = []
    mad = C.tabuas("PS_Mad", "#8a5f38", "#553620", 2.6)
    fundo = H.material("PS_Fundo", [(0, "#1f2f28"), (1, "#2f4a3e")], 0.08)
    ferro = H.material("PS_Ferro", FERRO, 0.1)
    ouro = H.material("PS_Ouro", OURO, 0.1)
    clara = H.material("PS_Clara", [(0, "#fff4d0"), (1, "#fff4d0")], 0)
    verm = H.material("PS_Verm", [(0, "#ff6a50"), (1, "#ff6a50")], 0)
    cx(obs, (2.0, 0.1, 1.1), mad, (0, 0, 0.55), chanfro=0.04)
    for y in (-0.055, 0.055): cx(obs, (1.84, 0.02, 0.94), fundo, (0, y, 0.55), chanfro=0.01)
    for (s, z, t, m) in (("SENHA ATUAL", 0.9, 0.13, clara), ("0003", 0.68, 0.27, verm), ("SUA SENHA", 0.41, 0.13, clara), ("4872", 0.19, 0.27, ouro)):
        texto(obs, s, t, m, (0, -0.075, z))
    for x in (-0.85, 0.85):
        for k in range(6):
            tn(obs, [(0.03, -0.01), (0.042, 0), (0.03, 0.01)], ferro, loc=(x, 0, 1.14 + k * 0.07), rot=(90, 0, 90 if k % 2 else 0), lados=10)
    return entregar(obs, "PlacaSenha", res=1024)


def pilha_papeis():
    """Torre torta de formulários amarrados com fita."""
    H.limpar(); obs = []
    papel = H.material("PP_Papel", [(0, "#cfc2a4"), (0.5, "#f4ecd8"), (1, "#fffaf0")], 0.12, escala=20)
    capa = [H.material("PP_Capa%d" % i, [(0, a), (1, b)], 0.1) for i, (a, b) in enumerate((("#6a3a2a", "#a86a4a"), ("#2f4a6a", "#5f86b0"), ("#4a5a34", "#84986a")))]
    fita = H.material("PP_Fita", [(0, "#8a1f28"), (1, "#d04a54")], 0.08)
    rnd = random.Random(12)
    z = 0; x = y = 0
    for i in range(11):
        h = rnd.uniform(0.1, 0.19); l = rnd.uniform(0.44, 0.56); p = rnd.uniform(0.32, 0.4); g = rnd.uniform(-16, 16)
        x += rnd.uniform(-0.035, 0.035); y += rnd.uniform(-0.03, 0.03)
        cx(obs, (l - 0.02, p - 0.02, h), papel, (x, y, z + h / 2), rot=(0, 0, g), chanfro=0.006)
        for dz in (0.006, h - 0.006): cx(obs, (l, p, 0.012), capa[i % 3], (x, y, z + dz), rot=(0, 0, g), chanfro=0.004)
        if i % 2 == 0:
            cx(obs, (0.05, p + 0.012, h + 0.012), fita, (x, y, z + h / 2), rot=(0, 0, g), chanfro=0.004)
        z += h
    # folhas soltas no chão
    for k in range(7):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0.35, 0.65)
        cx(obs, (0.24, 0.17, 0.006), papel, (math.cos(a) * d, math.sin(a) * d, 0.006 + k * 0.002), rot=(0, 0, rnd.uniform(0, 180)), chanfro=0.001)
    return entregar(obs, "PilhaPapeis", res=512)


def quadro_avisos():
    H.limpar(); obs = []
    mad = H.material("QA_Mad", MADEIRA, 0.15)
    cort = H.material("QA_Cortica", [(0, "#a87a4a"), (1, "#d8ac74")], 0.35, escala=22)
    papel = H.material("QA_Papel", PAPEL, 0.08)
    amar = H.material("QA_Amarelo", [(0, "#e8cc6a"), (1, "#fff0a8")], 0.05)
    letra = H.material("QA_Letra", [(0, "#4a342a"), (1, "#4a342a")], 0)
    verm = H.material("QA_Verm", [(0, "#a02830"), (1, "#e0505a")], 0.05)
    _moldura(obs, 2.2, 1.35, mad, prof=0.09, larg=0.1)
    cx(obs, (2.04, 0.03, 1.19), cort, (0, -0.02, 0.675), chanfro=0)
    folhas = ((-0.7, 0.72, 0.5, 0.72, -4, papel), (-0.12, 0.8, 0.42, 0.55, 5, amar), (0.42, 0.68, 0.46, 0.66, -3, papel), (0.86, 0.86, 0.3, 0.4, 7, papel), (-0.1, 0.32, 0.36, 0.28, -8, papel), (0.86, 0.36, 0.32, 0.34, 4, amar))
    for i, (x, z, l, a, r, m) in enumerate(folhas):
        cx(obs, (l, 0.012, a), m, (x, -0.045 - i * 0.001, z), rot=(0, r, 0), chanfro=0.002)
        for k in range(int(a / 0.085) - 1):
            cx(obs, (l * (0.72 if k % 3 else 0.5), 0.006, 0.018), letra, (x - (0 if k % 3 else l * 0.1), -0.055 - i * 0.001, z + a / 2 - 0.12 - k * 0.075), chanfro=0)
        bl(obs, 0.022, verm, (x, -0.06, z + a / 2 - 0.035), sub=1)
    texto(obs, "EDITAL", 0.1, verm, (-0.7, -0.06, 1.0), extrude=0.004)
    return entregar(obs, "QuadroAvisos", res=1024)


def relogio():
    """Relógio de parede de pêndulo, parado às 11h58 (falta sempre pouco para o almoço)."""
    H.limpar(); obs = []
    mad = H.material("RL_Mad", MADEIRA, 0.15)
    cara = H.material("RL_Cara", [(0, "#efe4c8"), (1, "#fffaf0")], 0.05)
    preto = H.material("RL_Preto", [(0, "#1a1414"), (1, "#1a1414")], 0)
    ouro = H.material("RL_Ouro", OURO, 0.1)
    escuro = H.material("RL_Escuro", [(0, "#1a100a"), (1, "#33200f")], 0.08)
    cx(obs, (0.62, 0.2, 1.3), mad, (0, -0.1, 0.65), chanfro=0.03)
    plano(obs, [(-0.36, 1.28), (0.36, 1.28), (0.0, 1.58)], mad, y=-0.1, esp=0.2)
    disco(obs, 0.25, 0.03, ouro, (0, -0.2, 0.98)); disco(obs, 0.225, 0.012, cara, (0, -0.232, 0.98))
    for k in range(12):
        a = 2 * math.pi * k / 12
        cx(obs, (0.012, 0.006, 0.04 if k % 3 else 0.06), preto, (math.sin(a) * 0.185, -0.247, 0.98 + math.cos(a) * 0.185), rot=(0, math.degrees(a), 0), chanfro=0)
    for (g, c, l) in ((-1, 0.11, 0.022), (-12, 0.165, 0.014)):
        a = math.radians(g)
        cx(obs, (l, 0.008, c), preto, (math.sin(a) * c / 2, -0.254, 0.98 + math.cos(a) * c / 2), rot=(0, g, 0), chanfro=0)
    cx(obs, (0.38, 0.02, 0.52), escuro, (0, -0.2, 0.34), chanfro=0.02)
    tb(obs, [(0, -0.215, 0.58), (0.03, -0.215, 0.24)], 0.008, ouro, lados=5); disco(obs, 0.075, 0.02, ouro, (0.032, -0.21, 0.2))
    return entregar(obs, "Relogio", res=512)


def mesa_escriba():
    """Mesa de escriturário: gavetas, livro aberto, tinteiro, pilhas e vela."""
    H.limpar(); obs = []
    mad = C.tabuas("ME_Mad", "#a07044", "#643f24", 2.2)
    esc = H.material("ME_Esc", MADEIRA_ESC, 0.12)
    papel = H.material("ME_Papel", PAPEL, 0.08)
    capa = H.material("ME_Capa", [(0, "#5a2a20"), (1, "#8f4a38")], 0.1)
    letra = H.material("ME_Letra", [(0, "#5a463a"), (1, "#5a463a")], 0)
    ouro = H.material("ME_Ouro", OURO, 0.1)
    cera = H.material("ME_Cera", [(0, "#efe2c0"), (0.8, "#fff6dc"), (1, "#ffb340")], 0.05)
    cx(obs, (1.9, 0.9, 0.07), mad, (0, 0, 0.8), chanfro=0.02)
    for x in (-0.66, 0.66):
        cx(obs, (0.46, 0.78, 0.74), mad, (x, 0, 0.4), chanfro=0.02)
        for z in (0.2, 0.42, 0.64):
            cx(obs, (0.38, 0.03, 0.17), esc, (x, 0.395, z), chanfro=0.01); bl(obs, 0.022, ouro, (x, 0.42, z), sub=1)
    cx(obs, (0.9, 0.04, 0.5), mad, (0, -0.33, 0.52), chanfro=0.01)
    # livro aberto (virado para quem senta, em +Y)
    for s in (-1, 1):
        cx(obs, (0.25, 0.34, 0.03), capa, (s * 0.13, 0.12, 0.85), chanfro=0.006)
        cx(obs, (0.235, 0.32, 0.03), papel, (s * 0.122, 0.12, 0.872), rot=(0, s * 4, 0), chanfro=0.006)
        for k in range(7): cx(obs, (0.17, 0.01, 0.002), letra, (s * 0.122, 0.0 + k * 0.04, 0.892), rot=(0, s * 4, 0), chanfro=0)
    rnd = random.Random(5)
    for i in range(22): cx(obs, (0.28, 0.2, 0.011), papel, (0.68, 0.05, 0.84 + i * 0.012), rot=(0, 0, rnd.uniform(-10, 10)), chanfro=0.002)
    for i in range(12): cx(obs, (0.28, 0.2, 0.011), papel, (-0.7, -0.12, 0.84 + i * 0.012), rot=(0, 0, rnd.uniform(-10, 10)), chanfro=0.002)
    tn(obs, [(0.0, 0), (0.05, 0), (0.055, 0.05), (0.03, 0.08), (0.0, 0.08)], letra, loc=(0.36, 0.2, 0.835), lados=12)
    tb(obs, [(0.36, 0.2, 0.9), (0.44, 0.14, 1.16)], [0.006, 0.022], papel, lados=5)
    tn(obs, [(0.0, 0), (0.1, 0), (0.11, 0.02), (0.03, 0.03), (0.03, 0.06), (0.0, 0.06)], ouro, loc=(-0.72, 0.25, 0.835), lados=14)
    tn(obs, [(0.0, 0), (0.03, 0), (0.03, 0.17), (0.008, 0.17), (0.0, 0.22)], cera, loc=(-0.72, 0.25, 0.88), lados=10)
    return entregar(obs, "MesaEscriba", res=1024)


# ------------------------------------------------------------------ palácio

def coluna_palacio():
    """Coluna canelada de mármore com base e capitel dourados (7 m)."""
    H.limpar(); obs = []
    marm = H.material("CP_Marmore", [(0, "#b8aec4"), (0.4, "#e8e2f0"), (1, "#fbf8ff")], 0.22, escala=2.5)
    ouro = H.material("CP_Ouro", OURO, 0.12)
    cx(obs, (1.7, 1.7, 0.3), marm, (0, 0, 0.15), chanfro=0.05)
    tn(obs, [(0.0, 0), (0.78, 0), (0.82, 0.1), (0.7, 0.22), (0.74, 0.3), (0.62, 0.4), (0.0, 0.4)], ouro, loc=(0, 0, 0.3), lados=28)
    bm = bmesh.new(); tv = []; rings = []
    lados, an = 48, 10
    for i in range(an + 1):
        z = 0.68 + 5.35 * i / an; ring = []
        for k in range(lados):
            a = 2 * math.pi * k / lados
            r = 0.58 * (1 - 0.1 * i / an) * (1 - 0.055 * (0.5 + 0.5 * math.cos(a * 16)))
            ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z))); tv.append(i / an)
        rings.append(ring)
    for i in range(an):
        for k in range(lados): bm.faces.new((rings[i][k], rings[i][(k + 1) % lados], rings[i + 1][(k + 1) % lados], rings[i + 1][k]))
    obs.append(H._objeto("fuste", bm, marm, tv))
    tn(obs, [(0.5, 0), (0.6, 0.06), (0.54, 0.14), (0.62, 0.3), (0.82, 0.5), (0.86, 0.6), (0.0, 0.6)], ouro, loc=(0, 0, 6.0), lados=28)
    for k in range(8):
        f = H.lamina("folha", 0.52, 0.17, ouro, lambda u: math.sin(math.pi * min(1, 0.25 + u * 0.75)), curva=0.55, dobra=0.2, seg=8, cols=4, esp=0.02)
        H.por(f, loc=(0, -0.55, 6.04)); H.por(f, rot=(0, 0, k * 45)); obs.append(f)
    cx(obs, (1.75, 1.75, 0.36), marm, (0, 0, 6.8), chanfro=0.05)
    return entregar(obs, "ColunaPalacio", res=1024)


def vitral():
    """Vitral em arco do palácio (2,4 x 4,6 m): bilhete dourado, estrela e raios."""
    H.limpar(); obs = []
    pedra = H.material("VT_Pedra", [(0, "#8d84a0"), (1, "#d8d0e6")], 0.2, escala=4)
    chumbo = H.material("VT_Chumbo", [(0, "#241f2c"), (1, "#3a3346")], 0.05)
    cores = [("#1f4fc0", "#5a8cf0"), ("#c8305a", "#f0708c"), ("#e0a010", "#ffd860"), ("#1f8a5c", "#5cc894"), ("#6a34b8", "#a878e8"), ("#e0641c", "#ffa060"), ("#2a94dc", "#84ccf8")]
    mats = [H.material("VT_Vidro%d" % i, [(0, a), (1, b)], 0.15, escala=3) for i, (a, b) in enumerate(cores)]
    ouro = H.material("VT_Ouro", [(0, "#ffc83a"), (1, "#fff3a8")], 0.05)
    branco = H.material("VT_Branco", [(0, "#fffdf2"), (1, "#fffdf2")], 0.02)
    R, Z = 1.05, 3.2
    # moldura: ombreiras e arco
    for x in (-R - 0.12, R + 0.12): cx(obs, (0.28, 0.34, Z), pedra, (x, -0.17, Z / 2), chanfro=0.05)
    for k in range(15):
        a = math.pi * k / 14
        cx(obs, (0.3, 0.34, 0.3), pedra, (math.cos(a) * (R + 0.12), -0.17, Z + math.sin(a) * (R + 0.12)), rot=(0, -math.degrees(a) + 90, 0), chanfro=0.04)
    cx(obs, (2.8, 0.44, 0.2), pedra, (0, -0.2, 0.1), chanfro=0.05)
    # vidros: raios em volta da estrela, cortados pela forma do arco
    cz = 2.5
    def borda(a):
        # distância do centro até a borda do vitral na direção a
        d = 0.05
        while d < 5:
            x, z = math.cos(a) * d, cz + math.sin(a) * d
            dentro = abs(x) <= R and z >= 0.2 and (z <= Z or x * x + (z - Z) ** 2 <= R * R)
            if not dentro: break
            d += 0.01
        return d
    N = 28
    for k in range(N):
        a0, a1 = 2 * math.pi * k / N, 2 * math.pi * (k + 1) / N
        b0, b1 = borda(a0), borda(a1)
        for j, (f0, f1) in enumerate(((0.0, 0.62), (0.62, 1.0))):
            r0a, r0b = (0.42, 0.42) if j == 0 else (0.42 + (b0 - 0.42) * f0, 0.42 + (b1 - 0.42) * f0)
            r1a, r1b = 0.42 + (b0 - 0.42) * f1, 0.42 + (b1 - 0.42) * f1
            pts = [(math.cos(a0) * r0a, cz + math.sin(a0) * r0a), (math.cos(a0) * r1a, cz + math.sin(a0) * r1a), (math.cos(a1) * r1b, cz + math.sin(a1) * r1b), (math.cos(a1) * r0b, cz + math.sin(a1) * r0b)]
            plano(obs, pts, mats[(k * 3 + j * 2) % len(mats)], y=-0.08, esp=0.02)
        tb(obs, [(math.cos(a0) * 0.42, -0.1, cz + math.sin(a0) * 0.42), (math.cos(a0) * b0, -0.1, cz + math.sin(a0) * b0)], 0.014, chumbo, lados=4)
    # círculo com a estrela da sorte
    disco(obs, 0.43, 0.03, branco, (0, -0.07, cz)); tn(obs, [(0.4, -0.02), (0.45, 0), (0.4, 0.02)], chumbo, loc=(0, -0.11, cz), rot=(90, 0, 0), lados=32)
    est = []
    for k in range(10):
        a = math.pi / 2 + 2 * math.pi * k / 10; r = 0.34 if k % 2 == 0 else 0.145
        est.append((math.cos(a) * r, cz + math.sin(a) * r))
    plano(obs, est, ouro, y=-0.115, esp=0.03)
    # bilhete da loteria embaixo: vidro âmbar rente aos outros, com o contorno de chumbo, picotes e "impressão"
    amb = H.material("VT_Ambar", [(0, "#a8741a"), (1, "#d8a63c")], 0.12, escala=3); esc = H.material("VT_Escuro", [(0, "#6a4410"), (1, "#7d5418")], 0.04)
    ang = math.radians(8); ca, sa = math.cos(ang), math.sin(ang)
    def no(x, z): return (x * ca + z * sa, 0.74 - x * sa + z * ca)
    cont = [(-0.58, -0.26), (0.58, -0.26), (0.58, -0.07)] + [(0.58 - 0.07 * math.cos(math.radians(k)), 0.07 * math.sin(math.radians(k))) for k in (-60, 0, 60)] + [(0.58, 0.07), (0.58, 0.26), (-0.58, 0.26), (-0.58, 0.07)] + [(-0.58 + 0.07 * math.cos(math.radians(k)), 0.07 * math.sin(math.radians(k))) for k in (60, 0, -60)] + [(-0.58, -0.07)]
    plano(obs, [no(x, z) for x, z in cont], amb, y=-0.101, esp=0.012)
    tb(obs, [(no(x, z)[0], -0.108, no(x, z)[1]) for x, z in cont + cont[:1]], 0.018, chumbo, lados=5)
    tb(obs, [(no(0.3, z)[0], -0.11, no(0.3, z)[1]) for z in (-0.26, 0.26)], 0.01, chumbo, lados=4)
    for z, l in ((0.12, 0.5), (0.0, 0.62), (-0.12, 0.4)): plano(obs, [no(-0.46, z - 0.022), no(-0.46 + l, z - 0.022), no(-0.46 + l, z + 0.022), no(-0.46, z + 0.022)], esc, y=-0.111, esp=0.006)
    mini = []
    for k in range(10): a = math.pi / 2 + 2 * math.pi * k / 10; r = 0.1 if k % 2 == 0 else 0.043; mini.append(no(0.44 + math.cos(a) * r, math.sin(a) * r))
    plano(obs, mini, esc, y=-0.111, esp=0.006)
    return entregar(obs, "Vitral", res=1024)


def estandarte():
    """Estandarte real comprido (1,5 x 4,2 m) com a coroa e a estrela. Cor clara no pano: a Unity tinge."""
    H.limpar(); obs = []
    pano = H.material("ES_Pano", [(0, "#c8c0c8"), (0.5, "#f4eef4"), (1, "#dcd4dc")], 0.12, escala=4)
    ouro = H.material("ES_Ouro", OURO, 0.12)
    vara = H.material("ES_Vara", MADEIRA_ESC, 0.12)
    linhas = []
    for i in range(25):
        v = i / 24; linha = []
        for j in range(17):
            s = j / 16 * 2 - 1
            zb = 0.0 + 0.75 * abs(s)                   # ponta em V
            z = zb + (4.0 - zb) * v
            linha.append((s * 0.72, -0.1 - 0.05 * math.sin(s * 5 + v * 2.2) * (1 - v * 0.7), z))
        linhas.append(linha)
    o = C._grade("pano", linhas, pano); md = o.modifiers.new("esp", "SOLIDIFY"); md.thickness = 0.02; H.aplicar_mods(o); obs.append(o)
    for s in (-1, 1):
        pts = [(s * 0.72, -0.12 - 0.05 * math.sin(s * 5 + v * 2.2) * (1 - v * 0.7), 0.75 + 3.25 * v) for v in [k / 12 for k in range(13)]]
        tb(obs, pts, 0.03, ouro, lados=6)
        tb(obs, [(s * 0.72, -0.13, 0.75), (0, -0.12, 0.0)], 0.03, ouro, lados=6)
    bl(obs, 0.075, ouro, (0, -0.12, -0.04))
    tb(obs, [(-0.86, -0.1, 4.04), (0.86, -0.1, 4.04)], 0.04, vara)
    for x in (-0.9, 0.9): bl(obs, 0.075, ouro, (x, -0.1, 4.04))
    # coroa
    plano(obs, [(-0.38, 2.45), (0.38, 2.45), (0.46, 2.98), (0.2, 2.72), (0.0, 3.08), (-0.2, 2.72), (-0.46, 2.98)], ouro, y=-0.17, esp=0.04)
    for x, z in ((-0.46, 3.02), (0.0, 3.13), (0.46, 3.02)): bl(obs, 0.06, ouro, (x, -0.18, z))
    est = []
    for k in range(10):
        a = math.pi / 2 + 2 * math.pi * k / 10; r = 0.36 if k % 2 == 0 else 0.15
        est.append((math.cos(a) * r, 1.72 + math.sin(a) * r))
    plano(obs, est, ouro, y=-0.17, esp=0.04)
    return entregar(obs, "Estandarte", res=1024)


def armadura():
    """Armadura de enfeite num pedestal, com espada na frente."""
    H.limpar(); obs = []
    aco = H.material("AR_Aco", [(0, "#5a6472"), (0.5, "#9aa6b6"), (1, "#e4ecf4")], 0.12)
    ouro = H.material("AR_Ouro", OURO, 0.1)
    escuro = H.material("AR_Escuro", [(0, "#14141a"), (1, "#2a2a34")], 0.05)
    pedra = H.material("AR_Pedra", [(0, "#7a7288"), (1, "#c4bcd2")], 0.2)
    pluma = H.material("AR_Pluma", [(0, "#8a1f30"), (1, "#e85a6a")], 0.12)
    tn(obs, [(0.0, 0), (0.55, 0), (0.55, 0.16), (0.48, 0.2), (0.48, 0.3), (0.0, 0.3)], pedra, lados=8)
    for s in (-1, 1):
        cx(obs, (0.17, 0.32, 0.1), aco, (s * 0.14, -0.05, 0.35), chanfro=0.04)
        tb(obs, [(s * 0.14, 0, 0.38), (s * 0.15, 0, 0.72), (s * 0.14, 0, 1.12)], [0.085, 0.1, 0.12], aco, lados=12)
        bl(obs, 0.105, ouro, (s * 0.15, -0.05, 0.75), esc=(1, 0.8, 1))
        tb(obs, [(s * 0.34, 0, 1.68), (s * 0.4, -0.04, 1.4), (s * 0.3, -0.2, 1.2), (s * 0.1, -0.3, 1.22)], [0.09, 0.08, 0.07, 0.06], aco, lados=12)
        bl(obs, 0.17, aco, (s * 0.35, 0, 1.72), esc=(1, 1, 0.8)); tn(obs, [(0.15, 0), (0.18, 0.02), (0.15, 0.04)], ouro, loc=(s * 0.35, 0, 1.66), lados=16)
        bl(obs, 0.075, aco, (s * 0.07, -0.31, 1.22))
    tn(obs, [(0.2, 0), (0.24, 0.06), (0.2, 0.2), (0.27, 0.5), (0.29, 0.66), (0.16, 0.78), (0.0, 0.8)], aco, loc=(0, 0, 1.08), lados=20)
    tn(obs, [(0.26, 0), (0.3, -0.16), (0.24, 0.02)], aco, loc=(0, 0, 1.12), lados=20)
    tn(obs, [(0.255, 0), (0.27, 0.02), (0.255, 0.05)], ouro, loc=(0, 0, 1.12), lados=20)
    tn(obs, [(0.1, 0), (0.145, 0.06), (0.16, 0.2), (0.14, 0.33), (0.07, 0.41), (0.0, 0.43)], aco, loc=(0, 0, 1.86), lados=20)
    cx(obs, (0.2, 0.05, 0.035), escuro, (0, -0.14, 2.07), chanfro=0.01)
    for k in range(4): cx(obs, (0.012, 0.04, 0.07), escuro, (-0.045 + k * 0.03, -0.145, 1.96), chanfro=0)
    tb(obs, [(0, -0.05, 2.28), (0, 0.04, 2.42), (0, 0.18, 2.4), (0, 0.28, 2.2)], [0.03, 0.07, 0.07, 0.02], pluma, lados=8)
    # espada apoiada no chão do pedestal
    cx(obs, (0.075, 0.018, 0.82), aco, (0, -0.34, 0.75), chanfro=0.006); cx(obs, (0.32, 0.04, 0.045), ouro, (0, -0.34, 1.16), chanfro=0.015)
    tb(obs, [(0, -0.34, 1.16), (0, -0.34, 1.36)], 0.022, pluma, lados=8); bl(obs, 0.04, ouro, (0, -0.34, 1.39))
    return entregar(obs, "Armadura", res=1024)


def candelabro():
    """Candelabro de pé com cinco velas (1,9 m)."""
    H.limpar(); obs = []
    ouro = H.material("CA_Ouro", OURO, 0.12)
    cera = H.material("CA_Cera", [(0, "#efe2c0"), (0.72, "#fff6dc"), (0.8, "#ffb340"), (1, "#fff0a0")], 0.04)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        tb(obs, [(0, 0, 0.3), (math.cos(a) * 0.16, math.sin(a) * 0.16, 0.2), (math.cos(a) * 0.32, math.sin(a) * 0.32, 0.03)], [0.03, 0.028, 0.035], ouro, lados=8)
    tn(obs, [(0.0, 0.25), (0.035, 0.28), (0.028, 0.6), (0.06, 0.66), (0.028, 0.72), (0.028, 1.2), (0.065, 1.28), (0.03, 1.35), (0.03, 1.55), (0.0, 1.55)], ouro, lados=14)
    pos = [(0, 0, 1.55)]
    for k in range(4):
        a = 2 * math.pi * k / 4
        x, y = math.cos(a), math.sin(a)
        tb(obs, [(0, 0, 1.3), (x * 0.18, y * 0.18, 1.24), (x * 0.33, y * 0.33, 1.34), (x * 0.34, y * 0.34, 1.45)], 0.018, ouro, lados=7)
        pos.append((x * 0.34, y * 0.34, 1.45))
    for (x, y, z) in pos:
        tn(obs, [(0.0, 0), (0.05, 0.0), (0.075, 0.03), (0.0, 0.035)], ouro, loc=(x, y, z), lados=12)
        tn(obs, [(0.0, 0), (0.03, 0), (0.03, 0.2), (0.01, 0.2), (0.018, 0.23), (0.0, 0.29)], cera, loc=(x, y, z + 0.03), lados=9)
    return entregar(obs, "Candelabro", res=512)


TODOS = {
    "Lareira": lareira, "Cortina": cortina, "Tapete": tapete_ret, "TapeteRedondo": tapete_redondo,
    "QuadroMontanha": quadro_montanha, "QuadroPorco": quadro_porco, "Fogao": fogao, "PilhaLenha": pilha_lenha,
    "VasoPlanta": vaso_planta, "RedePesca": rede_pesca, "EstanteLoja": estante_loja, "Balcao": balcao,
    "BalcaoLiso": lambda: balcao("BalcaoLiso", papelada=True),
    "Guiche": guiche, "PlacaSenha": placa_senha, "PilhaPapeis": pilha_papeis, "QuadroAvisos": quadro_avisos,
    "Relogio": relogio, "MesaEscriba": mesa_escriba, "ColunaPalacio": coluna_palacio, "Vitral": vitral,
    "Estandarte": estandarte, "Armadura": armadura, "Candelabro": candelabro,
}


# ------------------------------------------------------------------ fila (um modelo por vez, sem travar o Blender)

FILA, FEITOS, ERROS = [], [], []
FOTOS = ""      # pasta das fotos de conferência (vazio: não tira)


def _retrato(ob, caminho):
    """Foto de três quartos, enquadrada pelo tamanho do modelo."""
    vs = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    lo = Vector([min(v[i] for v in vs) for i in range(3)]); hi = Vector([max(v[i] for v in vs) for i in range(3)])
    tam = max(hi - lo)
    H.foto(caminho, alvo=tuple((lo + hi) / 2), dist=tam * 1.75, alt=tam * 0.45, res=420)


def _proximo():
    import traceback
    if not FILA: return None
    nome = FILA.pop(0)
    try:
        ob = TODOS[nome](); FEITOS.append(nome)
        if FOTOS: _retrato(ob, os.path.join(FOTOS, nome + ".png"))
    except Exception:
        ERROS.append((nome, traceback.format_exc()[-900:]))
    return 0.3


def fazer(nomes=None, fotos=""):
    """Põe os modelos na fila; o Blender faz um a cada volta do relógio dele. Acompanhe por FEITOS e ERROS."""
    global FOTOS
    FOTOS = fotos
    FILA[:] = list(nomes or TODOS); FEITOS.clear(); ERROS.clear()
    bpy.app.timers.register(_proximo, first_interval=0.2)
