# Árvores, pedras, javali de pedra e lobo. Frente dos bichos = +Y no Blender (-Z no Godot).
import math, random, sys
sys.path.insert(0, r"C:\Users\oenni\Documents\HeroiPorSorteio\_blender")
import importlib, comum; importlib.reload(comum)
from comum import *
import bmesh

def bolha(r, loc, m, semente, forca=0.18, sub=2, escala=(1,1,1)):
    o = esfera(r, loc, m, escala, sub)
    rnd = random.Random(semente)
    for v in o.data.vertices:
        n = v.co - o.data.vertices[0].co * 0
        v.co += v.normal * rnd.uniform(-forca, forca) * r
    return o

def arvore(nome, semente, folha_cor):
    rnd = random.Random(semente)
    tronco_m = mat("tronco", (0.45, 0.3, 0.2))
    folha_m = mat("folhas_"+nome, folha_cor)
    folha2 = mat("folhas2_"+nome, tuple(min(1, c*1.18) for c in folha_cor))
    p = []
    p.append(cilindro(0.38, 0.22, 2.6, (0,0,1.3), tronco_m, lados=8))
    for k in range(3):
        a = k * 2.1 + rnd.uniform(-0.3, 0.3)
        p.append(cilindro(0.12, 0.05, 1.1, (math.cos(a)*0.35, math.sin(a)*0.35, 2.2), tronco_m, rot=(math.sin(a)*0.8, -math.cos(a)*0.8, 0), lados=6))
    for k in range(5):
        a = rnd.uniform(0, math.tau)
        d = rnd.uniform(0.3, 0.9) if k else 0.0
        z = 3.3 + rnd.uniform(-0.3, 0.6) + (0.5 if k == 0 else 0)
        r = rnd.uniform(0.9, 1.3) if k else 1.45
        p.append(bolha(r, (math.cos(a)*d, math.sin(a)*d, z), folha_m if k % 2 == 0 else folha2, semente*10+k, escala=(1, 1, 0.85)))
    return juntar(p, nome)

def pedra(nome, semente):
    m = mat("rocha", (0.6, 0.6, 0.64))
    o = bolha(1.0, (0,0,0.35), m, semente, forca=0.25, sub=1, escala=(1.2, 1.0, 0.7))
    o.name = nome
    return o

def javali():
    corpo_m = mat("javali_corpo", (0.5, 0.48, 0.47))
    placa_m = mat("javali_placa", (0.68, 0.66, 0.63))
    escuro = mat("javali_escuro", (0.35, 0.33, 0.33))
    presa_m = mat("presa", (0.98, 0.96, 0.88))
    olho_m = mat("olho_vermelho", (0.95, 0.15, 0.12))
    p = []
    p.append(bolha(0.55, (0,-0.1,0.66), corpo_m, 3, forca=0.1, escala=(0.9, 1.35, 0.8)))
    p.append(bolha(0.4, (0,0.6,0.62), corpo_m, 4, forca=0.08, escala=(0.95, 1.05, 0.88)))
    p.append(cilindro(0.2, 0.17, 0.2, (0,0.98,0.55), escuro, rot=(math.pi/2,0,0), lados=8))
    rnd = random.Random(7)
    for k in range(9):
        a = rnd.uniform(-1.1, 1.1)
        y = rnd.uniform(-0.75, 0.45)
        b = box((0.34, 0.36, 0.2), (math.sin(a)*0.45, y, 0.66+math.cos(a)*0.4), placa_m, rot=(rnd.uniform(-0.3,0.3), a, rnd.uniform(-0.3,0.3)), bevel=0.04)
        p.append(b)
    for s in (-1, 1):
        p.append(cilindro(0.06, 0.0, 0.32, (0.16*s, 0.95, 0.5), presa_m, rot=(-0.6, 0, 0.3*s), lados=6))
        p.append(esfera(0.06, (0.17*s, 0.88, 0.74), olho_m, sub=1))
        p.append(cilindro(0.1, 0.0, 0.2, (0.22*s, 0.5, 0.98), escuro, rot=(0.3, 0.4*s, 0), lados=5))
        for y in (-0.5, 0.35):
            p.append(cilindro(0.1, 0.08, 0.4, (0.27*s, y, 0.2), escuro, lados=6))
    return juntar(p, "javali")

def lobo():
    pelo = mat("lobo_pelo", (0.5, 0.55, 0.66))
    claro = mat("lobo_claro", (0.78, 0.8, 0.86))
    escuro = mat("lobo_escuro", (0.32, 0.35, 0.44))
    olho = mat("olho_amarelo", (1.0, 0.85, 0.2))
    p = []
    p.append(bolha(0.38, (0,-0.05,0.68), pelo, 21, forca=0.08, escala=(0.85, 1.6, 0.85)))
    p.append(bolha(0.3, (0,0.42,0.72), claro, 22, forca=0.06, escala=(0.9, 0.8, 0.9)))
    p.append(bolha(0.27, (0,0.62,0.92), pelo, 23, forca=0.06, escala=(1, 1.05, 0.95)))
    p.append(bolha(0.14, (0,0.9,0.85), claro, 24, forca=0.05, escala=(0.9, 1.5, 0.8)))
    p.append(esfera(0.05, (0,1.1,0.88), escuro, sub=1))
    for s in (-1, 1):
        p.append(cilindro(0.1, 0.0, 0.26, (0.13*s, 0.58, 1.2), pelo, rot=(-0.2, 0.25*s, 0), lados=4))
        p.append(esfera(0.045, (0.11*s, 0.8, 0.98), olho, sub=1))
        for y in (-0.4, 0.35):
            p.append(cilindro(0.07, 0.06, 0.5, (0.18*s, y, 0.25), escuro, lados=6))
    p.append(bolha(0.13, (0,-0.75,0.85), pelo, 25, forca=0.05, escala=(1, 2.6, 1)))
    o = juntar(p, "lobo")
    return o

limpar()
saida = r"C:\Users\oenni\Documents\HeroiPorSorteio\modelos"
objs = []
for i, cor in enumerate([(0.32,0.6,0.3), (0.38,0.66,0.33), (0.45,0.62,0.28)]):
    a = arvore("arvore%d" % (i+1), i+5, cor)
    exportar(a, saida + "\\arvore%d.glb" % (i+1))
    objs.append(a)
for i in range(2):
    pd = pedra("pedra%d" % (i+1), 40+i)
    exportar(pd, saida + "\\pedra%d.glb" % (i+1))
    objs.append(pd)
j = javali(); exportar(j, saida + "\\javali.glb"); objs.append(j)
l = lobo(); exportar(l, saida + "\\lobo.glb"); objs.append(l)
for i, o in enumerate(objs):
    o.location.x = i * 4.5
