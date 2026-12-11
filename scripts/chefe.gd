extends CharacterBody3D
## Base dos chefes (os generais e o Rei Demônio).
## Cada general tem um defeito que vira a mecânica: fora da "janela" ele leva pouco dano,
## dentro dela leva dano cheio (ou mais). Os filhos sobrescrevem _ia() e montam o visual.
## Ataques prontos: area() (círculo no chão que explode depois de um tempo), arremesso(), investida().

const Efeitos = preload("res://scripts/efeitos.gd")
const ModeloChibi = preload("res://scripts/modelo_chibi.gd")
const Toon = preload("res://scripts/toon.gd")

signal derrotado
signal fase_mudou(fase: int)

var nome := "General"
var vida_max := 600.0
var vida := 600.0
var morto := false
var nivel := 1
var dano_base := 14.0
var fase := 1
var vulneravel := false          # janela aberta pelo defeito
var mult_fora := 0.3             # dano que passa sem a janela
var mult_dentro := 1.6           # dano que passa com a janela aberta
var modelo: Node3D
var corpo: Node3D
var _t := 0.0
var _cd := 2.0
var parado := false
var gravidade := 22.0
var raio_colisao := 0.6
var altura := 2.0

func _ready() -> void:
	add_to_group("inimigo")
	add_to_group("atingivel")
	add_to_group("chefe")
	collision_layer = 4
	collision_mask = 1
	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = raio_colisao
	cap.height = altura
	col.shape = cap
	col.position.y = altura / 2.0
	add_child(col)
	corpo = Node3D.new()
	add_child(corpo)
	vida_max *= 1.0 + 0.3 * (nivel - 1)
	dano_base *= 1.0 + 0.2 * (nivel - 1)
	vida = vida_max
	montar()
	Jogo.vida(nome, vida, vida_max, Color(0.9, 0.35, 0.45))
	Som.musica("chefe_final" if Progresso.reino == "crepusculo" and nome.contains("Rei") else "chefe", false)

## Visual padrão: um personagem chibi grande. Os filhos podem trocar.
func montar() -> void:
	pass

func chibi(cfg: Dictionary, escala: float = 1.4) -> ModeloChibi:
	var m := ModeloChibi.new()
	for k in cfg:
		m.set(k, cfg[k])
	m.scale = Vector3.ONE * escala
	m.rotation.y = PI
	corpo.add_child(m)
	modelo = m
	return m

func alvo() -> Node3D:
	if Jogo.isca and is_instance_valid(Jogo.isca):
		return Jogo.isca
	return Jogo.jogador

func _physics_process(delta: float) -> void:
	if not is_on_floor():
		velocity.y -= gravidade * delta
	else:
		velocity.y = -0.5
	if morto:
		return
	if not Jogo.pode_controlar() or parado:
		velocity.x = 0.0
		velocity.z = 0.0
		move_and_slide()
		return
	_t += delta
	_cd -= delta
	_ia(delta)
	move_and_slide()
	if modelo:
		modelo.set("andando", clampf(Vector2(velocity.x, velocity.z).length() / 6.0, 0.0, 1.0))

func _ia(_delta: float) -> void:
	pass

func olhar(p: Vector3, delta: float = 1.0, rapidez: float = 8.0) -> void:
	var d := p - global_position
	if Vector2(d.x, d.z).length() > 0.05:
		rotation.y = lerp_angle(rotation.y, atan2(-d.x, -d.z), clampf(delta * rapidez, 0.0, 1.0))

func andar_ate(p: Vector3, vel: float, delta: float, perto: float = 2.0) -> bool:
	var d := p - global_position
	d.y = 0.0
	olhar(p, delta)
	if d.length() < perto:
		velocity.x = move_toward(velocity.x, 0.0, 30.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 30.0 * delta)
		return true
	velocity.x = d.normalized().x * vel
	velocity.z = d.normalized().z * vel
	return false

# ------------------------------------------------------------------ dano
func receber_dano(qtd: float, critico: bool = false, _empurrao: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
	if morto:
		return
	var real := qtd * (mult_dentro if vulneravel else mult_fora)
	vida -= real
	_piscar()
	Efeitos.numero(get_parent(), global_position + Vector3(0, altura + 0.5, 0), ("CRÍTICO! " if critico else "") + str(int(real)), Color(1, 0.95, 0.5) if vulneravel else Color(0.75, 0.75, 0.8), 64 if vulneravel else 44)
	Jogo.vida(nome, maxf(vida, 0.0), vida_max, Color(0.9, 0.35, 0.45))
	if not vulneravel and not critico and randf() < 0.25:
		Efeitos.numero(get_parent(), global_position + Vector3(0, altura + 1.2, 0), "Quase nada!", Color(0.8, 0.8, 0.9), 40)
	ao_apanhar(real, pesado)
	var nova_fase := 1
	if vida < vida_max * 0.66:
		nova_fase = 2
	if vida < vida_max * 0.33:
		nova_fase = 3
	if nova_fase != fase:
		fase = nova_fase
		fase_mudou.emit(fase)
	if vida <= 0.0:
		_morrer()

func ao_apanhar(_qtd: float, _pesado: bool) -> void:
	pass

var _overlay: StandardMaterial3D
func _piscar() -> void:
	if _overlay == null:
		_overlay = StandardMaterial3D.new()
		_overlay.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_overlay.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_overlay.albedo_color = Color(1, 1, 1, 0.7)
	var malhas := corpo.find_children("*", "MeshInstance3D", true, false)
	for m in malhas:
		(m as MeshInstance3D).material_overlay = _overlay
	get_tree().create_timer(0.07, false, false, true).timeout.connect(func():
		for m in malhas:
			if is_instance_valid(m):
				(m as MeshInstance3D).material_overlay = null)

func _musica_depois() -> void:
	if not Jogo.combate:
		Som.musica_base()

func _morrer() -> void:
	Som.musica("vitoria", false, 0.4)
	get_tree().create_timer(9.0).timeout.connect(_musica_depois)
	morto = true
	vulneravel = false
	remove_from_group("inimigo")
	remove_from_group("atingivel")
	collision_layer = 0
	Jogo.vida(nome, 0.0, vida_max, Color(0.9, 0.35, 0.45))
	Jogo.congelar(0.25)
	Jogo.camera_lenta(0.35, 1.2)
	Efeitos.clarao(get_parent(), global_position + Vector3(0, 1.5, 0), 4.0)
	if Jogo.jogador:
		Jogo.jogador.call("tremer", 0.6)
	if modelo and modelo.has_method("soltar_acao"):
		modelo.set("deitado", true)
	derrotado.emit()

## Janela de dano: o defeito do general aparece.
func abrir_janela(segundos: float, texto: String = "") -> void:
	vulneravel = true
	if texto != "":
		Efeitos.numero(get_parent(), global_position + Vector3(0, altura + 1.4, 0), texto, Color(1, 0.85, 0.3), 60)
	_anel_vulneravel(true)
	await get_tree().create_timer(segundos).timeout
	if not morto:
		vulneravel = false
		_anel_vulneravel(false)

var _anel: MeshInstance3D
func _anel_vulneravel(ligado: bool) -> void:
	if ligado and _anel == null:
		var t := TorusMesh.new()
		t.inner_radius = 1.1
		t.outer_radius = 1.35
		_anel = MeshInstance3D.new()
		_anel.mesh = t
		_anel.material_override = Efeitos._mat_brilho(Color(1, 0.85, 0.3, 0.8))
		_anel.position.y = 0.1
		add_child(_anel)
	if _anel:
		_anel.visible = ligado

# ------------------------------------------------------------------ ataques
## Círculo no chão que explode depois de "atraso" segundos (dá tempo de sair ou rolar).
func area(pos: Vector3, raio: float, atraso: float, dano: float, cor: Color = Color(1, 0.3, 0.25)) -> void:
	var t := CylinderMesh.new()
	t.top_radius = raio
	t.bottom_radius = raio
	t.height = 0.05
	var mi := MeshInstance3D.new()
	mi.mesh = t
	var m := Efeitos._mat_brilho(Color(cor.r, cor.g, cor.b, 0.35))
	mi.material_override = m
	get_parent().add_child(mi)
	mi.global_position = Vector3(pos.x, 0.06, pos.z)
	var tw := mi.create_tween()
	tw.tween_property(m, "albedo_color:a", 0.75, atraso)
	await tw.finished
	if not is_instance_valid(mi):
		return
	mi.queue_free()
	if morto:
		return
	Efeitos.clarao(get_parent(), Vector3(pos.x, 0.8, pos.z), raio * 0.9, cor.lightened(0.4))
	Efeitos.poeira(get_parent(), Vector3(pos.x, 0.0, pos.z), 10)
	for v in [Jogo.jogador, Jogo.tanque]:
		if v and is_instance_valid(v):
			var d: Vector3 = (v as Node3D).global_position - pos
			d.y = 0.0
			if d.length() < raio:
				v.call("receber_dano", dano, self)

## Arremesso em arco no ponto onde o alvo está agora.
func arremesso(destino: Vector3, dano: float, cor: Color = Color(0.95, 0.95, 0.9), tempo: float = 1.0) -> void:
	var s := SphereMesh.new()
	s.radius = 0.3
	s.height = 0.6
	var mi := MeshInstance3D.new()
	mi.mesh = s
	mi.material_override = Efeitos._mat_brilho(cor)
	get_parent().add_child(mi)
	var inicio := global_position + Vector3(0, altura, 0)
	var meio := (inicio + destino) / 2.0 + Vector3(0, 3.0, 0)
	mi.global_position = inicio
	area(destino, 1.6, tempo, dano, cor)
	var tw := mi.create_tween()
	tw.tween_method(func(k: float):
		mi.global_position = inicio.lerp(meio, k).lerp(meio.lerp(destino, k), k), 0.0, 1.0, tempo)
	tw.tween_callback(mi.queue_free)

## No teste automático: abre a janela e bate até cair, passando por todas as fases.
func forcar_vitoria() -> void:
	while not morto:
		vulneravel = true
		receber_dano(vida_max * 0.12, false, Vector3.ZERO, true)
		await get_tree().create_timer(0.15).timeout
