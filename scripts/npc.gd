extends StaticBody3D
## Personagem com quem dá pra conversar. Também pode seguir o jogador (membro do grupo).

const ModeloChibi = preload("res://scripts/modelo_chibi.gd")
const Efeitos = preload("res://scripts/efeitos.gd")

var nome := ""
var cfg := {}            # cores e acessórios do modelo
var falas: Array = []    # falas simples
var acao: Callable = Callable()   # ou uma ação personalizada (pode usar await)
var raio := 2.4
var virado := 0.0        # pra onde olha no começo (yaw)
var conversavel := true

var modelo: ModeloChibi
var seguir: Node3D = null
var distancia_seguir := 2.2
var _vel := Vector3.ZERO

# papel no grupo: "curandeira" (Celestina), "maga" (Lira), "tanque" (Hilda)
var papel := ""
var vida := 100.0
var vida_max := 100.0
var roncando := 0.0      # tempo restante do ronco (isca)
var parado := false      # fica no lugar (ex.: Lira carregando a magia)
var _cd := 0.0
var _ronco_label: Label3D

func _ready() -> void:
	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.32
	cap.height = 1.45
	col.shape = cap
	col.position.y = 0.725
	add_child(col)
	modelo = ModeloChibi.new()
	for k in cfg:
		modelo.set(k, cfg[k])
	add_child(modelo)
	modelo.rotation.y = virado
	if conversavel:
		add_to_group("interagivel")

var texto_override := ""

func texto_prompt() -> String:
	if texto_override != "":
		return texto_override
	return "[E] Falar com " + nome

func interagir() -> void:
	if Jogo.jogador:
		olhar_para(Jogo.jogador.global_position)
	if acao.is_valid():
		await acao.call()
	elif not falas.is_empty():
		await Dialogo.falar(falas)

func olhar_para(p: Vector3) -> void:
	var d := p - global_position
	if Vector2(d.x, d.z).length() > 0.01:
		modelo.rotation.y = atan2(-d.x, -d.z)

## Vira membro do grupo e passa a seguir o alvo.
func entrar_no_grupo(alvo: Node3D, distancia: float) -> void:
	seguir = alvo
	distancia_seguir = distancia
	conversavel = false
	remove_from_group("interagivel")
	collision_layer = 0

func _physics_process(delta: float) -> void:
	if seguir == null:
		return
	_cd -= delta
	if papel == "curandeira":
		_curar_grupo()
	if papel == "tanque":
		_tanque(delta)
	if papel == "maga":
		_maga()
	if roncando > 0.0 or parado:
		modelo.andando = 0.0
		return
	var destino := seguir.global_position
	if papel == "tanque" and Jogo.combate:
		var alvo_inimigo := _inimigo_mais_perto(14.0)
		if alvo_inimigo:
			destino = alvo_inimigo.global_position
	var d := destino - global_position
	d.y = 0.0
	var dist := d.length()
	if dist > 18.0:
		global_position = seguir.global_position + Vector3(1.0, 0, 1.5)
		return
	var alvo_vel := Vector3.ZERO
	var folga := distancia_seguir if destino == seguir.global_position else 1.6
	if dist > folga:
		var rapidez := clampf((dist - folga) * 2.5, 0.0, 9.0)
		alvo_vel = d.normalized() * rapidez
	_vel = _vel.lerp(alvo_vel, clamp(delta * 8.0, 0.0, 1.0))
	global_position += _vel * delta
	global_position.y = lerp(global_position.y, seguir.global_position.y, clamp(delta * 10.0, 0.0, 1.0))
	if _vel.length() > 0.3:
		modelo.rotation.y = lerp_angle(modelo.rotation.y, atan2(-_vel.x, -_vel.z), delta * 10.0)
	modelo.andando = clamp(_vel.length() / 8.5, 0.0, 1.0)

func _inimigo_mais_perto(raio_max: float) -> Node3D:
	var melhor: Node3D = null
	var md := raio_max
	for e in get_tree().get_nodes_in_group("inimigo"):
		var e3 := e as Node3D
		var dd := e3.global_position.distance_to(global_position)
		if dd < md:
			md = dd
			melhor = e3
	return melhor

## Celestina: cura quem estiver mal (e cobra, claro).
func _curar_grupo() -> void:
	if _cd > 0.0 or not Jogo.pode_controlar():
		return
	var j: Node3D = Jogo.jogador
	var forca := 1.5 if Progresso.tem("Celestina", "cura_maior") else 1.0
	var espera := 4.9 if Progresso.tem("Celestina", "bencao_rapida") else 7.0
	if j and not bool(j.get("morto")) and float(j.get("vida")) < float(j.get("vida_max")) * 0.55:
		_cd = espera
		modelo.magia()
		j.call("curar", 40.0 * forca + 4.0 * Jogo.nivel)
		Jogo.ganhar_moedas(-2)
		Jogo.fala_rapida("Celestina", "Luz sagrada, cure este pobre coitado! ...São duas moedas.", "CEL_P_007")
		return
	var h: Node3D = Jogo.tanque
	if h and float(h.get("vida")) < float(h.get("vida_max")) * 0.4:
		_cd = espera
		modelo.magia()
		h.call("curar", 80.0 * forca)
		Jogo.ganhar_moedas(-2)
		Jogo.fala_rapida("Celestina", "Cura de armadura amassada: duas moedas.")

## Hilda: bate em quem estiver perto. Enquanto ronca, puxa os inimigos.
func _tanque(delta: float) -> void:
	if roncando > 0.0:
		roncando -= delta
		modelo.dormindo = true
		if _ronco_label:
			_ronco_label.scale = Vector3.ONE * (1.0 + 0.15 * sin(Time.get_ticks_msec() * 0.012))
		if roncando <= 0.0:
			modelo.dormindo = false
			Jogo.isca = null
			if _ronco_label:
				_ronco_label.queue_free()
				_ronco_label = null
		return
	if _cd <= 0.0 and Jogo.combate and Jogo.pode_controlar():
		var e := _inimigo_mais_perto(2.2)
		if e:
			_cd = 1.4
			modelo.golpe()
			e.call("receber_dano", 8.0, false)

## Lira sem magia: dá cajadada em quem chegar perto (fraquinha).
func _maga() -> void:
	if _cd > 0.0 or not Jogo.combate or parado or not Jogo.pode_controlar():
		return
	var e := _inimigo_mais_perto(2.2)
	if e:
		_cd = 2.2
		olhar_para(e.global_position)
		modelo.golpe()
		e.call("receber_dano", 12.0 if Progresso.tem("Lira", "cajadada_arcana") else 4.0, false)

func roncar(tempo: float) -> void:
	roncando = tempo
	Jogo.isca = self
	Efeitos.ondas(get_parent(), global_position)
	if _ronco_label == null:
		_ronco_label = Label3D.new()
		_ronco_label.text = "RRROOONC!"
		_ronco_label.font_size = 90
		_ronco_label.pixel_size = 0.006
		_ronco_label.modulate = Color(1, 0.94, 0.78)
		_ronco_label.outline_size = 18
		_ronco_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		_ronco_label.position = Vector3(0, 2.4, 0)
		add_child(_ronco_label)

func receber_dano(qtd: float, _origem: Node3D = null) -> void:
	if papel != "tanque":
		return
	var real := qtd * (0.3 if roncando > 0.0 else 0.6)
	vida = max(vida - real, 1.0)
	Efeitos.numero(get_parent(), global_position + Vector3(0, 2.0, 0), "-" + str(int(ceil(real))), Color(1, 0.6, 0.4), 52)
	Jogo.vida("Hilda", vida, vida_max, Color(0.95, 0.6, 0.4))
	if vida <= 1.0 and _cd <= 0.0:
		_cd = 3.0
		Jogo.fala_rapida("Hilda", "Zzz... cinco minutinhos...")

func curar(qtd: float) -> void:
	vida = min(vida + qtd, vida_max)
	Efeitos.cura(get_parent(), global_position)
	Jogo.vida("Hilda", vida, vida_max, Color(0.95, 0.6, 0.4))
