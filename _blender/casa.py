# Casa enxaimel de Pedraluz. Frente = +Y no Blender (vira -Z no Godot).
import math, sys
sys.path.insert(0, r"C:\Users\oenni\Documents\HeroiPorSorteio\_blender")
import importlib, comum; importlib.reload(comum)
from comum import *

def casa(nome, telha_cor=(0.78, 0.32, 0.24), parede_cor=(0.96, 0.9, 0.78), W=5.5, D=5.0, H=4.0):
    reboco = mat("reboco_"+nome, parede_cor)
    madeira = mat("madeira", (0.42, 0.26, 0.16))
    pedra = mat("pedra", (0.62, 0.6, 0.58))
    telha = mat("telha_"+nome, telha_cor)
    vidro = mat("vidro", (1.0, 0.86, 0.5))
    porta_m = mat("porta", (0.5, 0.3, 0.18))
    flor = mat("flor", (0.95, 0.45, 0.6))
    folha = mat("folha", (0.35, 0.62, 0.3))
    verde = mat("veneziana", (0.3, 0.5, 0.42))
    metal = mat("metal", (0.85, 0.7, 0.3))
    p = []
    p.append(box((W+0.3, D+0.3, 0.5), (0,0,0.25), pedra, bevel=0.05))
    p.append(box((W, D, H-0.5), (0,0,0.5+(H-0.5)/2), reboco, bevel=0.03))
    for x in (-W/2, W/2):
        for y in (-D/2, D/2):
            p.append(box((0.24,0.24,H-0.5), (x, y, 0.5+(H-0.5)/2), madeira))
    for y in (-D/2-0.01, D/2+0.01):
        p.append(box((W+0.1,0.16,0.2), (0, y, 2.25), madeira))
        p.append(box((W+0.1,0.16,0.2), (0, y, H-0.05), madeira))
    for x in (-W/2-0.01, W/2+0.01):
        p.append(box((0.16,D+0.1,0.2), (x, 0, 2.25), madeira))
        p.append(box((0.16,D+0.1,0.2), (x, 0, H-0.05), madeira))
    for s in (-1, 1):
        p.append(box((0.14, 0.14, 1.9), (s*1.75, D/2+0.02, 3.1), madeira, rot=(0, s*0.6, 0)))
    inc = math.radians(36)
    meia = W/2 + 0.55
    comp = meia / math.cos(inc)
    alt = math.tan(inc) * (W/2)
    topo = H + alt
    for s in (-1, 1):
        cx = s * meia/2
        cz = topo - math.tan(inc)*abs(cx) + 0.12
        p.append(box((comp, D+1.1, 0.24), (cx, 0, cz), telha, rot=(0, s*inc, 0), bevel=0.04))
    for y in (D/2-0.1, -D/2+0.1):
        p.append(prisma(W, alt, 0.2, (0, y, H), reboco))
    p.append(box((0.3, D+1.2, 0.3), (0,0,topo+0.2), madeira))
    p.append(box((0.7,0.7,2.4), (1.4,-1.2,topo-0.2), pedra, bevel=0.04))
    p.append(box((0.85,0.85,0.2), (1.4,-1.2,topo+1.0), pedra))
    p.append(box((1.5,0.12,2.3), (0, D/2+0.06, 1.6), madeira))
    p.append(box((1.15,0.14,2.0), (0, D/2+0.09, 1.5), porta_m, bevel=0.02))
    p.append(box((0.1,0.08,0.1), (0.4, D/2+0.18, 1.5), metal))
    p.append(box((1.8,0.7,0.25), (0, D/2+0.45, 0.12), pedra, bevel=0.03))
    for x in (-1.75, 1.75):
        z = 2.0
        p.append(box((0.85,0.1,0.85), (x, D/2+0.06, z), vidro))
        p.append(box((0.08,0.12,0.85), (x, D/2+0.1, z), madeira))
        p.append(box((0.85,0.12,0.08), (x, D/2+0.1, z), madeira))
        for s in (-1, 1):
            p.append(box((0.4,0.08,0.95), (x+s*0.65, D/2+0.08, z), verde))
        p.append(box((0.95,0.3,0.22), (x, D/2+0.2, z-0.55), madeira))
        for k in range(4):
            p.append(esfera(0.12, (x-0.33+k*0.22, D/2+0.22, z-0.38), flor if k%2==0 else folha, sub=1))
    for x in (-W/2-0.03, W/2+0.03):
        p.append(box((0.1,0.8,0.8), (x, 0, 2.0), vidro))
    p.append(box((0.7,0.1,0.7), (0, D/2-0.02, H+alt*0.35), vidro))
    return juntar(p, nome)

limpar()
saida = r"C:\Users\oenni\Documents\HeroiPorSorteio\modelos"
cores = [((0.78,0.32,0.24),(0.96,0.9,0.78)), ((0.32,0.43,0.68),(0.94,0.93,0.87)), ((0.75,0.45,0.24),(0.97,0.86,0.74)), ((0.47,0.28,0.36),(0.9,0.86,0.8))]
for i, (t, pa) in enumerate(cores):
    o = casa("casa%d" % (i+1), t, pa)
    exportar(o, saida + "\\casa%d.glb" % (i+1))
    o.location.x = i * 9
