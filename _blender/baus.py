# Baús do Herói por Sorteio (Comum, Precioso, Guardado, Esplêndido): corpo + tampa com dobradiça atrás.
import bpy, bmesh, math
from mathutils import Vector
import heroi_blender as H

W, D, ALT = 1.0, 0.62, 0.46      # largura (X), fundo (Y), altura do corpo (Z). Frente = -Y
R = D / 2                        # raio da tampa (meia-cana)


def madeira(nome, clara, escura, metal=False):
    m = H.material(nome, [(0, escura), (1, clara)], 0.12, escala=5)
    nt = m.node_tree; n = nt.nodes; l = nt.links
    bsdf = n["Principled BSDF"]
    mix_ant = bsdf.inputs["Base Color"].links[0].from_node
    # tábuas: faixas horizontais escuras (veio) por cima do degradê
    tc = n.new("ShaderNodeTexCoord")
    onda = n.new("ShaderNodeTexWave"); onda.wave_type = "BANDS"; onda.bands_direction = "Z"
    onda.inputs["Scale"].default_value = 3.2; onda.inputs["Distortion"].default_value = 2.0; onda.inputs["Detail"].default_value = 2.0
    l.new(tc.outputs["Object"], onda.inputs["Vector"])
    rampa = n.new("ShaderNodeValToRGB"); e = rampa.color_ramp.elements
    e[0].position = 0.0; e[0].color = (0.55, 0.55, 0.55, 1); e[1].position = 0.12; e[1].color = (1, 1, 1, 1)
    l.new(onda.outputs["Fac"], rampa.inputs["Fac"])
    mul = n.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 1.0
    l.new(mix_ant.outputs[2], mul.inputs[6]); l.new(rampa.outputs["Color"], mul.inputs[7])
    l.new(mul.outputs[2], bsdf.inputs["Base Color"])
    return m


def meia_cana(nome, larg, raio, mat, lados=16, cx=0.0):
    """Tampa arredondada: meia-cana ao longo de X, base em z=0, de y=-raio a y=+raio. t pela altura."""
    bm = bmesh.new(); tv = []
    aneis = []
    for xi in (-larg / 2 + cx, larg / 2 + cx):
        anel = []
        for k in range(lados + 1):
            a = math.pi * k / lados
            anel.append(bm.verts.new((xi, -math.cos(a) * raio, math.sin(a) * raio * 0.75)))
            tv.append(math.sin(a))
        aneis.append(anel)
    for k in range(lados):
        bm.faces.new((aneis[0][k], aneis[0][k + 1], aneis[1][k + 1], aneis[1][k]))
    bm.faces.new(list(reversed(aneis[0]))); bm.faces.new(aneis[1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return H._objeto(nome, bm, mat, tv)


def bau(tipo):
    H.limpar()
    cores = {
        "Comum":      ("#a8713f", "#5e3a1e", "#8a8f99", "#4e525a", "#c9a24a"),
        "Precioso":   ("#3f6aa0", "#1c3050", "#e4ebf3", "#8f9bab", "#bfe0ff"),
        "Guardado":   ("#7a2c42", "#34121d", "#5a5a64", "#2c2c33", "#d0a040"),
        "Esplendido": ("#fff8ea", "#d8c8a6", "#ffd45a", "#c98a1c", "#ff4d6a"),
    }[tipo]
    mad = madeira("Madeira_" + tipo, cores[0], cores[1])
    met = H.material("Metal_" + tipo, [(0, cores[3]), (0.7, cores[2]), (1, "#ffffff")], 0.1, escala=10)
    det = H.material("Detalhe_" + tipo, [(0, cores[4]), (0.8, cores[4]), (1, "#ffffff")], 0.08)
    escuro = H.material("Escuro_" + tipo, [(0, "#151218"), (1, "#2a2430")], 0.05)
    corpo, tampa = [], []
    # ---------- corpo
    corpo.append(H.por(H.caixa("corpo", (W, D, ALT), mad, chanfro=0.025, seg=2), loc=(0, 0, ALT / 2)))
    corpo.append(H.por(H.caixa("rodape", (W + 0.04, D + 0.04, 0.07), met, chanfro=0.012), loc=(0, 0, 0.035)))
    corpo.append(H.por(H.caixa("borda", (W + 0.03, D + 0.03, 0.05), met, chanfro=0.01), loc=(0, 0, ALT - 0.02)))
    for x in (-0.33, 0.33):
        corpo.append(H.por(H.caixa("faixa", (0.075, D + 0.035, ALT - 0.02), met, chanfro=0.01), loc=(x, 0, ALT / 2)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            corpo.append(H.por(H.caixa("canto", (0.09, 0.09, 0.12), met, chanfro=0.015), loc=(sx * (W / 2 - 0.03), sy * (D / 2 - 0.03), 0.07)))
    # fechadura
    corpo.append(H.por(H.caixa("fechadura", (0.17, 0.035, 0.2), det, chanfro=0.015), loc=(0, -D / 2 - 0.02, ALT - 0.08)))
    corpo.append(H.por(H.caixa("buraco", (0.03, 0.02, 0.07), escuro), loc=(0, -D / 2 - 0.04, ALT - 0.1)))
    # ---------- tampa (feita em volta da origem do corpo; a dobradiça fica em y=+D/2, z=ALT)
    tampa.append(H.por(meia_cana("tampa", W, R, mad), loc=(0, 0, ALT)))
    for x in (-0.33, 0.33):
        tampa.append(H.por(meia_cana("aro", 0.08, R + 0.018, met), loc=(x, 0, ALT)))
    tampa.append(H.por(meia_cana("aro_f", 0.05, R + 0.012, met), loc=(-W / 2 + 0.02, 0, ALT)))
    tampa.append(H.por(meia_cana("aro_f", 0.05, R + 0.012, met), loc=(W / 2 - 0.02, 0, ALT)))
    tampa.append(H.por(H.caixa("lingueta", (0.13, 0.03, 0.11), det, chanfro=0.012), loc=(0, -D / 2 - 0.02, ALT + 0.04)))
    if tipo == "Esplendido":
        g = H.bola("joia", 0.06, det, sub=1); H.por(g, loc=(0, -D / 2 - 0.035, ALT + 0.12), esc=(1, 0.6, 1)); tampa.append(g)
        for i in range(7):
            x = -0.27 + i * 0.09
            if abs(x) < 0.05: continue
            b = H.bola("enfeite", 0.022, met, sub=2); H.por(b, loc=(x, 0, ALT + R * 0.75 + 0.01)); tampa.append(b)
        for x in (-0.33, 0.33):
            b = H.bola("rebite", 0.035, det, sub=2); H.por(b, loc=(x, -D / 2 - 0.03, ALT * 0.55)); corpo.append(b)
    if tipo == "Precioso":
        for x in (-0.33, 0.33):
            b = H.bola("cristal", 0.03, det, sub=1); H.por(b, loc=(x, -D / 2 - 0.03, ALT * 0.55)); corpo.append(b)
    if tipo == "Guardado":
        # correntes cruzando a frente e cadeado grande
        for lado in (-1, 1):
            for i in range(7):
                u = i / 6
                x = lado * (-0.45 + 0.9 * u); z = 0.08 + 0.36 * u
                bpy.ops.mesh.primitive_torus_add(major_radius=0.035, minor_radius=0.011, major_segments=12, minor_segments=6)
                el = bpy.context.active_object; el.name = "elo"
                el.data.materials.append(met)
                a = el.data.attributes.new("t", "FLOAT", "POINT"); a.data.foreach_set("value", [0.6] * len(el.data.vertices))
                H.por(el, loc=(x, -D / 2 - 0.035, z), rot=(90 if i % 2 else 0, 0, math.degrees(math.atan2(0.36, 0.9 * lado))))
                corpo.append(el)
        cad = H.por(H.caixa("cadeado", (0.16, 0.06, 0.14), det, chanfro=0.02), loc=(0, -D / 2 - 0.07, ALT - 0.17)); corpo.append(cad)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.05, minor_radius=0.012, major_segments=14, minor_segments=6)
        arg = bpy.context.active_object; arg.name = "argola"; arg.data.materials.append(met)
        a = arg.data.attributes.new("t", "FLOAT", "POINT"); a.data.foreach_set("value", [0.7] * len(arg.data.vertices))
        H.por(arg, loc=(0, -D / 2 - 0.07, ALT - 0.08), rot=(90, 0, 0)); corpo.append(arg)
    for o in corpo + tampa:
        for p in o.data.polygons: p.use_smooth = True
    # junta tudo marcando a tampa num grupo de vértices
    tj = H.juntar(tampa, "Tampa")
    vg = tj.vertex_groups.new(name="tampa"); vg.add(list(range(len(tj.data.vertices))), 1.0, "REPLACE")
    cj = H.juntar(corpo, "Corpo")
    tudo = H.juntar([cj, tj], "Bau" + tipo)
    return tudo


def separar_tampa(ob, tipo):
    H._selecionar([ob])
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="DESELECT")
    ob.vertex_groups.active = ob.vertex_groups["tampa"]
    bpy.ops.object.vertex_group_select()
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    tampa = [o for o in bpy.context.selected_objects if o != ob][0]
    tampa.name = "Tampa"; ob.name = "Corpo"
    # pivô da tampa na dobradiça (atrás, em cima)
    bpy.context.scene.cursor.location = (0, D / 2, ALT)
    H._selecionar([tampa]); bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = (0, 0, 0)
    return ob, tampa
