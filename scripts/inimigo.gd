extends CharacterBody3D
## Inimigos. Cada tipo usa uma IA:
##   "javali": investida em linha reta (bate na parede e fica tonto)
##   "lobo": corre e morde de perto
##   "atirador": fica longe e arremessa coisas (dá para desviar)
## e um visual: o modelo .glb do tipo, ou um montado com formas simples.

const Toon = preload("res://scripts/toon.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const Modelos = preload("res://scripts/modelos.gd")
const ModeloChibi = preload("res://scripts/modelo_chibi.gd")

## ia, vida, dano, xp, vel (multiplicador), visual, cores, tamanho
const TIPOS := {
	"javali": {"ia": "javali", "vida": 30, "dano": 12, "xp": 12, "visual": "javali"},
	"lobo": {"ia": "lobo", "vida": 18, "dano": 6, "xp": 8, "visual": "lobo"},
	"sapo": {"ia": "lobo", "vida": 26, "dano": 8, "xp": 10, "visual": "bolota", "cor": Color(0.4, 0.62, 0.3), "olho": Color(1, 0.9, 0.3), "vel": 0.8},
	"sapo_gigante": {"ia": "javali", "vida": 70, "dano": 14, "xp": 30, "visual": "bolota", "cor": Color(0.32, 0.52, 0.25), "olho": Color(1, 0.6, 0.2), "tam": 1.7},
	"burocrata": {"ia": "atirador", "vida": 24, "dano": 8, "xp": 12, "visual": "humanoide", "cor": Color(0.25, 0.22, 0.3), "detalhe": Color(0.85, 0.8, 0.7), "projetil": Color(0.97, 0.95, 0.88)},
	"soldado": {"ia": "lobo", "vida": 40, "dano": 10, "xp": 15, "visual": "humanoide", "cor": Color(0.28, 0.12, 0.2), "detalhe": Color(0.6, 0.2, 0.25), "vel": 0.85},
	"golem": {"ia": "javali", "vida": 60, "dano": 16, "xp": 22, "visual": "bolota", "tinta": Color(0.55, 0.52, 0.5), "cor": Color(0.5, 0.45, 0.42), "olho": Color(0.4, 0.9, 1.0), "tam": 1.4},
	"morcego": {"ia": "lobo", "vida": 16, "dano": 6, "xp": 9, "visual": "voador", "cor": Color(0.3, 0.22, 0.35), "olho": Color(1, 0.3, 0.3), "vel": 1.2},
	"caranguejo": {"ia": "lobo", "vida": 36, "dano": 9, "xp": 13, "visual": "inseto", "cor": Color(0.9, 0.38, 0.28), "vel": 0.75},
	"pirata": {"ia": "atirador", "vida": 32, "dano": 9, "xp": 14, "visual": "humanoide", "cor": Color(0.2, 0.28, 0.45), "detalhe": Color(0.85, 0.2, 0.2), "projetil": Color(0.2, 0.2, 0.22)},
	"escorpiao": {"ia": "javali", "vida": 44, "dano": 13, "xp": 16, "visual": "inseto", "cor": Color(0.78, 0.6, 0.3)},
	"mumia": {"ia": "lobo", "vida": 50, "dano": 11, "xp": 17, "visual": "humanoide", "cor": Color(0.88, 0.84, 0.72), "detalhe": Color(0.7, 0.65, 0.5), "vel": 0.6},
	"copia": {"ia": "lobo", "vida": 14, "dano": 7, "xp": 6, "visual": "humanoide", "cor": Color(0.62, 0.4, 0.85), "detalhe": Color(0.95, 0.75, 1.0), "vel": 1.1},
	"espirito": {"ia": "atirador", "vida": 28, "dano": 9, "xp": 14, "visual": "voador", "cor": Color(0.6, 0.95, 0.75), "olho": Color(1, 1, 1), "projetil": Color(0.6, 1.0, 0.8)},
	"salamandra": {"ia": "lobo", "vida": 42, "dano": 12, "xp": 18, "visual": "bolota", "tinta": Color(1.0, 0.45, 0.12), "cor": Color(0.95, 0.42, 0.15), "olho": Color(1, 0.95, 0.4), "vel": 1.0},
	"diabrete": {"ia": "atirador", "vida": 34, "dano": 12, "xp": 18, "visual": "voador", "cor": Color(0.8, 0.2, 0.15), "olho": Color(1, 0.9, 0.2), "projetil": Color(1.0, 0.55, 0.15)},
	"lobo_neve": {"ia": "lobo", "vida": 52, "dano": 13, "xp": 20, "visual": "lobo", "cor": Color(0.9, 0.93, 0.98), "vel": 1.05},
	"boneco_neve": {"ia": "atirador", "vida": 46, "dano": 12, "xp": 20, "visual": "bolota", "cor": Color(0.95, 0.97, 1.0), "olho": Color(0.1, 0.1, 0.15), "projetil": Color(0.95, 0.98, 1.0)},
	"servo": {"ia": "lobo", "vida": 50, "dano": 14, "xp": 22, "visual": "humanoide", "cor": Color(0.15, 0.1, 0.12), "detalhe": Color(0.7, 0.1, 0.15), "vel": 0.95},
	"morcego_rubro": {"ia": "lobo", "vida": 34, "dano": 13, "xp": 20, "visual": "voador", "tinta": Color(0.75, 0.08, 0.15), "cor": Color(0.55, 0.08, 0.12), "olho": Color(1, 0.9, 0.3), "vel": 1.3},
	"morto_vivo": {"ia": "lobo", "vida": 60, "dano": 15, "xp": 24, "visual": "humanoide", "cor": Color(0.55, 0.62, 0.5), "detalhe": Color(0.35, 0.32, 0.3), "vel": 0.65},
	"sombra": {"ia": "lobo", "vida": 70, "dano": 18, "xp": 30, "visual": "humanoide", "tinta": Color(0.25, 0.12, 0.4), "cor": Color(0.12, 0.08, 0.2), "detalhe": Color(0.5, 0.25, 0.8), "vel": 1.0},
}

## Modelos animados (Cute Animated Monsters, Quaternius, CC0) usados no lugar das formas simples.
const MONSTROS := {
	"golem": "Cyclops", "morcego": "Bat",
	"caranguejo": "Crab", "espirito": "Ghost", "salamandra": "GreenDemon", "diabrete": "Demon",
	"morcego_rubro": "Bat", "morto_vivo": "Skull", "sombra": "Alien_Tall",
}
var _anim: AnimationPlayer = null
var _anim_acao := 0.0      # tempo que falta da animação de ataque/dano
var _escala_base := 1.0

var nivel := 1          # força do inimigo (sobe a cada capítulo)
var dano := 6.0
var xp := 8
var ia := "lobo"
var vel_mult := 1.0
var _dados: Dictionary = {}
var _cd_tiro := 1.5
var _humanoide: Node3D = null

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
	_dados = TIPOS.get(tipo, TIPOS["lobo"])
	ia = _dados["ia"]
	var forca := 1.0 + 0.35 * (nivel - 1)
	vida_max = float(_dados["vida"]) * forca
	dano = float(_dados["dano"]) * (1.0 + 0.25 * (nivel - 1))
	xp = int(float(_dados["xp"]) * (1.0 + 0.3 * (nivel - 1)))
	vel_mult = float(_dados.get("vel", 1.0))
	var tam := float(_dados.get("tam", 1.0))
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	if ia == "javali":
		bs.size = Vector3(0.9, 0.9, 1.4) * tam
	else:
		bs.size = Vector3(0.6, 0.8 if _dados["visual"] != "humanoide" else 1.5, 1.0) * tam
	vida = vida_max
	col.shape = bs
	col.position.y = bs.size.y / 2.0
	add_child(col)
	_corpo = Node3D.new()
	add_child(_corpo)
	var visual: String = _dados["visual"]
	var modelo: Node3D = null
	if (visual == "javali" or visual == "lobo") and not _dados.has("cor"):
		modelo = Modelos.instanciar(visual, 0.015)
	if modelo == null and MONSTROS.has(tipo):
		modelo = _monstro(MONSTROS[tipo], visual == "voador")
	if modelo:
		_corpo.add_child(modelo)
	else:
		match visual:
			"javali": _montar_javali()
			"lobo": _montar_lobo(_dados.get("cor", Color(0.5, 0.55, 0.66)))
			"bolota": _montar_bolota()
			"humanoide": _montar_humanoide()
			"inseto": _montar_inseto()
			"voador": _montar_voador()
	_corpo.scale = Vector3.ONE * tam
	_escala_base = tam
	_montar_barra()
	_estrelas = Efeitos.estrelinhas(self, global_position + Vector3(0, 1.3, 0), 0.0)
	_estrelas.position = Vector3(0, 1.3, 0)
	_estrelas.visible = false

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

## Carrega um monstro animado, ajusta o tamanho (~1,1 m) e vira a frente para -Z.
func _monstro(nome: String, voa: bool) -> Node3D:
	var m := Modelos.instanciar("monstros/" + nome, 0.012)
	if m == null:
		return null
	var caixa := AABB()
	var primeiro := true
	for mi in m.find_children("*", "MeshInstance3D", true, false):
		var bb: AABB = (mi as MeshInstance3D).get_aabb()
		caixa = bb if primeiro else caixa.merge(bb)
		primeiro = false
	var alt := maxf(caixa.size.y, 0.01)
	var esc := (0.95 if voa else 1.15) / alt
	m.scale = Vector3.ONE * esc
	m.rotation.y = PI
	m.position.y = -caixa.position.y * esc + (0.7 if voa else 0.0)
	if _dados.has("tinta"):
		var tinta: Color = _dados["tinta"]
		for mi in m.find_children("*", "MeshInstance3D", true, false):
			var malha := mi as MeshInstance3D
			for i in range(malha.mesh.get_surface_count()):
				var mat := malha.get_surface_override_material(i) as ShaderMaterial
				if mat:
					var novo := mat.duplicate() as ShaderMaterial
					var c: Color = mat.get_shader_parameter("cor")
					novo.set_shader_parameter("cor", c.lerp(tinta, 0.55))
					malha.set_surface_override_material(i, novo)
	_anim = m.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if _anim:
		for a in ["Idle", "Walk", "Flying"]:
			if _anim.has_animation(a):
				_anim.get_animation(a).loop_mode = Animation.LOOP_LINEAR
		_anim.play("Flying" if _anim.has_animation("Flying") else "Idle")
	return m

func _tocar_acao(nome: String, dur: float) -> void:
	if _anim and _anim.has_animation(nome) and not morto:
		_anim.play(nome, 0.08)
		_anim_acao = dur

func _animar(delta: float) -> void:
	if _anim == null:
		return
	if _anim_acao > 0.0:
		_anim_acao -= delta
		return
	var quer := "Idle"
	if _anim.has_animation("Flying"):
		quer = "Flying"
	elif Vector2(velocity.x, velocity.z).length() > 0.6:
		quer = "Walk"
	if _anim.current_animation != quer:
		_anim.play(quer, 0.15)
	if quer == "Walk":
		_anim.speed_scale = clampf(Vector2(velocity.x, velocity.z).length() / 3.5, 0.8, 2.0)
	else:
		_anim.speed_scale = 1.0

func _montar_bolota() -> void:
	var cor: Color = _dados["cor"]
	var b := _esfera(0.5, cor, Vector3(0, 0.45, 0))
	b.scale = Vector3(1.1, 0.85, 1.05)
	var barriga := _esfera(0.38, cor.lightened(0.35), Vector3(0, 0.38, -0.2))
	barriga.scale = Vector3(1, 0.8, 0.7)
	for lado in [-1.0, 1.0]:
		_esfera(0.13, Color(1, 1, 1), Vector3(0.2 * lado, 0.85, -0.25))
		_esfera(0.07, _dados.get("olho", Color(0.1, 0.1, 0.1)), Vector3(0.2 * lado, 0.86, -0.36))
		var pe := _esfera(0.14, cor.darkened(0.2), Vector3(0.32 * lado, 0.08, -0.1))
		pe.scale = Vector3(1.2, 0.5, 1.5)

func _montar_humanoide() -> void:
	var m := ModeloChibi.new()
	m.cor_roupa = _dados["cor"]
	m.cor_detalhe = _dados.get("detalhe", Color(0.4, 0.4, 0.4))
	m.cor_cabelo = Color(0.15, 0.12, 0.12)
	m.cor_pele = Color(0.85, 0.78, 0.7) if tipo != "copia" else Color(0.85, 0.75, 0.95)
	if ia == "lobo":
		m.arma = "espada"
	m.rotation.y = PI
	_corpo.add_child(m)
	_humanoide = m

func _montar_inseto() -> void:
	var cor: Color = _dados["cor"]
	var b := _esfera(0.45, cor, Vector3(0, 0.4, 0))
	b.scale = Vector3(1.2, 0.5, 1.0)
	for lado in [-1.0, 1.0]:
		for k in range(3):
			var perna := CylinderMesh.new()
			perna.top_radius = 0.04
			perna.bottom_radius = 0.03
			perna.height = 0.55
			var p := _parte(perna, cor.darkened(0.25), Vector3(0.5 * lado, 0.25, -0.25 + k * 0.25))
			p.rotation.z = 0.9 * lado
		var garra := _esfera(0.16, cor.lightened(0.1), Vector3(0.35 * lado, 0.45, -0.6))
		garra.scale = Vector3(1, 0.7, 1.4)
		_esfera(0.05, Color(0.05, 0.05, 0.05), Vector3(0.12 * lado, 0.68, -0.35))
	if tipo == "escorpiao":
		var rabo := _esfera(0.12, cor, Vector3(0, 0.9, 0.5))
		rabo.scale = Vector3(1, 3, 1)
		rabo.rotation.x = -0.6

func _montar_voador() -> void:
	var cor: Color = _dados["cor"]
	var c := _esfera(0.3, cor, Vector3(0, 1.2, 0))
	c.scale = Vector3(1, 1, 1.1)
	for lado in [-1.0, 1.0]:
		_esfera(0.06, _dados.get("olho", Color(1, 0.3, 0.3)), Vector3(0.11 * lado, 1.28, -0.26))
		var asa := _esfera(0.3, cor.darkened(0.2), Vector3(0.45 * lado, 1.25, 0))
		asa.scale = Vector3(1.4, 0.15, 0.8)
		var tw := asa.create_tween().set_loops()
		tw.tween_property(asa, "rotation:z", 0.6 * lado, 0.12)
		tw.tween_property(asa, "rotation:z", -0.4 * lado, 0.12)

func _montar_lobo(pelo: Color = Color(0.5, 0.55, 0.66)) -> void:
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
	match ia:
		"javali": _ia_javali(delta, alvo, dist, dirn)
		"atirador": _ia_atirador(delta, alvo, dist, dirn)
		_: _ia_lobo(delta, alvo, dist, dirn)
	if _humanoide:
		_humanoide.set("andando", clampf(Vector2(velocity.x, velocity.z).length() / 6.0, 0.0, 1.0))
	_animar(delta)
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
			velocity.x = dirn.x * 2.8 * vel_mult
			velocity.z = dirn.z * 2.8 * vel_mult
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
					alvo.call("receber_dano", dano, self)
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
		velocity.x = dirn.x * 6.2 * vel_mult
		velocity.z = dirn.z * 6.2 * vel_mult
		_corpo.position.y = abs(sin(_tempo * 14.0)) * 0.08
	else:
		velocity.x = 0.0
		velocity.z = 0.0
		if _cd_mordida <= 0.0:
			_cd_mordida = 1.2
			_corpo.position.z = -0.3
			var tw := create_tween()
			tw.tween_property(_corpo, "position:z", 0.0, 0.25)
			if _humanoide:
				_humanoide.call("golpe")
			_tocar_acao("Bite_Front", 0.6)
			if alvo.has_method("receber_dano"):
				alvo.call("receber_dano", dano, self)

## Atirador: mantém distância e arremessa um projétil que leva um tempo para chegar.
func _ia_atirador(delta: float, alvo: Node3D, dist: float, dirn: Vector3) -> void:
	if _recuo(delta):
		return
	_virar(dirn, delta, 8.0)
	var quer := 0.0
	if dist > 10.0:
		quer = 1.0
	elif dist < 6.0:
		quer = -1.0
	velocity.x = dirn.x * 3.5 * quer * vel_mult
	velocity.z = dirn.z * 3.5 * quer * vel_mult
	_cd_tiro -= delta
	if _cd_tiro <= 0.0 and dist < 16.0:
		_cd_tiro = randf_range(2.0, 2.8)
		_atirar(alvo)

## Arremesso em arco: sai do inimigo e cai onde o alvo ESTAVA (dá para sair da frente).
func _atirar(alvo: Node3D) -> void:
	_tocar_acao("Bite_Front", 0.6)
	if _humanoide:
		_humanoide.call("golpe")
	var s := SphereMesh.new()
	s.radius = 0.18
	s.height = 0.36
	var mi := MeshInstance3D.new()
	mi.mesh = s
	var cor: Color = _dados.get("projetil", Color(1, 0.6, 0.2))
	mi.material_override = Efeitos._mat_brilho(cor)
	get_parent().add_child(mi)
	var inicio := global_position + Vector3(0, 1.2, 0)
	var destino := alvo.global_position + Vector3(0, 0.6, 0)
	var meio := (inicio + destino) / 2.0 + Vector3(0, 2.2, 0)
	mi.global_position = inicio
	var tw := mi.create_tween()
	tw.tween_method(func(k: float):
		mi.global_position = inicio.lerp(meio, k).lerp(meio.lerp(destino, k), k), 0.0, 1.0, 0.95)
	tw.tween_callback(func():
		var ponto := mi.global_position
		mi.queue_free()
		Efeitos.clarao(get_parent(), ponto, 0.8, cor)
		for vitima in [Jogo.jogador, Jogo.tanque]:
			if vitima and is_instance_valid(vitima) and (vitima as Node3D).global_position.distance_to(ponto) < 1.5:
				vitima.call("receber_dano", dano, self))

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
		if estado == "investida" and ia == "javali":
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
	_corpo.scale = Vector3(1.2, 0.85, 1.2) * _escala_base
	var tw := create_tween()
	tw.tween_property(_corpo, "scale", Vector3.ONE * _escala_base, 0.18)
	_tocar_acao("HitRecieve", 0.35)
	_barra.visible = true
	_barra_cheia.visible = true
	var r := clampf(vida / vida_max, 0.0, 1.0)
	_barra_cheia.scale = Vector3(max(r, 0.01), 1, 1)
	if vida <= 0.0:
		_morrer()
	elif randf() < 0.5:
		Som.efeito("monstro_dor", -6.0, 0.2)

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
	Som.efeito("monstro_morre", -3.0, 0.15)
	remove_from_group("inimigo")
	remove_from_group("atingivel")
	collision_layer = 0
	Progresso.ganhar_xp(xp)
	# a sorte do Dario: às vezes o inimigo deixa moedas
	if randf() < 0.35:
		Jogo.ganhar_moedas(randi_range(1, 3) * nivel)
	_barra.visible = false
	_barra_cheia.visible = false
	_estrelas.visible = false
	morreu.emit()
	var tw := create_tween()
	if _anim and _anim.has_animation("Death"):
		_anim.play("Death", 0.1)
		tw.tween_interval(1.1)
	else:
		tw.tween_property(_corpo, "rotation:z", PI / 2.0, 0.3)
		tw.tween_interval(0.6)
	tw.tween_property(_corpo, "scale", Vector3.ONE * 0.01, 0.3)
	tw.tween_callback(queue_free)
