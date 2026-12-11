extends CharacterBody3D
## Dario: movimento em 3ª pessoa, câmera livre (mouse ou analógico direito).

const ModeloChibi = preload("res://scripts/modelo_chibi.gd")
const Efeitos = preload("res://scripts/efeitos.gd")

signal caiu

var velocidade := 5.0
var velocidade_correr := 8.5
var forca_pulo := 7.2
var mult_queda := 1.35
const ALTURA_DEGRAU := 0.45
var sens_mouse := 0.0025
var sens_controle := 2.8
var gravidade: float = ProjectSettings.get_setting("physics/3d/default_gravity") * 2.3

var modelo: ModeloChibi
var camera: Camera3D
var _pivo: Node3D
var _braco: SpringArm3D
var _yaw := 0.0
var _pitch := -0.3
var _inicio := Vector3.ZERO
var _tempo_coyote := 0.0
var _ignorar_mouse := 3

var _alvo_interacao: Node = null

# combate
var vida_max := 100.0
var vida := 100.0
var morto := false
var chance_critico := 0.2   # sorte do Dario
var chance_esquivar := 0.12 # às vezes o inimigo erra "do nada"
var _invulneravel := 0.0
var _cd_ataque := 0.0
var _esquiva := 0.0
var _dir_esquiva := Vector3.ZERO
var _tremor := 0.0

func _ready() -> void:
	_inicio = global_position
	Jogo.jogador = self
	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.32
	cap.height = 1.45
	col.shape = cap
	col.position.y = 0.725
	add_child(col)
	floor_snap_length = 0.35

	modelo = ModeloChibi.new()
	modelo.cachecol = true
	modelo.arma = "espada"
	modelo.personagem = "dario"
	add_child(modelo)

	_pivo = Node3D.new()
	_pivo.top_level = true
	add_child(_pivo)
	_braco = SpringArm3D.new()
	_braco.spring_length = 5.0
	_braco.margin = 0.2
	_braco.add_excluded_object(get_rid())
	_pivo.add_child(_braco)
	camera = Camera3D.new()
	camera.fov = 62.0
	_braco.add_child(camera)
	camera.current = true
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		if _ignorar_mouse > 0:
			_ignorar_mouse -= 1
			return
		var mm := event as InputEventMouseMotion
		_yaw -= mm.relative.x * sens_mouse
		_pitch -= mm.relative.y * sens_mouse
	elif event is InputEventMouseButton and (event as InputEventMouseButton).pressed:
		if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			_ignorar_mouse = 3
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	elif event.is_action_pressed("pausar"):
		if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		else:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _physics_process(delta: float) -> void:
	# câmera
	_yaw -= Input.get_axis("camera_esquerda", "camera_direita") * sens_controle * delta
	_pitch -= Input.get_axis("camera_cima", "camera_baixo") * sens_controle * delta
	_pitch = clamp(_pitch, -1.25, 0.35)

	# gravidade e pulo (com uma folguinha depois de sair da beirada)
	if is_on_floor():
		_tempo_coyote = 0.12
	else:
		_tempo_coyote -= delta
		var g := gravidade * (mult_queda if velocity.y < 0.0 else 1.0)
		velocity.y -= g * delta
	_invulneravel -= delta
	_cd_ataque -= delta
	var pode := Jogo.pode_controlar() and not morto
	if pode and Input.is_action_just_pressed("atacar") and _cd_ataque <= 0.0:
		_atacar()
	if pode and Input.is_action_just_pressed("esquivar") and _esquiva <= 0.0 and is_on_floor():
		_esquivar()
	if pode and Input.is_action_just_pressed("pular") and _tempo_coyote > 0.0:
		velocity.y = forca_pulo
		_tempo_coyote = 0.0

	# movimento relativo à câmera
	var entrada := Input.get_vector("mover_esquerda", "mover_direita", "mover_frente", "mover_tras") if pode else Vector2.ZERO
	var dir := Basis(Vector3.UP, _yaw) * Vector3(entrada.x, 0.0, entrada.y)
	var alvo := velocidade_correr if Input.is_action_pressed("correr") else velocidade
	var acel := 40.0 if is_on_floor() else 12.0
	velocity.x = move_toward(velocity.x, dir.x * alvo, acel * delta)
	velocity.z = move_toward(velocity.z, dir.z * alvo, acel * delta)
	if _esquiva > 0.0:
		_esquiva -= delta
		velocity.x = _dir_esquiva.x * 16.0
		velocity.z = _dir_esquiva.z * 16.0
	if dir.length() > 0.05 and _esquiva <= 0.0:
		modelo.rotation.y = lerp_angle(modelo.rotation.y, atan2(-dir.x, -dir.z), 12.0 * delta)
	_subir_degrau(dir)
	move_and_slide()

	if global_position.y < -30.0:
		global_position = _inicio
		velocity = Vector3.ZERO

	modelo.andando = clamp(Vector2(velocity.x, velocity.z).length() / velocidade_correr, 0.0, 1.0)
	modelo.no_ar = not is_on_floor()

func _process(delta: float) -> void:
	_verificar_interacao()
	_pivo.global_position = global_position + Vector3(0, 1.3, 0)
	_pivo.rotation = Vector3(0, _yaw, 0)
	_braco.rotation = Vector3(_pitch, 0, 0)
	if _tremor > 0.0:
		_tremor -= delta
		camera.h_offset = randf_range(-1.0, 1.0) * _tremor * 0.6
		camera.v_offset = randf_range(-1.0, 1.0) * _tremor * 0.6
	else:
		camera.h_offset = 0.0
		camera.v_offset = 0.0

## Sobe degraus baixos andando, sem precisar pular.
var debug_degrau := false
func _subir_degrau(dir: Vector3) -> void:
	if not is_on_floor() or velocity.y > 0.5 or dir.length() < 0.1:
		return
	var passo := Vector3(dir.x, 0.0, dir.z).normalized() * 0.2
	var t := global_transform
	if not test_move(t, passo):
		return
	var subir := Vector3(0.0, ALTURA_DEGRAU, 0.0)
	if test_move(t, subir):
		if debug_degrau: print("degrau: bloqueado em cima")
		return
	t.origin += subir
	if test_move(t, passo):
		if debug_degrau: print("degrau: alto demais")
		return
	t.origin += passo
	var colisao := KinematicCollision3D.new()
	if not test_move(t, -subir, colisao):
		if debug_degrau: print("degrau: sem chao")
		return
	var altura := ALTURA_DEGRAU + colisao.get_travel().y
	if debug_degrau: print("degrau: altura ", altura)
	if altura > 0.02:
		global_position.y += altura + 0.01

## Procura alguém por perto pra conversar e mostra o aviso [E].
func _verificar_interacao() -> void:
	if not Jogo.pode_controlar():
		Jogo.prompt("")
		_alvo_interacao = null
		return
	var melhor: Node = null
	var melhor_dist := INF
	for n in get_tree().get_nodes_in_group("interagivel"):
		var n3 := n as Node3D
		if n3 == null:
			continue
		var dist := n3.global_position.distance_to(global_position)
		if dist < float(n.get("raio")) and dist < melhor_dist:
			melhor = n
			melhor_dist = dist
	_alvo_interacao = melhor
	Jogo.prompt(melhor.texto_prompt() if melhor else "")
	if melhor and Input.is_action_just_pressed("interagir"):
		Jogo.prompt("")
		melhor.interagir()

## Move o jogador na hora (portas, cenas). yaw = pra onde ele olha.
func teleportar(pos: Vector3, yaw: float) -> void:
	global_position = pos
	velocity = Vector3.ZERO
	_yaw = yaw
	_pitch = -0.3
	modelo.rotation.y = yaw
	_inicio = pos

func tremer(forca: float) -> void:
	_tremor = max(_tremor, forca)

func frente() -> Vector3:
	return Basis(Vector3.UP, modelo.rotation.y) * Vector3(0, 0, -1)

func _atacar() -> void:
	_cd_ataque = 0.4
	# mira automática: vira pro inimigo mais perto
	var perto: Node3D = null
	var melhor := 3.5
	for e in get_tree().get_nodes_in_group("inimigo"):
		var e3 := e as Node3D
		var dd := e3.global_position.distance_to(global_position)
		if dd < melhor:
			melhor = dd
			perto = e3
	if perto:
		var v := perto.global_position - global_position
		modelo.rotation.y = atan2(-v.x, -v.z)
	modelo.golpe()
	var f := frente()
	for e in get_tree().get_nodes_in_group("inimigo"):
		var e3 := e as Node3D
		var d := e3.global_position - global_position
		d.y = 0.0
		if d.length() < 2.5 and f.dot(d.normalized()) > 0.15:
			var critico := randf() < chance_critico
			e3.call("receber_dano", 20.0 if critico else 10.0, critico)
			if critico:
				tremer(0.15)

func _esquivar() -> void:
	_esquiva = 0.22
	_invulneravel = 0.35
	var entrada := Input.get_vector("mover_esquerda", "mover_direita", "mover_frente", "mover_tras")
	if entrada.length() > 0.1:
		_dir_esquiva = (Basis(Vector3.UP, _yaw) * Vector3(entrada.x, 0, entrada.y)).normalized()
	else:
		_dir_esquiva = -frente()

func receber_dano(qtd: float, origem: Node3D = null) -> void:
	if morto or _invulneravel > 0.0:
		return
	if randf() < chance_esquivar:
		Efeitos.numero(get_parent(), global_position + Vector3(0, 1.8, 0), "ERROU!", Color(0.6, 1.0, 0.7), 56)
		_invulneravel = 0.3
		return
	vida = max(vida - qtd, 0.0)
	_invulneravel = 0.6
	tremer(0.25)
	Efeitos.numero(get_parent(), global_position + Vector3(0, 1.8, 0), "-" + str(int(qtd)), Color(1, 0.4, 0.4), 60)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))
	if origem:
		var empurra := global_position - origem.global_position
		empurra.y = 0.0
		velocity += empurra.normalized() * 6.0 + Vector3(0, 3.0, 0)
	if vida <= 0.0:
		morto = true
		modelo.deitado = true
		caiu.emit()

func curar(qtd: float) -> void:
	vida = min(vida + qtd, vida_max)
	Efeitos.cura(get_parent(), global_position)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))

func reviver() -> void:
	morto = false
	modelo.deitado = false
	vida = vida_max
	_invulneravel = 2.0
	Efeitos.cura(get_parent(), global_position)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))
