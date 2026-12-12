extends Node3D
## Cena genérica de reino: monta o céu, o chão, a vegetação e a vila a partir da config do capítulo,
## põe o Dario e o grupo, e entrega a história para o script do capítulo
## (res://scripts/capitulos/<reino>.gd).

const C = preload("res://scripts/construtor.gd")
const Jogador = preload("res://scripts/jogador.gd")
const Decoracao = preload("res://scripts/decoracao.gd")
const Grupo = preload("res://scripts/grupo.gd")
const Modelos = preload("res://scripts/modelos.gd")
const Toon = preload("res://scripts/toon.gd")
const Interiores = preload("res://scripts/interiores.gd")
const Estatua = preload("res://scripts/estatua.gd")
const Terreno = preload("res://scripts/terreno.gd")

var jogador: Jogador
var grupo: Grupo
var capitulo: Node
var cfg: Dictionary
var amb: Dictionary

func _ready() -> void:
	Jogo.visible = true
	var caminho := "res://scripts/capitulos/%s.gd" % Progresso.reino
	capitulo = (load(caminho) as GDScript).new()
	capitulo.set("mundo", self)
	cfg = capitulo.call("config")
	Jogo.limpar_mapa(cfg.get("raio", 110.0), cfg.get("chao", Color(0.42, 0.68, 0.34)), Progresso.REINOS[Progresso.reino]["nome"])
	Dialogo.modo_teste = Progresso.flags.has("teste_cap")
	amb = C.ambiente(self)
	_ceu()
	C.chao(self, 700.0, cfg.get("chao", Color(0.42, 0.68, 0.34)))
	var chao_plano := get_child(get_child_count() - 1) as Node3D
	chao_plano.position.y = -0.12
	_bordas()
	var ate_aqui := get_child_count()
	if cfg.has("cidade"):
		_vila()
	jogador = Jogador.new()
	var entrada: Vector3 = cfg.get("entrada", Vector3.ZERO)
	jogador.position = (Progresso.chegada if Progresso.chegada != null else entrada) + Vector3(0, 0.3, 0)
	add_child(jogador)
	jogador._yaw = cfg.get("entrada_yaw", 0.0)
	jogador.modelo.rotation.y = jogador._yaw
	Jogo.ponto_seguro = entrada + Vector3(0, 0.3, 0)
	var interiores := Interiores.new()
	add_child(interiores)
	interiores.montar(self)
	_estatua("entrada", entrada + Vector3(-5, 0, -3), 0.0)
	if cfg.has("cidade"):
		_estatua("vila", (cfg["cidade"] as Vector3) + Vector3(4, 0, 4), PI)
	grupo = Grupo.new()
	add_child(grupo)
	grupo.montar(self, jogador)
	add_child(capitulo)
	capitulo.call("preparar", jogador, grupo)
	capitulo.call("montar")
	_relevo(ate_aqui)
	Som.musica(Progresso.reino)
	_decorar()
	Jogo.vida("Dario", jogador.vida, jogador.vida_max, Color(0.5, 0.85, 0.5))
	Jogo.objetivo("")
	Jogo.hud_nav.banner(Progresso.REINOS[Progresso.reino]["nome"])
	if Progresso.flags.has("foto"):
		_fotos()
		return
	capitulo.call("iniciar")

## Modo de captura (-- foto_cap=N): tira fotos do reino em volta da entrada e sai.
func _fotos() -> void:
	Dialogo.modo_teste = true
	Jogo.bloqueado = true
	var cid = cfg.get("cidade", null)
	var pontos := [[jogador.global_position, 0.0, "entrada"], [jogador.global_position, PI, "entrada_tras"]]
	if cid != null:
		pontos.append([(cid as Vector3) + Vector3(0, 0.3, 12), 0.0, "cidade"])
	await get_tree().create_timer(6.0).timeout
	if Progresso.flags.has("foto_chefe"):
		await _foto_chefe()
		get_tree().quit()
		return
	for p in pontos:
		jogador.teleportar(p[0], p[1])
		jogador._yaw = p[1]
		jogador._pitch = -0.1
		await get_tree().create_timer(2.0).timeout
		get_viewport().get_texture().get_image().save_png("res://_tmp/reino_%s_%s.png" % [Progresso.reino, p[2]])
		print("captura reino ", p[2])
	get_tree().quit()

func _foto_chefe() -> void:
	var cls = null
	var mapa: Dictionary = capitulo.get_script().get_script_constant_map()
	for k in mapa:
		if mapa[k] is GDScript and String(k) != "APELIDOS":
			var inst = (mapa[k] as GDScript).new()
			if inst is CharacterBody3D and inst.get("vida_max") != null:
				cls = inst
				break
			if inst is Node:
				inst.free()
	if cls == null:
		print("sem chefe")
		return
	var ch: Node3D = cls
	capitulo.get("mundo").add_child(ch)
	ch.global_position = jogador.global_position + Vector3(0, 0.5, -9)
	Dialogo.modo_teste = false
	capitulo.set("testando", false)
	Jogo.bloqueado = false
	var job = capitulo.call("apresentar_chefe", ch)
	for k in range(3):
		await get_tree().create_timer(1.1).timeout
		get_viewport().get_texture().get_image().save_png("res://_tmp/chefe_%s_%d.png" % [Progresso.reino, k])
		print("captura chefe ", k)

## Relevo: tudo que foi construído até aqui (vila, capítulo, estátuas) fica em chão plano.
func _relevo(desde: int) -> void:
	var raio: float = cfg.get("raio", 110.0)
	var prot := []
	var visitar := []
	for i in range(desde, get_child_count()):
		visitar.append(get_child(i))
	while not visitar.is_empty():
		var no = visitar.pop_back()
		if no is Interiores:
			continue
		if no is VisualInstance3D and (no as Node3D).is_inside_tree():
			var vi := no as VisualInstance3D
			var bb: AABB = vi.global_transform * vi.get_aabb()
			var c := bb.get_center()
			if bb.size.x < 400.0 and bb.size.z < 400.0 and Vector2(c.x, c.z).length() < raio + 8.0 and c.y < 40.0 and absf(c.x) < 900.0:
				prot.append(Rect2(bb.position.x - 3.0, bb.position.z - 3.0, bb.size.x + 6.0, bb.size.z + 6.0))
		for f in no.get_children():
			visitar.append(f)
	for a in capitulo.call("areas_livres"):
		var p: Vector3 = a[0]
		var r := float(a[1]) + 3.0
		prot.append(Rect2(p.x - r, p.z - r, r * 2.0, r * 2.0))
	var e: Vector3 = cfg.get("entrada", Vector3.ZERO)
	prot.append(Rect2(e.x - 12.0, e.z - 12.0, 24.0, 24.0))
	if cfg.has("cidade"):
		var cc: Vector3 = cfg["cidade"]
		var rc := float(cfg.get("raio_cidade", 20.0)) + 6.0
		prot.append(Rect2(cc.x - rc, cc.z - rc, rc * 2.0, rc * 2.0))
	var t := Terreno.new()
	t.name = "Terreno"
	add_child(t)
	t.montar(raio, cfg.get("chao", Color(0.42, 0.68, 0.34)), prot, float(cfg.get("relevo", 1.0)), hash(Progresso.reino))
	Jogo.terreno = t

func _estatua(qual: String, pos: Vector3, yaw: float) -> void:
	var e := Estatua.new()
	e.id = Progresso.reino + "_" + qual
	e.nome = "Estátua de viagem — " + ("entrada" if qual == "entrada" else "vila")
	e.position = pos
	e.rotation.y = yaw
	add_child(e)
	capitulo.call("livre", pos, 3.0)

func _ceu() -> void:
	var ceu: ProceduralSkyMaterial = amb["ceu"]
	var env: Environment = amb["env"]
	var sol: DirectionalLight3D = amb["sol"]
	ceu.sky_top_color = cfg.get("ceu_topo", ceu.sky_top_color)
	ceu.sky_horizon_color = cfg.get("ceu_horizonte", ceu.sky_horizon_color)
	ceu.ground_horizon_color = ceu.sky_horizon_color
	ceu.ground_bottom_color = cfg.get("chao", Color(0.4, 0.5, 0.4)).darkened(0.2)
	env.fog_light_color = cfg.get("neblina_cor", ceu.sky_horizon_color)
	env.fog_density = cfg.get("neblina", 0.003)
	env.ambient_light_energy = cfg.get("ambiente", 0.25)
	env.ssao_enabled = false
	env.adjustment_enabled = true
	env.adjustment_saturation = cfg.get("saturacao", 1.12)
	env.adjustment_contrast = 1.05
	sol.light_color = cfg.get("sol_cor", Color(1.0, 0.94, 0.84))
	sol.light_energy = cfg.get("sol_energia", 0.9)
	sol.rotation_degrees = cfg.get("sol_angulo", Vector3(-48, -35, 0))

## Montanhas ao longe e uma parede invisível no limite da área.
func _bordas() -> void:
	var raio: float = cfg.get("raio", 110.0)
	var cor_morro: Color = cfg.get("morros", cfg.get("chao", Color(0.4, 0.55, 0.35)).darkened(0.25))
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(Progresso.reino)
	for i in range(28):
		var a := TAU * i / 28.0 + rng.randf_range(-0.05, 0.05)
		var d := raio + rng.randf_range(12.0, 30.0)
		var alt := rng.randf_range(25.0, 60.0) * float(cfg.get("altura_morros", 1.0))
		var cone := CylinderMesh.new()
		cone.top_radius = rng.randf_range(2.0, 6.0)
		cone.bottom_radius = rng.randf_range(22.0, 34.0)
		cone.height = alt
		cone.radial_segments = 10
		C.visual(self, cone, cor_morro.lerp(cfg.get("ceu_horizonte", Color.WHITE), rng.randf_range(0.0, 0.25)), Vector3(cos(a) * d, alt / 2.0 - 2.0, sin(a) * d), 0.0)
	# parede invisível
	for i in range(36):
		var a := TAU * i / 36.0
		C.colisao(self, Vector3(raio * TAU / 36.0 + 2.0, 12.0, 2.0), Vector3(cos(a) * raio, 6.0, sin(a) * raio), -a + PI / 2.0)

## Vila: casas do kit em volta de uma praça.
func _vila() -> void:
	var centro: Vector3 = cfg["cidade"]
	var n: int = cfg.get("casas", 7)
	var raio: float = cfg.get("raio_cidade", 20.0)
	var praca := C.piso(self, Vector2(raio * 1.4, raio * 1.4), centro + Vector3(0, 0.02, 0), cfg.get("piso", Color(0.62, 0.58, 0.52)))
	C.calcada(praca, 0.33, cfg.get("piso_tom", Color(1.0, 0.96, 0.9)))
	var opc: Dictionary = cfg.get("casa_opc", {})
	var livre: Array = cfg.get("vila_livre", [])   # ângulos (rad) sem casa: entradas
	for i in range(n):
		var a := TAU * (i + 0.5) / n
		var pular := false
		for l in livre:
			if absf(angle_difference(a, float(l))) < 0.45:
				pular = true
		if pular:
			continue
		var pos := centro + Vector3(cos(a), 0, sin(a)) * raio
		var rot := C.direcao_para_yaw(centro - pos)
		if C.casa_vila(self, pos, rot, 3 + (i % 2), 3, 1 + (1 if i % 3 == 0 else 0), 100 + i + hash(Progresso.reino) % 50, opc) == null:
			C.predio(self, pos, rot, Vector3(6, 5, 6), cfg.get("parede", Color(0.9, 0.85, 0.75)), cfg.get("telhado", Color(0.6, 0.3, 0.25)))

func _decorar() -> void:
	var d := Decoracao.new()
	d.alvo = jogador
	add_child(d)
	var raio: float = cfg.get("raio", 110.0)
	var evitar: Array = capitulo.call("areas_livres")
	if cfg.has("cidade"):
		evitar.append([cfg["cidade"], float(cfg.get("raio_cidade", 20.0)) + 6.0])
	evitar.append([cfg.get("entrada", Vector3.ZERO), 5.0])
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(Progresso.reino) + 3
	if cfg.get("grama", true):
		d.grama_e_flores([[Vector3.ZERO, 0.0, raio - 5.0, int(float(cfg.get("n_grama", 3500)) * 1.6)]], evitar, 5)
	var arvores: Array = cfg.get("arvores", ["CommonTree_1", "CommonTree_2", "CommonTree_3"])
	if not arvores.is_empty():
		var area := [[Vector3.ZERO, 0.0, raio - 4.0, int(float(cfg.get("n_arvores", 70)) * 2.2)]]
		d.objetos(arvores, Decoracao.pontos(area, evitar, rng), 0.8 * float(cfg.get("escala_arvores", 1.0)), 1.3 * float(cfg.get("escala_arvores", 1.0)), 0.6, 11)
	var pedras: Array = cfg.get("pedras", ["Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3"])
	if not pedras.is_empty():
		d.objetos(pedras, Decoracao.pontos([[Vector3.ZERO, 0.0, raio - 4.0, int(float(cfg.get("n_pedras", 30)) * 2.0)]], evitar, rng), 0.6, 1.2, 0.8, 12)
	var miudos: Array = cfg.get("miudos", ["Fern_1", "Plant_1_Big", "Mushroom_Common"])
	if not miudos.is_empty():
		d.espalhar(miudos, Decoracao.pontos([[Vector3.ZERO, 0.0, raio - 4.0, int(float(cfg.get("n_miudos", 120)) * 3.0)]], evitar, rng), 0.25, 0.5, 13)
	if cfg.get("nuvens", true):
		d.nuvens(14, 220.0)
	if cfg.get("petalas", false):
		d.petalas()
