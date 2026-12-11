extends Node3D
## Mundo de teste da Etapa 1: uma pracinha pra testar movimento, câmera e visual.

const Toon = preload("res://scripts/toon.gd")
const Jogador = preload("res://scripts/jogador.gd")

var _fps: Label

func _ready() -> void:
	_ambiente()
	_chao()
	_cenario()
	var j := Jogador.new()
	j.position = Vector3(0, 0.5, 6)
	add_child(j)
	_hud()

func _ambiente() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var ceu := ProceduralSkyMaterial.new()
	ceu.sky_top_color = Color(0.3, 0.58, 0.95)
	ceu.sky_horizon_color = Color(0.74, 0.87, 0.98)
	ceu.ground_horizon_color = Color(0.74, 0.87, 0.98)
	ceu.ground_bottom_color = Color(0.42, 0.58, 0.42)
	var sky := Sky.new()
	sky.sky_material = ceu
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.22
	env.tonemap_exposure = 0.9
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.glow_enabled = true
	env.glow_intensity = 0.35
	env.fog_enabled = true
	env.fog_light_color = Color(0.78, 0.88, 0.98)
	env.fog_density = 0.0035
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)

	var sol := DirectionalLight3D.new()
	sol.rotation_degrees = Vector3(-48, -35, 0)
	sol.light_energy = 0.85
	sol.shadow_bias = 0.05
	sol.light_color = Color(1.0, 0.96, 0.88)
	sol.shadow_enabled = true
	sol.directional_shadow_max_distance = 90.0
	add_child(sol)

func _chao() -> void:
	var corpo := StaticBody3D.new()
	var forma := CollisionShape3D.new()
	forma.shape = WorldBoundaryShape3D.new()
	corpo.add_child(forma)
	var grama := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(300, 300)
	grama.mesh = pm
	grama.material_override = Toon.material(Color(0.42, 0.68, 0.34), 0.0, Color(0.5, 0.56, 0.74))
	corpo.add_child(grama)
	add_child(corpo)
	# praça de pedra
	var praca := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 13.0
	cm.bottom_radius = 13.0
	cm.height = 0.04
	praca.mesh = cm
	praca.position.y = 0.02
	praca.material_override = Toon.material(Color(0.74, 0.68, 0.6), 0.0)
	add_child(praca)

func _solido(mesh: Mesh, forma: Shape3D, cor: Color, pos: Vector3, rot_y: float = 0.0, contorno: float = 0.03) -> StaticBody3D:
	var corpo := StaticBody3D.new()
	corpo.position = pos
	corpo.rotation.y = rot_y
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, contorno)
	corpo.add_child(mi)
	var col := CollisionShape3D.new()
	col.shape = forma
	corpo.add_child(col)
	add_child(corpo)
	return corpo

func _caixa(tam: Vector3, pos: Vector3, cor: Color, rot_y: float = 0.0) -> StaticBody3D:
	var bm := BoxMesh.new()
	bm.size = tam
	var bs := BoxShape3D.new()
	bs.size = tam
	return _solido(bm, bs, cor, pos, rot_y)

func _casa(pos: Vector3, rot_y: float, parede: Color, telhado: Color) -> void:
	var casa := _caixa(Vector3(5, 3.6, 4.5), pos + Vector3(0, 1.8, 0), parede, rot_y)
	var pm := PrismMesh.new()
	pm.size = Vector3(5.8, 2.2, 5.3)
	var teto := MeshInstance3D.new()
	teto.mesh = pm
	teto.material_override = Toon.material(telhado, 0.04)
	teto.position = Vector3(0, 2.93, 0)
	teto.rotation.y = PI / 2.0
	casa.add_child(teto)
	var porta := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(1.1, 1.9, 0.1)
	porta.mesh = bm
	porta.material_override = Toon.material(Color(0.45, 0.29, 0.2), 0.02)
	porta.position = Vector3(0, -0.85, -2.28)
	casa.add_child(porta)
	for x in [-1.6, 1.6]:
		var jan := MeshInstance3D.new()
		var jm := BoxMesh.new()
		jm.size = Vector3(0.8, 0.8, 0.1)
		jan.mesh = jm
		jan.material_override = Toon.material(Color(1.0, 0.9, 0.6), 0.02)
		jan.position = Vector3(x, 0.3, -2.28)
		casa.add_child(jan)

func _arvore(pos: Vector3, escala: float) -> void:
	var tronco := CylinderMesh.new()
	tronco.top_radius = 0.22 * escala
	tronco.bottom_radius = 0.32 * escala
	tronco.height = 2.2 * escala
	var cs := CylinderShape3D.new()
	cs.radius = 0.3 * escala
	cs.height = 2.2 * escala
	var arv := _solido(tronco, cs, Color(0.5, 0.33, 0.22), pos + Vector3(0, 1.1 * escala, 0))
	var tons := [Color(0.33, 0.62, 0.32), Color(0.4, 0.7, 0.36), Color(0.3, 0.56, 0.3)]
	var offs := [Vector3(0, 1.6, 0), Vector3(0.6, 1.2, 0.3), Vector3(-0.5, 1.3, -0.3)]
	for i in range(3):
		var copa := MeshInstance3D.new()
		var sm := SphereMesh.new()
		sm.radius = (1.15 - i * 0.2) * escala
		sm.height = sm.radius * 2.0
		copa.mesh = sm
		copa.material_override = Toon.material(tons[i], 0.04, Color(0.4, 0.5, 0.72))
		copa.position = offs[i] * escala
		arv.add_child(copa)

func _cenario() -> void:
	# casas em volta da praça
	var paredes := [Color(0.96, 0.89, 0.78), Color(0.93, 0.92, 0.86), Color(0.97, 0.86, 0.74), Color(0.9, 0.86, 0.8)]
	var telhados := [Color(0.8, 0.36, 0.28), Color(0.32, 0.43, 0.68), Color(0.75, 0.45, 0.24), Color(0.47, 0.28, 0.36)]
	for i in range(8):
		var ang := TAU * i / 8.0 + 0.2
		if i == 2:
			continue  # saída da praça
		var p := Vector3(cos(ang), 0, sin(ang)) * 17.0
		_casa(p, -ang - PI / 2.0, paredes[i % 4], telhados[i % 4])
	# fonte no centro
	var base := CylinderMesh.new()
	base.top_radius = 2.2
	base.bottom_radius = 2.4
	base.height = 0.7
	var bs := CylinderShape3D.new()
	bs.radius = 2.4
	bs.height = 0.7
	_solido(base, bs, Color(0.78, 0.76, 0.74), Vector3(0, 0.35, 0))
	var agua := MeshInstance3D.new()
	var am := CylinderMesh.new()
	am.top_radius = 1.95
	am.bottom_radius = 1.95
	am.height = 0.05
	agua.mesh = am
	agua.material_override = Toon.material(Color(0.45, 0.75, 0.95), 0.0)
	agua.position.y = 0.66
	add_child(agua)
	var coluna := CylinderMesh.new()
	coluna.top_radius = 0.3
	coluna.bottom_radius = 0.4
	coluna.height = 1.6
	var cs := CylinderShape3D.new()
	cs.radius = 0.4
	cs.height = 1.6
	_solido(coluna, cs, Color(0.82, 0.8, 0.78), Vector3(0, 1.1, 0))
	# caixotes e plataformas pra testar pulo
	_caixa(Vector3(1.2, 1.0, 1.2), Vector3(5, 0.5, -4), Color(0.72, 0.52, 0.32))
	_caixa(Vector3(1.2, 1.0, 1.2), Vector3(6.3, 0.5, -4), Color(0.7, 0.5, 0.3))
	_caixa(Vector3(1.2, 2.0, 1.2), Vector3(6.3, 1.0, -5.3), Color(0.68, 0.48, 0.3))
	for i in range(7):
		_caixa(Vector3(2.5, 0.3 * (i + 1), 0.8), Vector3(-6, 0.15 * (i + 1), -3 + i * 0.8), Color(0.75, 0.73, 0.7))
	# árvores fora da praça
	var rng := RandomNumberGenerator.new()
	rng.seed = 42
	for i in range(60):
		var ang := rng.randf() * TAU
		var dist := rng.randf_range(26.0, 90.0)
		_arvore(Vector3(cos(ang) * dist, 0, sin(ang) * dist), rng.randf_range(0.8, 1.6))
	# pedras
	for i in range(20):
		var ang := rng.randf() * TAU
		var dist := rng.randf_range(22.0, 70.0)
		var r := rng.randf_range(0.4, 1.2)
		var sm := SphereMesh.new()
		sm.radius = r
		sm.height = r * 1.4
		var ss := SphereShape3D.new()
		ss.radius = r * 0.7
		_solido(sm, ss, Color(0.66, 0.66, 0.7), Vector3(cos(ang) * dist, r * 0.35, sin(ang) * dist), 0.0, 0.03)

func _hud() -> void:
	var camada := CanvasLayer.new()
	add_child(camada)
	var ajuda := Label.new()
	ajuda.text = "HERÓI POR SORTEIO — Etapa 1 (teste da base)\nAndar: WASD / analógico esquerdo   ·   Correr: Shift / RB\nPular: Espaço / A (Xbox) ou X (PS)   ·   Câmera: mouse / analógico direito\nEsc: soltar o mouse"
	ajuda.position = Vector2(20, 16)
	ajuda.add_theme_font_size_override("font_size", 18)
	ajuda.add_theme_color_override("font_color", Color.WHITE)
	ajuda.add_theme_color_override("font_outline_color", Color(0.1, 0.07, 0.15))
	ajuda.add_theme_constant_override("outline_size", 6)
	camada.add_child(ajuda)
	_fps = Label.new()
	_fps.position = Vector2(20, 130)
	_fps.add_theme_font_size_override("font_size", 16)
	_fps.add_theme_color_override("font_color", Color(1, 1, 0.7))
	_fps.add_theme_color_override("font_outline_color", Color(0.1, 0.07, 0.15))
	_fps.add_theme_constant_override("outline_size", 5)
	camada.add_child(_fps)

func _process(_delta: float) -> void:
	if _fps:
		_fps.text = "FPS: %d" % Engine.get_frames_per_second()
