extends Node3D
## Detalhes de ambiente: tufos de grama e flores balançando no vento, nuvens e pétalas no ar.

const Toon = preload("res://scripts/toon.gd")

var _nuvens: Array = []
var alvo: Node3D = null   # as pétalas seguem o jogador

const Modelos = preload("res://scripts/modelos.gd")

## Pontos aleatórios dentro das áreas, fora das zonas proibidas.
## areas: [centro, raio_min, raio_max, quantidade]; evitar: [centro, raio]
static func pontos(areas: Array, evitar: Array, rng: RandomNumberGenerator) -> Array:
	var lista := []
	for a in areas:
		var c: Vector3 = a[0]
		for i in range(int(a[3])):
			var ang := rng.randf() * TAU
			var d := sqrt(rng.randf_range(pow(a[1], 2.0), pow(a[2], 2.0)))
			var p := c + Vector3(cos(ang) * d, 0, sin(ang) * d)
			var ok := true
			for e in evitar:
				var ce: Vector3 = e[0]
				if Vector2(p.x - ce.x, p.z - ce.z).length() < float(e[1]):
					ok = false
					break
			if ok:
				p.y = Jogo.altura(p.x, p.z)
				lista.append(p)
	return lista

## Espalha modelos do MegaKit com MultiMesh (sem colisão): mato, flores, pedrinhas.
func espalhar(nomes: Array, posicoes: Array, esc_min: float, esc_max: float, semente: int, sombra := false) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = semente
	var grupos := {}
	for nome in nomes:
		grupos[nome] = []
	for p in posicoes:
		grupos[nomes[rng.randi() % nomes.size()]].append(p)
	for nome in nomes:
		var dados := Modelos.malha_natureza(nome)
		if dados.is_empty() or grupos[nome].is_empty():
			continue
		var mm := MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = dados[0]
		mm.instance_count = grupos[nome].size()
		for i in range(mm.instance_count):
			var b := Basis(Vector3.UP, rng.randf() * TAU).scaled(Vector3.ONE * rng.randf_range(esc_min, esc_max))
			mm.set_instance_transform(i, Transform3D(b, grupos[nome][i]))
		var mmi := MultiMeshInstance3D.new()
		mmi.multimesh = mm
		mmi.set_meta("mato", true)
		mmi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if sombra else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(mmi)

## Modelos soltos com colisão (pedras grandes, arbustos).
## Árvores e pedras: desenhadas com MultiMesh (uma chamada por modelo, bem mais leve)
## e colisão num único corpo com um cilindro por objeto.
func objetos(nomes: Array, posicoes: Array, esc_min: float, esc_max: float, raio_col: float, semente: int) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = semente
	var grupos := {}
	var corpo := StaticBody3D.new()
	add_child(corpo)
	for p in posicoes:
		var nome: String = nomes[rng.randi() % nomes.size()]
		var esc := rng.randf_range(esc_min, esc_max)
		var t := Transform3D(Basis(Vector3.UP, rng.randf() * TAU).scaled(Vector3.ONE * esc), p)
		if not grupos.has(nome):
			grupos[nome] = []
		grupos[nome].append(t)
		if raio_col > 0.0:
			var col := CollisionShape3D.new()
			var cs := CylinderShape3D.new()
			cs.radius = raio_col * esc
			cs.height = 2.0 * esc
			col.shape = cs
			col.position = p + Vector3(0, esc, 0)
			corpo.add_child(col)
	for nome in grupos:
		var malhas := Modelos.malha_natureza(nome)
		if malhas.is_empty():
			continue
		var lista: Array = grupos[nome]
		var mm := MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = malhas[0]
		mm.instance_count = lista.size()
		for i in range(lista.size()):
			mm.set_instance_transform(i, lista[i])
		var mmi := MultiMeshInstance3D.new()
		mmi.multimesh = mm
		add_child(mmi)

func grama_e_flores(areas: Array, evitar: Array, semente: int = 1) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = semente
	var pts := pontos(areas, evitar, rng)
	var grama := []
	var flores := []
	var trevos := []
	for i in range(pts.size()):
		if i % 7 == 0:
			flores.append(pts[i])
		elif i % 11 == 0:
			trevos.append(pts[i])
		else:
			grama.append(pts[i])
	espalhar(["Grass_Common_Short", "Grass_Wispy_Short", "Grass_Wide_Short", "Grass_Common_Short"], grama, 0.3, 0.55, semente + 1)
	espalhar(["Flower_3_Group", "Flower_4_Group", "Flower_1_Group", "Flower_2_Group", "Flower_7_Group"], flores, 0.3, 0.45, semente + 2)
	espalhar(["Clover_1", "Clover_2", "Plant_1", "Plant_3"], trevos, 0.4, 0.6, semente + 3)

func nuvens(quantidade: int, raio: float, semente: int = 4) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = semente
	for i in range(quantidade):
		var n := Node3D.new()
		var ang := rng.randf() * TAU
		var d := rng.randf_range(raio * 0.2, raio)
		n.position = Vector3(cos(ang) * d, rng.randf_range(55, 85), sin(ang) * d)
		for j in range(rng.randi_range(4, 7)):
			var s := SphereMesh.new()
			var r := rng.randf_range(5.0, 10.0)
			s.radius = r
			s.height = r * 1.6
			var mi := MeshInstance3D.new()
			mi.mesh = s
			mi.material_override = Toon.material(Color(1, 1, 1), 0.0, Color(0.78, 0.82, 0.95))
			mi.position = Vector3(rng.randf_range(-12, 12), rng.randf_range(-2, 3), rng.randf_range(-6, 6))
			mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			n.add_child(mi)
		add_child(n)
		_nuvens.append(n)

func petalas() -> void:
	var p := CPUParticles3D.new()
	p.amount = 70
	p.lifetime = 9.0
	p.preprocess = 9.0
	p.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	p.emission_box_extents = Vector3(22, 6, 22)
	p.direction = Vector3(1, -0.3, 0.4)
	p.spread = 25.0
	p.initial_velocity_min = 0.6
	p.initial_velocity_max = 1.4
	p.gravity = Vector3(0, -0.25, 0)
	p.angular_velocity_min = -90
	p.angular_velocity_max = 90
	p.scale_amount_min = 0.6
	p.scale_amount_max = 1.2
	var q := QuadMesh.new()
	q.size = Vector2(0.12, 0.08)
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	m.albedo_color = Color(1.0, 0.78, 0.86)
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	q.material = m
	p.mesh = q
	p.name = "Petalas"
	add_child(p)

func _process(delta: float) -> void:
	for n in _nuvens:
		n.position.x += delta * 1.2
		if n.position.x > 260.0:
			n.position.x = -260.0
	var pet := get_node_or_null("Petalas") as Node3D
	if pet and alvo:
		pet.global_position = alvo.global_position + Vector3(0, 4, 0)
