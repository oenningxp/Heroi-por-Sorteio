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


def fonte_praca():
    """Fonte da praça: bacia de pedra com pilastras, pé torneado, bacia de cima e o porco da sorte no topo.
    Medidas que a água da Unity usa: água de baixo em z = 0,56 (raio 2,25), de cima em z = 2,36 (raio 0,95), jato em z = 3,0."""
    H.limpar(); obs = []
    pedra = C.tijolo("FP_Pedra", "#d8d2c8", "#968e86", "#6a635c", 1.35); lisa = H.material("FP_Lisa", [(0, "#a39b92"), (0.6, "#cfc8be"), (1, "#f2ede4")], 0.16, escala=5)
    ouro = H.material("FP_Ouro", OURO, 0.1); musgo = H.material("FP_Musgo", [(0, "#4e6a38"), (1, "#8aa85a")], 0.2); fundo = H.material("FP_Fundo", [(0, "#4a7f9a"), (1, "#7fb6cc")], 0.1)
    tn(obs, [(0, 0), (2.78, 0), (2.78, 0.1), (2.7, 0.14), (0, 0.14)], lisa, lados=40)
    tn(obs, [(2.6, 0.12), (2.6, 0.22), (2.44, 0.3), (2.42, 0.62), (2.5, 0.68)], pedra, lados=40)
    tn(obs, [(2.44, 0.66), (2.62, 0.7), (2.66, 0.79), (2.6, 0.87), (2.3, 0.88), (2.18, 0.84), (2.16, 0.7), (2.16, 0.22)], lisa, lados=40)
    tn(obs, [(2.17, 0.24), (0.0, 0.25)], fundo, lados=40)
    for k in range(8):
        a = k * math.pi / 4 + math.pi / 8; g = math.degrees(a) + 90
        for tam, r, z, m in (((0.42, 0.2, 0.62), 2.46, 0.4, lisa), ((0.5, 0.3, 0.12), 2.46, 0.8, lisa)):
            o = cx(obs, tam, m, (0, 0, 0), chanfro=0.03); H.por(o, rot=(0, 0, g)); H.por(o, loc=(math.cos(a) * r, math.sin(a) * r, z))
        tn(obs, [(0, 0), (0.1, 0), (0.11, 0.02), (0.07, 0.05), (0, 0.06)], ouro, lados=14); H.por(obs[-1], rot=(90, 0, g)); H.por(obs[-1], loc=(math.cos(a) * 2.565, math.sin(a) * 2.565, 0.45))
    tn(obs, [(0.0, 0.24), (0.66, 0.24), (0.66, 0.42), (0.56, 0.5), (0.36, 0.62), (0.25, 0.95), (0.29, 1.35), (0.42, 1.66), (0.34, 1.78), (0.3, 1.86), (0.44, 1.98), (0.86, 2.1), (1.1, 2.2), (1.18, 2.31), (1.15, 2.41), (1.06, 2.42), (0.99, 2.36), (0.96, 2.28), (0.0, 2.26)], lisa, lados=32)
    tn(obs, [(0.31, 1.76), (0.37, 1.8), (0.31, 1.85)], ouro, lados=24); tn(obs, [(0.27, 0.9), (0.31, 0.95), (0.27, 1.0)], ouro, lados=24)
    for k in range(16):
        a = k * math.pi / 8; bl(obs, 0.085, lisa, (math.cos(a) * 1.13, math.sin(a) * 1.13, 2.3), esc=(1, 1, 0.8), sub=2)
    # porco da sorte sentado
    tn(obs, [(0, 2.24), (0.3, 2.24), (0.32, 2.42), (0.26, 2.5), (0, 2.5)], lisa, lados=20)
    bl(obs, 0.23, lisa, (0, 0.03, 2.68), esc=(1, 0.95, 1.05), sub=3); bl(obs, 0.17, lisa, (0, -0.07, 2.9), sub=3); tn(obs, [(0, 0), (0.075, 0), (0.08, 0.06), (0, 0.065)], lisa, lados=14); H.por(obs[-1], rot=(90, 0, 0)); H.por(obs[-1], loc=(0, -0.2, 2.88))
    esc = H.material("FP_Escuro", [(0, "#4a443e"), (1, "#5a534c")], 0.0)
    for s in (-1, 1):
        bl(obs, 0.016, esc, (s * 0.027, -0.265, 2.88)); bl(obs, 0.02, esc, (s * 0.075, -0.21, 2.95)); tb(obs, [(s * 0.09, -0.04, 3.02), (s * 0.13, -0.08, 3.1), (s * 0.12, -0.13, 3.06)], [0.05, 0.035, 0.01], lisa, lados=7)
        bl(obs, 0.085, lisa, (s * 0.15, -0.14, 2.52), esc=(0.8, 1.3, 0.6)); tb(obs, [(s * 0.14, -0.1, 2.76), (s * 0.13, -0.19, 2.6)], [0.055, 0.045], lisa, lados=8)
    disco(obs, 0.085, 0.025, ouro, (0, -0.2, 2.68), lados=16)
    rnd = random.Random(5)
    for k in range(14):
        a = rnd.uniform(0, 6.28); bl(obs, rnd.uniform(0.07, 0.16), musgo, (math.cos(a) * 2.68, math.sin(a) * 2.68, 0.12), esc=(1, 1, 0.35), sub=2)
    return entregar(obs, "FontePraca", res=2048)


def espelho():
    """Espelho mágico de corpo inteiro: moldura dourada oval, pés em garra e gema no alto (2,75 m)."""
    H.limpar(); obs = []
    ouro = H.material("ES_Ouro", OURO, 0.1); mad = H.material("ES_Madeira", [(0, "#3a2030"), (1, "#7a4a5e")], 0.18, escala=9); gema = H.material("ES_Gema", [(0, "#3a5ad0"), (1, "#bfe4ff")], 0.03)
    vidro = H.material("ES_Vidro", [(0, "#7fb4dc"), (0.55, "#b9def5"), (1, "#eef9ff")], 0.0); luz = H.material("ES_Luz", [(0, "#ffffff"), (1, "#ffffff")], 0.0)
    RX, RZ, CZ = 0.62, 1.05, 1.42; n = 40; oval = lambda k, e=1.0: (RX * e * math.cos(2 * math.pi * k / n), RZ * e * math.sin(2 * math.pi * k / n))
    plano(obs, [oval(k) for k in range(n)], vidro, y=0, esp=0.05); H.por(obs[-1], loc=(0, 0, CZ))
    plano(obs, [oval(k, 1.09) for k in range(n)], mad, y=0, esp=0.05); H.por(obs[-1], loc=(0, 0.05, CZ))
    for e, r, y in ((1.03, 0.07, -0.01), (0.985, 0.028, -0.05)): tb(obs, [(oval(k, e)[0], y, CZ + oval(k, e)[1]) for k in range(n + 1)], r, ouro, lados=10)
    for x0, w in ((-0.22, 0.12), (0.02, 0.05)):
        plano(obs, [(x0 - 0.22, -0.5), (x0 - 0.22 + w, -0.5), (x0 + 0.28 + w, 0.55), (x0 + 0.28, 0.55)], luz, y=0, esp=0.012, t=0.5); H.por(obs[-1], loc=(0, -0.03, CZ))
    for k in range(12):
        x, z = oval(k * n / 12 + 1.6, 1.1); bl(obs, 0.05, ouro, (x, -0.02, CZ + z), sub=2)
    # alto: gema com volutas
    tn(obs, [(0, 0), (0.1, 0.1), (0.075, 0.24), (0, 0.32)], gema, loc=(0, -0.04, CZ + RZ * 1.06), lados=8)
    for s in (-1, 1):
        tb(obs, [(s * 0.08, 0, CZ + RZ * 1.08), (s * 0.26, 0, CZ + RZ * 1.12), (s * 0.36, 0, CZ + RZ * 1.02), (s * 0.3, 0, CZ + RZ * 0.98)], [0.045, 0.05, 0.035, 0.02], ouro, lados=8)
        tb(obs, [(s * 0.72, 0.03, 0.1), (s * 0.76, 0.03, 0.9), (s * 0.74, 0.03, 1.75)], [0.06, 0.05, 0.045], mad, lados=9); bl(obs, 0.08, ouro, (s * 0.74, 0.03, 1.8)); bl(obs, 0.055, ouro, (s * 0.68, 0.0, CZ))
        for y in (-0.36, 0.36): tb(obs, [(s * 0.72, 0.03, 0.2), (s * 0.73, y * 0.6, 0.18), (s * 0.74, y, 0.05)], [0.055, 0.05, 0.06], mad, lados=8); bl(obs, 0.065, ouro, (s * 0.74, y, 0.055))
    tb(obs, [(-0.72, 0.03, 0.22), (0.72, 0.03, 0.22)], 0.04, mad, lados=8)
    return entregar(obs, "EspelhoMagico", res=1024)


def cristais():
    """Moita de cristais grandes (o maior com 6 m), cor neutra: o reino tinge."""
    H.limpar(); obs = []; rnd = random.Random(14)
    m = H.material("CR_Cristal", [(0, "#8f94a8"), (0.45, "#c9d0e2"), (1, "#ffffff")], 0.1, escala=1.6); base = H.material("CR_Base", [(0, "#8a8a92"), (1, "#c8c8d0")], 0.25)
    for (x, y, h, r, ax, ay) in ((0, 0, 6.0, 0.82, 4, -3), (1.05, -0.35, 4.1, 0.6, 9, 16), (-1.0, -0.2, 3.5, 0.55, 5, -19), (0.3, 1.0, 3.0, 0.5, -20, 6), (-0.35, -1.1, 2.3, 0.42, 24, -5), (1.6, 0.7, 1.8, 0.34, -14, 27), (-1.6, 0.8, 1.5, 0.3, -16, -28)):
        o = tn(obs, [(r * 0.7, -0.6), (r, h * 0.12), (r * 0.94, h * 0.72), (0.0, h)], m, lados=6); reto(o)
        H.por(o, rot=(0, 0, rnd.uniform(0, 60))); H.por(o, rot=(ax, ay, 0)); H.por(o, loc=(x, y, 0))
    for k in range(9):
        a = k * 0.7 + rnd.uniform(-0.2, 0.2); o = C.rocha_facetada("b", rnd.uniform(0.35, 0.6), base, semente=k + 90, achatar=0.6); H.por(o, loc=(math.cos(a) * 1.75, math.sin(a) * 1.6, 0.05)); obs.append(o)
    return entregar(obs, "CristalGrande", res=1024)


ROSA = [(0, "#e88f9a"), (0.5, "#f8b7bb"), (1, "#ffdcd8")]


def porco_corpo():
    """O porco fugido, em três peças que o código mexe: corpo (com rabo e lenço), cabeça e pata. Origem no chão, frente para -Y."""
    H.limpar(); obs = []
    rosa = H.material("PO_Rosa", ROSA, 0.07, escala=3); claro = H.material("PO_Claro", [(0, "#ffcfcb"), (1, "#ffe9e3")], 0.04); mancha = H.material("PO_Mancha", [(0, "#a86a58"), (1, "#c98d76")], 0.08); pano = H.material("PO_Lenco", VERMELHO, 0.06, escala=4); ouro = H.material("PO_Ouro", OURO, 0.05)
    bl(obs, 0.262, rosa, (0, 0.02, 0.44), esc=(1.04, 1.42, 0.97), sub=4); bl(obs, 0.24, rosa, (0, 0.24, 0.45), esc=(1.03, 1, 1), sub=3); bl(obs, 0.225, rosa, (0, -0.2, 0.46), sub=3); bl(obs, 0.215, claro, (0, 0.02, 0.35), esc=(0.92, 1.42, 0.86), sub=3)
    for loc, r, e in (((0.17, 0.2, 0.56), 0.115, (0.62, 1.15, 0.8)), ((-0.12, -0.02, 0.655), 0.1, (1, 1.2, 0.36)), ((-0.2, 0.3, 0.42), 0.075, (0.5, 1, 1))): bl(obs, r, mancha, loc, esc=e, sub=3)
    pts = [(0, 0.46, 0.5)] + [(math.sin(t * 6.6) * 0.05, 0.5 + t * 0.055, 0.53 + math.cos(t * 6.6) * 0.05 + t * 0.03) for t in (0, 0.16, 0.32, 0.48, 0.64, 0.8, 0.96, 1.12)]
    tb(obs, pts, [0.03, 0.028, 0.027, 0.025, 0.024, 0.022, 0.02, 0.017, 0.011], rosa, lados=8)
    # lenço no pescoço, com o nó atrás e uma moedinha na frente
    n = 22; tb(obs, [(math.cos(2 * math.pi * k / n) * 0.205, -0.315 + math.sin(2 * math.pi * k / n) * 0.05, 0.47 + math.sin(2 * math.pi * k / n) * 0.2) for k in range(n + 1)], 0.034, pano, lados=8)
    o = plano(obs, [(-0.13, 0), (0.13, 0), (0, -0.17)], pano, y=0, esp=0.03); H.por(o, rot=(-14, 0, 0)); H.por(o, loc=(0, -0.385, 0.32))
    disco(obs, 0.045, 0.02, ouro, (0, -0.415, 0.275), lados=18)
    return entregar(obs, "PorcoCorpo", res=512)


def porco_cabeca():
    """Cabeça do porco; a origem é o pescoço."""
    H.limpar(); obs = []
    rosa = H.material("PC_Rosa", ROSA, 0.07, escala=3); forte = H.material("PC_Forte", [(0, "#ee7f8e"), (1, "#ff9ea6")], 0.04); pr = H.material("PC_Preto", [(0, "#2a1620"), (1, "#3c2430")], 0.0); br = H.material("PC_Branco", [(0, "#ffffff"), (1, "#ffffff")], 0.0); nar = H.material("PC_Narina", [(0, "#9c3f50"), (1, "#b85264")], 0.0)
    bl(obs, 0.225, rosa, (0, -0.13, 0.05), esc=(1.06, 0.98, 1.0), sub=4)
    for s in (-1, 1): bl(obs, 0.1, rosa, (s * 0.115, -0.215, -0.02), esc=(1, 0.9, 0.95), sub=3); bl(obs, 0.045, forte, (s * 0.175, -0.255, 0.0), esc=(0.7, 0.5, 0.62), sub=2)
    tn(obs, [(0, 0), (0.098, 0), (0.104, 0.02), (0.1, 0.1), (0.09, 0.115), (0, 0.115)], forte, lados=20); H.por(obs[-1], rot=(90, 0, 0)); H.por(obs[-1], loc=(0, -0.31, 0.02))
    for s in (-1, 1):
        bl(obs, 0.022, nar, (s * 0.036, -0.422, 0.03), esc=(0.75, 0.4, 1.25), sub=2)
        bl(obs, 0.043, pr, (s * 0.098, -0.318, 0.125), esc=(0.82, 0.5, 1.18), sub=3); bl(obs, 0.0145, br, (s * 0.098 + 0.011, -0.342, 0.146), sub=2); bl(obs, 0.007, br, (s * 0.098 - 0.012, -0.341, 0.108), sub=1)
        tb(obs, [(s * 0.055, -0.335, 0.195), (s * 0.1, -0.33, 0.212), (s * 0.14, -0.312, 0.2)], [0.006, 0.0095, 0.005], pr, lados=6)
        # orelha caída: base larga, dobra e ponta
        tb(obs, [(s * 0.105, -0.06, 0.2), (s * 0.165, -0.085, 0.29), (s * 0.2, -0.15, 0.31), (s * 0.215, -0.215, 0.25)], [0.062, 0.07, 0.055, 0.012], rosa, lados=10)
        tb(obs, [(s * 0.128, -0.098, 0.225), (s * 0.172, -0.128, 0.282), (s * 0.198, -0.178, 0.282)], [0.03, 0.04, 0.02], forte, lados=8)
    tb(obs, [(-0.062, -0.372, -0.075), (-0.03, -0.386, -0.096), (0, -0.39, -0.102), (0.03, -0.386, -0.096), (0.062, -0.372, -0.075)], 0.0065, pr, lados=6)
    return entregar(obs, "PorcoCabeca", res=512)


def porco_pata():
    """Pata do porco; a origem é a junta de cima."""
    H.limpar(); obs = []
    rosa = H.material("PP_Rosa", ROSA, 0.07, escala=3); casco = H.material("PP_Casco", [(0, "#5a3a3c"), (1, "#8a5f5c")], 0.08)
    bl(obs, 0.092, rosa, (0, 0, -0.02), sub=3); tn(obs, [(0, -0.215), (0.068, -0.215), (0.066, -0.17), (0.08, -0.08), (0.088, 0), (0, 0)], rosa, lados=16)
    tn(obs, [(0, -0.285), (0.08, -0.285), (0.078, -0.25), (0.07, -0.205), (0, -0.205)], casco, lados=16); cx(obs, (0.012, 0.06, 0.07), H.material("PP_Risco", [(0, "#2e1c1e"), (1, "#2e1c1e")], 0.0), (0, -0.062, -0.25), chanfro=0)
    return entregar(obs, "PorcoPata", res=256)


def janela_larga():
    """Janela de vidro com arco, caixilho e cortininhas, na medida do vão da parede larga do kit (1,2 x 1,7 m, peitoril em z = 1,0)."""
    H.limpar(); obs = []
    mad = H.material("JL_Madeira", [(0, "#4a2f1d"), (1, "#7a5434")], 0.18, escala=12); vid = H.material("JL_Vidro", [(0, "#5d87a8"), (0.55, "#8fb8d2"), (1, "#c4e0ee")], 0.05, escala=2)
    cort = H.material("JL_Cortina", [(0, "#e8d6ae"), (1, "#fff4d8")], 0.1, escala=9); luz = H.material("JL_Luz", [(0, "#eaf6fc"), (1, "#eaf6fc")], 0.0)
    R, CZ, Y = 0.63, 2.09, 0.07
    arco = [(R * math.cos(math.pi * k / 18), CZ + R * math.sin(math.pi * k / 18)) for k in range(19)]
    plano(obs, [(R, 0.96)] + arco + [(-R, 0.96)], vid, y=0, esp=0.03); H.por(obs[-1], loc=(0, Y + 0.03, 0))
    for s in (-1, 1):   # cortina presa de lado (duas peças convexas)
        for pts in ([(0.6, 1.6), (0.6, 2.2), (0.5, 2.44), (0.3, 2.6), (0.05, 2.66), (0.12, 2.2), (0.3, 1.85), (0.46, 1.6)], [(0.6, 1.6), (0.46, 1.6), (0.36, 1.3), (0.3, 1.02), (0.6, 1.02)]):
            o = plano(obs, [(s * x, z) for x, z in pts][::s], cort, y=0, esp=0.01); H.por(o, loc=(0, Y + 0.008, 0))
    for x0, w in ((-0.02, 0.05), (0.1, 0.025)):
        o = plano(obs, [(x0 - 0.16, 1.12), (x0 - 0.16 + w, 1.12), (x0 + 0.2 + w, 1.98), (x0 + 0.2, 1.98)], luz, y=0, esp=0.006, t=0.5); H.por(o, loc=(0, Y, 0))
    pts = [(-0.6, Y, 1.0)] + [(-x * 0.955, Y, z if z <= CZ else CZ + (z - CZ) * 0.955) for x, z in arco] + [(0.6, Y, 1.0)]
    tb(obs, pts, 0.05, mad, lados=6)
    cx(obs, (1.36, 0.24, 0.09), mad, (0, Y - 0.1, 0.985), chanfro=0.02); cx(obs, (0.05, 0.05, 1.68), mad, (0, Y - 0.015, 1.84), chanfro=0.01)
    for z in (1.42, 1.86): cx(obs, (1.16, 0.045, 0.045), mad, (0, Y - 0.012, z), chanfro=0.01)
    for a in (45, 135): tb(obs, [(0, Y - 0.012, 1.9), (0.55 * math.cos(math.radians(a)), Y - 0.012, 2.09 + 0.55 * math.sin(math.radians(a)))], 0.02, mad, lados=6)
    return entregar(obs, "JanelaLarga", res=512)


def floreira():
    """Floreira de janela (encaixa embaixo da janela larga)."""
    H.limpar(); obs = []; rnd = random.Random(31)
    mad = C.tabuas("FL_Madeira", "#9a6a42", "#5e3e26", 5.0); folha = H.material("FL_Folha", [(0, "#3f6a34"), (1, "#86b45a")], 0.2, escala=9); terra = H.material("FL_Terra", [(0, "#3a281c"), (1, "#5a4030")], 0.2)
    cores = [H.material("FL_%d" % i, c, 0.04) for i, c in enumerate(([(0, "#c0283a"), (1, "#ff7a72")], [(0, "#e0a020"), (1, "#fff09a")], [(0, "#c04a92"), (1, "#ffb4dc")], [(0, "#dfe2f2"), (1, "#ffffff")]))]
    cx(obs, (1.2, 0.26, 0.22), mad, (0, -0.2, 0.83), chanfro=0.02); cx(obs, (1.1, 0.18, 0.03), terra, (0, -0.2, 0.94), chanfro=0)
    for x in (-0.42, 0.42): tb(obs, [(x, -0.05, 0.55), (x, -0.12, 0.66), (x, -0.26, 0.72)], 0.022, mad, lados=6)
    for k in range(13): bl(obs, rnd.uniform(0.07, 0.11), folha, (-0.52 + k * 0.087, -0.2 + rnd.uniform(-0.09, 0.07), 0.98 + rnd.uniform(-0.02, 0.05)), esc=(1, 1, 0.8), sub=1)
    for k in range(15):
        x, y, z, m = -0.53 + k * 0.076, -0.22 + rnd.uniform(-0.11, 0.06), 1.06 + rnd.uniform(-0.03, 0.08), cores[rnd.randint(0, 3)]
        for q in range(5):
            a = q * 1.257 + k; bl(obs, 0.026, m, (x + math.cos(a) * 0.03, y - 0.012, z + math.sin(a) * 0.03), esc=(1, 0.6, 1), sub=1)
        bl(obs, 0.018, cores[1], (x, y - 0.03, z), sub=1)
    return entregar(obs, "Floreira", res=512)


def mastro():
    """Mastro com estandarte da coroa (4,9 m)."""
    H.limpar(); obs = []
    pedra = H.material("MA_Pedra", [(0, "#8a837b"), (1, "#c8c0b6")], 0.2); mad = H.material("MA_Madeira", MADEIRA, 0.2, escala=10); ouro = H.material("MA_Ouro", OURO, 0.08); pano = H.material("MA_Pano", [(0, "#7a1628"), (0.6, "#b52a3e"), (1, "#d8485a")], 0.1, escala=3)
    tn(obs, [(0, 0), (0.5, 0), (0.5, 0.14), (0.4, 0.2), (0.36, 0.42), (0.2, 0.5), (0, 0.5)], pedra, lados=8)
    tb(obs, [(0, 0, 0.4), (0, 0, 2.5), (0, 0, 4.7)], [0.075, 0.065, 0.055], mad, lados=10); tn(obs, [(0, 0), (0.07, 0.02), (0.1, 0.1), (0.05, 0.2), (0, 0.32)], ouro, loc=(0, 0, 4.68), lados=12)
    for z in (0.55, 1.5): tn(obs, [(0.07, 0), (0.09, 0.02), (0.09, 0.07), (0.07, 0.09)], ouro, loc=(0, 0, z), lados=12)
    tb(obs, [(-0.72, -0.1, 4.35), (0.72, -0.1, 4.35)], 0.035, mad, lados=8)
    for s in (-1, 1): bl(obs, 0.06, ouro, (s * 0.74, -0.1, 4.35)); tb(obs, [(s * 0.4, -0.1, 4.35), (0, -0.02, 4.6)], 0.012, ouro, lados=5)
    n = 14; lin = []
    for i in range(n + 1):
        u = i / n; z = 4.33 - 2.45 * u; lin.append([(x, -0.11 + 0.05 * math.sin(u * 5 + x * 2.4) * u, z - (0.0 if i < n else 0.34 * (1 - abs(x) / 0.6))) for x in (-0.6, -0.3, 0.0, 0.3, 0.6)])
    o = C._grade("pano", lin[::-1], pano); md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = 0.03; H.aplicar_mods(o); obs.append(o)
    for s in (-1, 1): tb(obs, [l[0 if s < 0 else 4] for l in lin], 0.02, ouro, lados=6)
    def rec(pts, y=-0.19): o = plano(obs, pts, ouro, y=0, esp=0.03); H.por(o, loc=(0, y, 3.45))
    rec([(-0.34, -0.16), (0.34, -0.16), (0.36, 0.05), (-0.36, 0.05)]); rec([(-0.34, -0.29), (0.34, -0.29), (0.34, -0.2), (-0.34, -0.2)])
    for tri in ([(-0.36, 0.0), (-0.14, 0.0), (-0.4, 0.24)], [(-0.19, 0.0), (0.19, 0.0), (0, 0.32)], [(0.14, 0.0), (0.36, 0.0), (0.4, 0.24)]): rec(tri)
    for x, z in ((-0.4, 0.27), (0, 0.35), (0.4, 0.27)): bl(obs, 0.045, ouro, (x, -0.19, 3.45 + z))
    return entregar(obs, "MastroEstandarte", res=1024)


def estandarte_parede():
    """Estandarte da fachada do palácio (1,5 x 3,6 m): a origem é o meio da vara, encostada na parede."""
    H.limpar(); obs = []
    mad = H.material("EP_Madeira", MADEIRA, 0.2, escala=10); ouro = H.material("EP_Ouro", OURO, 0.08); pano = H.material("EP_Pano", [(0, "#7a1628"), (0.6, "#b52a3e"), (1, "#d8485a")], 0.1, escala=3); faixa = H.material("EP_Faixa", [(0, "#5c0f1e"), (1, "#8a1c30")], 0.06, escala=3)
    tb(obs, [(-0.88, -0.14, 0), (0.88, -0.14, 0)], 0.045, mad, lados=8)
    for s in (-1, 1): bl(obs, 0.08, ouro, (s * 0.92, -0.14, 0)); tb(obs, [(s * 0.62, 0.02, 0), (s * 0.62, -0.14, 0)], 0.03, ouro, lados=6)
    def folha(larg, comp, bico, y, mat, n=12):
        lin = []
        for i in range(n + 1):
            u = i / n; lin.append([(x * larg, y + 0.03 * math.sin(u * 5 + x * 2.2) * u, -0.03 - comp * u - (0.0 if i < n else bico * (1 - abs(x)))) for x in (-1, -0.5, 0, 0.5, 1)])
        o = C._grade("pano", lin[::-1], mat); md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = 0.025; H.aplicar_mods(o); obs.append(o); return lin
    lin = folha(0.75, 3.1, 0.5, -0.15, pano); folha(0.16, 3.1, 0.62, -0.175, faixa)
    for s in (0, 4): tb(obs, [l[s] for l in lin], 0.026, ouro, lados=6)
    tb(obs, [lin[-1][k] for k in range(5)], 0.026, ouro, lados=6)
    def rec(pts, e=0.03): o = plano(obs, pts, ouro, y=0, esp=e); H.por(o, loc=(0, -0.235, -1.05))
    for pts in ([(-0.44, -0.2), (0.44, -0.2), (0.47, 0.06), (-0.47, 0.06)], [(-0.44, -0.37), (0.44, -0.37), (0.44, -0.26), (-0.44, -0.26)], [(-0.47, 0.0), (-0.18, 0.0), (-0.52, 0.32)], [(-0.25, 0.0), (0.25, 0.0), (0, 0.42)], [(0.18, 0.0), (0.47, 0.0), (0.52, 0.32)]): rec(pts)
    for x, z in ((-0.52, 0.35), (0, 0.46), (0.52, 0.35)): bl(obs, 0.06, ouro, (x, -0.235, -1.05 + z))
    for k in range(5): a = math.radians(90 + 72 * k); b = math.radians(126 + 72 * k); c = math.radians(54 + 72 * k); plano(obs, [(0, 0), (0.12 * math.cos(c), 0.12 * math.sin(c)), (0.3 * math.cos(a), 0.3 * math.sin(a)), (0.12 * math.cos(b), 0.12 * math.sin(b))], ouro, y=0, esp=0.03); H.por(obs[-1], loc=(0, -0.235, -2.2))
    return entregar(obs, "EstandarteParede", res=1024)


def barricada():
    """Barricada do castelo (5,2 m): cavaletes em X, toras apontadas e uma placa pouco ameaçadora."""
    H.limpar(); obs = []; rnd = random.Random(17)
    tora = H.material("BA_Tora", [(0, "#3e281a"), (0.5, "#6a4830"), (1, "#8a6444")], 0.25, escala=9); ponta = H.material("BA_Ponta", [(0, "#b48a5c"), (1, "#e4c294")], 0.15); tab = C.tabuas("BA_Tabua", "#8a6242", "#4e3422", 3.0); cord = H.material("BA_Corda", [(0, "#8a6a3e"), (1, "#c8a468")], 0.2, escala=20); ferro = H.material("BA_Ferro", FERRO, 0.1); tinta = H.material("BA_Tinta", [(0, "#8a1c28"), (1, "#c23a44")], 0.0)
    def estaca(a, b, r):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); tb(obs, [tuple(a), tuple(b)], [r, r * 0.92], tora, lados=9); tb(obs, [tuple(b), tuple(b + d * 0.34)], [r * 0.92, 0.005], ponta, lados=9)
    for x in (-2.0, 0.0, 2.0):
        estaca((x - 0.05, 0.6, 0.0), (x - 0.05, -0.55, 1.95), 0.12); estaca((x + 0.18, -0.6, 0.0), (x + 0.18, 0.55, 1.85), 0.12); tb(obs, [(x - 0.2, 0, 1.0), (x + 0.32, 0, 1.0)], 0.17, cord, lados=8)
    estaca((-2.75, 0, 1.12), (2.55, 0, 1.18), 0.13)
    for k in range(5): x = -2.3 + k * 1.15; estaca((x, 0.35, 0.35 + 0.1 * (k % 2)), (x + 0.1, -1.0, 1.25 + 0.2 * (k % 2)), 0.085)
    for z, r in ((0.45, 3), (1.62, -4), (2.1, 2)): o = cx(obs, (5.1, 0.09, 0.32), tab, (0, 0, 0), chanfro=0.02); H.por(o, rot=(0, r, 0)); H.por(o, loc=(0, -0.24 if z < 2 else -0.05, z))
    placa = H.material("BA_Placa", [(0, "#c8a878"), (1, "#f0dcb0")], 0.15, escala=5)
    o = cx(obs, (1.7, 0.07, 0.72), placa, (0, 0, 0), chanfro=0.03); H.por(o, rot=(0, -5, 0)); H.por(o, loc=(0.75, -0.42, 1.42));
    texto(obs, "VOLTE", 0.32, tinta, (0, 0, 0.12), extrude=0.008); H.por(obs[-1], rot=(0, -5, 0)); H.por(obs[-1], loc=(0.75, -0.462, 1.42)); texto(obs, "outro dia", 0.19, tinta, (0, 0, -0.18), extrude=0.008); H.por(obs[-1], rot=(0, -5, 0)); H.por(obs[-1], loc=(0.75, -0.462, 1.42))
    for x in (0.02, 1.48): bl(obs, 0.035, ferro, (x, -0.47, 1.62 if x > 1 else 1.75))
    return entregar(obs, "Barricada", res=1024)


def cavalete():
    """Barreira da vistoria: três cavaletes listrados com lampiões e a placa (5,2 m)."""
    H.limpar(); obs = []
    mad = H.material("CV_Madeira", MADEIRA, 0.2, escala=10); am = H.material("CV_Amarelo", [(0, "#c8921e"), (1, "#ffd95a")], 0.08); pr = H.material("CV_Preto", [(0, "#26242c"), (1, "#45424e")], 0.08); papel = H.material("CV_Papel", PAPEL, 0.06); tinta = H.material("CV_Tinta", [(0, "#3a2c26"), (1, "#3a2c26")], 0.0); luz = H.material("CV_Luz", [(0, "#ff9a30"), (1, "#fff0a0")], 0.03); ferro = H.material("CV_Ferro", FERRO, 0.1); verm = H.material("CV_Verm", VERMELHO, 0.05)
    for x0 in (-1.75, 0.0, 1.75):
        for x in (x0 - 0.66, x0 + 0.66):
            for y in (-0.3, 0.3): tb(obs, [(x, y, 0.0), (x, y * 0.12, 1.22)], 0.045, mad, lados=8)
            tb(obs, [(x, -0.2, 0.42), (x, 0.2, 0.42)], 0.03, mad, lados=7)
        for z in (0.72, 1.08):
            for k in range(8): cx(obs, (0.2, 0.07, 0.24), am if k % 2 else pr, (x0 - 0.7 + k * 0.2, -0.07, z), chanfro=0.008)
        for x in (x0 - 0.66, x0 + 0.66):
            tn(obs, [(0, 0), (0.09, 0), (0.09, 0.03), (0.06, 0.05), (0.075, 0.16), (0.05, 0.22), (0, 0.22)], luz, loc=(x, -0.02, 1.24), lados=10); tn(obs, [(0, 0.2), (0.1, 0.2), (0.04, 0.29), (0, 0.29)], ferro, loc=(x, -0.02, 1.24), lados=10)
    tb(obs, [(0, 0.06, 0.9), (0, 0.06, 2.15)], 0.045, mad, lados=8); cx(obs, (1.5, 0.05, 0.72), mad, (0, 0, 1.92), chanfro=0.025); cx(obs, (1.38, 0.02, 0.6), papel, (0, -0.03, 1.92), chanfro=0)
    texto(obs, "VISTORIA", 0.23, verm, (0, -0.045, 2.03), extrude=0.005); texto(obs, "formulário em 3 vias", 0.105, tinta, (0, -0.045, 1.8), extrude=0.004)
    return entregar(obs, "BarreiraVistoria", res=1024)


def coruja():
    """Coruja-correio do Sir Protocolo com a carta lacrada (as asas são o modelo CorujaAsa)."""
    H.limpar(); obs = []
    pena = H.material("CO_Pena", [(0, "#241f33"), (0.6, "#3d3654"), (1, "#5c5278")], 0.2, escala=12); peito = H.material("CO_Peito", [(0, "#5a5072"), (1, "#8a80a6")], 0.25, escala=18); olho = H.material("CO_Olho", [(0, "#ffb020"), (1, "#ffe884")], 0.02); pr = H.material("CO_Preto", [(0, "#101018"), (1, "#1c1c26")], 0.0); ouro = H.material("CO_Ouro", OURO, 0.05); papel = H.material("CO_Papel", PAPEL, 0.06); cera = H.material("CO_Cera", [(0, "#5a2a8a"), (1, "#a86ae0")], 0.03)
    tn(obs, [(0, -0.36), (0.16, -0.33), (0.27, -0.12), (0.28, 0.1), (0.2, 0.28), (0, 0.33)], pena, lados=20); bl(obs, 0.245, pena, (0, -0.03, 0.36), sub=3); bl(obs, 0.21, peito, (0, -0.15, -0.03), esc=(0.98, 0.85, 1.25), sub=3)
    for s in (-1, 1):
        disco(obs, 0.115, 0.03, peito, (s * 0.1, -0.225, 0.38), lados=20); bl(obs, 0.078, olho, (s * 0.1, -0.245, 0.38), esc=(1, 0.45, 1), sub=3); bl(obs, 0.04, pr, (s * 0.095, -0.277, 0.38), esc=(1, 0.4, 1), sub=2); bl(obs, 0.012, papel, (s * 0.095 - 0.014, -0.293, 0.4))
        tb(obs, [(s * 0.13, -0.05, 0.54), (s * 0.19, -0.07, 0.66), (s * 0.21, -0.06, 0.74)], [0.06, 0.035, 0.005], pena, lados=8); tb(obs, [(s * 0.1, -0.02, -0.33), (s * 0.1, -0.05, -0.44)], [0.035, 0.03], ouro, lados=7)
    tn(obs, [(0, 0), (0.035, 0.03), (0.03, 0.08), (0, 0.1)], ouro, lados=8); H.por(obs[-1], rot=(200, 0, 0)); H.por(obs[-1], loc=(0, -0.27, 0.35))
    for k in (-1, 0, 1): tb(obs, [(k * 0.06, 0.12, -0.25), (k * 0.1, 0.26, -0.46)], [0.05, 0.03], pena, lados=7)
    cx(obs, (0.46, 0.3, 0.025), papel, (0, -0.05, -0.47), chanfro=0.004)
    for s in (-1, 1): tb(obs, [(s * 0.23, 0.1, -0.455), (0, -0.05, -0.452)], 0.005, cera, lados=4)
    tn(obs, [(0, 0), (0.05, 0), (0.045, 0.02), (0, 0.022)], cera, loc=(0, -0.05, -0.457), lados=12)
    return entregar(obs, "Coruja", res=512)


def coruja_asa():
    """Asa aberta para +X a partir da origem."""
    H.limpar(); obs = []
    pena = H.material("CA_Pena", [(0, "#2a243c"), (1, "#6a6088")], 0.2, escala=8)
    for k in range(9):
        u = k / 8; comp = 0.62 + 0.42 * math.sin(math.pi * (0.25 + 0.6 * u)); ang = -78 + 74 * u
        o = plano(obs, [(0, -0.055), (comp * 0.8, -0.075), (comp, 0), (comp * 0.8, 0.06), (0, 0.05)], pena, y=0, esp=0.016); H.por(o, rot=(90, 0, ang * -1)); H.por(o, loc=(0.05 + 0.3 * u, 0.02 + 0.05 * (1 - u), 0.006 * k))
    tb(obs, [(0, 0, 0), (0.25, -0.05, 0.02), (0.5, -0.04, 0.02)], [0.07, 0.055, 0.02], pena, lados=8)
    return entregar(obs, "CorujaAsa", res=512)


def mochila():
    """Mochila enorme do mercador viajante (origem embaixo, costas em y = 0, 1,25 m)."""
    H.limpar(); obs = []
    couro = H.material("MM_Couro", [(0, "#5a3522"), (0.6, "#8a5a3a"), (1, "#b07c50")], 0.2, escala=8); couro2 = H.material("MM_Couro2", [(0, "#42281a"), (1, "#6e4830")], 0.15); lona = H.material("MM_Lona", [(0, "#3f6a62"), (1, "#7fb2a4")], 0.15, escala=7); verm = H.material("MM_Verm", VERMELHO, 0.12); ouro = H.material("MM_Ouro", OURO, 0.06); ferro = H.material("MM_Ferro", FERRO, 0.1); luz = H.material("MM_Luz", [(0, "#ffb347"), (1, "#fff2b0")], 0.03); papel = H.material("MM_Papel", PAPEL, 0.05)
    cx(obs, (0.78, 0.48, 0.92), couro, (0, 0.24, 0.48), chanfro=0.13); cx(obs, (0.84, 0.54, 0.3), lona, (0, 0.25, 0.9), chanfro=0.12); cx(obs, (0.48, 0.18, 0.4), couro2, (0, 0.52, 0.33), chanfro=0.06); cx(obs, (0.5, 0.2, 0.14), lona, (0, 0.53, 0.52), chanfro=0.05); bl(obs, 0.035, ouro, (0, 0.64, 0.48))
    for x in (-0.22, 0.22): cx(obs, (0.07, 0.03, 0.42), couro2, (x, 0.505, 0.8), chanfro=0.01); cx(obs, (0.1, 0.035, 0.08), ouro, (x, 0.52, 0.7), chanfro=0.015); tb(obs, [(x, 0.0, 0.85), (x, -0.16, 0.7), (x, -0.16, 0.35), (x, 0.0, 0.18)], 0.03, couro2, lados=6)
    o = H.tubo("rolo", [(-0.52, 0, 0), (0.52, 0, 0)], [0.13, 0.13], verm, lados=16); H.por(o, loc=(0, 0.26, 1.16)); obs.append(o)
    for x in (-0.28, 0.28): o = tn(obs, [(0.13, 0), (0.145, 0.01), (0.145, 0.05), (0.13, 0.06)], ouro, lados=16); H.por(o, rot=(0, 90, 0)); H.por(o, loc=(x, 0.26, 1.16))
    tn(obs, [(0, 0), (0.14, 0), (0.17, 0.05), (0.17, 0.15), (0.14, 0.17), (0, 0.17)], ferro, loc=(-0.52, 0.3, 0.32), lados=14); tb(obs, [(-0.52, 0.3, 0.49), (-0.46, 0.3, 0.62)], 0.012, ferro)
    tn(obs, [(0, 0), (0.07, 0), (0.08, 0.03), (0.08, 0.17), (0.04, 0.23), (0, 0.24)], luz, loc=(0.52, 0.32, 0.4), lados=10); tn(obs, [(0, 0.17), (0.1, 0.17), (0.04, 0.26), (0, 0.26)], ferro, loc=(0.52, 0.32, 0.4), lados=10); tb(obs, [(0.52, 0.32, 0.64), (0.46, 0.28, 0.76)], 0.012, ferro)
    for x, r in ((-0.3, -14), (-0.18, 6), (0.32, 12)): o = H.tubo("perg", [(0, 0, -0.3), (0, 0, 0.3)], [0.04, 0.04], papel, lados=10); H.por(o, rot=(8, r, 0)); H.por(o, loc=(x, 0.44, 1.1)); obs.append(o)
    return entregar(obs, "MochilaMercador", res=512)


def placa_greve():
    """Cartaz de greve: sarrafo e folha em branco (o texto entra na Unity, centro em z = 2,6)."""
    H.limpar(); obs = []
    mad = H.material("PG_Madeira", MADEIRA, 0.2, escala=10); papel = H.material("PG_Papel", PAPEL, 0.12, escala=4)
    tb(obs, [(0, 0.05, 0.9), (0.01, 0.05, 2.9)], 0.04, mad, lados=8); cx(obs, (1.7, 0.04, 0.86), mad, (0, 0.01, 2.6), chanfro=0.02)
    plano(obs, [(-0.8, -0.38), (-0.3, -0.4), (0.2, -0.37), (0.8, -0.39), (0.79, 0.38), (0.25, 0.4), (-0.3, 0.37), (-0.81, 0.39)], papel, y=0, esp=0.012); H.por(obs[-1], loc=(0, -0.025, 2.6))
    return entregar(obs, "PlacaGreve", res=512)


def tenda():
    """Tenda do quartel (3,6 x 4,4 m, 2,7 m de altura): lona clara com barrado azul, fundo fechado e entrada com as abas presas."""
    H.limpar(); obs = []
    lona = H.material("TQ_Lona", [(0, "#a8946a"), (0.25, "#d8c79c"), (1, "#f4ead0")], 0.2, escala=5); azul = H.material("TQ_Azul", [(0, "#20386e"), (1, "#3f66ae")], 0.12, escala=5); dentro = H.material("TQ_Dentro", [(0, "#4a3d30"), (1, "#7d6a50")], 0.15, escala=4)
    mad = H.material("TQ_Madeira", MADEIRA, 0.2, escala=10); cord = H.material("TQ_Corda", [(0, "#8a6a3e"), (1, "#c8a468")], 0.2, escala=20); ouro = H.material("TQ_Ouro", OURO, 0.06); palha = H.material("TQ_Palha", [(0, "#7a5a34"), (1, "#c49a5c")], 0.2, escala=10); verm = H.material("TQ_Verm", VERMELHO, 0.1)
    P0, P1, ALT = -2.1, 2.1, 2.55                      # frente (-Y), fundo (+Y) e cumeeira
    perfil = [(0.0, ALT), (0.42, 1.92), (0.86, 1.36), (1.3, 0.86), (1.62, 0.5), (1.72, 0.02)]        # da cumeeira ao chão
    def lado(s, folga, mat, y0, y1, corte=0, n=10, esp=0.045):
        lin = []
        for i, (x, z) in enumerate(perfil[corte:]):
            u = (i + corte) / (len(perfil) - 1); fila = []
            for j in range(n + 1):
                v = j / n; barriga = 0.06 * math.sin(math.pi * v) * math.sin(math.pi * min(1, u * 1.1)) - 0.018 * math.cos(v * math.pi * 6) * u
                fila.append((s * (x - barriga + folga), y0 + (y1 - y0) * v, z - 0.05 * math.sin(math.pi * v) * (1 - u) + folga * 0.7))
            lin.append(fila)
        o = C._grade("pano", lin[::-1], mat); md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = esp; md.offset = 0; H.aplicar_mods(o); obs.append(o); return lin
    for s in (-1, 1):
        lado(s, 0.0, lona, P0, P1); lado(s, 0.03, azul, P0 - 0.02, P1 + 0.02, corte=4, esp=0.03)              # barrado azul embaixo
        for y in (P0 + 0.05, P1 - 0.05): tb(obs, [(s * x, y, z + 0.015) for x, z in perfil], 0.035, azul, lados=6)       # viés nas pontas
        lado(s, -0.05, dentro, P0 + 0.12, P1 - 0.05, esp=0.02)
    # fundo fechado e abas da frente presas com cordão (sobra um vão escuro no meio)
    def frente(y, mat, meio, giro=0):
        for s in (-1, 1):
            pts = [(0.0, ALT - 0.02)] + [(s * (x - 0.02), z) for x, z in perfil[1:]]
            pts += [(s * meio, 0.02), (s * meio * 0.55, 1.15)] if meio else [(0.0, 0.02)]
            plano(obs, pts, mat, y=y, esp=0.035)
    frente(P1 - 0.06, lona, 0); frente(P1 - 0.1, dentro, 0); frente(P0 + 0.08, lona, 0.78)
    for s in (-1, 1):
        tb(obs, [(s * 0.02, P0 + 0.03, ALT - 0.25), (s * 0.4, P0 - 0.02, 1.25), (s * 0.62, P0 - 0.03, 0.9), (s * 0.78, P0 - 0.02, 0.06)], [0.03, 0.075, 0.06, 0.1], lona, lados=8)      # aba enrolada
        tb(obs, [(s * 0.7, P0 - 0.08, 0.86), (s * 0.6, P0 - 0.12, 0.84), (s * 0.5, P0 - 0.07, 0.9)], 0.022, azul, lados=6); bl(obs, 0.035, ouro, (s * 0.6, P0 - 0.13, 0.84))
    # mastros, cumeeira, cordas e estacas
    for y in (P0 - 0.05, P1 + 0.03):
        tb(obs, [(0, y, 0), (0, y, ALT + 0.3)], 0.055, mad, lados=8); bl(obs, 0.085, ouro, (0, y, ALT + 0.36))
    tb(obs, [(0, P0 - 0.2, ALT + 0.03), (0, P1 + 0.16, ALT + 0.03)], 0.05, mad, lados=8)
    for s in (-1, 1):
        for y in (-1.5, 0.0, 1.5): corda(obs, (s * 1.45, y, 0.74), (s * 2.35, y, 0.06), cord, barriga=0.03, r=0.016, n=4); tb(obs, [(s * 2.3, y, 0.0), (s * 2.42, y, 0.22)], [0.03, 0.04], mad, lados=6)
    for y, d in ((P0, -1), (P1, 1)):
        corda(obs, (0, y, ALT + 0.15), (0.0 if d > 0 else -1.1, y + d * 1.05, 0.06), cord, barriga=0.04, r=0.016, n=5); tb(obs, [(0.0 if d > 0 else -1.1, y + d * 1.0, 0.0), (0.0 if d > 0 else -1.12, y + d * 1.12, 0.22)], [0.03, 0.04], mad, lados=6)
    # flâmula com a estrela da sorte
    plano(obs, [(0.05, ALT + 0.28), (0.05, ALT - 0.12), (0.42, ALT - 0.02), (0.78, ALT + 0.02), (0.44, ALT + 0.14)], azul, y=P0 - 0.05, esp=0.02)
    est = []
    for k in range(10): a = math.pi / 2 + math.pi * k / 5; r = 0.095 if k % 2 == 0 else 0.042; est.append((0.2 + math.cos(a) * r, ALT + 0.08 + math.sin(a) * r))
    plano(obs, est, ouro, y=P0 - 0.075, esp=0.012); plano(obs, est, ouro, y=P0 - 0.03, esp=0.012)
    # cama de campanha, travesseiro e baú
    cx(obs, (0.78, 1.9, 0.2), palha, (-0.75, 0.85, 0.2), chanfro=0.07); cx(obs, (0.82, 1.35, 0.1), verm, (-0.75, 1.0, 0.31), chanfro=0.045); cx(obs, (0.6, 0.32, 0.14), lona, (-0.75, 0.12, 0.35), chanfro=0.06)
    cx(obs, (0.72, 0.46, 0.4), mad, (0.8, 1.45, 0.21), chanfro=0.04); cx(obs, (0.76, 0.5, 0.12), palha, (0.8, 1.45, 0.45), chanfro=0.04); bl(obs, 0.04, ouro, (0.8, 1.19, 0.36))
    cx(obs, (3.2, 4.0, 0.03), dentro, (0, 0, 0.02), chanfro=0)
    return entregar(obs, "TendaQuartel", res=1024)


I.TODOS.update({
    "QuadroEdital": quadro_edital, "Palanque": palanque, "PalcoFestival": palco_festival, "PlacaFila": placa_fila, "TorreVigia": torre_vigia,
    "RochedoA": rochedo_a, "RochedoB": rochedo_b, "SuporteCajados": suporte_cajados, "ForjaPedra": forja_pedra, "MonteOuro": monte_ouro,
    "PosteLanterna": poste_lanterna, "FarolGelo": farol_gelo, "MostradorRelogio": mostrador, "CarrinhoMina": carrinho_mina, "FogueiraBase": fogueira,
    "FontePraca": fonte_praca, "EspelhoMagico": espelho, "CristalGrande": cristais,
    "PorcoCorpo": porco_corpo, "PorcoCabeca": porco_cabeca, "PorcoPata": porco_pata,
    "JanelaLarga": janela_larga, "Floreira": floreira, "MastroEstandarte": mastro, "EstandarteParede": estandarte_parede, "Barricada": barricada, "BarreiraVistoria": cavalete,
    "Coruja": coruja, "CorujaAsa": coruja_asa, "MochilaMercador": mochila, "PlacaGreve": placa_greve, "TendaQuartel": tenda,
})
NOVOS = ["QuadroEdital", "Palanque", "PalcoFestival", "PlacaFila", "TorreVigia", "RochedoA", "RochedoB", "SuporteCajados", "ForjaPedra", "MonteOuro",
         "PosteLanterna", "FarolGelo", "MostradorRelogio", "CarrinhoMina", "FogueiraBase", "FontePraca", "EspelhoMagico", "CristalGrande", "JanelaLarga", "Floreira",
         "MastroEstandarte", "EstandarteParede", "Barricada", "BarreiraVistoria", "Coruja", "CorujaAsa", "MochilaMercador", "PlacaGreve", "PorcoCorpo", "PorcoCabeca", "PorcoPata", "TendaQuartel"]
