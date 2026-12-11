# Personagens anime em partes animáveis. Frente = +Y (vira -Z no Godot).
# Partes (objetos separados, origem no ponto de giro): corpo, cabeca, braco_e, braco_d, perna_e, perna_d
import math, random, sys
sys.path.insert(0, r"C:\Users\oenni\Documents\HeroiPorSorteio\_blender")
import importlib, comum; importlib.reload(comum)
from comum import *
import bpy, bmesh
from mathutils import Vector

def parte(objs, nome, pivo):
    """Junta objetos numa parte e coloca a origem no pivô."""
    o = juntar(objs, nome)
    bpy.context.scene.cursor.location = pivo
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.shade_smooth()
    return o

def esf(r, loc, m, esc=(1,1,1), sub=3):
    return esfera(r, loc, m, esc, sub)

def cil(r1, r2, h, loc, m, rot=(0,0,0), lados=16):
    return cilindro(r1, r2, h, loc, m, rot, lados)

def mecha(base, ponta, r, m, lados=6):
    """Mecha de cabelo: cone da base até a ponta."""
    b = Vector(base); p = Vector(ponta)
    d = p - b
    meio = (b + p) / 2
    bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=r, radius2=0.0, depth=d.length, location=meio)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0,0,1)).rotation_difference(d.normalized())
    bpy.ops.object.transform_apply(rotation=True)
    o.data.materials.append(m)
    return o

def calota(r, centro, m, corte_frente=0.1, corte_baixo=0.0):
    """Esfera de cabelo sem a parte da frente/baixo (pra não cobrir o rosto)."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=r, location=centro)
    o = bpy.context.object
    bm = bmesh.new(); bm.from_mesh(o.data)
    apagar = [v for v in bm.verts if (v.co.y > corte_frente * r and v.co.z < 0.15 * r) or v.co.z < corte_baixo * r]
    bmesh.ops.delete(bm, geom=apagar, context='VERTS')
    bm.to_mesh(o.data); bm.free()
    md = o.modifiers.new("s", "SOLIDIFY"); md.thickness = 0.02
    bpy.ops.object.modifier_apply(modifier=md.name)
    o.data.materials.append(m)
    return o

def rosto(p, c, M, olheiras=False, olhos_fechados=False):
    """Olhos de anime, sobrancelhas, boca e bochechas na frente da cabeça (centro c, raio 0.33)."""
    for s in (-1, 1):
        x = 0.12 * s
        if olhos_fechados:
            p.append(box((0.1, 0.02, 0.018), (c[0]+x, c[1]+0.31, c[2]-0.04), M["escuro"], rot=(0, s*0.15, 0)))
            continue
        p.append(esf(1, (c[0]+x, c[1]+0.292, c[2]-0.03), M["branco"], esc=(0.072, 0.03, 0.098)))
        p.append(esf(1, (c[0]+x, c[1]+0.31, c[2]-0.037), M["olhos"], esc=(0.058, 0.022, 0.083)))
        p.append(esf(1, (c[0]+x, c[1]+0.319, c[2]-0.045), M["pupila"], esc=(0.032, 0.012, 0.05)))
        p.append(esf(0.02, (c[0]+x-0.02*s, c[1]+0.328, c[2]+0.005), M["branco"], sub=2))
        p.append(esf(0.01, (c[0]+x+0.022*s, c[1]+0.327, c[2]-0.08), M["branco"], sub=1))
        p.append(box((0.15, 0.03, 0.026), (c[0]+x, c[1]+0.31, c[2]+0.06), M["escuro"], rot=(0, -s*0.14, 0)))
        p.append(box((0.08, 0.02, 0.014), (c[0]+x+0.005*s, c[1]+0.31, c[2]+0.105), M["cabelo"], rot=(0, -s*0.2, 0)))
        p.append(esf(1, (c[0]+0.19*s, c[1]+0.265, c[2]-0.11), M["bochecha"], esc=(0.045, 0.012, 0.022)))
        if olheiras:
            p.append(esf(1, (c[0]+x, c[1]+0.3, c[2]-0.12), M["olheira"], esc=(0.05, 0.012, 0.012)))
    p.append(esf(1, (c[0], c[1]+0.317, c[2]-0.13), M["boca"], esc=(0.028, 0.01, 0.012)))
    p.append(esf(0.012, (c[0], c[1]+0.33, c[2]-0.07), M["pele"], sub=1))

def materiais(nome, cores):
    padrao = {"pele": (0.99, 0.86, 0.76), "branco": (1, 1, 1), "pupila": (0.08, 0.05, 0.1),
              "escuro": (0.18, 0.12, 0.14), "bochecha": (0.98, 0.6, 0.62), "boca": (0.65, 0.3, 0.32),
              "olheira": (0.55, 0.42, 0.68), "bota": (0.33, 0.22, 0.16), "ouro": (0.98, 0.78, 0.3),
              "metal": (0.72, 0.76, 0.84)}
    padrao.update(cores)
    return {k: mat("%s_%s" % (nome, k), v) for k, v in padrao.items()}

def personagem(nome, cores, w=1.0, estilo="dario"):
    M = materiais(nome, cores)
    ox = 0.0
    # ---------------- pernas (pivô no quadril)
    pernas = {}
    for lado, s in (("perna_e", -1), ("perna_d", 1)):
        px = 0.1 * w * s
        p = []
        p.append(cil(0.075*w, 0.065*w, 0.2, (px, 0, 0.2), M["calca"]))
        p.append(esf(1, (px, 0.025, 0.06), M["bota"], esc=(0.08*w, 0.11, 0.07)))
        p.append(cil(0.072*w, 0.075*w, 0.08, (px, 0, 0.11), M["bota"]))
        if estilo == "hilda":
            p.append(esf(1, (px, 0.04, 0.2), M["metal"], esc=(0.08*w, 0.06, 0.07)))
        pernas[lado] = parte(p, lado, (px, 0, 0.3))
    # ---------------- corpo
    p = []
    p.append(cil(0.17*w, 0.21*w, 0.32, (0, 0, 0.62), M["roupa"]))
    p.append(cil(0.21*w, 0.3*w, 0.26, (0, 0, 0.36), M["roupa"]))
    p.append(cil(0.215*w, 0.215*w, 0.05, (0, 0, 0.49), M["detalhe"]))
    p.append(box((0.07, 0.03, 0.06), (0, 0.215*w, 0.49), M["ouro"]))
    p.append(cil(0.06, 0.06, 0.1, (0, 0, 0.82), M["pele"]))
    if estilo == "dario":
        p.append(cil(0.19*w, 0.225*w, 0.3, (0, 0, 0.61), M["colete"]))
        p.append(box((0.08, 0.06, 0.28), (0, 0.205, 0.62), M["roupa_peito"]))
        bpy.ops.mesh.primitive_torus_add(major_radius=0.14, minor_radius=0.06, location=(0, 0, 0.79))
        t = bpy.context.object; t.data.materials.append(M["cachecol"]); p.append(t)
        p.append(mecha((0.1, 0.1, 0.78), (0.16, 0.2, 0.5), 0.06, M["cachecol"]))
        p.append(mecha((0.02, -0.12, 0.79), (0.0, -0.32, 0.6), 0.06, M["cachecol"]))
        p.append(box((0.04, 0.3, 0.04), (0.0, -0.18, 0.62), M["bota"], rot=(0.0, 0.7, 0)))
    elif estilo == "celestina":
        p.append(cil(0.3, 0.38, 0.3, (0, 0, 0.15), M["roupa"]))
        p.append(cil(0.385, 0.39, 0.04, (0, 0, 0.02), M["ouro"]))
        p.append(cil(0.215, 0.215, 0.03, (0, 0, 0.75), M["ouro"]))
        for k in range(7):
            a = -0.9 + k * 0.3
            p.append(esf(0.018, (math.sin(a)*0.2, math.cos(a)*0.17+0.02, 0.73 - abs(a)*0.06), M["ouro"], sub=1))
        p.append(cil(0.055, 0.055, 0.015, (0, 0.205, 0.63), M["ouro"], rot=(math.pi/2-0.25, 0, 0)))
        p.append(box((0.07, 0.03, 0.5), (0, 0.235, 0.3), M["ouro"]))
    elif estilo == "lira":
        p.append(cil(0.3, 0.36, 0.25, (0, 0, 0.13), M["roupa"]))
        p.append(box((0.5, 0.03, 0.72), (0, -0.2, 0.42), M["capa"], rot=(0.12, 0, 0)))
        rnd = random.Random(5)
        for k in range(10):
            a = rnd.uniform(-1.2, 1.2); z = rnd.uniform(0.15, 0.7)
            r = 0.2 + (0.7 - z) * 0.18
            p.append(esf(0.016, (math.sin(a)*r, math.cos(a)*r, z), M["ouro"], sub=1))
        p.append(cil(0.19, 0.19, 0.06, (0, 0, 0.77), M["detalhe"]))
    elif estilo == "hilda":
        p.append(esf(1, (0, 0.03, 0.65), M["metal"], esc=(0.24*w, 0.2, 0.2)))
        p.append(esf(1, (0, 0.11, 0.68), M["metal2"], esc=(0.16*w, 0.13, 0.13)))
        for k in range(6):
            a = k * math.tau / 6
            p.append(box((0.16, 0.04, 0.2), (math.sin(a)*0.27*w, math.cos(a)*0.24, 0.3), M["metal"], rot=(0.25*math.cos(a), 0, -0.25*math.sin(a)), bevel=0.01))
    elif estilo == "rei":
        p.append(cil(0.3, 0.42, 0.32, (0, 0, 0.16), M["roupa"]))
        p.append(box((0.52, 0.03, 0.85), (0, -0.21, 0.4), M["capa"], rot=(0.1, 0, 0)))
        bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.07, location=(0, 0, 0.77))
        t = bpy.context.object; t.data.materials.append(M["arminho"]); p.append(t)
        for k in range(8):
            a = k * math.tau / 8
            p.append(esf(0.015, (math.cos(a)*0.2, math.sin(a)*0.2, 0.8), M["pupila"], sub=1))
    elif estilo == "npc_m":
        p.append(cil(0.29, 0.34, 0.24, (0, 0, 0.12), M["roupa"]))
        p.append(box((0.3, 0.03, 0.5), (0, 0.24, 0.32), M["detalhe"], rot=(-0.08, 0, 0)))
    corpo = parte(p, "corpo", (0, 0, 0))
    # ---------------- braços (pivô no ombro)
    bracos = {}
    for lado, s in (("braco_e", -1), ("braco_d", 1)):
        bx = 0.25 * w * s
        p = []
        manga = M["manga"]
        p.append(esf(0.075*w, (bx, 0, 0.72), manga))
        p.append(cil(0.068*w, 0.06*w, 0.22, (bx, 0, 0.6), manga))
        p.append(cil(0.065*w, 0.068*w, 0.05, (bx, 0, 0.48), M["detalhe"]))
        mao_r = 0.058 * (1.25 if estilo == "hilda" else 1.0)
        mao = M["metal"] if estilo == "hilda" else M["pele"]
        p.append(esf(1, (bx, 0.01, 0.42), mao, esc=(mao_r*0.85, mao_r*0.75, mao_r)))
        p.append(esf(mao_r*0.38, (bx - 0.045*s, 0.035, 0.44), mao, sub=2))
        if estilo == "hilda":
            p.append(esf(1, (bx+0.02*s, 0, 0.75), M["metal"], esc=(0.13*w*0.7, 0.13, 0.09)))
        if lado == "braco_d" and estilo == "dario":
            ang = -0.6435
            p.append(box((0.045, 0.62, 0.09), (bx, 0.01 + 0.8*0.38, 0.42 - 0.6*0.38), M["lamina"], rot=(ang, 0, 0), bevel=0.01))
            p.append(box((0.24, 0.05, 0.06), (bx, 0.01 + 0.8*0.06, 0.42 - 0.6*0.06), M["ouro"], rot=(ang, 0, 0)))
            p.append(cil(0.024, 0.024, 0.14, (bx, 0.01 - 0.8*0.02, 0.42 + 0.6*0.02), M["bota"], rot=(math.pi/2 + ang, 0, 0), lados=8))
        if lado == "braco_d" and estilo == "lira":
            p.append(cil(0.025, 0.03, 1.45, (bx, 0.02, 0.72), M["bota"], lados=8))
            p.append(esf(1, (bx, 0.02, 1.5), M["gema"], esc=(0.07, 0.07, 0.1)))
            bpy.ops.mesh.primitive_torus_add(major_radius=0.1, minor_radius=0.015, location=(bx, 0.02, 1.5), rotation=(math.pi/2, 0, 0))
            t = bpy.context.object; t.data.materials.append(M["ouro"]); p.append(t)
        bracos[lado] = parte(p, lado, (bx, 0, 0.72))
    # ---------------- cabeça (pivô no centro da cabeça)
    c = (0, 0, 1.08)
    p = []
    p.append(esf(0.33, c, M["pele"], esc=(1, 0.95, 0.97), sub=4))
    for s in (-1, 1):
        p.append(esf(1, (0.325*s, -0.01, 1.04), M["pele"], esc=(0.035, 0.05, 0.07)))
    rosto(p, c, M, olheiras=(estilo == "rei"), olhos_fechados=False)
    cab = M["cabelo"]
    rnd = random.Random(hash(nome) % 1000)
    p.append(calota(0.355, (0, -0.02, 1.1), cab, corte_frente=0.15))
    p.append(esf(1, (0, -0.12, 1.04), cab, esc=(0.31, 0.27, 0.3)))
    # franja
    for k in range(7):
        a = -0.75 + k * 0.25
        x = math.sin(a) * 0.3
        y = math.cos(a) * 0.27
        comp = 0.2 if abs(a) < 0.5 else 0.26
        p.append(mecha((x, y-0.03, 1.33), (x*1.05 + rnd.uniform(-0.02, 0.02), y + 0.05, 1.33 - comp), 0.065, cab))
    # laterais
    for s in (-1, 1):
        p.append(mecha((0.31*s, 0.08, 1.22), (0.33*s, 0.13, 0.86 if estilo in ("celestina", "lira", "npc_m") else 0.95), 0.06, cab))
        p.append(mecha((0.33*s, -0.05, 1.2), (0.37*s, -0.02, 0.92), 0.065, cab))
    if estilo in ("dario", "npc_h"):
        for k in range(8):
            a = k * math.tau / 8
            base = (math.cos(a)*0.2, math.sin(a)*0.2 - 0.05, 1.32)
            p.append(mecha(base, (math.cos(a)*0.34, math.sin(a)*0.32 - 0.12, 1.5 + rnd.uniform(-0.05, 0.05)), 0.08, cab))
        for k in range(5):
            x = -0.2 + k * 0.1
            p.append(mecha((x, -0.25, 1.15), (x*1.3, -0.4, 0.98), 0.08, cab))
        p.append(mecha((0.02, 0.05, 1.42), (0.08, 0.15, 1.62), 0.05, cab))
    elif estilo in ("celestina", "lira", "npc_m"):
        comp = 0.32 if estilo == "npc_m" else 0.62
        for k in range(9):
            a = math.pi + (-1.1 + k * 0.275)
            x = math.sin(a) * 0.26
            y = math.cos(a) * 0.24
            p.append(mecha((x, y, 1.2), (x*1.4, y*1.25 - 0.05, 1.1 - comp + rnd.uniform(-0.05, 0.05)), 0.11, cab))
        if estilo == "npc_m":
            p.append(esf(0.13, (0, -0.25, 1.32), cab))
    elif estilo == "hilda":
        for k in range(10):
            a = k * math.tau / 10
            base = (math.cos(a)*0.22, math.sin(a)*0.22 - 0.03, 1.3)
            p.append(mecha(base, (math.cos(a)*0.4, math.sin(a)*0.37 - 0.05, 1.28 + rnd.uniform(-0.1, 0.12)), 0.09, cab))
        p.append(box((0.42, 0.06, 0.12), (0, 0.14, 1.36), M["mascara"], rot=(-0.4, 0, 0), bevel=0.03))
        for s in (-1, 1):
            p.append(box((0.08, 0.02, 0.015), (0.09*s, 0.175, 1.37), M["escuro"], rot=(-0.4, 0, 0)))
    elif estilo == "rei":
        for k in range(6):
            x = -0.25 + k * 0.1
            p.append(mecha((x, -0.25, 1.15), (x*1.2, -0.36, 0.92), 0.08, cab))
        p.append(esf(1, (0, 0.2, 0.86), cab, esc=(0.17, 0.12, 0.12)))
        p.append(cil(0.2, 0.22, 0.16, (0, 0, 1.43), M["ouro"]))
        for k in range(6):
            a = k * math.tau / 6
            p.append(cil(0.045, 0.0, 0.14, (math.cos(a)*0.19, math.sin(a)*0.19, 1.57), M["ouro"], lados=6))
            p.append(esf(0.025, (math.cos(a)*0.21, math.sin(a)*0.21, 1.43), M["gema"], sub=1))
    if estilo == "celestina":
        capuz = calota(0.4, (0, -0.06, 1.1), M["roupa"], corte_frente=0.05, corte_baixo=-0.6)
        p.append(capuz)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.34, minor_radius=0.025, location=(0, 0.12, 1.12), rotation=(math.pi/2 - 0.35, 0, 0))
        t = bpy.context.object; t.data.materials.append(M["ouro"]); p.append(t)
    if estilo == "lira":
        bpy.ops.mesh.primitive_torus_add(major_radius=0.33, minor_radius=0.018, location=(0, 0.02, 1.25), rotation=(0.2, 0, 0))
        t = bpy.context.object; t.data.materials.append(M["ouro"]); p.append(t)
        p.append(esf(1, (0, 0.33, 1.3), M["gema"], esc=(0.035, 0.02, 0.05)))
    cabeca = parte(p, "cabeca", c)
    return [corpo, cabeca, bracos["braco_e"], bracos["braco_d"], pernas["perna_e"], pernas["perna_d"]]

def exportar_partes(objs, caminho):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, export_format='GLB', export_apply=True)
    print("exportado", caminho)

PERSONAGENS = {
    "dario": ("dario", 1.0, {"cabelo": (0.36, 0.22, 0.14), "olhos": (0.22, 0.55, 0.3), "roupa": (0.3, 0.46, 0.32), "roupa_peito": (0.9, 0.87, 0.78), "colete": (0.45, 0.3, 0.18), "manga": (0.85, 0.82, 0.72), "detalhe": (0.4, 0.26, 0.15), "calca": (0.3, 0.3, 0.38), "cachecol": (0.2, 0.62, 0.38), "lamina": (0.78, 0.8, 0.86)}),
    "celestina": ("celestina", 1.0, {"pele": (1.0, 0.9, 0.82), "cabelo": (0.98, 0.82, 0.45), "olhos": (0.85, 0.62, 0.18), "roupa": (0.97, 0.97, 1.0), "manga": (0.97, 0.97, 1.0), "detalhe": (0.9, 0.74, 0.3), "calca": (0.97, 0.97, 1.0)}),
    "lira": ("lira", 1.0, {"pele": (0.99, 0.9, 0.85), "cabelo": (0.62, 0.84, 0.86), "olhos": (0.4, 0.34, 0.85), "roupa": (0.14, 0.2, 0.48), "manga": (0.2, 0.28, 0.6), "detalhe": (0.9, 0.74, 0.3), "calca": (0.14, 0.2, 0.48), "capa": (0.3, 0.22, 0.55), "gema": (0.7, 0.55, 1.0)}),
    "hilda": ("hilda", 1.45, {"pele": (0.96, 0.82, 0.72), "cabelo": (0.72, 0.27, 0.16), "olhos": (0.5, 0.32, 0.2), "roupa": (0.42, 0.48, 0.6), "manga": (0.5, 0.55, 0.66), "detalhe": (0.3, 0.34, 0.45), "calca": (0.3, 0.32, 0.4), "metal": (0.66, 0.72, 0.82), "metal2": (0.8, 0.85, 0.92), "mascara": (0.96, 0.6, 0.76)}),
    "rei": ("rei", 1.0, {"cabelo": (0.6, 0.6, 0.66), "olhos": (0.4, 0.3, 0.55), "roupa": (0.42, 0.18, 0.52), "manga": (0.42, 0.18, 0.52), "detalhe": (0.9, 0.74, 0.3), "calca": (0.42, 0.18, 0.52), "capa": (0.7, 0.14, 0.2), "arminho": (0.97, 0.97, 0.95), "gema": (0.85, 0.2, 0.3)}),
    "npc_h": ("npc_h", 1.0, {"cabelo": (0.35, 0.25, 0.2), "olhos": (0.3, 0.3, 0.3), "roupa": (0.6, 0.45, 0.3), "manga": (0.6, 0.45, 0.3), "detalhe": (0.4, 0.3, 0.22), "calca": (0.35, 0.32, 0.3)}),
    "npc_m": ("npc_m", 1.0, {"cabelo": (0.35, 0.25, 0.2), "olhos": (0.3, 0.3, 0.3), "roupa": (0.6, 0.45, 0.55), "manga": (0.6, 0.45, 0.55), "detalhe": (0.95, 0.93, 0.88), "calca": (0.6, 0.45, 0.55)}),
}

limpar()
saida = r"C:\Users\oenni\Documents\HeroiPorSorteio\modelos"
x = 0
so = globals().get("SO_ESTES")
for nome, (estilo, w, cores) in PERSONAGENS.items():
    if so and nome not in so:
        continue
    objs = personagem(nome, cores, w, estilo)
    exportar_partes(objs, saida + "\\personagem_%s.glb" % nome)
    if so and len(so) == 1:
        continue
    # apaga antes do próximo, senão o Blender renomeia as partes (corpo.001...)
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)
print("ok")
