# Praça e cenários das missões (Herói por Sorteio): quadro de editais, palanques, torre de vigia, rochedos, forja,
# monte de ouro, lanternas do festival, farol de gelo, relógio da torre, carrinho de mina, placa da fila e fogueira.
# Vão para Arte/Blender/Cenarios (as missões carregam por nome em Resources/Cenarios).
# Convenção: origem no chão, frente para -Y (vira +Z na Unity); o +X daqui vira -X na Unity.
import bpy, bmesh, math, os, random
from mathutils import Vector
import heroi_blender as H
import cenarios as C
import interiores as I
from interiores import cx, tb, bl, tn, disco, texto, plano, reto, MADEIRA, MADEIRA_ESC, OURO, FERRO, PAPEL

VERMELHO = [(0, "#7a1826"), (0.6, "#b92c3c"), (1, "#e4596a")]


def entregar(obs, nome, res=1024):
    ob = H.juntar(obs, nome)
    img = H.assar(ob, nome, res=res)
    H.exportar([ob], nome, img, subpasta="Cenarios")
    return ob


def corda(obs, a, b, mat, barriga=0.18, r=0.022, n=8):
    a, b = Vector(a), Vector(b); pts = []
    for i in range(n + 1):
        u = i / n; p = a.lerp(b, u); p.z -= barriga * 4 * u * (1 - u); pts.append(tuple(p))
    return tb(obs, pts, r, mat, lados=6)


def bandeirolas(obs, a, b, mats, barriga=0.3, n=9, tam=0.2):
    """Cordão de bandeirinhas triangulares entre dois pontos (o cordão corre em X)."""
    a, b = Vector(a), Vector(b)
    corda(obs, a, b, mats[0], barriga, r=0.012, n=10)
    for i in range(n):
        u = (i + 0.5) / n; p = a.lerp(b, u); p.z -= barriga * 4 * u * (1 - u)
        w = (b - a).length / n * 0.42
        o = plano(obs, [(-w, 0), (w, 0), (0, -tam * 1.35)], mats[1 + i % (len(mats) - 1)], y=0, esp=0.012, t=0.5)
        ang = math.degrees(math.atan2((b - a).y, (b - a).x))
        H.por(o, loc=tuple(p), rot=(0, 0, ang))


# ------------------------------------------------------------------ praça

def quadro_edital():
    """Quadro de editais com telhadinho: o edital do sorteio, o cartaz do porco e bilhetes (2,7 x 2,9 m)."""
    H.limpar(); obs = []
    mad = C.tabuas("QE_Madeira", "#a8764a", "#6a4427", 3.0)
    esc = H.material("QE_Escura", MADEIRA_ESC, 0.2, escala=10)
    telha = H.material("QE_Telha", [(0, "#8a3426"), (0.6, "#c4553a"), (1, "#e88a5e")], 0.2, escala=8)
    papel = H.material("QE_Papel", PAPEL, 0.1, escala=5)
    tinta = H.material("QE_Tinta", [(0, "#4a3a30"), (1, "#4a3a30")], 0.0)
    ouro = H.material("QE_Ouro", OURO, 0.08)
    lacre = H.material("QE_Lacre", VERMELHO, 0.05)
    rosa = H.material("QE_Rosa", [(0, "#e08a92"), (1, "#f8bcc0")], 0.05)
    pedra = H.material("QE_Pedra", [(0, "#77706a"), (1, "#b8b0a6")], 0.2)
    for x in (-1.25, 1.25):
        tb(obs, [(x, 0, 0), (x, 0, 1.4), (x, 0, 2.62)], [0.1, 0.09, 0.085], esc, lados=10)
        for k in range(5):
            a = k * 1.257 + x
            b = C.rocha_facetada("pd", 0.15, pedra, semente=k + int(x * 7), achatar=0.7); H.por(b, loc=(x + math.cos(a) * 0.19, math.sin(a) * 0.19, 0.06)); obs.append(b)
    for k in range(8):
        cx(obs, (0.292, 0.07, 1.62), mad, (-1.03 + k * 0.294, 0, 1.36), chanfro=0.012)
    for z in (0.52, 2.2): cx(obs, (2.56, 0.13, 0.11), esc, (0, 0, z), chanfro=0.025)
    # telhado de duas águas com telhas em fileiras
    for s in (-1, 1):
        for f in range(3):
            for k in range(10):
                w = 3.0 / 10
                cx(obs, (w * 0.96, 0.24, 0.05), telha, (-1.35 + k * w, s * (0.09 + f * 0.17), 2.86 - f * 0.1 - 0.0), rot=(s * -30, 0, (k % 3 - 1) * 1.5), chanfro=0.018)
    tb(obs, [(-1.52, 0, 2.93), (1.52, 0, 2.93)], 0.055, esc, lados=8)
    # placa do nome
    cx(obs, (1.5, 0.07, 0.34), esc, (0, -0.1, 2.21), chanfro=0.04)
    texto(obs, "EDITAL", 0.27, ouro, (0, -0.14, 2.205), extrude=0.014)
    # edital grande
    def folha(x, z, l, a, r, linhas, m=papel):
        o = cx(obs, (l, 0.012, a), m, (0, 0, 0), chanfro=0.0); H.por(o, loc=(x, -0.05, z), rot=(0, r, 0))
        for i in range(linhas):
            y = a * (0.11 if linhas == 6 else 0.24) - i * a * (0.5 if linhas == 6 else 0.62) / max(1, linhas)
            q = cx(obs, (l * (0.74 if i % 3 else 0.62), 0.006, a * 0.028), tinta, (0, 0, 0), chanfro=0); H.por(q, loc=(x, -0.06, z + y), rot=(0, r, 0))
    folha(-0.22, 1.3, 0.98, 1.28, 1.5, 6)
    texto(obs, "PROCURA-SE", 0.115, tinta, (-0.21, -0.062, 1.8), extrude=0.004)
    texto(obs, "HERÓI", 0.16, lacre, (-0.21, -0.062, 1.66), extrude=0.005)
    disco(obs, 0.085, 0.03, lacre, (0.08, -0.06, 0.8), lados=18); plano(obs, [(-0.04, -0.02), (0.04, -0.02), (0.05, 0.03), (0.02, 0.0), (0, 0.045), (-0.02, 0.0), (-0.05, 0.03)], ouro, esp=0.012, t=0.8); H.por(obs[-1], loc=(0.08, -0.1, 0.8))
    # cartaz do porco
    folha(0.7, 1.53, 0.6, 0.76, -3, 0)
    bl(obs, 0.15, rosa, (0.7, -0.06, 1.58), esc=(1, 0.16, 0.9), sub=3); bl(obs, 0.062, lacre, (0.7, -0.085, 1.55), esc=(1.15, 0.2, 0.8)); bl(obs, 0.055, rosa, (0.7, -0.092, 1.55), esc=(1.1, 0.2, 0.75))
    for s in (-1, 1):
        bl(obs, 0.014, tinta, (0.7 + s * 0.06, -0.09, 1.63)); bl(obs, 0.01, tinta, (0.7 + s * 0.02, -0.108, 1.55))
        plano(obs, [(s * 0.02, 0), (s * 0.075, 0.02), (s * 0.075, 0.09)], rosa, esp=0.014, t=0.3); H.por(obs[-1], loc=(0.7 + s * 0.055, -0.065, 1.68))
    texto(obs, "5 MOEDAS", 0.085, tinta, (0.7, -0.062, 1.32), extrude=0.004)
    folha(0.62, 0.92, 0.42, 0.34, 4, 3); folha(0.98, 0.98, 0.3, 0.38, -6, 3); folha(-0.96, 1.68, 0.34, 0.42, 5, 4); folha(-0.95, 1.02, 0.36, 0.5, -4, 4)
    for x, z in ((-0.22, 1.9), (0.7, 1.88), (0.62, 1.06), (0.98, 1.14), (-0.96, 1.86), (-0.95, 1.24)): bl(obs, 0.022, ouro, (x, -0.075, z))
    return entregar(obs, "QuadroEdital", res=2048)


def _palco(nome, L, P, A, costas, festa=False):
    H.limpar(); obs = []
    mad = C.tabuas("PC_Madeira", "#b98552", "#7a5230", 2.6)
    esc = H.material("PC_Escura", MADEIRA_ESC, 0.2, escala=10)
    pano = H.material("PC_Pano", VERMELHO, 0.08, escala=4)
    ouro = H.material("PC_Ouro", OURO, 0.08)
    cord = H.material("PC_Corda", [(0, "#8a6a3e"), (1, "#c8a468")], 0.2, escala=20)
    n = max(4, round(P / 0.32)); lp = P / n
    for k in range(n): cx(obs, (L, lp - 0.016, 0.09), mad, (0, -P / 2 + lp * (k + 0.5), A - 0.045), chanfro=0.012)
    for x in (-L / 2 + 0.06, L / 2 - 0.06): cx(obs, (0.1, P - 0.1, A - 0.1), esc, (x, 0, (A - 0.1) / 2), chanfro=0.02)
    for y in (-P / 2 + 0.06, P / 2 - 0.06): cx(obs, (L - 0.1, 0.1, A - 0.1), esc, (0, y, (A - 0.1) / 2), chanfro=0.02)
    # tábuas em pé na saia
    q = max(6, round(L / 0.4))
    for k in range(q):
        for y, s in ((-P / 2 - 0.005, -1), (P / 2 + 0.005, 1)): cx(obs, (L / q - 0.02, 0.03, A - 0.16), mad, (-L / 2 + L / q * (k + 0.5), y, (A - 0.12) / 2), chanfro=0.006)
    q2 = max(4, round(P / 0.4))
    for k in range(q2):
        for x in (-L / 2 - 0.005, L / 2 + 0.005): cx(obs, (0.03, P / q2 - 0.02, A - 0.16), mad, (x, -P / 2 + P / q2 * (k + 0.5), (A - 0.12) / 2), chanfro=0.006)
    # cortininha em meia-lua com barra dourada na frente e do lado aberto
    def saia(comp, por):
        m = max(3, round(comp / 0.95)); w = comp / m
        for k in range(m):
            cont = [(-w / 2, 0)] + [(-w / 2 * math.cos(math.pi * i / 10), -(0.12 + min(A * 0.55, 0.4) * math.sin(math.pi * i / 10))) for i in range(11)] + [(w / 2, 0)]
            o = plano(obs, cont, pano, esp=0.03); por(o, -comp / 2 + w * (k + 0.5))
            br = [(-w / 2 * math.cos(math.pi * i / 10), 0, -(0.12 + min(A * 0.55, 0.4) * math.sin(math.pi * i / 10))) for i in range(11)]
            t = tb(obs, br, 0.02, ouro, lados=6); por(t, -comp / 2 + w * (k + 0.5))
            b = bl(obs, 0.05, ouro, (-w / 2, 0, -0.04)); por(b, -comp / 2 + w * (k + 0.5))
    saia(L, lambda o, d: H.por(o, loc=(d, -P / 2 - 0.05, A - 0.02)))
    if not festa: saia(P, lambda o, d: H.por(o, loc=(-L / 2 - 0.05, d, A - 0.02), rot=(0, 0, 90)))
    # postes nos cantos e corda nos lados de trás
    alto = 2.5 if festa else 0.95
    cantos = {(-1, -1): 0.95 if not festa else 0, (1, -1): 0.95 if not festa else 0, (-1, 1): alto, (1, 1): alto}
    topo = {}
    for (sx, sy), h in cantos.items():
        x, y = sx * (L / 2 - 0.09), sy * (P / 2 - 0.09)
        if h <= 0: continue
        tb(obs, [(x, y, A - 0.05), (x, y, A + h)], 0.055, esc, lados=9); bl(obs, 0.085, ouro, (x, y, A + h + 0.05)); topo[(sx, sy)] = (x, y, A + h - 0.08)
    if festa:
        cores = [H.material("PC_F0", [(0, "#6a4a30"), (1, "#8a6a48")]), H.material("PC_F1", VERMELHO), H.material("PC_F2", [(0, "#c8922a"), (1, "#ffd96a")]), H.material("PC_F3", [(0, "#2a6a4a"), (1, "#62b98a")]), H.material("PC_F4", [(0, "#4a3a8a"), (1, "#8a7ad0")])]
        bandeirolas(obs, topo[(-1, 1)], topo[(1, 1)], cores, barriga=0.45, n=15, tam=0.3)
        bandeirolas(obs, (topo[(-1, 1)][0], topo[(-1, 1)][1], topo[(-1, 1)][2] - 0.7), (topo[(1, 1)][0], topo[(1, 1)][1], topo[(1, 1)][2] - 0.7), cores[:1] + cores[:0:-1], barriga=0.35, n=15, tam=0.26)
    else:
        for (a, b) in costas: corda(obs, topo[a], topo[b], cord, 0.16, r=0.026)
    # degrauzinho
    if not festa:
        for k in range(2): cx(obs, (0.32 * (2 - k), 0.8, A * (k + 1) / 3), mad, (-L / 2 - 0.16 * (2 - k) - 0.03, P / 2 - 0.75, A * (k + 1) / 6), chanfro=0.02)
    return entregar(obs, nome, res=1024)


def palanque(): return _palco("Palanque", 3.0, 3.0, 0.8, [((1, -1), (1, 1)), ((1, 1), (-1, 1))])
def palco_festival(): return _palco("PalcoFestival", 8.0, 5.0, 0.6, [], festa=True)


def placa_fila():
    """Placa da fila do reconhecimento de firma (poste de latão)."""
    H.limpar(); obs = []
    lat = H.material("PF_Latao", OURO, 0.08); fundo = H.material("PF_Fundo", [(0, "#173a31"), (1, "#26584a")], 0.08)
    mad = H.material("PF_Moldura", MADEIRA, 0.2, escala=10); letra = H.material("PF_Letra", [(0, "#f4ead0"), (1, "#f4ead0")], 0.0)
    tn(obs, [(0, 0), (0.26, 0), (0.26, 0.03), (0.1, 0.06), (0.05, 0.12), (0, 0.12)], lat, lados=20)
    tb(obs, [(0, 0, 0.08), (0, 0, 2.6)], 0.03, lat, lados=10); bl(obs, 0.06, lat, (0, 0, 2.63))
    cx(obs, (1.72, 0.06, 0.74), mad, (0, -0.02, 2.16), chanfro=0.025); cx(obs, (1.6, 0.03, 0.62), fundo, (0, -0.05, 2.16), chanfro=0.0)
    texto(obs, "RECONHECIMENTO", 0.165, letra, (0, -0.068, 2.33), extrude=0.005); texto(obs, "DE FIRMA", 0.165, letra, (0, -0.068, 2.15), extrude=0.005)
    texto(obs, "espera: 3 dias úteis", 0.095, lat, (0, -0.068, 1.96), extrude=0.004)
    return entregar(obs, "PlacaFila", res=1024)


def torre_vigia():
    """Torre de vigia com escada larga de frente (-Y). Piso em z = 3,6; a escada começa a 6,95 m do centro."""
    H.limpar(); obs = []
    mad = C.tabuas("TV_Madeira", "#b07e4e", "#6e4a2b", 2.4)
    esc = H.material("TV_Escura", [(0, "#3a2617"), (0.5, "#5a3d25"), (1, "#7a5636")], 0.2, escala=8)
    ferro = H.material("TV_Ferro", FERRO, 0.1); ouro = H.material("TV_Ouro", OURO, 0.08); pano = H.material("TV_Pano", VERMELHO, 0.06)
    pedra = H.material("TV_Pedra", [(0, "#6f6963"), (1, "#b2aaa0")], 0.2)
    T = 3.6; q = 1.76
    for k in range(12): cx(obs, (4.0, 4.0 / 12 - 0.018, 0.11), mad, (0, -2.0 + (k + 0.5) / 3, T - 0.055), chanfro=0.014)
    for x in (-1.6, 0, 1.6): cx(obs, (0.18, 3.9, 0.2), esc, (x, 0, T - 0.21), chanfro=0.03)
    for y in (-1.9, 1.9): cx(obs, (4.05, 0.16, 0.26), esc, (0, y, T - 0.2), chanfro=0.03)
    for sx in (-1, 1):
        for sy in (-1, 1):
            alto = T + 1.15 if sy < 0 else T + 2.0
            tb(obs, [(sx * q, sy * q, 0), (sx * q, sy * q, 2), (sx * q, sy * q, alto)], [0.17, 0.15, 0.12], esc, lados=10)
            tn(obs, [(0.0, 0), (0.16, 0), (0.17, 0.06), (0.05, 0.2), (0, 0.22)], ouro, loc=(sx * q, sy * q, alto), lados=12)
            for k in range(4):
                a = k * 1.57 + 0.4; b = C.rocha_facetada("pd", 0.22, pedra, semente=k + 3 * sx + 5 * sy + 11, achatar=0.7); H.por(b, loc=(sx * q + math.cos(a) * 0.27, sy * q + math.sin(a) * 0.27, 0.08)); obs.append(b)
            for z in (0.9, 3.0): tn(obs, [(0.165, 0), (0.18, 0.02), (0.165, 0.09)], ferro, loc=(sx * q, sy * q, z), lados=12)
    # travas em X nos três lados sem escada
    def trava(a, b): tb(obs, [a, b], 0.065, esc, lados=7)
    trava((-q, q, 0.5), (q, q, 3.1)); trava((q, q, 0.5), (-q, q, 3.1))
    for sx in (-1, 1): trava((sx * q, -q, 0.5), (sx * q, q, 3.1)); trava((sx * q, q, 0.5), (sx * q, -q, 3.1))
    # guarda-corpo
    for z in (T + 0.5, T + 0.98):
        tb(obs, [(-q, q, z), (q, q, z)], 0.05, mad, lados=8)
        for sx in (-1, 1):
            tb(obs, [(sx * q, -q, z), (sx * q, q, z)], 0.05, mad, lados=8); tb(obs, [(sx * q, -q, z), (sx * 0.92, -q, z)], 0.05, mad, lados=8)
    for sx in (-1, 1): tb(obs, [(sx * 0.92, -q, T), (sx * 0.92, -q, T + 1.08)], 0.07, esc, lados=8); bl(obs, 0.09, ouro, (sx * 0.92, -q, T + 1.12))
    for k in range(1, 6):
        x = -q + k * 2 * q / 6; tb(obs, [(x, q, T), (x, q, T + 0.98)], 0.035, mad, lados=6)
        for sx in (-1, 1): tb(obs, [(sx * q, x, T), (sx * q, x, T + 0.98)], 0.035, mad, lados=6)
    # escada: nove degraus de 0,40 x 0,55
    H0, P0, N = 0.4, 0.55, 9
    ini = Vector((0, -2.0 - N * P0, 0)); fim = Vector((0, -2.0, T)); ang = math.degrees(math.atan2(T, N * P0)); comp = (fim - ini).length
    for k in range(N): cx(obs, (1.6, P0 + 0.07, 0.09), mad, (0, -2.0 - (N - k - 0.5) * P0, H0 * (k + 1) - 0.045), chanfro=0.016)
    for sx in (-1, 1):
        o = H.caixa("banzo", (0.11, comp + 0.1, 0.34), esc, chanfro=0.025); H.por(o, rot=(ang, 0, 0)); H.por(o, loc=(sx * 0.83, (ini.y + fim.y) / 2, T / 2 - 0.1)); obs.append(o)
        topo = []
        for k in (0, 3, 6, 9):
            y = ini.y + k * P0; z = k * H0; tb(obs, [(sx * 0.86, y, max(0, z - 0.1)), (sx * 0.86, y, z + 1.02)], 0.045, esc, lados=7); topo.append((sx * 0.86, y, z + 1.0))
        tb(obs, topo, 0.045, mad, lados=8)
    # sino de alarme atrás e flâmulas
    tb(obs, [(-0.55, q, T + 0.98), (-0.55, q, T + 1.95), (0.55, q, T + 1.95), (0.55, q, T + 0.98)], 0.06, esc, lados=8)
    tn(obs, [(0.0, 0.42), (0.06, 0.42), (0.13, 0.36), (0.17, 0.2), (0.21, 0.08), (0.27, 0.0), (0.23, 0.0), (0.0, 0.05)], ouro, loc=(0, q, T + 1.42), lados=18); bl(obs, 0.05, ferro, (0, q, T + 1.4)); tb(obs, [(0, q, T + 1.95), (0, q, T + 1.82)], 0.025, ferro, lados=6)
    for sx in (-1, 1):
        tb(obs, [(sx * q, q, T + 2.1), (sx * q, q, T + 2.95)], 0.022, ferro, lados=6)
        o = plano(obs, [(0, 0), (0, 0.42), (sx * 0.4, 0.3), (sx * 0.78, 0.26), (sx * 0.45, 0.16)], pano, esp=0.02); H.por(o, loc=(sx * q, q, T + 2.46))
    return entregar(obs, "TorreVigia", res=2048)


# ------------------------------------------------------------------ missões

def _rochedo(nome, sem):
    """Paredão de pedra de uns 6 x 5,5 x 4 m (cor neutra: a missão tinge)."""
    H.limpar(); obs = []; rnd = random.Random(sem)
    m = H.material("RC_Pedra", [(0, "#7d7873"), (0.5, "#a8a29b"), (1, "#dcd6cd")], 0.28, escala=1.4)
    for (x, y, z, r, ac) in ((-1.3, 0.1, 1.7, 2.1, 1.2), (1.4, 0.2, 1.4, 2.0, 1.0), (0.1, 0.3, 3.4, 1.7, 1.1), (-2.5, -0.3, 0.6, 1.1, 0.8), (2.6, -0.2, 0.5, 1.0, 0.8), (0.3, -1.3, 0.5, 1.0, 0.75)):
        o = C.rocha_facetada("r", r, m, semente=rnd.randint(0, 9999), achatar=ac); H.por(o, loc=(x + rnd.uniform(-0.25, 0.25), y, z), rot=(0, 0, rnd.uniform(0, 360))); obs.append(o)
    return entregar(obs, nome, res=1024)


def rochedo_a(): return _rochedo("RochedoA", 21)
def rochedo_b(): return _rochedo("RochedoB", 77)


def suporte_cajados():
    """Painel de parede com quatro cajados do Mestre Bordão (4 m)."""
    H.limpar(); obs = []
    mad = C.tabuas("SC_Madeira", "#7a5636", "#4a3220", 2.4); esc = H.material("SC_Escura", MADEIRA_ESC, 0.2, escala=10)
    ouro = H.material("SC_Ouro", OURO, 0.08); aco = H.material("SC_Aco", [(0, "#5a6472"), (1, "#c8d2de")], 0.1)
    cores = [H.material("SC_C%d" % i, c, 0.06) for i, c in enumerate(([(0, "#2a5ac0"), (1, "#9ad0ff")], [(0, "#b0321e"), (1, "#ffb060")], [(0, "#2a8a4a"), (1, "#a8f0b0")], [(0, "#6a3ab0"), (1, "#dcb0ff")]))]
    pau = [H.material("SC_P%d" % i, c, 0.2, escala=14) for i, c in enumerate(([(0, "#5a3a22"), (1, "#a8784a")], [(0, "#3a2418"), (1, "#7a5230")], [(0, "#7a6a4a"), (1, "#c8b488")], [(0, "#2e2430"), (1, "#5e4a66")]))]
    for k in range(6): cx(obs, (0.66, 0.06, 2.5), mad, (-1.675 + k * 0.67, -0.03, 1.45), chanfro=0.012)
    for z in (0.62, 2.1): cx(obs, (4.1, 0.16, 0.16), esc, (0, -0.1, z), chanfro=0.03)
    for i, x in enumerate((-1.5, -0.5, 0.5, 1.5)):
        y = -0.26
        tb(obs, [(x, y, 0.15), (x + 0.02, y, 1.1), (x - 0.02, y, 2.35)], [0.05, 0.045, 0.055], pau[i], lados=9)
        for z in (0.62, 2.1): tb(obs, [(x - 0.09, -0.16, z), (x - 0.09, y - 0.06, z), (x + 0.09, y - 0.06, z), (x + 0.09, -0.16, z)], 0.018, ouro, lados=6)
        for z in (0.95, 1.6): tn(obs, [(0.05, 0), (0.07, 0.02), (0.07, 0.07), (0.05, 0.09)], ouro, loc=(x, y, z), lados=12)
        if i == 0:   # lua
            tb(obs, [(x + 0.2 * math.cos(a), y, 2.58 + 0.2 * math.sin(a)) for a in [math.radians(g) for g in range(130, 411, 28)]], [0.012, 0.035, 0.05, 0.06, 0.065, 0.065, 0.06, 0.05, 0.035, 0.02, 0.01][:11], ouro, lados=7); bl(obs, 0.085, cores[0], (x, y, 2.6))
        elif i == 1:   # garra com cristal
            for g in (0, 120, 240):
                a = math.radians(g); tb(obs, [(x, y, 2.32), (x + math.cos(a) * 0.15, y + math.sin(a) * 0.15, 2.48), (x + math.cos(a) * 0.08, y + math.sin(a) * 0.08, 2.68)], [0.03, 0.026, 0.01], aco, lados=6)
            tn(obs, [(0, 0), (0.1, 0.12), (0.07, 0.26), (0, 0.36)], cores[1], loc=(x, y, 2.38), lados=6)
        elif i == 2:   # espiral
            tb(obs, [(x + (0.2 - k * 0.012) * math.cos(k * 0.55), y, 2.5 + (0.2 - k * 0.012) * math.sin(k * 0.55 - 1.5)) for k in range(15)], [0.05 - k * 0.0026 for k in range(15)], pau[2], lados=7); bl(obs, 0.06, cores[2], (x, y, 2.5))
        else:   # estrela
            est = [(0.24 * (1 if k % 2 == 0 else 0.45) * math.sin(math.pi * k / 5), 0.24 * (1 if k % 2 == 0 else 0.45) * math.cos(math.pi * k / 5)) for k in range(10)]
            o = plano(obs, est, ouro, esp=0.06); H.por(o, loc=(x, y, 2.6)); bl(obs, 0.07, cores[3], (x, y - 0.03, 2.6), esc=(1, 0.6, 1))
    return entregar(obs, "SuporteCajados", res=1024)


def forja_pedra():
    """Forja de pedra com brasas acesas, coifa e chaminé (3 x 2 m, 4,6 m de altura)."""
    H.limpar(); obs = []
    pedra = C.tijolo("FJ_Pedra", "#a39b92", "#625b55", "#332e2a", 1.6); esc = H.material("FJ_Fuligem", [(0, "#120d0b"), (1, "#2c221c")], 0.1)
    brasa = H.material("FJ_Brasa", [(0, "#ff5a14"), (0.6, "#ffa030"), (1, "#ffe27a")], 0.25, escala=9); ferro = H.material("FJ_Ferro", FERRO, 0.1)
    mad = H.material("FJ_Madeira", MADEIRA, 0.2, escala=10); couro = H.material("FJ_Couro", [(0, "#5a3524"), (1, "#a0684a")], 0.15)
    cx(obs, (3.0, 2.0, 1.05), pedra, (0, 0, 0.525), chanfro=0.06); cx(obs, (3.16, 2.16, 0.14), pedra, (0, 0, 1.1), chanfro=0.04)
    cx(obs, (1.9, 1.2, 0.06), esc, (0, -0.15, 1.16), chanfro=0); rnd = random.Random(3)
    for k in range(26):
        o = C.rocha_facetada("b", rnd.uniform(0.09, 0.17), brasa if k % 4 else esc, semente=k, achatar=0.7); H.por(o, loc=(rnd.uniform(-0.8, 0.8), -0.15 + rnd.uniform(-0.45, 0.45), 1.22)); obs.append(o)
    for x in (-1.3, 1.3): cx(obs, (0.3, 0.3, 1.2), pedra, (x, 0.75, 1.75), chanfro=0.04); cx(obs, (0.24, 0.24, 1.2), ferro, (x, -0.82, 1.75), chanfro=0.03)
    cam = [(1.5, 1.0, 2.35), (1.4, 0.92, 2.5), (0.62, 0.5, 3.35), (0.5, 0.46, 3.6), (0.5, 0.46, 4.6)]
    pts = [[(-a, 0.1 - b, z), (a, 0.1 - b, z), (a, 0.1 + b, z), (-a, 0.1 + b, z)] for a, b, z in cam]
    o = C._grade("coifa", pts, pedra, fechar_u=True); reto(o); obs.append(o)
    cx(obs, (1.2, 1.1, 0.16), pedra, (0, 0.1, 4.62), chanfro=0.04); cx(obs, (0.8, 0.7, 0.05), esc, (0, 0.1, 4.7), chanfro=0)
    cx(obs, (3.1, 0.1, 0.1), ferro, (0, -0.94, 2.33), chanfro=0.02)
    # fole e ferramentas
    for k in range(4): tn(obs, [(0.0, 0), (0.34 - k * 0.03, 0), (0.26 - k * 0.03, 0.06), (0.34 - k * 0.03, 0.12), (0, 0.12)], couro, loc=(1.95, 0.1, 0.62 + k * 0.12), lados=14)
    cx(obs, (0.8, 0.5, 0.06), mad, (1.95, 0.1, 0.6), chanfro=0.02); cx(obs, (0.8, 0.42, 0.06), mad, (1.95, 0.1, 1.13), chanfro=0.02); tb(obs, [(1.95, 0.1, 0), (1.95, 0.1, 0.6)], 0.07, mad); tb(obs, [(1.6, 0.1, 0.8), (1.45, 0.05, 0.9)], [0.07, 0.05], ferro)
    for i, x in enumerate((-1.0, -0.75, -0.5)): tb(obs, [(x, -1.1, 0.95), (x, -1.12, 0.3)], 0.018, ferro, lados=6); cx(obs, (0.12, 0.06, 0.09 + i * 0.03), ferro, (x, -1.12, 0.28), chanfro=0.015)
    return entregar(obs, "ForjaPedra", res=1024)


def monte_ouro():
    """Monte de moedas com coroa, taça, baú e joias (raio 1,7 m)."""
    H.limpar(); obs = []; rnd = random.Random(8)
    ouro = H.material("MO_Ouro", [(0, "#a8741e"), (0.5, "#e8b53a"), (1, "#fff0a0")], 0.2, escala=16); ouro2 = H.material("MO_Ouro2", [(0, "#d89a28"), (1, "#ffe27a")], 0.1)
    mad = H.material("MO_Madeira", MADEIRA, 0.2, escala=10); ferro = H.material("MO_Ferro", FERRO, 0.1)
    joia = [H.material("MO_J%d" % i, c, 0.05) for i, c in enumerate(([(0, "#a01a3a"), (1, "#ff8aa0")], [(0, "#1a5aa0"), (1, "#8ad0ff")], [(0, "#1a8a4a"), (1, "#9af0b0")]))]
    o = tn(obs, [(1.72, -0.05), (1.6, 0.1), (1.2, 0.42), (0.75, 0.82), (0.35, 1.08), (0.0, 1.16)], ouro, lados=26)
    for v in o.data.vertices: v.co += Vector((rnd.uniform(-0.05, 0.05), rnd.uniform(-0.05, 0.05), rnd.uniform(-0.03, 0.04)))
    perfil = [(0.0, 1.16), (0.35, 1.08), (0.75, 0.82), (1.2, 0.42), (1.6, 0.1), (1.72, 0.0), (9.0, 0.0)]
    def alt(r):
        for (a0, z0), (a1, z1) in zip(perfil, perfil[1:]):
            if r <= a1: return z0 + (z1 - z0) * (r - a0) / (a1 - a0)
        return 0.0
    for k in range(190):
        a, r = rnd.uniform(0, 6.283), 1.95 * math.sqrt(rnd.random())
        c = tn(obs, [(0, 0), (0.085, 0), (0.085, 0.022), (0, 0.022)], ouro2 if k % 3 else ouro, lados=12); H.por(c, rot=(rnd.uniform(-35, 35), rnd.uniform(-35, 35), 0)); H.por(c, loc=(math.cos(a) * r, math.sin(a) * r, alt(r) + 0.02))
    for k in range(14):
        a, r = rnd.uniform(0, 6.283), rnd.uniform(0.3, 1.6); g = tn(obs, [(0, 0), (0.07, 0.06), (0.05, 0.11), (0, 0.12)], joia[k % 3], lados=6); H.por(g, rot=(rnd.uniform(-40, 40), rnd.uniform(-40, 40), 0)); H.por(g, loc=(math.cos(a) * r, math.sin(a) * r, alt(r) + 0.03))
    # coroa no topo
    H.por(tn(obs, [(0.2, 0), (0.22, 0.1), (0.2, 0.1), (0.18, 0.0)], ouro2, lados=20), rot=(12, 8, 0)); H.por(obs[-1], loc=(0.05, -0.05, 1.18))
    for k in range(6):
        a = k * math.pi / 3; tb(obs, [(math.cos(a) * 0.21 + 0.06, math.sin(a) * 0.21 - 0.06, 1.24), (math.cos(a) * 0.24 + 0.08, math.sin(a) * 0.24 - 0.08, 1.42)], [0.045, 0.008], ouro2, lados=6); bl(obs, 0.026, joia[k % 3], (math.cos(a) * 0.24 + 0.08, math.sin(a) * 0.24 - 0.08, 1.43))
    # taça e baú meio enterrado
    H.por(tn(obs, [(0, 0), (0.09, 0), (0.09, 0.02), (0.02, 0.05), (0.02, 0.16), (0.1, 0.22), (0.12, 0.36), (0.1, 0.36), (0.0, 0.24)], ouro2, lados=16), rot=(-22, 10, 0)); H.por(obs[-1], loc=(-0.7, -0.75, alt(1.02) + 0.02))
    for dz, tam in ((0.0, (0.75, 0.5, 0.4)),):
        b = cx(obs, tam, mad, (0, 0, 0), chanfro=0.03); H.por(b, rot=(-14, 10, 28)); H.por(b, loc=(0.85, -0.65, 0.5))
        for x in (-0.28, 0.28): f = cx(obs, (0.07, 0.53, 0.43), ferro, (x, 0, 0), chanfro=0.015); H.por(f, rot=(-14, 10, 28)); H.por(f, loc=(0.85, -0.65, 0.5))
        t = H.tubo("tampa", [(-0.375, 0, 0), (0.375, 0, 0)], [0.25, 0.25], mad, lados=14); H.por(t, loc=(0, 0.28, 0.32), rot=(0, 0, 0)); H.por(t, rot=(-14, 10, 28)); H.por(t, loc=(0.85, -0.65, 0.5)); obs.append(t)
    return entregar(obs, "MonteOuro", res=1024)


def poste_lanterna():
    """Poste do festival com a armação da lanterna (o miolo aceso entra na Unity, centro em z = 3,1)."""
    H.limpar(); obs = []
    esc = H.material("PL_Madeira", MADEIRA, 0.2, escala=10); ouro = H.material("PL_Ouro", OURO, 0.08); verm = H.material("PL_Verm", VERMELHO, 0.06)
    tn(obs, [(0, 0), (0.2, 0), (0.18, 0.1), (0.09, 0.2), (0, 0.2)], esc, lados=10)
    tb(obs, [(0, 0, 0.1), (0.015, 0, 1.4), (0, 0, 2.7)], [0.07, 0.055, 0.06], esc, lados=9)
    for z in (0.5, 2.3): tn(obs, [(0.062, 0), (0.08, 0.02), (0.08, 0.06), (0.062, 0.08)], ouro, loc=(0, 0, z), lados=10)
    tb(obs, [(0, 0, 0.6), (0, 0, 2.2)], 0.0615, verm, lados=9)
    tn(obs, [(0, 0), (0.2, 0), (0.25, 0.05), (0, 0.06)], esc, loc=(0, 0, 2.7), lados=12)
    for k in range(6):
        a = k * math.pi / 3; tb(obs, [(math.cos(a) * r, math.sin(a) * r, z) for r, z in ((0.2, 2.74), (0.29, 2.92), (0.31, 3.1), (0.29, 3.28), (0.2, 3.46))], 0.012, esc, lados=5)
    for z, r in ((2.92, 0.285), (3.1, 0.305), (3.28, 0.285)): tn(obs, [(r, 0), (r + 0.012, 0.006), (r, 0.012)], ouro, loc=(0, 0, z), lados=18)
    tn(obs, [(0, 0.0), (0.3, 0.0), (0.36, -0.03), (0.2, 0.08), (0.06, 0.2), (0, 0.22)], verm, loc=(0, 0, 3.47), lados=12); bl(obs, 0.05, ouro, (0, 0, 3.7))
    return entregar(obs, "PosteLanterna", res=512)


def farol_gelo():
    """Farol de gelo (raio 1 m, 7 m): o fogo azul entra na Unity em z = 5,2."""
    H.limpar(); obs = []
    gelo = C.tijolo("FG_Gelo", "#cfe6fa", "#6f9cc8", "#4a6f96", 1.5); neve = H.material("FG_Neve", [(0, "#c8daf0"), (1, "#ffffff")], 0.08); az = H.material("FG_Azul", [(0, "#2a5a94"), (1, "#5a92cc")], 0.12); cri = H.material("FG_Cristal", [(0, "#4aa0e0"), (1, "#e0f6ff")], 0.05)
    tn(obs, [(0, 0), (1.25, 0), (1.2, 0.35), (1.0, 0.5), (0.86, 2.2), (0.78, 3.9), (0.98, 4.1), (1.02, 4.35), (0, 4.36)], gelo, lados=18)
    tn(obs, [(1.32, 0), (1.36, 0.14), (1.1, 0.4), (0.98, 0.44)], neve, lados=18); tn(obs, [(1.04, 4.28), (1.1, 4.38), (0.9, 4.47), (0, 4.45)], neve, lados=18)
    for k in range(9):
        a = k * 0.698; r = 0.99; h = 0.25 + 0.2 * ((k * 7) % 3); tn(obs, [(0, -h), (0.05, 0), (0, 0.02)], cri, loc=(math.cos(a) * r, math.sin(a) * r, 4.2), lados=6)
    for k in range(6):
        a = k * math.pi / 3; tb(obs, [(math.cos(a) * 0.8, math.sin(a) * 0.8, 4.4), (math.cos(a) * 0.76, math.sin(a) * 0.76, 6.0)], 0.06, az, lados=7)
    tn(obs, [(0.9, 5.98), (1.0, 6.0), (1.0, 6.1), (0.5, 6.6), (0.12, 7.05), (0, 7.1)], az, lados=14); tn(obs, [(1.04, 6.06), (1.05, 6.16), (0.55, 6.68), (0.16, 7.12), (0, 7.2)], neve, lados=14)
    for (x, y, h, r) in ((1.5, 0.3, 0.9, 0.2), (1.35, -0.4, 0.6, 0.15), (-1.45, -0.3, 0.75, 0.18), (-1.2, 0.8, 0.5, 0.14)):
        o = tn(obs, [(r * 0.8, 0), (r, h * 0.55), (0, h)], cri, lados=6); H.por(o, rot=(0, 14 if x > 0 else -14, 0)); H.por(o, loc=(x, y, 0))
    return entregar(obs, "FarolGelo", res=1024)


def mostrador():
    """Mostrador do relógio da torre (raio 2,6 m), de pé, centrado na origem."""
    H.limpar(); obs = []
    face = H.material("MR_Face", [(0, "#e8dcc0"), (1, "#fffaea")], 0.08, escala=2); ouro = H.material("MR_Ouro", OURO, 0.1); esc = H.material("MR_Escuro", [(0, "#22263a"), (1, "#3a4060")], 0.05); gelo = H.material("MR_Gelo", [(0, "#8ac0ea"), (1, "#f0faff")], 0.05)
    disco(obs, 2.45, 0.18, face, (0, 0, 0), lados=48); H.por(tn(obs, [(2.4, 0), (2.68, 0.0), (2.72, 0.14), (2.62, 0.3), (2.42, 0.26)], ouro, lados=48), rot=(90, 0, 0))
    disco(obs, 1.35, 0.2, ouro, (0, 0, 0), lados=40); disco(obs, 1.28, 0.21, face, (0, 0, 0), lados=40)
    for k in range(12):
        a = math.radians(k * 30); g = k % 3 == 0
        o = cx(obs, (0.17 if g else 0.1, 0.06, 0.62 if g else 0.4), esc, (0, 0, 1.92), chanfro=0.02); H.por(o, rot=(0, math.degrees(a), 0)); H.por(o, loc=(0, -0.2, 0))
    for comp, larg, ang in ((1.25, 0.2, -52), (2.0, 0.13, 18)):
        o = plano(obs, [(-larg / 2, -0.3), (larg / 2, -0.3), (larg / 2, comp * 0.75), (larg * 1.2, comp * 0.78), (0, comp), (-larg * 1.2, comp * 0.78), (-larg / 2, comp * 0.75)], esc, esp=0.05); H.por(o, rot=(0, ang, 0)); H.por(o, loc=(0, -0.28, 0))
    H.por(tn(obs, [(0, 0), (0.2, 0), (0.2, 0.08), (0.1, 0.16), (0, 0.18)], ouro, lados=20), rot=(90, 0, 0)); H.por(obs[-1], loc=(0, -0.24, 0)); rnd = random.Random(2)
    for k in range(11):
        x = -1.9 + k * 0.38; z = -math.sqrt(max(0.05, 2.62 ** 2 - x * x)); h = rnd.uniform(0.3, 0.8); tn(obs, [(0, -h), (0.07, 0), (0, 0.03)], gelo, loc=(x, -0.12, z), lados=6)
    return entregar(obs, "MostradorRelogio", res=1024)


def carrinho_mina():
    """Carrinho de minério (1,6 x 2,4 m, frente -Y) com cristais e pedras."""
    H.limpar(); obs = []; rnd = random.Random(12)
    mad = C.tabuas("CM_Madeira", "#a07048", "#5e3e26", 3.0); ferro = H.material("CM_Ferro", [(0, "#33343c"), (1, "#7a7d8a")], 0.15); roda = H.material("CM_Roda", FERRO, 0.1)
    mine = H.material("CM_Pedra", [(0, "#5a544e"), (1, "#a8a096")], 0.25); cri = [H.material("CM_C%d" % i, c, 0.05) for i, c in enumerate(([(0, "#c8781e"), (1, "#ffd878")], [(0, "#2a8ac8"), (1, "#b8f0ff")]))]; luz = H.material("CM_Luz", [(0, "#ffb347"), (1, "#fff2b0")], 0.03)
    a, b = [(-0.62, -0.95, 0.5), (0.62, -0.95, 0.5), (0.62, 0.95, 0.5), (-0.62, 0.95, 0.5)], [(-0.8, -1.2, 1.35), (0.8, -1.2, 1.35), (0.8, 1.2, 1.35), (-0.8, 1.2, 1.35)]
    o = C._grade("caixa", [a, b], mad, fechar_u=True); md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = 0.08; H.aplicar_mods(o); reto(o); obs.append(o)
    cx(obs, (1.3, 1.95, 0.08), ferro, (0, 0, 0.5), chanfro=0.02)
    for s in (-1, 1):
        cx(obs, (0.09, 2.5, 0.1), ferro, (s * 0.81, 0, 1.36), chanfro=0.02); cx(obs, (1.7, 0.09, 0.1), ferro, (0, s * 1.21, 1.36), chanfro=0.02); cx(obs, (0.12, 2.5, 0.16), ferro, (s * 0.45, 0, 0.42), chanfro=0.03)
        for y in (-0.62, 0.62): tb(obs, [(s * 0.63, y, 0.5), (s * 0.82, y * 1.15, 1.35)], 0.035, ferro, lados=6)
        for y in (-0.7, 0.7):
            o = tn(obs, [(0, 0), (0.28, 0), (0.31, 0.03), (0.28, 0.05), (0.28, 0.11), (0.1, 0.13), (0.1, 0.17), (0, 0.17)], roda, lados=18); H.por(o, rot=(0, 90 * s, 0)); H.por(o, loc=(s * 0.52, y, 0.31))
    for y in (-0.7, 0.7): tb(obs, [(-0.6, y, 0.31), (0.6, y, 0.31)], 0.04, ferro, lados=7)
    for k in range(20):
        o = C.rocha_facetada("m", rnd.uniform(0.18, 0.32), mine, semente=k + 40, achatar=0.85); H.por(o, loc=(rnd.uniform(-0.5, 0.5), rnd.uniform(-0.85, 0.85), rnd.uniform(1.2, 1.45))); obs.append(o)
    for k in range(9):
        r, h = rnd.uniform(0.06, 0.11), rnd.uniform(0.3, 0.55); o = tn(obs, [(r * 0.7, 0), (r, h * 0.6), (0, h)], cri[k % 2], lados=6); H.por(o, rot=(rnd.uniform(-30, 30), rnd.uniform(-30, 30), 0)); H.por(o, loc=(rnd.uniform(-0.45, 0.45), rnd.uniform(-0.8, 0.8), 1.45))
    tb(obs, [(0, -1.22, 1.4), (0, -1.42, 1.62), (0, -1.5, 1.5)], 0.022, ferro, lados=6); tn(obs, [(0, 0), (0.08, 0.0), (0.1, 0.03), (0.1, 0.2), (0.05, 0.27), (0, 0.28)], luz, loc=(0, -1.5, 1.2), lados=10); tn(obs, [(0, 0.2), (0.12, 0.2), (0.05, 0.3), (0, 0.3)], ferro, loc=(0, -1.5, 1.2), lados=10)
    return entregar(obs, "CarrinhoMina", res=1024)


def fogueira():
    """Fogueira de acampamento: roda de pedras, toras cruzadas e brasas (a chama entra na Unity)."""
    H.limpar(); obs = []; rnd = random.Random(6)
    pedra = H.material("FO_Pedra", [(0, "#605a55"), (1, "#b4aca2")], 0.25); lenha = H.material("FO_Lenha", [(0, "#2e1c12"), (0.5, "#6a452a"), (1, "#8e6440")], 0.25, escala=12); brasa = H.material("FO_Brasa", [(0, "#ff5a14"), (1, "#ffd060")], 0.2, escala=10); cinza = H.material("FO_Cinza", [(0, "#2a2522"), (1, "#4e4642")], 0.2)
    tn(obs, [(0, 0.0), (0.62, 0.0), (0.5, 0.05), (0, 0.08)], cinza, lados=16)
    for k in range(10):
        a = k * 0.628 + rnd.uniform(-0.08, 0.08); o = C.rocha_facetada("p", rnd.uniform(0.17, 0.23), pedra, semente=k + 60, achatar=0.75); H.por(o, loc=(math.cos(a) * 0.68, math.sin(a) * 0.68, 0.09), rot=(0, 0, rnd.uniform(0, 360))); obs.append(o)
    for k in range(5):
        a = k * 1.257; tb(obs, [(math.cos(a) * 0.5, math.sin(a) * 0.5, 0.08), (math.cos(a) * -0.06, math.sin(a) * -0.06, 0.52)], [0.075, 0.06], lenha, lados=8)
    for k in range(12): o = C.rocha_facetada("b", rnd.uniform(0.05, 0.09), brasa, semente=k, achatar=0.7); H.por(o, loc=(rnd.uniform(-0.28, 0.28), rnd.uniform(-0.28, 0.28), 0.11)); obs.append(o)
    return entregar(obs, "FogueiraBase", res=512)


I.TODOS.update({
    "QuadroEdital": quadro_edital, "Palanque": palanque, "PalcoFestival": palco_festival, "PlacaFila": placa_fila, "TorreVigia": torre_vigia,
    "RochedoA": rochedo_a, "RochedoB": rochedo_b, "SuporteCajados": suporte_cajados, "ForjaPedra": forja_pedra, "MonteOuro": monte_ouro,
    "PosteLanterna": poste_lanterna, "FarolGelo": farol_gelo, "MostradorRelogio": mostrador, "CarrinhoMina": carrinho_mina, "FogueiraBase": fogueira,
})
NOVOS = ["QuadroEdital", "Palanque", "PalcoFestival", "PlacaFila", "TorreVigia", "RochedoA", "RochedoB", "SuporteCajados", "ForjaPedra", "MonteOuro",
         "PosteLanterna", "FarolGelo", "MostradorRelogio", "CarrinhoMina", "FogueiraBase"]
