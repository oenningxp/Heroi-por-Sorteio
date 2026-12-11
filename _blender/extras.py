# Paliçada, cerca de pedra, trono, estante, palanque, quadro de avisos. Frente = +Y.
import math, random, sys
sys.path.insert(0, r"C:\Users\oenni\Documents\HeroiPorSorteio\_blender")
import importlib, comum; importlib.reload(comum)
from comum import *

madeira = mat("madeira", (0.42, 0.26, 0.16))
madeira_cl = mat("madeira_clara", (0.6, 0.42, 0.26))
madeira_esc = mat("madeira_escura", (0.38, 0.22, 0.14))
pedra = mat("pedra_cerca", (0.66, 0.66, 0.68))
pedra2 = mat("pedra_cerca2", (0.56, 0.56, 0.6))
ouro = mat("ouro", (0.95, 0.75, 0.28))
veludo = mat("veludo", (0.72, 0.16, 0.26))
papel = mat("papel", (0.96, 0.93, 0.82))
corda = mat("corda", (0.75, 0.62, 0.42))

def palicada():
    p = []
    rnd = random.Random(2)
    n = 9
    for k in range(n):
        x = -2.0 + 0.22 + k * (4.0 - 0.44) / (n - 1)
        h = rnd.uniform(2.7, 3.2)
        p.append(cilindro(0.22, 0.22, h, (x, 0, h/2), madeira if k % 2 else madeira_cl, lados=7))
        p.append(cilindro(0.22, 0.0, 0.5, (x, 0, h+0.25), madeira if k % 2 else madeira_cl, lados=7))
    for z in (0.8, 2.2):
        p.append(box((4.1, 0.14, 0.18), (0, 0.24, z), madeira_esc))
        p.append(box((4.1, 0.14, 0.18), (0, -0.24, z), madeira_esc))
    return juntar(p, "palicada")

def cerca():
    p = []
    rnd = random.Random(5)
    x = -2.0
    while x < 2.0:
        w = min(rnd.uniform(0.5, 0.9), 2.0 - x)
        for z, hz in ((0.25, 0.5), (0.72, 0.42)):
            p.append(box((w-0.04, 0.55, hz), (x + w/2, rnd.uniform(-0.04, 0.04), z), pedra if rnd.random() > 0.4 else pedra2, bevel=0.06))
        x += w
    p.append(box((4.0, 0.62, 0.12), (0, 0, 1.0), pedra2, bevel=0.03))
    return juntar(p, "cerca")

def trono():
    p = []
    p.append(box((1.8, 1.2, 0.5), (0, 0, 0.25), ouro, bevel=0.05))
    p.append(box((1.5, 1.0, 0.25), (0, 0.05, 0.62), veludo, bevel=0.06))
    p.append(box((1.8, 0.3, 2.6), (0, -0.5, 1.6), ouro, bevel=0.05))
    p.append(box((1.4, 0.12, 2.1), (0, -0.33, 1.6), veludo, bevel=0.04))
    for s in (-1, 1):
        p.append(box((0.25, 1.1, 0.6), (s*0.85, 0.05, 0.85), ouro, bevel=0.05))
        p.append(esfera(0.16, (s*0.85, 0.55, 1.2), ouro, sub=1))
        p.append(cilindro(0.12, 0.0, 0.45, (s*0.8, -0.5, 3.1), ouro, lados=6))
    p.append(cilindro(0.18, 0.0, 0.7, (0, -0.5, 3.25), ouro, lados=6))
    p.append(esfera(0.12, (0, -0.32, 2.5), veludo, sub=1))
    return juntar(p, "trono")

def estante():
    p = []
    p.append(box((1.6, 0.6, 3.4), (0, 0, 1.7), madeira))
    for z in (0.6, 1.4, 2.2, 3.0):
        p.append(box((1.45, 0.5, 0.06), (0, 0.06, z), madeira_esc))
        rnd = random.Random(int(z*10))
        x = -0.65
        while x < 0.6:
            w = rnd.uniform(0.06, 0.16)
            h = rnd.uniform(0.35, 0.6)
            if rnd.random() < 0.3:
                p.append(box((0.45, 0.4, 0.12), (x+0.22, 0.1, z+0.09), papel))
                x += 0.5
            else:
                p.append(box((w, 0.38, h), (x+w/2, 0.1, z+0.03+h/2), mat("livro%d" % rnd.randint(0,3), [(0.6,0.2,0.2),(0.2,0.35,0.6),(0.3,0.5,0.3),(0.7,0.55,0.25)][rnd.randint(0,3)])))
                x += w + 0.01
    return juntar(p, "estante")

def palanque():
    p = []
    p.append(box((3.0, 3.0, 0.8), (0, 0, 0.4), madeira_cl, bevel=0.04))
    for x in [-1.2 + 0.6*i for i in range(5)]:
        p.append(box((0.08, 3.02, 0.82), (x, 0, 0.4), madeira_esc))
    for s in (-1, 1):
        for t in (-1, 1):
            p.append(cilindro(0.07, 0.07, 1.0, (s*1.4, t*1.4, 1.3), madeira, lados=6))
    for s in (-1, 1):
        p.append(box((2.9, 0.08, 0.08), (0, s*1.4, 1.75), madeira))
        p.append(box((0.08, 2.9, 0.08), (s*1.4, 0, 1.75), madeira))
    p.append(box((2.8, 0.06, 0.6), (0, 1.52, 0.5), veludo))
    return juntar(p, "palanque")

def quadro():
    p = []
    for s in (-1, 1):
        p.append(cilindro(0.08, 0.08, 2.2, (s*1.05, 0, 1.1), madeira, lados=6))
    p.append(box((2.3, 0.12, 1.4), (0, 0, 1.4), madeira_cl, bevel=0.03))
    p.append(prisma(2.6, 0.45, 0.5, (0, 0, 2.15), madeira_esc))
    rnd = random.Random(9)
    for k in range(5):
        p.append(box((rnd.uniform(0.35,0.55), 0.03, rnd.uniform(0.4,0.6)), (rnd.uniform(-0.8,0.8), 0.07, rnd.uniform(1.05,1.75)), papel, rot=(0, rnd.uniform(-0.15,0.15), 0)))
    return juntar(p, "quadro")

limpar()
saida = r"C:\Users\oenni\Documents\HeroiPorSorteio\modelos"
objs = []
for f in (palicada, cerca, trono, estante, palanque, quadro):
    o = f()
    exportar(o, saida + "\\" + o.name + ".glb")
    objs.append(o)
x = 0
for o in objs:
    o.location.x = x
    x += o.dimensions.x + 2
print("ok")
