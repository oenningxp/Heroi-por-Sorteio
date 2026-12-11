# Funções comuns pros modelos do Herói por Sorteio (rodar dentro do Blender).
import bpy, bmesh, math

def limpar():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)

def mat(nome, cor):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*cor, 1)
    b.inputs["Roughness"].default_value = 0.9
    m.diffuse_color = (*cor, 1)
    return m

def _final(o, m, bevel):
    o.data.materials.append(m)
    if bevel > 0:
        md = o.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 1
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=md.name)
    return o

def box(tam, loc, m, rot=(0,0,0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.object
    o.scale = tam
    bpy.ops.object.transform_apply(scale=True)
    return _final(o, m, bevel)

def esfera(r, loc, m, escala=(1,1,1), sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=loc)
    o = bpy.context.object
    o.scale = escala
    bpy.ops.object.transform_apply(scale=True)
    return _final(o, m, 0)

def cilindro(r1, r2, h, loc, m, rot=(0,0,0), lados=10):
    bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=r1, radius2=r2, depth=h, location=loc, rotation=rot)
    o = bpy.context.object
    bpy.ops.object.transform_apply(rotation=True)
    return _final(o, m, 0)

def prisma(largura, altura, prof, loc, m):
    """Triângulo (frontão) de pé, extrudado no eixo Y."""
    me = bpy.data.meshes.new("prisma")
    bm = bmesh.new()
    x, z = largura/2, altura
    y = prof/2
    vs = [bm.verts.new((-x,-y,0)), bm.verts.new((x,-y,0)), bm.verts.new((0,-y,z)),
          bm.verts.new((-x,y,0)), bm.verts.new((x,y,0)), bm.verts.new((0,y,z))]
    bm.faces.new([vs[0],vs[1],vs[2]]); bm.faces.new([vs[5],vs[4],vs[3]])
    bm.faces.new([vs[0],vs[3],vs[4],vs[1]]); bm.faces.new([vs[1],vs[4],vs[5],vs[2]]); bm.faces.new([vs[2],vs[5],vs[3],vs[0]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("prisma", me); bpy.context.collection.objects.link(o)
    o.location = loc
    return _final(o, m, 0)

def juntar(partes, nome):
    bpy.ops.object.select_all(action='DESELECT')
    for p in partes:
        p.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = nome
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o

def exportar(obj, caminho):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, export_format='GLB', export_apply=True)
    print("exportado", caminho)
