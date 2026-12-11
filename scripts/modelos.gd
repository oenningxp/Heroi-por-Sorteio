extends RefCounted
## Carrega os modelos 3D feitos no Blender (pasta modelos/) e aplica o visual anime (toon + contorno).
## Funciona com e sem a importação do editor: se o .glb ainda não foi importado, lê o arquivo direto.

const Toon = preload("res://scripts/toon.gd")

static var _cache := {}
## Partes pequenas do rosto ficam sem contorno (senão o rosto fica "sujo").
const SEM_CONTORNO := ["olhos", "pupila", "branco", "escuro", "bochecha", "boca", "olheira", "gema"]

static func _contorno_para(nome_mat: String, contorno: float) -> float:
	for s in SEM_CONTORNO:
		if nome_mat.ends_with("_" + s):
			return 0.0
	return contorno

static func existe(nome: String) -> bool:
	var p := "res://modelos/%s.glb" % nome
	return ResourceLoader.exists(p) or FileAccess.file_exists(p)

static func instanciar(nome: String, contorno: float = 0.02) -> Node3D:
	var chave := "%s|%s" % [nome, contorno]
	if _cache.has(chave):
		var base: Node3D = _cache[chave]
		return base.duplicate()
	var p := "res://modelos/%s.glb" % nome
	var raiz: Node3D = null
	if ResourceLoader.exists(p):
		var cena := load(p) as PackedScene
		if cena:
			raiz = cena.instantiate() as Node3D
	if raiz == null and FileAccess.file_exists(p):
		var doc := GLTFDocument.new()
		var estado := GLTFState.new()
		if doc.append_from_file(ProjectSettings.globalize_path(p), estado) == OK:
			raiz = doc.generate_scene(estado) as Node3D
	if raiz == null:
		return null
	_toonificar(raiz, contorno)
	_cache[chave] = raiz
	return raiz.duplicate()

static func _toonificar(n: Node, contorno: float) -> void:
	var mi := n as MeshInstance3D
	if mi and mi.mesh:
		var nomes := []
		for i in range(mi.mesh.get_surface_count()):
			var mm := mi.mesh.surface_get_material(i)
			nomes.append(mm.resource_name if mm else "")
		mi.set_meta("mat_nomes", nomes)
		mi.set_meta("contorno", contorno)
		for i in range(mi.mesh.get_surface_count()):
			var cor := Color(0.8, 0.8, 0.8)
			var m := mi.mesh.surface_get_material(i)
			if m is BaseMaterial3D:
				# o Blender guarda a cor em espaço linear; volta pro tom que eu escolhi
				cor = (m as BaseMaterial3D).albedo_color.srgb_to_linear()
			var nm := String(nomes[i])
			var vento := 0.05 if nm.contains("folha") else 0.0
			var ct := _contorno_para(nomes[i], contorno)
			var tex_nome := ""
			var esc := 0.5
			if nm.begins_with("pedra"):
				tex_nome = "T_RockTrim"
				esc = 0.45
			elif nm.begins_with("madeira"):
				tex_nome = "T_WoodTrim"
				esc = 0.8
				cor = cor.lightened(0.3)
			var tex_uv: Texture2D = null
			if m is BaseMaterial3D and (m as BaseMaterial3D).albedo_texture:
				tex_uv = (m as BaseMaterial3D).albedo_texture
			if tex_uv:
				var mt := Toon.material_novo(Color(1, 1, 1), ct)
				mt.set_shader_parameter("textura", tex_uv)
				mt.set_shader_parameter("usar_textura", 2.0)
				mi.set_surface_override_material(i, mt)
			elif nm == "agua":
				mi.set_surface_override_material(i, material_agua(cor))
			elif tex_nome != "":
				mi.set_surface_override_material(i, Toon.material_textura(cor, _textura("res://assets/vila/%s_BaseColor.png" % tex_nome), esc, ct))
			else:
				mi.set_surface_override_material(i, Toon.material(cor, ct, Color(0.52, 0.48, 0.7), vento, 2.2))
	for c in n.get_children():
		_toonificar(c, contorno)

## Água simples estilo anime: azul com ondinhas claras se mexendo.
static func material_agua(cor: Color) -> ShaderMaterial:
	if _mats_estilo.has("mat_agua"):
		return _mats_estilo["mat_agua"]
	var sh := Shader.new()
	sh.code = """shader_type spatial;
render_mode cull_disabled, specular_disabled;
uniform vec3 cor : source_color = vec3(0.35, 0.68, 0.92);
varying vec3 pm;
void vertex() { pm = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float o = sin(pm.x * 3.1 + TIME * 1.7) * sin(pm.z * 2.7 - TIME * 1.3);
	float risco = smoothstep(0.82, 0.95, o);
	ALBEDO = mix(cor, vec3(0.92, 0.98, 1.0), risco * 0.8);
	ROUGHNESS = 0.15;
	ALPHA = 0.85;
	EMISSION = cor * 0.15;
}"""
	var m := ShaderMaterial.new()
	m.shader = sh
	m.set_shader_parameter("cor", Color(cor.r, cor.g, cor.b))
	_mats_estilo["mat_agua"] = m
	return m

# ------------------------------------------------------------ assets prontos (Quaternius, CC0)
static var _mats_estilo := {}
const TONS_FOLHA := {
	"Leaves_NormalTree": Color(0.44, 0.7, 0.26),
	"Leaves_Birch": Color(0.68, 0.82, 0.3),
	"Leaves_TallThick": Color(0.33, 0.6, 0.3),
	"Leaves_TwistedTree": Color(0.5, 0.74, 0.3),
	"Leaves_CherryBlossom": Color(1.0, 0.74, 0.84),
	"Leaves_GiantPine": Color(0.24, 0.5, 0.36),
	"Leaf_Pine": Color(0.26, 0.52, 0.36),
}

## Carrega um modelo do Stylized Nature MegaKit (assets/natureza/<nome>.gltf) com textura e sombra toon.
static func natureza(nome: String) -> Node3D:
	return kit("natureza", nome)

## Peça do Medieval Village MegaKit (assets/vila/<nome>.gltf).
static func vila(nome: String) -> Node3D:
	return kit("vila", nome)

static func existe_kit(pasta: String, nome: String) -> bool:
	var p := "res://assets/%s/%s.gltf" % [pasta, nome]
	return ResourceLoader.exists(p) or FileAccess.file_exists(p)

static func kit(pasta: String, nome: String) -> Node3D:
	var chave := pasta + "|" + nome
	if _cache.has(chave):
		return (_cache[chave] as Node3D).duplicate()
	var p := "res://assets/%s/%s.gltf" % [pasta, nome]
	var raiz: Node3D = null
	if ResourceLoader.exists(p):
		var cena := load(p) as PackedScene
		if cena:
			raiz = cena.instantiate() as Node3D
	if raiz == null and FileAccess.file_exists(p):
		var doc := GLTFDocument.new()
		var estado := GLTFState.new()
		if doc.append_from_file(ProjectSettings.globalize_path(p), estado) == OK:
			raiz = doc.generate_scene(estado) as Node3D
	if raiz == null:
		return null
	_estilizar(raiz)
	_cache[chave] = raiz
	return raiz.duplicate()

## A primeira malha do modelo + o material dela (para espalhar com MultiMesh).
static func malha_natureza(nome: String) -> Array:
	var n := natureza(nome)
	if n == null:
		return []
	var mi := _achar_malha(n)
	var res := []
	if mi:
		# grava o material estilizado na própria malha (serve para MultiMesh)
		for i in range(mi.mesh.get_surface_count()):
			var m := mi.get_surface_override_material(i)
			if m:
				mi.mesh.surface_set_material(i, m)
		res = [mi.mesh]
	n.free()
	return res

static func _achar_malha(n: Node) -> MeshInstance3D:
	if n is MeshInstance3D:
		return n
	for c in n.get_children():
		var r := _achar_malha(c)
		if r:
			return r
	return null

static func _textura(p: String) -> Texture2D:
	if ResourceLoader.exists(p):
		return load(p) as Texture2D
	if FileAccess.file_exists(p):
		var img := Image.load_from_file(ProjectSettings.globalize_path(p))
		if img:
			img.generate_mipmaps()
			return ImageTexture.create_from_image(img)
	return null

static func _estilizar(n: Node) -> void:
	var mi := n as MeshInstance3D
	if mi and mi.mesh:
		for i in range(mi.mesh.get_surface_count()):
			var m := mi.mesh.surface_get_material(i) as BaseMaterial3D
			if m == null:
				continue
			var nome := m.resource_name
			if not _mats_estilo.has(nome):
				var novo := m.duplicate() as BaseMaterial3D
				novo.diffuse_mode = BaseMaterial3D.DIFFUSE_TOON
				novo.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
				novo.roughness = 1.0
				novo.metallic = 0.0
				# a cor de vértice do kit é dado de vento/AO, não cor: ignorar
				novo.vertex_color_use_as_albedo = false
				if nome == "Grass":
					novo.albedo_color = Color(0.5, 0.78, 0.32)
				var folhagem := nome.begins_with("Leaves") or nome.begins_with("Leaf") or nome == "Grass" or nome == "Flowers"
				# folhas: o kit vem com texturas de teste coloridas (_C); usamos a branca + tom escolhido
				if TONS_FOLHA.has(nome):
					var branca := _textura("res://assets/natureza/%s.png" % nome)
					if branca:
						novo.albedo_texture = branca
					novo.albedo_color = TONS_FOLHA[nome]
				if folhagem:
					novo.cull_mode = BaseMaterial3D.CULL_DISABLED
					novo.backlight_enabled = true
					novo.backlight = Color(0.35, 0.4, 0.2)
					novo.rim_enabled = true
					novo.rim = 0.3
				_mats_estilo[nome] = novo
			mi.set_surface_override_material(i, _mats_estilo[nome])
	for c in n.get_children():
		_estilizar(c)

## Libera os modelos guardados na memória (chamar ao sair da cena).
static func limpar() -> void:
	_mats_estilo.clear()
	for k in _cache:
		var n: Node = _cache[k]
		if is_instance_valid(n):
			n.free()
	_cache.clear()

## Troca cores pelo fim do nome do material (ex.: {"cabelo": Color(...)} pinta "npc_h_cabelo").
static func recolorir(n: Node, cores: Dictionary) -> void:
	var mi := n as MeshInstance3D
	if mi and mi.has_meta("mat_nomes"):
		var nomes: Array = mi.get_meta("mat_nomes")
		var contorno: float = mi.get_meta("contorno")
		for i in range(nomes.size()):
			var nome: String = nomes[i]
			for chave in cores:
				if nome.ends_with("_" + str(chave)):
					mi.set_surface_override_material(i, Toon.material(cores[chave], _contorno_para(nome, contorno)))
	for c in n.get_children():
		recolorir(c, cores)
