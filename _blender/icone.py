# Ícone do jogo: o bilhete premiado do sorteio na frente da espada do herói, num escudo azul com moldura dourada.
import bpy, bmesh, math, os
from mathutils import Vector
import heroi_blender as H
import interiores as I
from interiores import tb, bl, tn, plano, OURO

def _luz(nome, tipo, loc, energia, cor, tam=1.0, mira=(0, 0, 0)):
    l = bpy.data.lights.new(nome, tipo); l.energy = energia; l.color = cor
    if tipo == "AREA": l.size = tam
    o = bpy.data.objects.new(nome, l); bpy.context.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector(mira) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); return o

def _arredondado(l, a, r, n=10):
    pts = []
    for cx, cz, a0 in ((l / 2 - r, a / 2 - r, 0), (-l / 2 + r, a / 2 - r, 90), (-l / 2 + r, -a / 2 + r, 180), (l / 2 - r, -a / 2 + r, 270)):
        for k in range(n + 1): t = math.radians(a0 + 90 * k / n); pts.append((cx + r * math.cos(t), cz + r * math.sin(t)))
    return pts

def fazer(saida, res=1024):
    H.limpar()
    for o in list(bpy.data.objects):
        if o.type == "LIGHT": bpy.data.objects.remove(o, do_unlink=True)
    obs = []
    azul = H.material("IC_Azul", [(0, "#1b2a78"), (0.55, "#3558c8"), (1, "#7cb2ff")], 0.05, escala=2)
    ouro = H.material("IC_Ouro", [(0, "#b8801e"), (0.5, "#f0bc44"), (1, "#fff2ae")], 0.05); ouro.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 0.35; ouro.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.35
    aco = H.material("IC_Aco", [(0, "#8fa2bc"), (0.5, "#cfdcec"), (1, "#f2f8ff")], 0.04); aco.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.3
    aco2 = H.material("IC_Aco2", [(0, "#6f82a0"), (1, "#b2c2d8")], 0.03)
    papel = H.material("IC_Papel", [(0, "#f2dca0"), (0.6, "#fff3cf"), (1, "#fffdf0")], 0.05, escala=3); borda = H.material("IC_Borda", [(0, "#c23a3a"), (1, "#f0705c")], 0.04)
    verm = H.material("IC_Verm", [(0, "#8a1c30"), (1, "#e4485c")], 0.05)
    # escudo e moldura
    def placa(l, a, r, y, esp, m, bis=0.03):
        o = plano(obs, _arredondado(l, a, r), m, y=0, esp=esp); md = o.modifiers.new("b", "BEVEL"); md.width = bis; md.segments = 4; md.limit_method = "ANGLE"; H.aplicar_mods(o)
        for p in o.data.polygons: p.use_smooth = False
        H.por(o, loc=(0, y, 0)); return o
    placa(2.0, 2.0, 0.46, 0.18, 0.2, ouro, 0.05); placa(1.8, 1.8, 0.38, 0.06, 0.12, azul, 0.04)
    # raios atrás do bilhete
    raio = H.material("IC_Raio", [(0, "#5d8df0"), (1, "#a8ccff")], 0.0)
    for k in range(12):
        a = k * math.pi / 6 + 0.13; w = 0.085
        plano(obs, [(math.cos(a - w) * 0.12, math.sin(a - w) * 0.12), (math.cos(a - w) * 0.86, math.sin(a - w) * 0.86), (math.cos(a + w) * 0.86, math.sin(a + w) * 0.86), (math.cos(a + w) * 0.12, math.sin(a + w) * 0.12)], raio, y=-0.004, esp=0.01, t=0.6)
    # espada na diagonal
    esp = []
    for s, m in ((-1, aco), (1, aco2)):
        plano(esp, [(0, -0.32), (s * 0.115, -0.32), (s * 0.105, 0.92), (0, 1.16)], m, y=0, esp=0.05)
    tn(esp, [(0.0, -0.2), (0.045, -0.2), (0.05, 0.2), (0, 0.2)], ouro, loc=(0, 0, 0), lados=16); H.por(esp[-1], rot=(0, 90, 0)); 
    tb(esp, [(-0.36, 0, -0.3), (-0.18, 0, -0.36), (0.18, 0, -0.36), (0.36, 0, -0.3)], [0.05, 0.065, 0.065, 0.05], ouro, lados=14)
    for s in (-1, 1): bl(esp, 0.075, ouro, (s * 0.38, 0, -0.29), sub=3)
    H.por(esp[2], loc=(0, 0, -0.36))
    tb(esp, [(0, 0, -0.38), (0, 0, -0.78)], [0.06, 0.055], verm, lados=14)
    for k in range(4): tn(esp, [(0.055, 0), (0.068, 0.012), (0.055, 0.024)], ouro, loc=(0, 0, -0.46 - k * 0.085), lados=14)
    bl(esp, 0.095, ouro, (0, 0, -0.84), sub=3)
    for o in esp: H.por(o, loc=(0, 0, -0.27), esc=1.12); H.por(o, rot=(0, 45, 0)); H.por(o, loc=(0, -0.14, 0)); obs.append(o)
    # bilhete com a mordida redonda dos dois lados e a estrela no meio
    L, A, R = 1.3, 0.78, 0.115
    def recorte(pts, m, esp, bis=0.0):
        bm = bmesh.new(); vs = [bm.verts.new((x, 0, z)) for x, z in pts]; f = bm.faces.new(vs)
        bmesh.ops.triangulate(bm, faces=[f], ngon_method="EAR_CLIP"); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        zs = [z for _, z in pts]; o = H._objeto("rec", bm, m, [(z - min(zs)) / (max(zs) - min(zs)) for _, z in pts])
        md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = esp; md.offset = 0; H.aplicar_mods(o)
        for p in o.data.polygons: p.use_smooth = False
        obs.append(o); return o
    def forma(l, a, r, m, esp):
        """Bilhete em fatias horizontais (sem depender da triangulação): cantos cortados e mordida redonda dos lados."""
        q = 0.05; zs = sorted(set([-a / 2, a / 2, -a / 2 + q, a / 2 - q] + [r * math.cos(math.pi * k / 20) for k in range(21)] + [a * (k / 12 - 0.5) for k in range(13)]))
        def meia(z):
            w = l / 2
            if abs(z) < r: w -= math.sqrt(max(0, r * r - z * z))
            if abs(z) > a / 2 - q: w -= abs(z) - (a / 2 - q)
            return w
        bm = bmesh.new(); lin = [(bm.verts.new((-meia(z), 0, z)), bm.verts.new((meia(z), 0, z))) for z in zs]
        for (a0, a1), (b0, b1) in zip(lin, lin[1:]): bm.faces.new((a0, a1, b1, b0))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = H._objeto("bil", bm, m, [(z + a / 2) / a for z in zs for _ in (0, 1)])
        md = o.modifiers.new("e", "SOLIDIFY"); md.thickness = esp; md.offset = 0; H.aplicar_mods(o)
        for p in o.data.polygons: p.use_smooth = False
        obs.append(o); return o
    bs = [forma(L + 0.07, A + 0.07, R - 0.015, borda, 0.04), forma(L, A, R + 0.02, papel, 0.06)]
    H.por(bs[1], loc=(0, -0.03, 0))
    def faixa(x0, x1, z0, z1, m, dy): o = recorte([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], m, 0.014); H.por(o, loc=(0, dy, 0)); bs.append(o)
    for x in (-0.4, 0.4):
        for k in range(6): faixa(x - 0.011, x + 0.011, -0.33 + k * 0.118, -0.27 + k * 0.118, borda, -0.065)
    for x in (-0.485, 0.485):
        for z in (0.21, -0.21): faixa(x - 0.045, x + 0.045, z - 0.016, z + 0.016, borda, -0.065)
    est = lambda R, r: [((R if k % 2 == 0 else r) * math.sin(math.pi * k / 5), (R if k % 2 == 0 else r) * math.cos(math.pi * k / 5)) for k in range(10)]
    e1 = recorte(est(0.33, 0.155), borda, 0.04); H.por(e1, loc=(0, -0.07, -0.015)); bs.append(e1)
    e2 = recorte(est(0.265, 0.122), ouro, 0.07); H.por(e2, loc=(0, -0.09, -0.015)); bs.append(e2)
    for o in bs: H.por(o, rot=(0, -14, 0)); H.por(o, loc=(0.06, -0.36, -0.02))
    # brilhos
    luz = H.material("IC_Luz", [(0, "#ffffff"), (1, "#fffbe0")], 0.0); luz.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (1, 0.97, 0.8, 1); luz.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 1.6
    for x, z, t in ((-0.58, 0.6, 0.17), (0.6, -0.58, 0.14), (0.27, -0.7, 0.075)):
        if t: o = plano(obs, [((t if k % 2 == 0 else t * 0.26) * math.sin(math.pi * k / 4), (t if k % 2 == 0 else t * 0.26) * math.cos(math.pi * k / 4)) for k in range(8)], luz, y=0, esp=0.02); H.por(o, loc=(x, -0.42, z))
    # câmera reta, luz macia
    sc = bpy.context.scene; cam = sc.camera
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.08; cam.location = (0, -6, 0); cam.rotation_euler = (math.radians(90), 0, 0)
    ls = [_luz("k", "AREA", (-2.4, -4.0, 3.4), 230, (1, 0.96, 0.88), 2.0), _luz("f", "AREA", (3.4, -3.4, -0.6), 80, (0.72, 0.82, 1), 3.0), _luz("r", "AREA", (0.4, 2.2, 3.6), 110, (0.8, 0.9, 1), 2.0)]
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = res; sc.render.film_transparent = True; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    if sc.world and sc.world.node_tree and sc.world.node_tree.nodes.get("Background"): sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.82, 1, 1); sc.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.42
    vt = sc.view_settings.view_transform
    try: sc.view_settings.view_transform = "Standard"
    except Exception: pass
    os.makedirs(os.path.dirname(saida), exist_ok=True); sc.render.filepath = saida; bpy.ops.render.render(write_still=True)
    sc.view_settings.view_transform = vt; sc.render.image_settings.color_mode = "RGB"; sc.render.film_transparent = False; cam.data.type = "PERSP"
    for l in ls: bpy.data.objects.remove(l, do_unlink=True)
    return saida
