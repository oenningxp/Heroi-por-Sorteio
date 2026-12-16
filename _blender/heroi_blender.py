# Ajudantes do Herói por Sorteio no Blender: peças estilizadas (estética parecida com a do Tripo),
# cor pintada por degradê ao longo de cada peça + manchas, textura assada (cor x oclusão) e exportação FBX.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler

PROJ = r"C:\Users\oenni\Documents\HeroiPorSorteioUnity"
SAIDA = os.path.join(PROJ, "Assets", "_Heroi", "Arte", "Blender")


def limpar():
    for o in list(bpy.data.objects):
        if o.type in ("MESH", "CURVE", "EMPTY"):
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0: bpy.data.meshes.remove(m)
    for m in list(bpy.data.materials):
        if m.users == 0: bpy.data.materials.remove(m)
    for i in list(bpy.data.images):
        if i.users == 0: bpy.data.images.remove(i)


# ------------------------------------------------------------------ materiais pintados

def hexrgb(c):
    if isinstance(c, str):
        c = c.lstrip("#"); c = tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
    # sRGB -> linear (o ColorRamp trabalha em linear)
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c) + (1.0,)


def material(nome, paradas, manchas=0.12, escala=6.0):
    """paradas: [(posição 0..1 ao longo da peça, cor)]. 't' é o atributo gravado em cada vértice."""
    m = bpy.data.materials.get(nome)
    if m: bpy.data.materials.remove(m)
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; l = nt.links
    bsdf = n["Principled BSDF"]
    at = n.new("ShaderNodeAttribute"); at.attribute_name = "t"
    rampa = n.new("ShaderNodeValToRGB")
    els = rampa.color_ramp.elements
    els[0].position = paradas[0][0]; els[0].color = hexrgb(paradas[0][1])
    els[1].position = paradas[-1][0]; els[1].color = hexrgb(paradas[-1][1])
    for p, c in paradas[1:-1]:
        e = els.new(p); e.color = hexrgb(c)
    l.new(at.outputs["Fac"], rampa.inputs["Fac"])
    # manchas de pincel: ruído clareia/escurece um pouco
    tc = n.new("ShaderNodeTexCoord")
    rz = n.new("ShaderNodeTexNoise"); rz.inputs["Scale"].default_value = escala; rz.inputs["Detail"].default_value = 3.0
    l.new(tc.outputs["Object"], rz.inputs["Vector"])
    mix = n.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "OVERLAY"
    mix.inputs["Factor"].default_value = manchas
    l.new(rampa.outputs["Color"], mix.inputs[6]); l.new(rz.outputs["Color"], mix.inputs[7])
    l.new(mix.outputs[2], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    return m


# ------------------------------------------------------------------ peças (todas gravam o atributo t)

def _objeto(nome, bm, mat, t_vals=None):
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me); bm.free()
    if t_vals is not None:
        a = me.attributes.new("t", "FLOAT", "POINT")
        a.data.foreach_set("value", t_vals)
    ob = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(ob)
    if mat: me.materials.append(mat)
    for p in me.polygons: p.use_smooth = True
    return ob


def tubo(nome, pontos, raios, mat, lados=10, tampa=True):
    """Tubo ao longo de uma linha (caules, galhos). t = 0 na base, 1 na ponta."""
    bm = bmesh.new(); tv = []
    n = len(pontos); aneis = []
    for i, p in enumerate(pontos):
        p = Vector(p)
        d = (Vector(pontos[min(i + 1, n - 1)]) - Vector(pontos[max(i - 1, 0)])).normalized()
        ref = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
        u = d.cross(ref).normalized(); v = d.cross(u).normalized()
        anel = []
        for k in range(lados):
            a = 2 * math.pi * k / lados
            anel.append(bm.verts.new(p + (u * math.cos(a) + v * math.sin(a)) * raios[i]))
            tv.append(i / (n - 1))
        aneis.append(anel)
    for i in range(n - 1):
        for k in range(lados):
            a, b = aneis[i][k], aneis[i][(k + 1) % lados]
            c, d = aneis[i + 1][(k + 1) % lados], aneis[i + 1][k]
            bm.faces.new((a, b, c, d))
    if tampa:
        bm.faces.new(list(reversed(aneis[0]))); bm.faces.new(aneis[-1])
    return _objeto(nome, bm, mat, tv)


def lamina(nome, comp, larg, mat, perfil, curva=0.3, dobra=0.15, torcao=0.0, ondas=0.0, seg=14, cols=6, esp=0.012):
    """Folha/pétala/fita ao longo de +Z. perfil(u) dá a largura relativa (0..1) em u = 0 (base) .. 1 (ponta).
    curva: quanto a ponta tomba para +Y; dobra: vinco central; ondas: ondulação lateral (algas)."""
    bm = bmesh.new(); tv = []
    grade = []
    for i in range(seg + 1):
        u = i / seg
        w = larg * perfil(u)
        linha = []
        for j in range(cols + 1):
            s = j / cols * 2 - 1          # -1..1 através da folha
            x = s * w
            y = curva * comp * u * u + dobra * w * (1 - abs(s)) + ondas * math.sin(u * 7.0) * comp * 0.08
            z = comp * u * (1 - 0.35 * curva * u)
            ang = torcao * u
            xr = x * math.cos(ang) - y * math.sin(ang); yr = x * math.sin(ang) + y * math.cos(ang)
            linha.append(bm.verts.new((xr, yr, z)))
            tv.append(u)
        grade.append(linha)
    for i in range(seg):
        for j in range(cols):
            bm.faces.new((grade[i][j], grade[i][j + 1], grade[i + 1][j + 1], grade[i + 1][j]))
    ob = _objeto(nome, bm, mat, tv)
    if esp > 0:
        md = ob.modifiers.new("esp", "SOLIDIFY"); md.thickness = esp; md.offset = 0
        aplicar_mods(ob)
    return ob


def bola(nome, raio, mat, sub=3, achatar=1.0, irregular=0.0, semente=1):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=raio)
    rnd = random.Random(semente)
    fases = [rnd.random() * 6.28 for _ in range(3)]
    tv = []
    for v in bm.verts:
        v.co.z *= achatar
        if irregular:
            k = 1 + irregular * (math.sin(v.co.x * 9 + fases[0]) * math.sin(v.co.y * 8 + fases[1]) + 0.5 * math.sin(v.co.z * 11 + fases[2]))
            v.co *= k
        tv.append(max(0.0, min(1.0, v.co.z / (2 * raio * achatar) + 0.5)))
    return _objeto(nome, bm, mat, tv)


def torno(nome, perfil, mat, lados=18):
    """Sólido de revolução em volta de Z: perfil = [(raio, z)] de baixo para cima. t pela altura."""
    bm = bmesh.new(); tv = []
    zs = [p[1] for p in perfil]; z0, z1 = min(zs), max(zs)
    aneis = []
    for r, z in perfil:
        anel = []
        for k in range(lados):
            a = 2 * math.pi * k / lados
            anel.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
            tv.append((z - z0) / max(1e-5, z1 - z0))
        aneis.append(anel)
    for i in range(len(aneis) - 1):
        for k in range(lados):
            bm.faces.new((aneis[i][k], aneis[i][(k + 1) % lados], aneis[i + 1][(k + 1) % lados], aneis[i + 1][k]))
    return _objeto(nome, bm, mat, tv)


def caixa(nome, tam, mat, chanfro=0.0, seg=2, t_eixo=2):
    """Caixa centrada na origem; t pela altura (ou pelo eixo pedido). chanfro arredonda as quinas."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], v.co.z * tam[2]))
    if chanfro > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=chanfro, segments=seg, affect="EDGES")
    half = tam[t_eixo] / 2
    tv = [max(0.0, min(1.0, (v.co[t_eixo] + half) / (2 * half))) for v in bm.verts]
    return _objeto(nome, bm, mat, tv)


def por(ob, loc=(0, 0, 0), rot=(0, 0, 0), esc=1.0):
    """Posiciona e já aplica a transformação na malha."""
    if isinstance(esc, (int, float)): esc = (esc, esc, esc)
    ob.matrix_world = Matrix.LocRotScale(Vector(loc), Euler([math.radians(a) for a in rot]), Vector(esc)) @ ob.matrix_world
    me = ob.data; me.transform(ob.matrix_world); ob.matrix_world = Matrix.Identity(4)
    return ob


def aplicar_mods(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
    velho = ob.data; ob.modifiers.clear(); ob.data = me
    bpy.data.meshes.remove(velho)


# ------------------------------------------------------------------ assar textura e exportar

def _selecionar(obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]


def juntar(obs, nome):
    _selecionar(obs)
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = nome; ob.data.name = nome
    return ob


def assar(ob, nome, res=1024, ao=True):
    """UV automática, assa a cor base (+ oclusão suave) numa textura só e troca os materiais por um que usa a textura."""
    _selecionar([ob])
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.006)
    bpy.ops.object.mode_set(mode="OBJECT")
    sc = bpy.context.scene; sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"; sc.cycles.samples = 8; sc.cycles.use_denoising = False
    if not sc.world:
        sc.world = bpy.data.worlds.new("Mundo")
    img_c = bpy.data.images.new(nome + "_cor", res, res, alpha=False)
    nos = []
    for m in ob.data.materials:
        tn = m.node_tree.nodes.new("ShaderNodeTexImage"); tn.image = img_c
        m.node_tree.nodes.active = tn; nos.append((m, tn))
    sc.render.bake.margin = 8
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, use_clear=True)
    px = list(img_c.pixels)
    if ao:
        img_a = bpy.data.images.new(nome + "_ao", res, res, alpha=False)
        for m, tn in nos: tn.image = img_a
        sc.cycles.samples = 24
        bpy.ops.object.bake(type="AO", use_clear=True)
        pa = img_a.pixels[:]
        for i in range(0, len(px), 4):
            k = 0.62 + 0.38 * pa[i]
            px[i] *= k; px[i + 1] *= k; px[i + 2] *= k
        bpy.data.images.remove(img_a)
    final = bpy.data.images.new(nome + "_tex", res, res, alpha=False)
    final.pixels[:] = px
    return final


def exportar(obs, nome, img, subpasta=""):
    """Grava <SAIDA>/<subpasta>/<nome>/<nome>.fbx e <nome>_tex.png. Material único com a textura."""
    pasta = os.path.join(SAIDA, subpasta, nome) if subpasta else os.path.join(SAIDA, nome)
    os.makedirs(pasta, exist_ok=True)
    png = os.path.join(pasta, nome + "_tex.png")
    img.filepath_raw = png; img.file_format = "PNG"; img.save()
    mat = bpy.data.materials.new(nome + "_Mat"); mat.use_nodes = True
    tn = mat.node_tree.nodes.new("ShaderNodeTexImage"); tn.image = img
    mat.node_tree.links.new(tn.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    for o in obs:
        o.data.materials.clear(); o.data.materials.append(mat)
    _selecionar(obs)
    bpy.ops.export_scene.fbx(filepath=os.path.join(pasta, nome + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, object_types={"MESH"},
                             mesh_smooth_type="FACE", path_mode="COPY", embed_textures=False, add_leaf_bones=False)
    return pasta


def foto(caminho, alvo=(0, 0, 0.45), dist=2.4, alt=1.0, res=640):
    """Render rápido (Eevee) para conferir o modelo."""
    sc = bpy.context.scene
    cam = sc.camera
    a = Vector(alvo)
    cam.location = a + Vector((dist * 0.75, -dist * 0.75, alt))
    cam.rotation_euler = (a - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 50
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    sc.render.resolution_x = res; sc.render.resolution_y = res
    sc.render.film_transparent = False
    if sc.world is None: sc.world = bpy.data.worlds.new("Mundo")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get("Background")
    if bg: bg.inputs["Color"].default_value = (0.55, 0.62, 0.72, 1); bg.inputs["Strength"].default_value = 1.0
    sc.render.filepath = caminho
    bpy.ops.render.render(write_still=True)
