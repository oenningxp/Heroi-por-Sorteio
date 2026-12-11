# Palácio, muralha, torre, fonte, tenda, porco, barril e caixote. Frente = +Y no Blender (-Z no Godot).
import math, random, sys
sys.path.insert(0, r"C:\Users\oenni\Documents\HeroiPorSorteio\_blender")
import importlib, comum; importlib.reload(comum)
from comum import *

pedra_clara = mat("pedra_clara", (0.9, 0.88, 0.84))
pedra_base = mat("pedra_base", (0.66, 0.64, 0.62))
azul = mat("telhado_azul", (0.3, 0.42, 0.72))
ouro = mat("ouro", (0.95, 0.75, 0.28))
madeira_esc = mat("madeira_escura", (0.38, 0.22, 0.14))
vidro = mat("vidro", (1.0, 0.86, 0.5))
vermelho = mat("estandarte", (0.72, 0.16, 0.22))
agua = mat("agua", (0.4, 0.72, 0.95))
lona = mat("lona", (0.9, 0.86, 0.74))
madeira = mat("madeira", (0.42, 0.26, 0.16))
rosa = mat("porco_rosa", (0.97, 0.66, 0.72))
rosa_esc = mat("porco_rosa_esc", (0.9, 0.5, 0.58))
preto = mat("preto", (0.08, 0.06, 0.08))
metal = mat("metal_escuro", (0.35, 0.35, 0.4))

def janela_arco(x, y, z, larg, alt, p):
    p.append(box((larg, 0.12, alt), (x, y, z), vidro))
    p.append(cilindro(larg/2, larg/2, 0.12, (x, y, z+alt/2), vidro, rot=(math.pi/2,0,0), lados=12))
    p.append(box((larg+0.2, 0.16, 0.12), (x, y+0.02, z-alt/2), pedra_base))

def torre(p, x, y, r, h, telhado, cor_pedra=pedra_clara, ameias=True):
    p.append(cilindro(r*1.08, r*1.08, 0.8, (x, y, 0.4), pedra_base, lados=16))
    p.append(cilindro(r, r, h, (x, y, h/2), cor_pedra, lados=16))
    if ameias:
        p.append(cilindro(r*1.15, r*1.15, 0.5, (x, y, h-0.25), cor_pedra, lados=16))
        for k in range(10):
            a = k * math.tau / 10
            p.append(box((0.45, 0.45, 0.5), (x+math.cos(a)*r*1.08, y+math.sin(a)*r*1.08, h+0.25), cor_pedra))
    p.append(cilindro(r*1.3, 0.0, r*1.7, (x, y, h+0.5+r*0.85), telhado, lados=16))
    p.append(esfera(0.22, (x, y, h+0.6+r*1.7), ouro, sub=1))
    for k in range(3):
        a = k * math.tau / 3 + 0.5
        janela_arco(x+math.cos(a)*r*0.98, y+math.sin(a)*r*0.98, h*0.6, 0.5, 0.9, p)

def palacio():
    p = []
    W, D, H = 18.0, 10.0, 9.0
    p.append(box((W+0.8, D+0.8, 1.0), (0,0,0.5), pedra_base, bevel=0.06))
    p.append(box((W, D, H-1), (0,0,1+(H-1)/2), pedra_clara, bevel=0.05))
    p.append(box((W+0.3, D+0.3, 0.35), (0,0,H), pedra_base))
    for x in [-W/2 + 1.5*i for i in range(13)]:
        p.append(box((0.6, 0.6, 0.6), (x, D/2+0.05, H+0.45), pedra_clara))
        p.append(box((0.6, 0.6, 0.6), (x, -D/2-0.05, H+0.45), pedra_clara))
    # telhado de duas águas azul
    inc = math.radians(32)
    meia = D/2 + 0.4
    comp = meia / math.cos(inc)
    alt = math.tan(inc) * (D/2 - 0.6)
    for s in (-1, 1):
        cy = s * meia/2
        cz = H + 0.4 + alt - math.tan(inc)*abs(cy) + 0.15
        p.append(box((W-1.2, comp, 0.3), (0, cy, cz), azul, rot=(-s*inc, 0, 0), bevel=0.05))
    for x in (-(W-1.2)/2, (W-1.2)/2):
        p.append(prisma(D-1.2, alt, 0.3, (x, 0, H+0.4), pedra_clara))
    # torreão central com cúpula
    p.append(cilindro(2.0, 2.0, 4.0, (0, -0.5, H+2.4), pedra_clara, lados=16))
    p.append(esfera(2.2, (0, -0.5, H+4.4), azul, escala=(1,1,0.9), sub=3))
    p.append(cilindro(0.12, 0.0, 2.2, (0, -0.5, H+7.3), ouro, lados=8))
    # porta grande em arco
    fy = D/2 + 0.06
    p.append(box((3.6, 0.3, 4.4), (0, fy+0.05, 3.2), pedra_base))
    p.append(cilindro(1.8, 1.8, 0.3, (0, fy+0.05, 5.4), pedra_base, rot=(math.pi/2,0,0), lados=20))
    p.append(box((2.8, 0.34, 3.6), (0, fy+0.08, 2.8), madeira_esc))
    p.append(cilindro(1.4, 1.4, 0.34, (0, fy+0.08, 4.6), madeira_esc, rot=(math.pi/2,0,0), lados=20))
    for x in (-0.5, 0.5):
        p.append(esfera(0.12, (x, fy+0.3, 3.0), ouro, sub=1))
    p.append(box((0.08, 0.36, 4.8), (0, fy+0.1, 3.0), ouro))
    # colunas e sacada
    for x in (-2.6, 2.6):
        p.append(cilindro(0.35, 0.35, 5.4, (x, fy+0.45, 3.7), pedra_clara, lados=12))
        p.append(box((0.9, 0.9, 0.3), (x, fy+0.45, 1.15), pedra_base))
        p.append(box((0.9, 0.9, 0.3), (x, fy+0.45, 6.45), pedra_base))
    p.append(box((6.4, 1.6, 0.35), (0, fy+0.7, 6.75), pedra_base, bevel=0.04))
    for x in [-2.8 + 0.4*i for i in range(15)]:
        p.append(cilindro(0.07, 0.07, 0.7, (x, fy+1.4, 7.25), pedra_clara, lados=6))
    p.append(box((6.4, 0.2, 0.15), (0, fy+1.4, 7.65), pedra_base))
    # janelas
    for x in (-7.2, -5.0, 5.0, 7.2):
        for z in (3.0, 6.6):
            janela_arco(x, fy, z, 1.1, 1.6, p)
    # estandartes
    for x in (-3.9, 3.9):
        p.append(box((1.3, 0.08, 3.2), (x, fy+0.08, 5.6), vermelho))
        p.append(box((0.4, 0.1, 0.4), (x, fy+0.12, 5.9), ouro, rot=(0, math.pi/4, 0)))
        p.append(box((1.5, 0.15, 0.12), (x, fy+0.1, 7.25), ouro))
    # torres nos cantos
    for x in (-9.5, 9.5):
        for y in (4.75, -4.75):
            torre(p, x, y, 2.1, 13.0, azul)
    return juntar(p, "palacio")

def muralha():
    p = []
    L, E, H = 6.9, 1.6, 5.0
    p.append(box((L, E+0.2, 0.8), (0,0,0.4), pedra_base))
    p.append(box((L, E, H-0.8), (0,0,0.8+(H-0.8)/2), pedra_clara, bevel=0.03))
    rnd = random.Random(3)
    for k in range(10):
        p.append(box((rnd.uniform(0.6,1.2), 0.08, rnd.uniform(0.3,0.5)), (rnd.uniform(-L/2+0.6, L/2-0.6), E/2+0.02, rnd.uniform(1.2, H-0.6)), pedra_base))
        p.append(box((rnd.uniform(0.6,1.2), 0.08, rnd.uniform(0.3,0.5)), (rnd.uniform(-L/2+0.6, L/2-0.6), -E/2-0.02, rnd.uniform(1.2, H-0.6)), pedra_base))
    for k in range(5):
        x = -L/2 + 0.55 + k * (L-1.1)/4
        for y in (E/2-0.25, -E/2+0.25):
            p.append(box((0.8, 0.5, 0.7), (x, y, H+0.35), pedra_clara))
    return juntar(p, "muralha")

def torre_portao():
    p = []
    torre(p, 0, 0, 1.7, 8.0, mat("telhado_vermelho", (0.8, 0.36, 0.28)))
    return juntar(p, "torre_portao")

def fonte():
    p = []
    p.append(cilindro(2.45, 2.55, 0.7, (0,0,0.35), pedra_clara, lados=8))
    p.append(cilindro(2.05, 2.05, 0.08, (0,0,0.66), agua, lados=16))
    p.append(cilindro(2.6, 2.6, 0.15, (0,0,0.72), pedra_base, lados=8))
    p.append(cilindro(0.45, 0.35, 1.4, (0,0,1.3), pedra_clara, lados=10))
    p.append(cilindro(0.35, 0.95, 0.35, (0,0,2.1), pedra_clara, lados=12))
    p.append(cilindro(0.85, 0.85, 0.06, (0,0,2.26), agua, lados=12))
    p.append(cilindro(0.15, 0.25, 0.7, (0,0,2.6), pedra_clara, lados=8))
    p.append(esfera(0.25, (0,0,3.05), pedra_clara, sub=2))
    for k in range(8):
        a = k * math.tau / 8
        p.append(esfera(0.09, (math.cos(a)*0.9, math.sin(a)*0.9, 1.7), agua, sub=1))
        p.append(esfera(0.07, (math.cos(a)*1.3, math.sin(a)*1.3, 1.1), agua, sub=1))
    return juntar(p, "fonte")

def tenda():
    p = []
    p.append(prisma(3.6, 2.6, 4.0, (0,0,0), lona))
    p.append(box((0.18, 4.2, 0.18), (0,0,2.65), mat("lona_listra", (0.72, 0.16, 0.22))))
    p.append(prisma(1.2, 1.5, 0.06, (0, 2.03, 0), madeira_esc))
    for y in (2.1, -2.1):
        p.append(cilindro(0.06, 0.06, 3.0, (0, y, 1.5), madeira, lados=6))
    p.append(cilindro(0.04, 0.04, 1.2, (0, 2.1, 3.4), madeira, lados=6))
    p.append(prisma(0.6, 0.8, 0.04, (0, 2.1, 3.5), vermelho))
    return juntar(p, "tenda")

def porco():
    p = []
    p.append(esfera(0.35, (0,0,0.42), rosa, escala=(0.95, 1.35, 0.9), sub=2))
    p.append(esfera(0.25, (0,0.45,0.55), rosa, sub=2))
    p.append(cilindro(0.1, 0.11, 0.1, (0,0.68,0.52), rosa_esc, rot=(math.pi/2,0,0), lados=10))
    for s in (-1, 1):
        p.append(esfera(0.03, (0.035*s, 0.73, 0.53), preto, sub=1))
        p.append(esfera(0.035, (0.1*s, 0.62, 0.64), preto, sub=1))
        p.append(cilindro(0.09, 0.0, 0.16, (0.14*s, 0.4, 0.8), rosa_esc, rot=(0.5, 0.3*s, 0), lados=4))
        for y in (-0.25, 0.25):
            p.append(cilindro(0.06, 0.06, 0.25, (0.18*s, y, 0.12), rosa_esc, lados=6))
    bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.025, location=(0, -0.48, 0.5), rotation=(0, math.pi/2, 0))
    rabo = bpy.context.object
    bpy.ops.object.transform_apply(rotation=True)
    rabo.data.materials.append(rosa_esc)
    p.append(rabo)
    return juntar(p, "porco")

def barril():
    p = []
    p.append(cilindro(0.38, 0.38, 0.95, (0,0,0.48), madeira, lados=12))
    p.append(cilindro(0.42, 0.42, 0.5, (0,0,0.48), madeira, lados=12))
    for z in (0.15, 0.8):
        p.append(cilindro(0.4, 0.4, 0.06, (0,0,z), metal, lados=12))
    return juntar(p, "barril")

def caixote():
    p = []
    p.append(box((0.9, 0.9, 0.9), (0,0,0.45), mat("caixote", (0.72, 0.52, 0.32))))
    for s in (-1, 1):
        for eixo in range(2):
            if eixo == 0:
                p.append(box((0.94, 0.1, 0.12), (0, s*0.43, 0.45), madeira))
            else:
                p.append(box((0.1, 0.94, 0.12), (s*0.43, 0, 0.45), madeira))
    p.append(box((0.1, 0.94, 0.94), (0, 0.0, 0.45), madeira, rot=(math.pi/4, 0, 0)))
    return juntar(p, "caixote")

limpar()
saida = r"C:\Users\oenni\Documents\HeroiPorSorteio\modelos"
objs = []
for f in (palacio, muralha, torre_portao, fonte, tenda, porco, barril, caixote):
    o = f()
    exportar(o, saida + "\\" + o.name + ".glb")
    objs.append(o)
x = 0
for o in objs:
    o.location.x = x
    x += o.dimensions.x + 3
print("ok", [o.name for o in objs])
