extends StaticBody3D
## Boneco de treino da praça: poste de madeira com corpo de palha.
## Não ataca e não morre. Balança quando apanha e mostra o dano de cada golpe e da sequência.

const Toon = preload("res://scripts/toon.gd")
const Efeitos = preload("res://scripts/efeitos.gd")

var morto := false   # nunca morre; o campo existe porque o jogo pergunta isso aos alvos
var vida := 1.0
var vida_max := 1.0

var _corpo: Node3D
var _inclinacao := Vector2.ZERO   # balanço (x, z) em radianos
var _vel_incl := Vector2.ZERO
var _sequencia := 0.0
var _acertos := 0
var _t_sequencia := 0.0
var _placa: Label3D
var _overlay: StandardMaterial3D

func _ready() -> void:
	add_to_group("atingivel")
	add_to_group("boneco")
	collision_layer = 4
	collision_mask = 0
	var col := CollisionShape3D.new()
	var cap := CylinderShape3D.new()
	cap.radius = 0.35
	cap.height = 1.8
	col.shape = cap
	col.position.y = 0.9
	add_child(col)

	# base fixa
	var base := CylinderMesh.new()
	base.top_radius = 0.42
	base.bottom_radius = 0.48
	base.height = 0.14
	_peca(base, Color(0.45, 0.32, 0.2), Vector3(0, 0.07, 0), self)

	# parte que balança (pivô no pé)
	_corpo = Node3D.new()
	add_child(_corpo)
	var poste := CylinderMesh.new()
	poste.top_radius = 0.06
	poste.bottom_radius = 0.07
	poste.height = 1.9
	_peca(poste, Color(0.55, 0.38, 0.22), Vector3(0, 0.95, 0), _corpo)
	var palha := CylinderMesh.new()
	palha.top_radius = 0.26
	palha.bottom_radius = 0.3
	palha.height = 0.75
	_peca(palha, Color(0.88, 0.76, 0.45), Vector3(0, 1.15, 0), _corpo)
	for y in [0.88, 1.42]:
		var corda := CylinderMesh.new()
		corda.top_radius = 0.31
		corda.bottom_radius = 0.31
		corda.height = 0.05
		_peca(corda, Color(0.62, 0.45, 0.28), Vector3(0, y, 0), _corpo)
	var braco := CylinderMesh.new()
	braco.top_radius = 0.05
	braco.bottom_radius = 0.05
	braco.height = 1.2
	var b := _peca(braco, Color(0.55, 0.38, 0.22), Vector3(0, 1.32, 0), _corpo)
	b.rotation.z = PI / 2.0
	var cabeca := SphereMesh.new()
	cabeca.radius = 0.2
	cabeca.height = 0.4
	_peca(cabeca, Color(0.9, 0.8, 0.55), Vector3(0, 1.75, 0), _corpo)
	# rostinho desenhado no saco de palha
	var rosto := Label3D.new()
	rosto.text = "x_x"
	rosto.font_size = 48
	rosto.pixel_size = 0.005
	rosto.modulate = Color(0.25, 0.15, 0.1)
	rosto.outline_size = 0
	rosto.position = Vector3(0, 1.76, -0.205)
	rosto.rotation.y = PI
	_corpo.add_child(rosto)

	_placa = Label3D.new()
	_placa.font_size = 44
	_placa.pixel_size = 0.006
	_placa.modulate = Color(1, 0.92, 0.6)
	_placa.outline_modulate = Color(0.12, 0.06, 0.12)
	_placa.outline_size = 12
	_placa.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_placa.position = Vector3(0, 2.45, 0)
	_placa.visible = false
	add_child(_placa)

func _peca(mesh: Mesh, cor: Color, pos: Vector3, pai: Node3D) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, 0.015)
	mi.position = pos
	pai.add_child(mi)
	return mi

func receber_dano(qtd: float, critico: bool = false, empurrao: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
	var texto := str(int(qtd))
	if critico:
		texto = "CRÍTICO! " + texto
	Efeitos.numero(get_parent(), global_position + Vector3(0, 2.0, 0), texto, Color(1, 0.95, 0.5) if critico else Color(1, 1, 1), 72 if critico else 56)
	# balança para longe do golpe
	var dir := Vector2(empurrao.x, empurrao.z)
	if dir.length() < 0.01:
		dir = Vector2(randf_range(-1, 1), randf_range(-1, 1))
	var forca := 0.35 if pesado else 0.16
	_vel_incl += dir.normalized() * forca * 14.0
	_sequencia += qtd
	_acertos += 1
	_t_sequencia = 2.2
	_placa.visible = true
	_placa.text = "Sequência: %d golpes  •  %d de dano" % [_acertos, int(_sequencia)]
	_piscar()

func _piscar() -> void:
	if _overlay == null:
		_overlay = StandardMaterial3D.new()
		_overlay.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_overlay.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_overlay.albedo_color = Color(1, 1, 1, 0.8)
	var malhas := _corpo.find_children("*", "MeshInstance3D", true, false)
	for m in malhas:
		(m as MeshInstance3D).material_overlay = _overlay
	get_tree().create_timer(0.07, false, false, true).timeout.connect(func():
		for m in malhas:
			if is_instance_valid(m):
				(m as MeshInstance3D).material_overlay = null)

func _physics_process(delta: float) -> void:
	# mola amortecida: o boneco volta a ficar em pé
	var forca := -_inclinacao * 90.0 - _vel_incl * 7.0
	_vel_incl += forca * delta
	_inclinacao += _vel_incl * delta
	_inclinacao = _inclinacao.limit_length(0.9)
	_corpo.rotation = Vector3(_inclinacao.y, 0.0, -_inclinacao.x)
	if _t_sequencia > 0.0:
		_t_sequencia -= delta
		if _t_sequencia <= 0.0:
			_sequencia = 0.0
			_acertos = 0
			var tw := _placa.create_tween()
			tw.tween_property(_placa, "modulate:a", 0.0, 0.4)
			tw.tween_callback(func():
				_placa.visible = false
				_placa.modulate.a = 1.0)
