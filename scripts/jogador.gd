extends CharacterBody3D
## Dario: movimento em 3ª pessoa, câmera livre (mouse ou analógico direito) e combate de espada.
##
## Combate:
##   clique / X ............ sequência de 3 golpes (A, B, C)
##   segurar o clique ...... carrega o golpe pesado (solta para bater; quanto mais carrega, mais forte)
##   atacar correndo ....... estocada (avança cortando)
##   botão direito / B ..... rolamento (invulnerável no começo). Rolar na hora certa = esquiva perfeita
##   Tab / meio do mouse / R3  trava a câmera num inimigo (mexer o mouse/analógico troca de alvo)

const ModeloChibi = preload("res://scripts/modelo_chibi.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const Rastro = preload("res://scripts/rastro.gd")

signal caiu

var velocidade := 5.0
var velocidade_correr := 8.5
var forca_pulo := 7.2
var mult_queda := 1.35
const ALTURA_DEGRAU := 0.45
var sens_mouse := 0.0025
var sens_controle := 2.8
var gravidade: float = ProjectSettings.get_setting("physics/3d/default_gravity") * 2.3
const FOV := 62.0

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

# ------------------------------------------------------------------ combate
var vida_max := 100.0
var vida := 100.0
var morto := false
var chance_critico := 0.2   # sorte do Dario
var chance_esquivar := 0.12 # às vezes o inimigo erra "do nada"
var _invulneravel := 0.0
var _tremor := 0.0
var _fov_kick := 0.0

## Dados de cada golpe. Tempos em segundos da animação (o jogo divide por "vel").
## impacto: quando a lâmina acerta | fim: até onde a animação do golpe vai | cone: -1 = em volta toda, 1 = só bem na frente
const GOLPES := {
	"leve_a": {"anim": "leve_a", "rec": "leve_a_rec", "fim": 0.37, "impacto": 0.20, "vel": 1.15, "dano": 10.0,
		"alcance": 2.5, "cone": 0.0, "empurrao": 3.0, "avanco": 4.5, "hitstop": 0.045, "tremor": 0.06, "prox": "leve_b"},
	"leve_b": {"anim": "leve_b", "rec": "leve_b_rec", "fim": 0.43, "impacto": 0.25, "vel": 1.15, "dano": 12.0,
		"alcance": 2.5, "cone": 0.0, "empurrao": 3.5, "avanco": 4.5, "hitstop": 0.05, "tremor": 0.07, "prox": "leve_c"},
	"leve_c": {"anim": "leve_c", "rec": "leve_c_rec", "fim": 0.87, "impacto": 0.47, "vel": 1.2, "dano": 20.0,
		"alcance": 2.9, "cone": -0.35, "empurrao": 8.0, "avanco": 6.0, "hitstop": 0.09, "tremor": 0.22, "prox": "", "pesado": true},
	"pesado": {"anim": "pesado", "rec": "pesado_rec", "fim": 0.73, "impacto": 0.38, "vel": 1.0, "dano": 28.0,
		"alcance": 3.0, "cone": -0.3, "empurrao": 11.0, "avanco": 5.0, "hitstop": 0.12, "tremor": 0.4, "prox": "", "pesado": true},
	"estocada": {"anim": "estocada", "rec": "", "fim": 0.78, "impacto": 0.33, "vel": 1.25, "dano": 22.0,
		"alcance": 2.7, "cone": 0.25, "empurrao": 9.0, "avanco": 13.0, "hitstop": 0.08, "tremor": 0.2, "prox": "", "pesado": true},
}
const POSE_CARGA := 0.22        # ponto da animação do pesado onde a espada fica erguida
const TEMPO_CARGA := 0.85       # segundos para carregar tudo
const SEGURAR_PARA_CARREGAR := 0.3
const ROLAR_VEL := 1.8          # velocidade da animação de rolamento
const ROLAR_DUR := 1.47 / 1.8

var _estado := "livre"          # livre / golpe / recuperar / carregar / rolar / dano
var _t := 0.0                   # tempo no estado atual
var _dur := 0.0                 # duração do estado atual
var _golpe := ""                # golpe atual
var _acertou := false
var _buffer_ataque := 0.0       # apertou atacar há pouco (vale por um tempinho)
var _buffer_esquiva := 0.0
var _segurando := false         # botão de ataque ainda pressionado
var _t_segurando := 0.0
var _carga := 0.0
var _carga_cheia := false
var _mult_dano := 1.0
var _dir_golpe := Vector3.FORWARD
var _vel_avanco := 0.0
var _dir_rolar := Vector3.ZERO
var _esquiva_perfeita_usada := false
var _critico_garantido := false # esquiva perfeita: o próximo golpe é crítico (sorte do herói)
var _t_sem_lutar := 99.0
var rastro: Rastro

# trava de alvo
var alvo_travado: Node3D = null
var _marcador: Node3D
var _troca_cd := 0.0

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
	if modelo.lamina_ponta:
		rastro = Rastro.new()
		rastro.base = modelo.lamina_base
		rastro.ponta = modelo.lamina_ponta
		add_child(rastro)

	_pivo = Node3D.new()
	_pivo.top_level = true
	add_child(_pivo)
	_braco = SpringArm3D.new()
	_braco.spring_length = 5.0
	_braco.margin = 0.2
	_braco.add_excluded_object(get_rid())
	_pivo.add_child(_braco)
	camera = Camera3D.new()
	camera.fov = FOV
	_braco.add_child(camera)
	camera.current = true
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	_criar_marcador()
	Progresso.aplicar_status.call_deferred()

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		if _ignorar_mouse > 0:
			_ignorar_mouse -= 1
			return
		var mm := event as InputEventMouseMotion
		if alvo_travado:
			# com alvo travado o mouse na horizontal troca de alvo
			if absf(mm.relative.x) > 28.0:
				_trocar_alvo(signf(mm.relative.x))
		else:
			_yaw -= mm.relative.x * sens_mouse
		_pitch -= mm.relative.y * sens_mouse
	elif event is InputEventMouseButton and (event as InputEventMouseButton).pressed:
		if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			_ignorar_mouse = 3
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

# ------------------------------------------------------------------ comandos (o teste automático também usa)
func comando_atacar() -> void:
	_buffer_ataque = 0.32
	_segurando = true
	_t_segurando = 0.0

func soltar_ataque() -> void:
	_segurando = false

func comando_esquivar() -> void:
	_buffer_esquiva = 0.2

func comando_travar() -> void:
	if alvo_travado:
		alvo_travado = null
	else:
		alvo_travado = _melhor_alvo_para_travar()

# ------------------------------------------------------------------ física
func _physics_process(delta: float) -> void:
	var stick := Input.get_axis("camera_esquerda", "camera_direita")
	if alvo_travado:
		_troca_cd -= delta
		if absf(stick) > 0.8 and _troca_cd <= 0.0:
			_trocar_alvo(signf(stick))
			_troca_cd = 0.35
	else:
		_yaw -= stick * sens_controle * delta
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
	_regenerar(delta)
	_buffer_ataque -= delta
	_buffer_esquiva -= delta
	_passos(delta)
	_t_sem_lutar += delta

	var pode := Jogo.pode_controlar() and not morto
	if pode:
		if Input.is_action_just_pressed("atacar"):
			comando_atacar()
		if Input.is_action_just_released("atacar"):
			soltar_ataque()
		if Input.is_action_just_pressed("esquivar"):
			comando_esquivar()
		if Input.is_action_just_pressed("travar_alvo"):
			comando_travar()
	else:
		_buffer_ataque = 0.0
		_buffer_esquiva = 0.0
		_segurando = false
	if _segurando:
		_t_segurando += delta

	var livre_para_pular := _estado == "livre"
	if pode and livre_para_pular and Input.is_action_just_pressed("pular") and _tempo_coyote > 0.0:
		velocity.y = forca_pulo
		_tempo_coyote = 0.0

	# entrada de movimento relativa à câmera
	var entrada := Input.get_vector("mover_esquerda", "mover_direita", "mover_frente", "mover_tras") if pode else Vector2.ZERO
	var dir := Basis(Vector3.UP, _yaw) * Vector3(entrada.x, 0.0, entrada.y)

	_verificar_alvo()
	var travado := _combate(delta, dir, pode)

	if not travado:
		var alvo_vel := velocidade_correr if Input.is_action_pressed("correr") else velocidade
		var acel := 40.0 if is_on_floor() else 12.0
		velocity.x = move_toward(velocity.x, dir.x * alvo_vel, acel * delta)
		velocity.z = move_toward(velocity.z, dir.z * alvo_vel, acel * delta)
		if dir.length() > 0.05:
			modelo.rotation.y = lerp_angle(modelo.rotation.y, atan2(-dir.x, -dir.z), 12.0 * delta)
		_subir_degrau(dir)
	move_and_slide()

	if global_position.y < -30.0:
		global_position = _inicio
		velocity = Vector3.ZERO

	modelo.andando = clamp(Vector2(velocity.x, velocity.z).length() / velocidade_correr, 0.0, 1.0) if not travado else 0.0
	modelo.no_ar = not is_on_floor() and not travado
	modelo.em_guarda = Jogo.combate or _t_sem_lutar < 4.0 or alvo_travado != null

func _process(delta: float) -> void:
	_verificar_interacao()
	if alvo_travado and is_instance_valid(alvo_travado):
		var v := alvo_travado.global_position - global_position
		var quer := atan2(-v.x, -v.z)
		_yaw = lerp_angle(_yaw, quer, clampf(7.0 * delta, 0.0, 1.0))
		_pitch = lerpf(_pitch, -0.28, clampf(2.0 * delta, 0.0, 1.0))
	_pivo.global_position = global_position + Vector3(0, 1.3, 0)
	_pivo.rotation = Vector3(0, _yaw, 0)
	_braco.rotation = Vector3(_pitch, 0, 0)
	# o tremor usa tempo real, para continuar tremendo durante o congelamento do acerto
	var real := delta / maxf(Engine.time_scale, 0.01)
	if _tremor > 0.0:
		_tremor -= real
		camera.h_offset = randf_range(-1.0, 1.0) * _tremor * 0.6
		camera.v_offset = randf_range(-1.0, 1.0) * _tremor * 0.6
	else:
		camera.h_offset = 0.0
		camera.v_offset = 0.0
	_fov_kick = move_toward(_fov_kick, 0.0, real * 18.0)
	camera.fov = float(Config.v("fov")) - _fov_kick
	_atualizar_marcador(delta)

# ------------------------------------------------------------------ máquina de estados do combate
## Devolve true quando o combate controla o movimento (golpe, rolamento...).
func _combate(delta: float, dir: Vector3, pode: bool) -> bool:
	if morto:
		if _estado != "livre":
			_ir_livre()
		return false
	_t += delta
	match _estado:
		"livre":
			if _buffer_esquiva > 0.0 and is_on_floor():
				_rolar(dir)
				return true
			if _buffer_ataque > 0.0 and pode:
				var corre := Input.is_action_pressed("correr") and Vector2(velocity.x, velocity.z).length() > velocidade * 1.2
				_iniciar_golpe("estocada" if corre else "leve_a", dir)
				return true
			return false
		"golpe":
			return _estado_golpe(delta, dir)
		"recuperar":
			return _estado_recuperar(delta, dir)
		"carregar":
			return _estado_carregar(delta, dir)
		"rolar":
			return _estado_rolar(delta, dir)
		"dano":
			velocity.x = move_toward(velocity.x, 0.0, 20.0 * delta)
			velocity.z = move_toward(velocity.z, 0.0, 20.0 * delta)
			if _t >= _dur:
				_ir_livre()
			return true
	return false

func _iniciar_golpe(nome: String, dir: Vector3, inicio_anim: float = 0.0) -> void:
	var g: Dictionary = GOLPES[nome]
	Som.efeito("golpe", -2.0 if nome.begins_with("leve") else 1.0, 0.1)
	_estado = "golpe"
	_golpe = nome
	_t = 0.0
	_acertou = false
	_buffer_ataque = 0.0
	_t_sem_lutar = 0.0
	if nome != "pesado":
		_mult_dano = 1.0
	var vel: float = g["vel"]
	_dur = (float(g["fim"]) - inicio_anim) / vel
	modelo.acao(g["anim"], vel, 0.05, inicio_anim)
	# mira automática: vira para o melhor alvo; sem alvo, para onde o jogador aponta
	var pref := dir if dir.length() > 0.1 else frente()
	var alvo := _escolher_alvo(pref)
	var t_impacto: float = maxf((float(g["impacto"]) - inicio_anim) / vel, 0.06)
	_vel_avanco = float(g["avanco"])
	if alvo:
		var v := alvo.global_position - global_position
		v.y = 0.0
		_dir_golpe = v.normalized()
		# chega perto sozinho se o alvo estiver um pouco longe (até ~2,5 m)
		var falta := clampf(v.length() - 1.4, 0.0, 2.5)
		_vel_avanco = maxf(_vel_avanco, 2.0 * falta / t_impacto)
	else:
		_dir_golpe = pref.normalized()
	if nome == "estocada":
		_vel_avanco = maxf(_vel_avanco, Vector2(velocity.x, velocity.z).length() * 1.4)
	modelo.rotation.y = atan2(-_dir_golpe.x, -_dir_golpe.z)

func _estado_golpe(delta: float, dir: Vector3) -> bool:
	var g: Dictionary = GOLPES[_golpe]
	var vel: float = g["vel"]
	var t_impacto: float = maxf(float(g["impacto"]) / vel - (float(GOLPES[_golpe]["fim"]) / vel - _dur), 0.06)
	# avanço: forte no começo e some até a hora do acerto
	var k := clampf(1.0 - _t / (t_impacto + 0.05), 0.0, 1.0)
	velocity.x = _dir_golpe.x * _vel_avanco * k
	velocity.z = _dir_golpe.z * _vel_avanco * k
	if rastro:
		rastro.ativo = _t > t_impacto - 0.13 and _t < t_impacto + 0.07
	if not _acertou and _t >= t_impacto:
		_acertou = true
		_acertar(g)
	# segurou o botão na sequência: passa a carregar o pesado
	if _segurando and _t_segurando >= SEGURAR_PARA_CARREGAR and _golpe.begins_with("leve"):
		_iniciar_carga()
		return true
	# rolamento cancela o golpe (depois de um instante)
	if _buffer_esquiva > 0.0 and _t > 0.08:
		_rolar(dir)
		return true
	if _t >= _dur:
		var prox: String = g["prox"]
		if _buffer_ataque > 0.0 and prox != "":
			_iniciar_golpe(prox, dir)
		elif String(g["rec"]) != "" and modelo.tem_acao(g["rec"]):
			_estado = "recuperar"
			_t = 0.0
			_dur = modelo.acao(g["rec"], 1.1, 0.04)
		else:
			_ir_livre()
	return true

func _estado_recuperar(delta: float, dir: Vector3) -> bool:
	velocity.x = move_toward(velocity.x, 0.0, 30.0 * delta)
	velocity.z = move_toward(velocity.z, 0.0, 30.0 * delta)
	var prox: String = GOLPES[_golpe]["prox"]
	if _buffer_esquiva > 0.0:
		_rolar(dir)
		return true
	if _buffer_ataque > 0.0:
		if prox != "" and _t < _dur * 0.85:
			_iniciar_golpe(prox, dir)
			return true
		if prox == "" and _t > 0.2:
			_iniciar_golpe("leve_a", dir)
			return true
	# andar cancela a recuperação
	if dir.length() > 0.1 and _t > 0.15:
		_ir_livre()
		return false
	if _t >= _dur:
		_ir_livre()
		return false
	return true

func _iniciar_carga() -> void:
	_estado = "carregar"
	_t = 0.0
	_carga = 0.0
	_carga_cheia = false
	if rastro:
		rastro.ativo = false
	modelo.acao("pesado", 1.0, 0.12)
	modelo.pausar_acao(POSE_CARGA)

func _estado_carregar(delta: float, dir: Vector3) -> bool:
	_t_sem_lutar = 0.0
	velocity.x = move_toward(velocity.x, dir.x * 1.2, 20.0 * delta)
	velocity.z = move_toward(velocity.z, dir.z * 1.2, 20.0 * delta)
	if dir.length() > 0.1:
		modelo.rotation.y = lerp_angle(modelo.rotation.y, atan2(-dir.x, -dir.z), 6.0 * delta)
	_carga = minf(_carga + delta / (TEMPO_CARGA * (0.6 if Progresso.tem("Dario", "carga_rapida") else 1.0)), 1.0)
	modelo.brilho_lamina(0.25 + _carga * 0.75)
	# tremidinha da espada carregando
	modelo.position.x = sin(_t * 70.0) * 0.012 * _carga
	if _carga >= 1.0 and not _carga_cheia:
		_carga_cheia = true
		if modelo.lamina_ponta:
			Efeitos.clarao(get_parent(), modelo.lamina_ponta.global_position, 1.2, Color(1, 0.85, 0.4))
		tremer(0.08)
	if _buffer_esquiva > 0.0:
		modelo.brilho_lamina(0.0)
		modelo.position.x = 0.0
		_rolar(dir)
		return true
	if not _segurando:
		modelo.brilho_lamina(0.0)
		modelo.position.x = 0.0
		_mult_dano = 1.0 + _carga * (1.0 if _carga_cheia else 0.6)
		_iniciar_golpe("pesado", dir if dir.length() > 0.1 else frente(), POSE_CARGA)
		return true
	return true

func _rolar(dir: Vector3) -> void:
	_estado = "rolar"
	Som.efeito("rolar", -4.0)
	_t = 0.0
	_dur = ROLAR_DUR
	_buffer_esquiva = 0.0
	_buffer_ataque = 0.0
	_esquiva_perfeita_usada = false
	if rastro:
		rastro.ativo = false
	modelo.brilho_lamina(0.0)
	modelo.position.x = 0.0
	if dir.length() > 0.1:
		_dir_rolar = dir.normalized()
	else:
		# sem direção: rola para longe do inimigo mais perto (ou para frente)
		var perto := _escolher_alvo(frente(), 4.0)
		if perto:
			var v := global_position - perto.global_position
			v.y = 0.0
			_dir_rolar = v.normalized()
		else:
			_dir_rolar = frente()
	modelo.rotation.y = atan2(-_dir_rolar.x, -_dir_rolar.z)
	_invulneravel = 0.55 if Progresso.tem("Dario", "rolamento_agil") else 0.42
	if modelo.acao("rolar", ROLAR_VEL, 0.04) <= 0.0:
		_dur = 0.5
	Efeitos.poeira(get_parent(), global_position, 6)

func _estado_rolar(delta: float, dir: Vector3) -> bool:
	var vel := 11.0
	if _t > 0.32:
		vel = lerpf(11.0, 0.0, clampf((_t - 0.32) / 0.28, 0.0, 1.0))
	velocity.x = _dir_rolar.x * vel
	velocity.z = _dir_rolar.z * vel
	if _t > 0.5:
		if _buffer_ataque > 0.0:
			_iniciar_golpe("leve_a", dir)
			return true
		if dir.length() > 0.1 and _t > 0.6:
			_ir_livre()
			return false
	if _t >= _dur:
		_ir_livre()
		return false
	return true

func _ir_livre() -> void:
	_estado = "livre"
	_t = 0.0
	if rastro:
		rastro.ativo = false
	modelo.brilho_lamina(0.0)
	modelo.position.x = 0.0
	modelo.soltar_acao()

# ------------------------------------------------------------------ acerto
func _acertar(g: Dictionary) -> void:
	var f := _dir_golpe
	var alcance: float = g["alcance"]
	var cone: float = g["cone"]
	var pesado := bool(g.get("pesado", false))
	var acertos := 0
	var maior_critico := false
	for e in get_tree().get_nodes_in_group("atingivel"):
		var e3 := e as Node3D
		if e3 == null or bool(e3.get("morto")):
			continue
		var d := e3.global_position - global_position
		d.y = 0.0
		if d.length() > alcance + 0.4:
			continue
		if d.length() > 0.5 and f.dot(d.normalized()) < cone:
			continue
		var critico := _critico_garantido or randf() < chance_critico
		var dano: float = float(g["dano"]) * _mult_dano * (2.0 if critico else 1.0) * Progresso.mult_dano()
		if _golpe.begins_with("leve") and Progresso.tem("Dario", "corte_duplo"):
			dano *= 1.15
		if _golpe == "estocada" and Progresso.tem("Dario", "estocada_relampago"):
			dano *= 1.3
		var empurra: Vector3 = (d.normalized() if d.length() > 0.1 else f) * float(g["empurrao"])
		e3.call("receber_dano", dano, critico, empurra, pesado)
		acertos += 1
		maior_critico = maior_critico or critico
		var ponto := e3.global_position + Vector3(0, 1.0, 0) - d.normalized() * 0.35
		Efeitos.faiscas(get_parent(), ponto, -d.normalized() + Vector3(0, 0.4, 0) + _dir_lateral(), pesado or critico)
		Efeitos.clarao(get_parent(), ponto, 1.4 if (pesado or critico) else 0.9)
	if acertos > 0:
		Som.efeito("critico" if maior_critico else "acerto", 2.0 if (pesado or maior_critico) else 0.0)
		_critico_garantido = false
		var fator := 1.5 if maior_critico else 1.0
		Jogo.congelar(float(g["hitstop"]) * fator * (1.0 + 0.4 * (_mult_dano - 1.0)))
		tremer(float(g["tremor"]) * fator)
		if pesado:
			_fov_kick = 4.0 * _mult_dano
	elif pesado:
		tremer(float(g["tremor"]) * 0.3)
	if pesado:
		Efeitos.poeira(get_parent(), global_position + _dir_golpe * 1.6, 8)

## Direção para o lado do corte (as faíscas saem acompanhando a lâmina).
func _dir_lateral() -> Vector3:
	var lado := _dir_golpe.cross(Vector3.UP)
	return lado * (0.8 if _golpe == "leve_b" else -0.8)

# ------------------------------------------------------------------ alvos
func _alvos_vivos() -> Array:
	var r := []
	for e in get_tree().get_nodes_in_group("atingivel"):
		if e is Node3D and not bool(e.get("morto")):
			r.append(e)
	return r

## Melhor alvo para a mira automática: perto e na direção que o jogador quer.
func _escolher_alvo(pref: Vector3, raio: float = 5.0) -> Node3D:
	if alvo_travado and is_instance_valid(alvo_travado) and alvo_travado.global_position.distance_to(global_position) < 7.0:
		return alvo_travado
	var melhor: Node3D = null
	var nota := INF
	var p := pref.normalized() if pref.length() > 0.01 else frente()
	for e3 in _alvos_vivos():
		var d: Vector3 = (e3 as Node3D).global_position - global_position
		d.y = 0.0
		var dist := d.length()
		if dist > raio:
			continue
		var n := dist - 2.5 * p.dot(d.normalized() if dist > 0.01 else p)
		if n < nota:
			nota = n
			melhor = e3
	return melhor

func _melhor_alvo_para_travar() -> Node3D:
	var frente_cam := -camera.global_transform.basis.z
	frente_cam.y = 0.0
	frente_cam = frente_cam.normalized()
	var melhor: Node3D = null
	var nota := INF
	for e3 in _alvos_vivos():
		var d: Vector3 = (e3 as Node3D).global_position - global_position
		d.y = 0.0
		var dist := d.length()
		if dist > 18.0:
			continue
		var n := dist * 0.25 - 3.0 * frente_cam.dot(d.normalized() if dist > 0.01 else frente_cam)
		if n < nota:
			nota = n
			melhor = e3
	return melhor

## Troca para o alvo vizinho na tela (lado: -1 esquerda, 1 direita).
func _trocar_alvo(lado: float) -> void:
	if alvo_travado == null:
		return
	var x_atual := camera.unproject_position(alvo_travado.global_position).x
	var melhor: Node3D = null
	var menor := INF
	for e3 in _alvos_vivos():
		if e3 == alvo_travado or (e3 as Node3D).global_position.distance_to(global_position) > 18.0:
			continue
		if camera.is_position_behind((e3 as Node3D).global_position):
			continue
		var dx := camera.unproject_position((e3 as Node3D).global_position).x - x_atual
		if signf(dx) == lado and absf(dx) < menor:
			menor = absf(dx)
			melhor = e3
	if melhor:
		alvo_travado = melhor

func _verificar_alvo() -> void:
	if alvo_travado == null:
		return
	if not is_instance_valid(alvo_travado) or bool(alvo_travado.get("morto")) or not alvo_travado.is_in_group("atingivel") \
			or alvo_travado.global_position.distance_to(global_position) > 22.0:
		# o alvo caiu: passa para o próximo por perto, se tiver
		alvo_travado = null
		var prox := _escolher_alvo(frente(), 10.0)
		if prox and Jogo.combate:
			alvo_travado = prox

func _criar_marcador() -> void:
	_marcador = Node3D.new()
	_marcador.top_level = true
	add_child(_marcador)
	# losango 3D (duas pirâmides) apontando para o alvo travado
	for lado in [1.0, -1.0]:
		var c := CylinderMesh.new()
		c.top_radius = 0.0
		c.bottom_radius = 0.16
		c.height = 0.22
		c.radial_segments = 4
		var mi := MeshInstance3D.new()
		mi.mesh = c
		var m := Efeitos._mat_brilho(Color(1.0, 0.55, 0.35, 1.0))
		m.no_depth_test = true
		m.render_priority = 9
		mi.material_override = m
		mi.position.y = 0.11 * lado
		mi.scale.y = lado
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		_marcador.add_child(mi)
	_marcador.visible = false

func _atualizar_marcador(delta: float) -> void:
	if alvo_travado == null or not is_instance_valid(alvo_travado):
		_marcador.visible = false
		return
	_marcador.visible = true
	var altura := 2.1 if alvo_travado.is_in_group("boneco") else 1.75
	var pulso := 1.0 + sin(Time.get_ticks_msec() * 0.012) * 0.12
	_marcador.global_position = alvo_travado.global_position + Vector3(0, altura + sin(Time.get_ticks_msec() * 0.006) * 0.05, 0)
	_marcador.scale = Vector3.ONE * pulso
	_marcador.rotation.y += delta * 3.0

# ------------------------------------------------------------------ resto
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
	pos.y = maxf(pos.y, Jogo.altura(pos.x, pos.z) + 0.3)
	global_position = pos
	velocity = Vector3.ZERO
	_yaw = yaw
	_pitch = -0.3
	modelo.rotation.y = yaw
	_inicio = pos
	alvo_travado = null
	if _estado != "livre":
		_ir_livre()

func tremer(forca: float) -> void:
	_tremor = max(_tremor, forca * float(Config.v("tremor")))

func frente() -> Vector3:
	return Basis(Vector3.UP, modelo.rotation.y) * Vector3(0, 0, -1)

## Estado do combate (para o teste automático e a interface).
func estado_combate() -> String:
	return _estado

func golpe_atual() -> String:
	return _golpe

func receber_dano(qtd: float, origem: Node3D = null) -> void:
	if morto:
		return
	if _invulneravel > 0.0:
		# rolou bem na hora: esquiva perfeita (tempo desacelera e o próximo golpe é crítico)
		if _estado == "rolar" and not _esquiva_perfeita_usada:
			_esquiva_perfeita_usada = true
			_critico_garantido = true
			Jogo.camera_lenta(0.3, 0.9)
			Jogo.piscar(Color(0.6, 0.85, 1.0), 0.35)
			Efeitos.numero(get_parent(), global_position + Vector3(0, 2.0, 0), "ESQUIVA PERFEITA!", Color(0.6, 0.9, 1.0), 64)
		return
	if randf() < chance_esquivar:
		Efeitos.numero(get_parent(), global_position + Vector3(0, 1.8, 0), "ERROU!", Color(0.6, 1.0, 0.7), 56)
		_invulneravel = 0.3
		return
	qtd *= Progresso.mult_defesa()
	vida = max(vida - qtd, 0.0)
	_invulneravel = 0.6
	_t_sem_lutar = 0.0
	tremer(0.25)
	Efeitos.numero(get_parent(), global_position + Vector3(0, 1.8, 0), "-" + str(int(qtd)), Color(1, 0.4, 0.4), 60)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))
	if origem:
		var empurra := global_position - origem.global_position
		empurra.y = 0.0
		velocity += empurra.normalized() * 6.0 + Vector3(0, 3.0, 0)
		var v := origem.global_position - global_position
		modelo.rotation.y = atan2(-v.x, -v.z)
	if vida <= 0.0:
		morto = true
		_ir_livre()
		modelo.deitado = true
		alvo_travado = null
		caiu.emit()
		return
	# reação ao golpe: interrompe o que estava fazendo (menos o golpe pesado já em andamento)
	var armadura := _estado == "golpe" and bool(GOLPES[_golpe].get("pesado", false)) and _t > 0.1
	if not armadura:
		_estado = "dano"
		_t = 0.0
		if rastro:
			rastro.ativo = false
		modelo.brilho_lamina(0.0)
		var forte := qtd >= 10.0
		var d := modelo.acao("recuo" if forte else "dano", 1.3, 0.04)
		_dur = minf(d, 0.55) if d > 0.0 else 0.3

## Primeiros Socorros: fora de luta, a vida volta aos poucos.
var _t_regen := 0.0
func _regenerar(delta: float) -> void:
	if morto or Jogo.combate or vida >= vida_max or not Progresso.tem("Dario", "primeiros_socorros"):
		return
	vida = minf(vida + 3.0 * delta, vida_max)
	_t_regen += delta
	if _t_regen > 0.5:
		_t_regen = 0.0
		Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))

func curar(qtd: float) -> void:
	vida = min(vida + qtd, vida_max)
	Efeitos.cura(get_parent(), global_position)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))

func reviver() -> void:
	morto = false
	modelo.deitado = false
	vida = vida_max
	_invulneravel = 2.0
	_ir_livre()
	Efeitos.cura(get_parent(), global_position)
	Jogo.vida("Dario", vida, vida_max, Color(0.5, 0.85, 0.5))

var _t_passo := 0.0
## Barulho de passos enquanto anda no chão (mais rápido correndo).
func _passos(delta: float) -> void:
	var v := Vector2(velocity.x, velocity.z).length()
	if not is_on_floor() or v < 1.0 or _estado != "livre":
		_t_passo = 0.12
		return
	_t_passo -= delta
	if _t_passo <= 0.0:
		_t_passo = clampf(1.9 / v, 0.26, 0.5)
		Som.efeito("passo", -14.0, 0.12)
