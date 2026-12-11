extends CharacterBody3D
## Inimigos do Prólogo: "javali" (javali de pedra, faz investida em linha reta)
## e "lobo" (rápido, morde de perto).

const Toon = preload("res://scripts/toon.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const Modelos = preload("res://scripts/modelos.gd")

signal morreu
signal atordoado

var tipo := "javali"
var vida := 30.0
var vida_max := 30.0
var morto := false
var estado := "perseguir"   # perseguir / preparar / investida / recuperar / atordoado / recuo
var _t := 0.0
var _dir_investida := Vector3.ZERO
var _cd_mordida := 0.0
var _corpo: Node3D
var _barra: MeshInstance3D
var _barra_cheia: MeshInstance3D
var _estrelas: Node3D
var _tempo := 0.0
var gravidade := 22.0

func _ready() -> void:
	add_to_group("inimigo")
	add_to_group("atingivel")
	collision_layer = 4
	collision_mask = 1
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	if tipo == "javali":
		vida_max = 30.0
		bs.size = Vector3(0.9, 0.9, 1.4)
	else:
		vida_max = 18.0
		bs.size = Vector3(0.6, 0.8, 1.2)
	vida = vida_max
	col.shape = bs
	col.position.y = bs.size.y / 2.0
	add_child(col)
	_corpo = Node3D.new()
	add_child(_corpo)
	var modelo := Modelos.instanciar(tipo, 0.015)
	if modelo:
		_corpo.add_child(modelo)
	elif tipo == "javali":
		_montar_javali()
	else:
		_montar_lobo()
	_montar_barra()
	_estrelas = Node3D.new()
	_estrelas.position = Vector3(0, 1.3, 0)
	_estrelas.visible = false
	add_child(_estrelas)
	for i in range(4):
		var l := Label3D.new()
		l.text = "*"
		l.font_size = 120
		l.pixel_size = 0.006
		l.modulate = Color(1, 0.9, 0.3)
		l.outline_size = 16
		l.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		var a := TAU * i / 4.0
		l.position = Vector3(cos(a) * 0.5, 0, sin(a) * 0.5)
		_estrelas.add_child(l)

func _parte(mesh: Mesh, cor: Color, pos: Vector3) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, 0.015)
	mi.position = pos
	_corpo.add_child(mi)
	return mi

func _esfera(r: float, cor: Color, pos: Vector3) -> MeshInstance3D:
	var s := SphereMesh.new()
	s.radius = r
	s.height = r * 2.0
	return _parte(s, cor, pos)

func _montar_javali() -> void:
	var pedra := Color(0.55, 0.53, 0.52)
	var b := _esfera(0.5, pedra, Vector3(0, 0.62, 0.1))
	b.scale = Vector3(0.95, 0.85, 1.4)
	for p in [Vector3(-0.25, 0.95, -0.1), Vector3(0.2, 1.0, 0.25), Vector3(0, 1.02, 0.6), Vector3(0.3, 0.85, -0.3), Vector3(-0.32, 0.85, 0.45)]:
		var bm := BoxMesh.new()
		bm.size = Vector3(0.3, 0.2, 0.3)
		var placa := _parte(bm, Color(0.68, 0.66, 0.64), p)
		placa.rotation = Vector3(randf() * 0.6, randf() * TAU, randf() * 0.6)
	var cabeca := _esfera(0.34, pedra, Vector3(0, 0.6, -0.65))
	cabeca.scale = Vector3(1.0, 0.9, 1.1)
	for lado in [-1.0, 1.0]:
		var presa := CylinderMesh.new()
		presa.top_radius = 0.0
		presa.bottom_radius = 0.05
		presa.height = 0.25
		var p2 := _parte(presa, Color(1, 0.98, 0.9), Vector3(0.14 * lado, 0.5, -0.95))
		p2.rotation.x = -1.2
		_esfera(0.05, Color(0.9, 0.15, 0.15), Vector3(0.15 * lado, 0.72, -0.9))
		for z in [-0.35, 0.45]:
			var perna := CylinderMesh.new()
			perna.top_radius = 0.09
			perna.bottom_radius = 0.09
			perna.height = 0.35
			_parte(perna, Color(0.42, 0.4, 0.4), Vector3(0.25 * lado, 0.17, z))

func _montar_lobo() -> void:
	var pelo := Color(0.5, 0.55, 0.66)
	var b := _esfera(0.36, pelo, Vector3(0, 0.62, 0.1))
	b.scale = Vector3(0.85, 0.85, 1.6)
	var cabeca := _esfera(0.26, pelo, Vector3(0, 0.82, -0.55))
	cabeca.scale = Vector3(1.0, 0.95, 1.1)
	var focinho := _esfera(0.13, Color(0.42, 0.46, 0.56), Vector3(0, 0.75, -0.8))
	focinho.scale = Vector3(1, 0.8, 1.4)
	for lado in [-1.0, 1.0]:
		var orelha := CylinderMesh.new()
		orelha.top_radius = 0.0
		orelha.bottom_radius = 0.09
		orelha.height = 0.22
		_parte(orelha, pelo, Vector3(0.13 * lado, 1.08, -0.5))
		_esfera(0.04, Color(1, 0.85, 0.2), Vector3(0.1 * lado, 0.88, -0.75))
		for z in [-0.3, 0.45]:
			var perna := CylinderMesh.new()
			perna.top_radius = 0.06
			perna.bottom_radius = 0.06
			perna.height = 0.45
			_parte(perna, Color(0.4, 0.44, 0.54), Vector3(0.18 * lado, 0.22, z))
	var rabo := _esfera(0.1, pelo, Vector3(0, 0.75, 0.75))
	rabo.scale = Vector3(1, 1, 2.5)
	rabo.rotation.x = 0.6

func _montar_barra() -> void:
	var fundo := QuadMesh.new()
	fundo.size = Vector2(1.0, 0.12)
	_barra = MeshInstance3D.new()
	_barra.mesh = fundo
	var mf := StandardMaterial3D.new()
	mf.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mf.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mf.albedo_color = Color(0.1, 0.05, 0.1)
	mf.no_depth_test = true
	mf.render_priority = 1
	_barra.material_override = mf
	_barra.position = Vector3(0, 1.55, 0)
	add_child(_barra)
	var cheia := QuadMesh.new()
	cheia.size = Vector2(0.94, 0.08)
	_barra_cheia = MeshInstance3D.new()
	_barra_cheia.mesh = cheia
	var mc := StandardMaterial3D.new()
	mc.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mc.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mc.albedo_color = Color(0.95, 0.3, 0.3)
	mc.no_depth_test = true
	mc.render_priority = 2
	_barra_cheia.material_override = mc
	_barra_cheia.position = Vector3(0, 1.55, 0)
	add_child(_barra_cheia)
	_barra.visible = false
	_barra_cheia.visible = false

func _alvo() -> Node3D:
	var isca: Node3D = Jogo.isca
	if isca != null and is_instance_valid(isca) and isca.global_position.distance_to(global_position) < 25.0:
		return isca
	var j: Node3D = Jogo.jogador
	if j != null and not bool(j.get("morto")):
		return j
	return Jogo.tanque

func _physics_process(delta: float) -> void:
	_tempo += delta
	if not is_on_floor():
		velocity.y -= gravidade * delta
	else:
		velocity.y = -0.5
	if morto:
		return
	if not Jogo.pode_controlar():
		velocity.x = 0.0
		velocity.z = 0.0
		move_and_slide()
		return
	var alvo := _alvo()
	if alvo == null:
		return
	_t += delta
	_cd_mordida -= delta
	var d := alvo.global_position - global_position
	d.y = 0.0
	var dist := d.length()
	var dirn := d.normalized() if dist > 0.01 else Vector3.FORWARD
	if tipo == "javali":
		_ia_javali(delta, alvo, dist, dirn)
	else:
		_ia_lobo(delta, alvo, dist, dirn)
	move_and_slide()
	_estrelas.visible = estado == "atordoado"
	if _estrelas.visible:
		_estrelas.rotation.y += delta * 4.0

func _virar(dirn: Vector3, delta: float, rapidez: float = 10.0) -> void:
	rotation.y = lerp_angle(rotation.y, atan2(-dirn.x, -dirn.z), clampf(delta * rapidez, 0.0, 1.0))

## Empurrado por um golpe: desliza para trás e perde o ritmo por um instante.
func _recuo(delta: float) -> bool:
	if estado != "recuo":
		return false
	velocity.x = move_toward(velocity.x, 0.0, 26.0 * delta)
	velocity.z = move_toward(velocity.z, 0.0, 26.0 * delta)
	if _t > _tempo_recuo:
		estado = "perseguir"
		_t = 0.0
	return true

func _ia_javali(delta: float, alvo: Node3D, dist: float, dirn: Vector3) -> void:
	_corpo.position.x = 0.0
	if _recuo(delta):
		return
	match estado:
		"perseguir":
			_virar(dirn, delta)
			velocity.x = dirn.x * 2.8
			velocity.z = dirn.z * 2.8
			_corpo.position.y = abs(sin(_tempo * 10.0)) * 0.05
			if _t > 1.6 and dist < 11.0 and dist > 2.5:
				estado = "preparar"
				_t = 0.0
		"preparar":
			velocity.x = 0.0
			velocity.z = 0.0
			_virar(dirn, delta, 6.0)
			_corpo.position.x = sin(_tempo * 60.0) * 0.05
			_dir_investida = dirn
			if _t > 0.9:
				estado = "investida"
				_t = 0.0
		"investida":
			velocity.x = _dir_investida.x * 15.0
			velocity.z = _dir_investida.z * 15.0
			_corpo.position.y = abs(sin(_tempo * 20.0)) * 0.08
			if dist < 1.5:
				if alvo.has_method("receber_dano"):
					alvo.call("receber_dano", 12.0, self)
				estado = "recuperar"
				_t = 0.0
			elif is_on_wall() and _t > 0.08:
				estado = "atordoado"
				_t = 0.0
				Efeitos.numero(get_parent(), global_position + Vector3(0, 1.6, 0), "ATORDOADO!", Color(1, 0.9, 0.3), 56)
				atordoado.emit()
			elif _t > 1.3:
				estado = "recuperar"
				_t = 0.0
		"recuperar":
			velocity.x = move_toward(velocity.x, 0.0, 30.0 * delta)
			velocity.z = move_toward(velocity.z, 0.0, 30.0 * delta)
			if _t > 1.0:
				estado = "perseguir"
				_t = 0.0
		"atordoado":
			velocity.x = 0.0
			velocity.z = 0.0
			if _t > 3.5:
				estado = "perseguir"
				_t = 0.0

func _ia_lobo(delta: float, alvo: Node3D, dist: float, dirn: Vector3) -> void:
	if _recuo(delta):
		return
	_virar(dirn, delta, 12.0)
	if dist > 1.5:
		velocity.x = dirn.x * 6.2
		velocity.z = dirn.z * 6.2
		_corpo.position.y = abs(sin(_tempo * 14.0)) * 0.08
	else:
		velocity.x = 0.0
		velocity.z = 0.0
		if _cd_mordida <= 0.0:
			_cd_mordida = 1.2
			_corpo.position.z = -0.3
			var tw := create_tween()
			tw.tween_property(_corpo, "position:z", 0.0, 0.25)
			if alvo.has_method("receber_dano"):
				alvo.call("receber_dano", 6.0, self)

var _tempo_recuo := 0.25
var _overlay_branco: StandardMaterial3D = null

## empurrao: velocidade do coice. pesado: golpe forte (quebra a investida do javali).
func receber_dano(qtd: float, critico: bool = false, empurrao: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
	if morto:
		return
	if estado == "atordoado":
		qtd *= 2.0
	vida -= qtd
	_piscar_branco()
	if empurrao.length() > 0.01 and estado != "atordoado":
		# o javali em investida só para com golpe pesado, e aí fica tonto
		if estado == "investida" and tipo == "javali":
			if pesado:
				estado = "atordoado"
				_t = 0.0
				velocity.x = empurrao.x
				velocity.z = empurrao.z
				Efeitos.numero(get_parent(), global_position + Vector3(0, 1.6, 0), "ATORDOADO!", Color(1, 0.9, 0.3), 56)
				atordoado.emit()
		else:
			estado = "recuo"
			_t = 0.0
			_tempo_recuo = 0.45 if pesado else 0.22
			velocity.x = empurrao.x
			velocity.z = empurrao.z
			velocity.y = 3.5 if pesado else 1.2
	var texto := str(int(qtd))
	if critico:
		texto = "CRÍTICO! " + texto
	Efeitos.numero(get_parent(), global_position + Vector3(0, 1.4, 0), texto, Color(1, 0.95, 0.5) if critico else Color(1, 1, 1), 72 if critico else 56)
	_corpo.scale = Vector3(1.2, 0.85, 1.2)
	var tw := create_tween()
	tw.tween_property(_corpo, "scale", Vector3.ONE, 0.18)
	_barra.visible = true
	_barra_cheia.visible = true
	var r := clampf(vida / vida_max, 0.0, 1.0)
	_barra_cheia.scale = Vector3(max(r, 0.01), 1, 1)
	if vida <= 0.0:
		_morrer()

## Pisca branco por um instante (todo o corpo), dá a sensação de acerto.
func _piscar_branco() -> void:
	if _overlay_branco == null:
		_overlay_branco = StandardMaterial3D.new()
		_overlay_branco.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_overlay_branco.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_overlay_branco.albedo_color = Color(1, 1, 1, 0.85)
	var malhas := _corpo.find_children("*", "MeshInstance3D", true, false)
	for m in malhas:
		(m as MeshInstance3D).material_overlay = _overlay_branco
	get_tree().create_timer(0.07, false, false, true).timeout.connect(func():
		for m in malhas:
			if is_instance_valid(m):
				(m as MeshInstance3D).material_overlay = null)

func _morrer() -> void:
	morto = true
	remove_from_group("inimigo")
	remove_from_group("atingivel")
	collision_layer = 0
	_barra.visible = false
	_barra_cheia.visible = false
	_estrelas.visible = false
	morreu.emit()
	var tw := create_tween()
	tw.tween_property(_corpo, "rotation:z", PI / 2.0, 0.3)
	tw.tween_interval(0.6)
	tw.tween_property(_corpo, "scale", Vector3.ONE * 0.01, 0.3)
	tw.tween_callback(queue_free)
