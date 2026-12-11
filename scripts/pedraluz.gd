extends Node3D
## Pedraluz, a capital de Vale-Trigo. Etapa 2: Cenas 1 a 4 do Prólogo.

const C = preload("res://scripts/construtor.gd")
const Jogador = preload("res://scripts/jogador.gd")
const Npc = preload("res://scripts/npc.gd")
const Porco = preload("res://scripts/porco.gd")
const Inimigo = preload("res://scripts/inimigo.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const Toon = preload("res://scripts/toon.gd")
const Decoracao = preload("res://scripts/decoracao.gd")
const Boneco = preload("res://scripts/boneco.gd")
const Grupo = preload("res://scripts/grupo.gd")

const CAMPO := Vector3(-26, 0, 78)
const TAVERNA := Vector3(22, 0, 75)
const COLINA := Vector3(58, -9, 88)
const QUARTEL := Vector3(-28, 0, 138)
const CLAREIRA := Vector3(0, 0, 186)

const CARTORIO := Vector3(-21, 0, 0)
const SALA_CARTORIO := Vector3(400, 0, 0)
const PALACIO := Vector3(0, 0, -38)
const SALA_TRONO := Vector3(-400, 0, 0)

const VISUAL := {
	"celestina": {"cor_pele": Color(1, 0.9, 0.82), "cor_cabelo": Color(0.95, 0.8, 0.43), "cor_roupa": Color(0.96, 0.96, 0.98), "cor_detalhe": Color(0.86, 0.7, 0.27), "cor_olhos": Color(0.78, 0.58, 0.15), "cabelo_longo": true, "acessorios": ["capuz", "moeda"], "personagem": "celestina"},
	"rei": {"cor_cabelo": Color(0.36, 0.36, 0.42), "cor_roupa": Color(0.43, 0.2, 0.51), "cor_detalhe": Color(0.96, 0.96, 0.96), "cor_olhos": Color(0.35, 0.27, 0.47), "acessorios": ["coroa", "olheiras"], "personagem": "rei"},
	"arauto": {"cor_cabelo": Color(0.24, 0.16, 0.12), "cor_roupa": Color(0.67, 0.16, 0.2), "cor_detalhe": Color(0.9, 0.75, 0.24), "cor_olhos": Color(0.3, 0.25, 0.2), "acessorios": ["chapeu"]},
	"escriva": {"cor_cabelo": Color(0.6, 0.6, 0.62), "cor_roupa": Color(0.35, 0.31, 0.27), "cor_detalhe": Color(0.55, 0.5, 0.47), "cor_olhos": Color(0.3, 0.3, 0.3), "acessorios": ["coque", "oculos"]},
	"guarda": {"cor_cabelo": Color(0.2, 0.14, 0.1), "cor_roupa": Color(0.45, 0.5, 0.6), "cor_detalhe": Color(0.3, 0.34, 0.45), "cor_olhos": Color(0.25, 0.25, 0.3)},
}

var jogador: Jogador
var porco: Node3D
var arauto: Npc
var escriva: Npc
var rei: Npc
var celestina: Npc = null
var multidao: Array = []
var _celestina_falou := false
var lira: Npc = null
var hilda: Npc = null
var colina: Node3D = null
var _amb := {}
var _teste := false

## O grupo: as companheiras decidem sozinhas (cura, Cataclisma, ronco).
var grupo: Grupo

static func L(quem: String, texto: String, id: String = "") -> Dictionary:
	return {"quem": quem, "texto": texto, "id": id}

func _ready() -> void:
	Jogo.visible = true
	_teste = "teste" in OS.get_cmdline_user_args()
	Dialogo.modo_teste = _teste or Progresso.flags.has("teste_cap")
	Progresso.reino = "pedraluz"
	Som.musica("pedraluz")
	Jogo.limpar_mapa(200.0, Color(0.42, 0.68, 0.34), "Pedraluz")
	_amb = C.ambiente(self)
	C.chao(self, 400.0, Color(0.42, 0.68, 0.34))
	_cidade()
	_cartorio_por_dentro()
	_sala_do_trono()
	_moradores()
	var Interiores = load("res://scripts/interiores.gd")
	var interiores: Node = Interiores.new()
	add_child(interiores)
	interiores.montar(self)
	var Estatua = load("res://scripts/estatua.gd")
	for par in [["praca", Vector3(-5, 0, -10), "praça"], ["estrada", Vector3(5, 0, 40), "estrada sul"], ["campos", CAMPO + Vector3(-12, 0, 0), "campos de trigo"]]:
		var e: Node3D = Estatua.new()
		e.set("id", "pedraluz_" + par[0])
		e.set("nome", "Estátua de viagem — " + par[2])
		e.position = par[1]
		add_child(e)
	_treino()
	_campos()
	jogador = Jogador.new()
	jogador.position = Progresso.chegada if Progresso.chegada != null else Vector3(4, 0.2, 9)
	add_child(jogador)
	grupo = Grupo.new()
	add_child(grupo)
	grupo.jogador = jogador
	jogador.caiu.connect(grupo._dario_caiu)
	grupo.cataclisma_lancado.connect(_cataclisma_caiu)
	Jogo.ponto_seguro = Vector3(4, 0.2, 9)
	_decorar()
	Jogo.vida("Dario", jogador.vida, jogador.vida_max, Color(0.5, 0.85, 0.5))
	if Jogo.etapa >= 10:
		_pos_prologo()
	elif _teste:
		_rodar_teste()
	else:
		_historia()
	if FileAccess.file_exists("res://_tmp/capturar.txt"):
		_capturas()

# ------------------------------------------------------------------ cenário
func _cidade() -> void:
	C.calcada(C.disco(self, 14.0, Vector3.ZERO, Color(0.74, 0.68, 0.6)))
	C.calcada(C.piso(self, Vector2(5, 20), Vector3(0, 0, -23), Color(0.72, 0.66, 0.58)))
	C.calcada(C.piso(self, Vector2(5, 38), Vector3(0, 0, 32), Color(0.72, 0.66, 0.58)))
	C.calcada(C.piso(self, Vector2(8, 5), Vector3(-15.5, 0, 0), Color(0.72, 0.66, 0.58)))
	# fonte
	if C.modelo_fixo(self, "fonte", Vector3.ZERO, 0.0, [C.forma_cilindro(2.5, 0.8, Vector3(0, 0.4, 0)), C.forma_cilindro(0.5, 3.2, Vector3(0, 1.6, 0))]) == null:
		C.cilindro(self, 2.2, 2.4, 0.7, Vector3(0, 0.35, 0), Color(0.78, 0.76, 0.74))
		C.disco(self, 1.95, Vector3(0, 0.64, 0), Color(0.45, 0.75, 0.95))
		C.cilindro(self, 0.3, 0.4, 1.6, Vector3(0, 1.1, 0), Color(0.82, 0.8, 0.78))
	# casas em volta da praça
	var paredes := [Color(0.96, 0.89, 0.78), Color(0.93, 0.92, 0.86), Color(0.97, 0.86, 0.74), Color(0.9, 0.86, 0.8)]
	var telhados := [Color(0.8, 0.36, 0.28), Color(0.32, 0.43, 0.68), Color(0.75, 0.45, 0.24), Color(0.47, 0.28, 0.36)]
	var i := 0
	for graus in [15, 45, 125, 150, 215, 240, 300, 325]:
		var a := deg_to_rad(graus)
		var centro := Vector3(cos(a), 0, sin(a)) * 21.0
		if C.casa_modelo(self, centro, PI / 2.0 - a, i % 4 + 1) == null:
			C.predio(self, centro, PI / 2.0 - a, Vector3(5.5, 4.0, 5.0), paredes[i % 4], telhados[i % 4])
		i += 1
	# cartório (oeste)
	var rot_c := -PI / 2.0
	if C.casa_modelo(self, CARTORIO, rot_c, 4, Vector3(8.0 / 5.5, 1.25, 7.0 / 5.0)) == null:
		C.predio(self, CARTORIO, rot_c, Vector3(8, 5, 7), Color(0.86, 0.74, 0.58), Color(0.4, 0.3, 0.25))
	C.lugar(self, "Cartório de Aventureiros", CARTORIO, 9.0)
	_porta(C.frente(CARTORIO, rot_c, 4.1) + Vector3(0, 1.5, 0), rot_c,
		SALA_CARTORIO + Vector3(0, 0.1, 4), 0.0,
		func(): return Jogo.etapa >= 1,
		[L("Dario", "Agora não, tenho um porco pra pegar!")], Callable())
	# palácio (norte)
	var formas_palacio := [C.forma_caixa(Vector3(18.8, 10, 10.8), Vector3(0, 5, 0))]
	for x in [-9.5, 9.5]:
		for z in [-4.75, 4.75]:
			formas_palacio.append(C.forma_cilindro(2.3, 14.0, Vector3(x, 7.0, z)))
	if _palacio_vila():
		pass
	elif C.modelo_fixo(self, "palacio", PALACIO, PI, formas_palacio) == null:
		C.predio(self, PALACIO, PI, Vector3(18, 9, 10), Color(0.92, 0.9, 0.86), Color(0.32, 0.43, 0.72))
		for x in [-9.5, 9.5]:
			for z in [-33.5, -43.0]:
				C.cilindro(self, 2.0, 2.2, 13.0, Vector3(x, 6.5, z), Color(0.9, 0.88, 0.84))
				C.cone(self, 2.6, 4.0, Vector3(x, 15.0, z), Color(0.32, 0.43, 0.72))
	for k in [1, 2, 3]:
		C.caixa(self, Vector3(8, 0.3 * k, 1.0), Vector3(0, 0.15 * k, -33.0 + 0.5 + (3 - k) * 1.0), Color(0.82, 0.8, 0.78), 0.0, 0.02)
	C.lugar(self, "Palácio Real", Vector3(0, 0, -34), 11.0)
	_porta(Vector3(0, 2.4, -32.6), 0.0,
		SALA_TRONO + Vector3(0, 0.1, 12.5), 0.0,
		func(): return Jogo.etapa >= 2,
		[L("Guarda", "O palácio só abre ao meio-dia, pro sorteio. Volte mais tarde, aventureiro.")],
		_entrou_no_palacio)
	# palanque do Arauto e edital
	if C.modelo_fixo(self, "palanque", Vector3(9, 0, -7), PI * 0.75, [C.forma_caixa(Vector3(3, 0.8, 3), Vector3(0, 0.4, 0))]) == null:
		C.caixa(self, Vector3(3, 0.8, 3), Vector3(9, 0.4, -7), Color(0.6, 0.43, 0.28))
	if C.modelo_fixo(self, "quadro", Vector3(6, 0, -9.5), PI, [C.forma_caixa(Vector3(2.3, 2.4, 0.3), Vector3(0, 1.2, 0))]) == null:
		C.caixa(self, Vector3(2.2, 1.4, 0.2), Vector3(6, 1.3, -9.5), Color(0.55, 0.38, 0.24))
	C.placa(self, "EDITAL: Loteria do Herói", Vector3(6, 2.75, -9.3), 0.0, 40, Color(0.98, 0.95, 0.85))
	# muralha com portão ao sul
	var raio := 46.0
	for g in range(0, 360, 8):
		if abs(g - 90) <= 8:
			continue
		var a2 := deg_to_rad(g)
		var p := Vector3(cos(a2), 0, sin(a2)) * raio
		var mur := C.modelo_fixo(self, "muralha", p, PI / 2.0 - a2, [C.forma_caixa(Vector3(6.9, 5.6, 1.7), Vector3(0, 2.8, 0))])
		if PALACIO_NOVO:
			C.texturizar(mur, "T_Brick", 0.45, Color(0.95, 0.93, 0.9))
		if mur == null:
			C.caixa(self, Vector3(6.8, 5.0, 1.6), p + Vector3(0, 2.5, 0), Color(0.78, 0.75, 0.7), PI / 2.0 - a2, 0.03)
	for x in [-6.5, 6.5]:
		if PALACIO_NOVO and C.casa_vila(self, Vector3(x, 0, raio), 0.0, 4, 4, 3, 120 + int(x), {"tijolo": true, "porta": false, "torre": true}):
			continue
		if C.modelo_fixo(self, "torre_portao", Vector3(x, 0, raio), 0.0, [C.forma_cilindro(1.9, 9.0, Vector3(0, 4.5, 0))]) == null:
			C.cilindro(self, 1.6, 1.8, 8.0, Vector3(x, 4.0, raio), Color(0.8, 0.77, 0.72))
			C.cone(self, 2.1, 2.6, Vector3(x, 9.3, raio), Color(0.8, 0.36, 0.28))
	C.lugar(self, "Portão Sul", Vector3(0, 0, raio), 9.0)
	# feira e bancos em volta da fonte (Fantasy Props MegaKit)
	for b in [Vector3(9.5, 0, 0.5), Vector3(-6.5, 0, 7.5), Vector3(0.5, 0, 9.6).rotated(Vector3.UP, 0.9), Vector3(-6.8, 0, -7.0), Vector3(7.0, 0, -6.8)]:
		C.prop(self, "Bench", b, atan2(-b.x, -b.z), Vector3(2.8, 0.55, 0.55))
	for e in [[Vector3(11.5, 0, 3.5), "Stall_Empty", ["FarmCrate_Apple", "FarmCrate_Carrot"]], [Vector3(12.0, 0, -4.5), "Stall_Cart_Empty", ["Barrel_Apples", "FarmCrate_Apple"]], [Vector3(-11.0, 0, 5.5), "Stall_Empty", ["FarmCrate_Carrot", "Pot_1_Lid"]]]:
		var pe: Vector3 = e[0]
		var r := atan2(-pe.x, -pe.z)
		C.prop(self, e[1], pe, r, Vector3(1.9 if e[1] == "Stall_Empty" else 3.0, 2.6, 1.0))
		var lado := Vector3(cos(r), 0, -sin(r))
		var fr := Vector3(sin(r), 0, cos(r))
		C.prop(self, e[2][0], pe + fr * 0.9 + lado * 0.5, r)
		C.prop(self, e[2][1], pe + fr * 0.9 - lado * 0.5, r + 0.2)
	C.prop(self, "Banner_1", Vector3(-4.2, 0, -30.5), 0.0)
	C.prop(self, "Banner_1", Vector3(4.2, 0, -30.5), 0.0)
	# barris e caixotes pela praça
	for adereco in [["barril", Vector3(7.5, 0, 9.5)], ["barril", Vector3(8.3, 0, 10.4)], ["caixote", Vector3(11.0, 0, 6.5)], ["caixote", Vector3(11.2, 0, 7.6)], ["barril", Vector3(-9.5, 0, -6)], ["caixote", Vector3(-10.4, 0, -7.0)], ["caixote", Vector3(-15.5, 0, 4.5)], ["barril", Vector3(4.5, 0, -27.5)]]:
		var forma: Array = C.forma_cilindro(0.42, 1.0, Vector3(0, 0.5, 0)) if adereco[0] == "barril" else C.forma_caixa(Vector3(0.9, 0.9, 0.9), Vector3(0, 0.45, 0))
		C.modelo_fixo(self, adereco[0], adereco[1], randf() * TAU, [forma], 1.0, 0.015)
	var fim := Area3D.new()
	var fc := CollisionShape3D.new()
	var fb := BoxShape3D.new()
	fb.size = Vector3(10, 4, 2)
	fc.shape = fb
	fim.add_child(fc)
	fim.position = Vector3(0, 2, raio + 3)
	fim.body_entered.connect(_corpo_no_portao)
	add_child(fim)
	# árvores fora da muralha
	var rng := RandomNumberGenerator.new()
	rng.seed = 7
	for n in range(90):
		var a3 := rng.randf() * TAU
		var d := rng.randf_range(52.0, 130.0)
		var pt := Vector3(cos(a3) * d, 0, sin(a3) * d)
		if pt.z > 40.0 and abs(pt.x) < 80.0:
			continue
		C.arvore(self, pt, rng.randf_range(0.9, 1.7))

## Palácio montado com o Medieval Village MegaKit: corpo central de 3 andares, alas e 4 torres.
const PALACIO_NOVO := true

func _palacio_vila() -> bool:
	if not PALACIO_NOVO or not C.Modelos.existe_kit("vila", "Roof_Tower_RoundTiles"):
		return false
	var p := PALACIO
	C.casa_vila(self, p, PI, 8, 10, 3, 101, {"tijolo": true, "chamine": false})
	for lado in [-1.0, 1.0]:
		C.casa_vila(self, p + Vector3(lado * 7.0, 0, -0.5), PI, 6, 8, 2, 102 + int(lado), {"tijolo": true, "porta": false})
		for z in [3.0, -4.0]:
			C.casa_vila(self, p + Vector3(lado * 11.0, 0, z), PI, 4, 4, 4, 110 + int(lado * 3.0 + z), {"tijolo": true, "porta": false, "torre": true})
	# estandartes vermelhos na fachada
	for x in [-2.6, 2.6]:
		var bm := BoxMesh.new()
		bm.size = Vector3(0.9, 2.4, 0.05)
		var e := C.visual(self, bm, Color(0.75, 0.15, 0.2), p + Vector3(x, 5.0, 5.35), 0.0)
		e.name = "Estandarte"
	return true

func _porta(pos: Vector3, rot_y: float, destino: Vector3, yaw: float, condicao: Callable, bloqueio: Array, ao_entrar: Callable) -> void:
	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = Vector3(2.6, 3.0, 1.2)
	col.shape = bs
	area.add_child(col)
	area.position = pos
	area.rotation.y = rot_y
	area.body_entered.connect(_corpo_na_porta.bind(destino, yaw, condicao, bloqueio, ao_entrar))
	add_child(area)

func _corpo_na_porta(corpo: Node3D, destino: Vector3, yaw: float, condicao: Callable, bloqueio: Array, ao_entrar: Callable) -> void:
	if corpo == jogador:
		_usar_porta(destino, yaw, condicao, bloqueio, ao_entrar)

func _corpo_no_portao(corpo: Node3D) -> void:
	if corpo == jogador:
		_fim_da_etapa()

func _entrou_no_palacio() -> void:
	if Jogo.etapa == 2:
		_cena_sorteio()

func _usar_porta(destino: Vector3, yaw: float, condicao: Callable, bloqueio: Array, ao_entrar: Callable) -> void:
	if Time.get_ticks_msec() - Jogo.ultimo_teleporte_ms < 900 or not Jogo.pode_controlar():
		return
	Jogo.ultimo_teleporte_ms = Time.get_ticks_msec()
	if condicao.is_valid() and not condicao.call():
		await Dialogo.falar(bloqueio)
		return
	Jogo.bloqueado = true
	var nome_dest := "Pedraluz"
	if destino.distance_to(SALA_CARTORIO) < 60.0:
		nome_dest = "Cartório de Aventureiros"
	elif destino.distance_to(SALA_TRONO) < 60.0:
		nome_dest = "Palácio Real"
	Som.efeito("porta_abre", -3.0)
	await Jogo.carregar(nome_dest)
	jogador.teleportar(destino, yaw)
	await get_tree().physics_frame
	await Jogo.carregado(0.5 if _teste else 0.7)
	Jogo.bloqueado = false
	Jogo.ultimo_teleporte_ms = Time.get_ticks_msec()
	if ao_entrar.is_valid():
		ao_entrar.call()

func _cartorio_por_dentro() -> void:
	var s := SALA_CARTORIO
	C.piso(self, Vector2(60, 60), s + Vector3(0, -0.06, 0), Color(0.36, 0.3, 0.28))
	C.sala(self, s, 14.0, 12.0, 5.0, Color(0.82, 0.68, 0.5), Color(0.55, 0.38, 0.27))
	C.caixa(self, Vector3(9, 1.1, 1.0), s + Vector3(0, 0.55, -2.0), Color(0.48, 0.32, 0.22))
	for k in range(6):
		C.caixa(self, Vector3(0.7, 0.08, 0.5), s + Vector3(-3.2 + k * 0.03, 1.14 + k * 0.08, -2.0), Color(0.96, 0.94, 0.86), 0.0, 0.006)
	for x in [-5.5, -3.5, 3.5, 5.5]:
		if C.prop(self, "Bookcase_2", s + Vector3(x, 0, -5.75), 0.0, Vector3(1.5, 2.6, 0.45), 1.15) == null:
			C.caixa(self, Vector3(1.6, 3.4, 0.6), s + Vector3(x, 1.7, -5.6), Color(0.45, 0.3, 0.2))
	C.prop(self, "Book_Stack_1", s + Vector3(-1.8, 1.1, -2.0), 0.3)
	C.prop(self, "Book_Stack_2", s + Vector3(2.6, 1.1, -2.1), -0.5)
	C.prop(self, "CandleStick_Triple", s + Vector3(1.2, 1.1, -2.2), 0.0)
	C.prop(self, "Coin_Pile_2", s + Vector3(3.6, 1.1, -1.9), 0.0)
	C.prop(self, "BookStand", s + Vector3(-6.0, 0, 2.0), PI / 2.0, Vector3(0.5, 1.4, 0.5))
	C.prop(self, "Chest_Wood", s + Vector3(6.0, 0, 1.5), -PI / 2.0, Vector3(1.3, 0.7, 0.8))
	C.prop(self, "Chandelier", s + Vector3(0, 5.0, 0.5), 0.0)
	for x in [-4.5, 4.5]:
		C.prop(self, "Bench", s + Vector3(x, 0, 3.0), PI / 2.0, Vector3(2.8, 0.55, 0.55), 0.8)
	C.placa(self, "CANCELAMENTOS: FILA AO LADO", s + Vector3(0, 3.6, -5.7), 0.0, 48)
	escriva = _npc("Escrivã", VISUAL["escriva"], s + Vector3(0, 0, -3.2), PI)
	escriva.raio = 3.4
	escriva.acao = _falar_escriva
	_porta(s + Vector3(0, 1.5, 6.7), 0.0, C.frente(CARTORIO, -PI / 2.0, 6.2) + Vector3(0, 0.1, 0), -PI / 2.0, Callable(), [], Callable())

func _sala_do_trono() -> void:
	var s := SALA_TRONO
	C.piso(self, Vector2(70, 70), s + Vector3(0, -0.06, 0), Color(0.3, 0.26, 0.34))
	C.sala(self, s, 22.0, 30.0, 7.0, Color(0.62, 0.5, 0.72), Color(0.6, 0.56, 0.64))
	C.piso(self, Vector2(4, 25), s + Vector3(0, 0.0, 2.0), Color(0.72, 0.2, 0.26))
	for x in [-6.5, 6.5]:
		for z in [-8.0, -2.0, 4.0, 10.0]:
			C.cilindro(self, 0.55, 0.65, 7.0, s + Vector3(x, 3.5, z), Color(0.88, 0.86, 0.92))
	C.caixa(self, Vector3(8, 0.6, 4), s + Vector3(0, 0.3, -11.5), Color(0.8, 0.74, 0.6))
	if C.modelo_fixo(self, "trono", s + Vector3(0, 0.6, -12.5), PI, [C.forma_caixa(Vector3(1.8, 2.6, 0.4), Vector3(0, 1.3, 0.5))], 1.0, 0.015) == null:
		C.caixa(self, Vector3(2.4, 3.0, 0.6), s + Vector3(0, 2.1, -13.0), Color(0.95, 0.75, 0.3))
		C.caixa(self, Vector3(1.8, 0.5, 1.2), s + Vector3(0, 0.85, -12.3), Color(0.72, 0.18, 0.26))
	var urna := CylinderMesh.new()
	urna.top_radius = 0.3
	urna.bottom_radius = 0.4
	urna.height = 0.8
	C.visual(self, urna, Color(0.95, 0.75, 0.3), s + Vector3(2.4, 1.0, -10.5), 0.02)
	var cfg_rei: Dictionary = VISUAL["rei"].duplicate()
	cfg_rei["sentado"] = true
	rei = _npc("Rei Aldemar III", cfg_rei, s + Vector3(0, 0.62, -12.15), PI)
	rei.falas = [L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente.")]
	var rng := RandomNumberGenerator.new()
	rng.seed = 3
	for x in [-5.0, -3.6, -2.2, 2.2, 3.6, 5.0]:
		for z in [-5.5, -3.0]:
			var cfg := {"cor_cabelo": Color(rng.randf(), rng.randf() * 0.6, rng.randf() * 0.4), "cor_roupa": Color(rng.randf_range(0.2, 0.8), rng.randf_range(0.2, 0.7), rng.randf_range(0.2, 0.8)), "cor_detalhe": Color(rng.randf_range(0.2, 0.6), rng.randf_range(0.2, 0.5), rng.randf_range(0.2, 0.5)), "cabelo_longo": rng.randf() < 0.4}
			var m := _npc("Aventureiro", cfg, s + Vector3(x + rng.randf_range(-0.3, 0.3), 0, z), PI, false)
			multidao.append(m)
	_porta(s + Vector3(0, 1.5, 15.7), 0.0, Vector3(0, 0.1, -28.0), PI, Callable(), [], _saiu_do_palacio)

func _npc(nome: String, cfg: Dictionary, pos: Vector3, virado: float, conversavel: bool = true) -> Npc:
	var n := Npc.new()
	n.nome = nome
	n.cfg = cfg
	n.position = pos
	n.virado = virado
	n.conversavel = conversavel
	add_child(n)
	return n

func _moradores() -> void:
	arauto = _npc("Arauto", VISUAL["arauto"], Vector3(9, 0.8, -7), PI * 0.75)
	arauto.falas = [L("Arauto", "Todo aventureiro registrado concorre! Que o destino escolha o mais... disponível!")]
	var guarda := _npc("Guarda", VISUAL["guarda"], Vector3(5.2, 0, -31.0), PI)
	guarda.acao = func():
		if Jogo.etapa < 2:
			await Dialogo.falar([L("Guarda", "O palácio só abre ao meio-dia, pro sorteio.")])
		else:
			await Dialogo.falar([L("Guarda", "Boa sorte, Herói. Sinceramente. De verdade.")])
	var padeiro := _npc("Padeiro", {"cor_cabelo": Color(0.3, 0.2, 0.15), "cor_roupa": Color(0.95, 0.95, 0.92), "cor_detalhe": Color(0.75, 0.6, 0.45)}, Vector3(10, 0, 8), -PI * 0.75)
	padeiro.falas = [L("Padeiro", "Ninguém quer ser herói. O último candidato se fingiu de batata pra fugir do alistamento.")]
	var senhora := _npc("Senhora", {"cor_cabelo": Color(0.85, 0.85, 0.88), "cor_roupa": Color(0.55, 0.35, 0.55), "cor_detalhe": Color(0.4, 0.3, 0.4), "acessorios": ["coque"]}, Vector3(-8, 0, 9), PI * 0.75)
	senhora.falas = [L("Senhora", "Rapaz, da próxima vez que for pegar um porco, confira se é um porco.")]
	var ferreiro := _npc("Ferreiro", {"cor_cabelo": Color(0.15, 0.1, 0.08), "cor_roupa": Color(0.4, 0.3, 0.25), "cor_detalhe": Color(0.25, 0.2, 0.18)}, Vector3(12, 0, -1), -PI / 2.0)
	ferreiro.falas = [L("Ferreiro", "Loteria do Herói... No meu tempo, herói se candidatava. Hoje é no sorteio.")]

## Campo de treino na praça: bonecos de palha para testar os golpes.
const TREINO := Vector3(-5.6, 0, 12.4)
var _dica_treino := false

func _treino() -> void:
	for p in [Vector3(0.6, 0, -1.4), Vector3(-1.6, 0, 0.2), Vector3(1.0, 0, 1.4)]:
		var b := Boneco.new()
		b.position = TREINO + p
		b.rotation.y = randf() * TAU
		add_child(b)
	C.lugar(self, "Campo de Treino", TREINO, 8.0)
	_area(TREINO, Vector3(8, 4, 8), _mostrar_dica_treino)

func _mostrar_dica_treino() -> void:
	if _dica_treino or _teste:
		return
	_dica_treino = true
	Jogo.toast("Treino: clique = sequência de golpes  •  segurar = golpe carregado", Color(1, 0.92, 0.6))
	Jogo.toast("correndo + clique = estocada  •  botão direito = rolar  •  Tab = travar alvo", Color(1, 0.92, 0.6))

# ------------------------------------------------------------------ história
func _historia() -> void:
	Jogo.bloqueado = true
	await get_tree().create_timer(0.6).timeout
	Jogo.aviso("PRÓLOGO", Color(1, 0.86, 0.45), 72, 1.4)
	await get_tree().create_timer(2.2).timeout
	Jogo.aviso("Pedraluz, capital de Vale-Trigo", Color(1, 1, 1), 40, 1.6)
	await get_tree().create_timer(1.6).timeout
	Jogo.bloqueado = false
	# Cena 1: o porco
	porco = Porco.new()
	porco.position = Vector3(1, 0, 6)
	add_child(porco)
	Jogo.objetivo("Pegue o porco fugido! (5 moedas)")
	await Dialogo.falar([L("Dario", "Volta aqui, seu presunto ambulante! São cinco moedas se eu te pegar!", "DAR_P_001")])
	await porco.pego
	Jogo.bloqueado = true
	await Dialogo.falar([L("Dario", "Peguei! ...Não, peguei a perna de uma senhora. Desculpa, senhora!", "DAR_P_002")])
	porco.fugir_de_vez(Vector3(0, 0, 80))
	Jogo.bloqueado = false
	# o Arauto
	await get_tree().create_timer(0.8).timeout
	Jogo.bloqueado = true
	arauto.olhar_para(jogador.global_position)
	await Dialogo.falar([
		L("Arauto", "Atenção, povo de Pedraluz! Por decreto de Sua Majestade, o Rei Aldemar Terceiro, fica criada a Loteria do Herói!", "ARA_P_001"),
		L("Arauto", "Todo aventureiro registrado concorre! O sorteado receberá o título de Herói Oficial e a honra de derrotar o Rei Demônio!", "ARA_P_002"),
		L("Dario", "Honra. Quando eles falam \"honra\", é porque não tem pagamento.", "DAR_P_003"),
		L("Arauto", "O sorteio acontece hoje, ao meio-dia, no palácio!", "ARA_P_003"),
		L("Dario", "Beleza. É só eu cancelar meu registro de aventureiro antes do meio-dia. Fácil.", "DAR_P_004"),
	])
	Jogo.bloqueado = false
	Jogo.etapa = 1
	Jogo.objetivo("Cancele seu registro no Cartório de Aventureiros (oeste da praça)")

func _falar_escriva() -> void:
	if Jogo.etapa != 1:
		await Dialogo.falar([L("Escrivã", "Próximo!")])
		return
	Jogo.bloqueado = true
	await Dialogo.falar([
		L("Escrivã", "Cancelamento de registro? Formulário 7-B, em três vias, com firma reconhecida.", "ESC_P_001"),
		L("Dario", "E onde eu reconheço firma?", "DAR_P_005"),
		L("Escrivã", "Na fila ao lado. Previsão de atendimento: depois de amanhã.", "ESC_P_002"),
		L("Dario", "O sorteio é hoje!", "DAR_P_006"),
		L("Escrivã", "Então parabéns. O senhor está concorrendo.", "ESC_P_003"),
	])
	Jogo.aviso("CONCORRENDO", Color(0.85, 0.16, 0.16), 90, 1.4)
	await get_tree().create_timer(1.8).timeout
	Jogo.bloqueado = false
	Jogo.etapa = 2
	Jogo.objetivo("Vá ao Palácio Real (norte da praça): o sorteio é ao meio-dia")

func _cena_sorteio() -> void:
	Jogo.bloqueado = true
	jogador.teleportar(SALA_TRONO + Vector3(-0.8, 0.1, -3.0), 0.0)
	await get_tree().create_timer(0.8).timeout
	await Dialogo.falar([
		L("Rei Aldemar III", "Bom dia... ou boa tarde. Que horas são? Não importa. Vamos ao sorteio.", "REI_P_001"),
		L("Rei Aldemar III", "E o Herói Oficial do reino é...", "REI_P_002"),
	])
	var papel := Jogo.quadro("", ["            DARIO            "])
	await get_tree().create_timer(1.4).timeout
	await Dialogo.falar([
		L("Rei Aldemar III", "Dario. Sem sobrenome, sem família, sem... perfeito. Quer dizer, que honra!", "REI_P_003"),
		L("Dario", "Não. Não, não, não. Tem algum engano. Eu nunca ganho nada!", "DAR_P_007"),
		L("Dario", "...Mentira. Eu ganho tudo. Só hoje achei três moedas no chão.", "DAR_P_008"),
		L("Dario", "Alguém quer trocar? Eu pago! Dou o porco de brinde!", "DAR_P_009"),
	])
	Jogo.fechar_quadro(papel)
	for m in multidao:
		var alvo: Vector3 = SALA_TRONO + Vector3(randf_range(-1.0, 1.0), 0, 17.0)
		m.olhar_para(alvo)
		m.modelo.andando = 1.0
		var tw := create_tween()
		tw.tween_property(m, "global_position", alvo, randf_range(1.0, 1.6))
		tw.tween_callback(m.queue_free)
	await Dialogo.falar([L("", "A multidão inteira foge do salão.")])
	multidao.clear()
	jogador.teleportar(SALA_TRONO + Vector3(0, 0.1, -7.0), 0.0)
	await Dialogo.falar([
		L("Rei Aldemar III", "Herói Dario, o reino conta com você. Aqui está o seu Kit do Herói.", "REI_P_004"),
		L("Dario", "Uma espada enferrujada, cinquenta moedas e um mapa desenhado à mão. Isso aqui é o castelo do Rei Demônio ou uma batata?", "DAR_P_010"),
	])
	Jogo.ganhar_moedas(50)
	await get_tree().create_timer(1.0).timeout
	await Dialogo.falar([
		L("Rei Aldemar III", "É uma estimativa. Ninguém volta de lá pra confirmar.", "REI_P_005"),
		L("Dario", "Muito animador, Majestade.", "DAR_P_011"),
		L("Rei Aldemar III", "Só falta assinar o seu decreto... pronto. Perdão pela mancha, derramei chá de camomila. Sem ele eu não aguento o dia.", "REI_P_006"),
		L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente. De verdade. Muita.", "REI_P_007"),
		L("Dario", "Ele disse boa sorte três vezes. Isso nunca é bom sinal.", "DAR_P_012"),
	])
	Jogo.etapa = 3
	Jogo.objetivo("Saia do palácio")
	Jogo.bloqueado = false

func _saiu_do_palacio() -> void:
	if Jogo.etapa == 3 and celestina == null:
		celestina = _npc("Celestina", VISUAL["celestina"], Vector3(3.0, 0, -24.0), PI)
		celestina.acao = _cena_celestina
		Jogo.objetivo("Alguém está esperando perto do palácio...")

func _checar_celestina() -> void:
	if celestina and not _celestina_falou and Jogo.pode_controlar():
		if celestina.global_position.distance_to(jogador.global_position) < 5.0:
			_cena_celestina()

func _cena_celestina() -> void:
	if _celestina_falou:
		return
	_celestina_falou = true
	Jogo.bloqueado = true
	celestina.olhar_para(jogador.global_position)
	await Dialogo.falar([
		L("Celestina", "Que a luz dos céus o abençoe, Herói Oficial!", "CEL_P_001"),
		L("Dario", "Até que enfim alguém simpático hoje.", "DAR_P_013"),
		L("Celestina", "Sou Celestina, archpriest da Igreja de Pedraluz. Soube que o Herói Oficial recebe verba da Igreja para despesas de cura.", "CEL_P_002"),
		L("Dario", "E você soube disso quando?", "DAR_P_014"),
		L("Celestina", "Há sete minutos. Vim correndo.", "CEL_P_003"),
	])
	var tabela := Jogo.quadro("TABELA DE SERVIÇOS", ["Arranhão ..................... 2 moedas", "Osso quebrado .............. 20 moedas", "Ressurreição ....................... ???"])
	await Dialogo.falar([
		L("Celestina", "Aqui está minha tabela. Cura de arranhão: duas moedas. Osso quebrado: vinte. Ressurreição...", "CEL_P_004"),
		L("Dario", "Quanto custa uma ressurreição?", "DAR_P_015"),
		L("Celestina", "Depende de quanto você gostava da pessoa.", "CEL_P_005"),
		L("Dario", "Você cobra até dos colegas de grupo?", "DAR_P_016"),
		L("Celestina", "Claro que não! Colega de grupo tem dez por cento de desconto.", "CEL_P_006"),
		L("Dario", "Bem-vinda ao grupo, eu acho.", "DAR_P_017"),
	])
	Jogo.fechar_quadro(tabela)
	Jogo.aviso("Celestina entrou no grupo!", Color(0.96, 0.8, 0.35), 48, 1.6)
	celestina.entrar_no_grupo(jogador, 2.2)
	grupo.registrar("Celestina", celestina)
	Jogo.etapa = 4
	Jogo.objetivo("Saia da cidade pelo Portão Sul")
	Jogo.bloqueado = false

func _fim_da_etapa() -> void:
	if Jogo.etapa < 4:
		if Jogo.pode_controlar():
			await Dialogo.falar([L("Dario", "Ainda não dá pra fugir da cidade... quer dizer, sair.")])
		return
	if Jogo.etapa == 4:
		Jogo.etapa = 5
		Jogo.objetivo("Atravesse os campos de trigo (a oeste da estrada)")

# ================================================================== fora da cidade
func _area(pos: Vector3, tam: Vector3, chamada: Callable) -> void:
	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = tam
	col.shape = bs
	area.add_child(col)
	area.position = pos
	area.body_entered.connect(_corpo_na_area.bind(chamada))
	add_child(area)

func _corpo_na_area(corpo: Node3D, chamada: Callable) -> void:
	if corpo == jogador:
		chamada.call()

func _campos() -> void:
	# estrada pro sul
	C.piso(self, Vector2(5, 146), Vector3(0, -0.03, 124), Color(0.72, 0.64, 0.5))
	# campo de trigo com cerca de pedra
	C.piso(self, Vector2(38, 36), CAMPO, Color(0.86, 0.72, 0.36))
	# trigo: talo fino + espiga dourada, balançando com o vento
	var talo := CylinderMesh.new()
	talo.top_radius = 0.012
	talo.bottom_radius = 0.018
	talo.height = 0.85
	talo.radial_segments = 4
	var espiga := SphereMesh.new()
	espiga.radius = 0.05
	espiga.height = 0.24
	espiga.radial_segments = 6
	espiga.rings = 4
	var rng := RandomNumberGenerator.new()
	rng.seed = 11
	var n_trigo := 4200
	var mm_talo := MultiMesh.new()
	mm_talo.transform_format = MultiMesh.TRANSFORM_3D
	mm_talo.mesh = talo
	mm_talo.instance_count = n_trigo
	var mm_esp := MultiMesh.new()
	mm_esp.transform_format = MultiMesh.TRANSFORM_3D
	mm_esp.mesh = espiga
	mm_esp.instance_count = n_trigo
	for i in range(n_trigo):
		var alt := rng.randf_range(0.8, 1.2)
		var base := CAMPO + Vector3(rng.randf_range(-18, 18), 0.0, rng.randf_range(-17, 17))
		var incl := Basis(Vector3.UP, rng.randf() * TAU).rotated(Vector3.RIGHT, rng.randf_range(-0.18, 0.18))
		mm_talo.set_instance_transform(i, Transform3D(incl.scaled(Vector3(1, alt, 1)), base + incl * Vector3(0, 0.425 * alt, 0)))
		mm_esp.set_instance_transform(i, Transform3D(incl, base + incl * Vector3(0, 0.85 * alt + 0.08, 0)))
	var trigo := MultiMeshInstance3D.new()
	trigo.multimesh = mm_talo
	trigo.material_override = Toon.material(Color(0.78, 0.72, 0.36), 0.0, Color(0.6, 0.55, 0.5), 0.25, -0.43)
	trigo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(trigo)
	var espigas := MultiMeshInstance3D.new()
	espigas.multimesh = mm_esp
	espigas.material_override = Toon.material(Color(0.97, 0.78, 0.32), 0.0, Color(0.75, 0.55, 0.45), 0.21, -1.0)
	add_child(espigas)
	var cercas := [
		[Vector3(-19, 0, -18.5), Vector3(19, 0, -18.5)],
		[Vector3(-19, 0, 18.5), Vector3(19, 0, 18.5)],
		[Vector3(-19.3, 0, -18.5), Vector3(-19.3, 0, 18.5)],
		[Vector3(19.3, 0, -18), Vector3(19.3, 0, -4)],
		[Vector3(19.3, 0, 4), Vector3(19.3, 0, 18)],
		[Vector3(-9, 0, 2), Vector3(1, 0, 2)],
	]
	for c in cercas:
		var a: Vector3 = CAMPO + c[0]
		var b: Vector3 = CAMPO + c[1]
		var meio := (a + b) / 2.0
		var dd := b - a
		var tam := Vector3(dd.length(), 1.1, 0.6) if abs(dd.x) > abs(dd.z) else Vector3(0.6, 1.1, dd.length())
		if C.fileira(self, "cerca", a, b, 4.0):
			C.colisao(self, tam, meio + Vector3(0, 0.55, 0))
		else:
			C.caixa(self, tam, meio + Vector3(0, 0.55, 0), Color(0.66, 0.66, 0.68))
	C.lugar(self, "Campos de Trigo", CAMPO, 20.0)
	_area(CAMPO + Vector3(6, 2, 0), Vector3(26, 4, 30), _entrou_no_campo)
	# taverna do Javali Bêbado e a colina atrás
	if C.casa_modelo(self, TAVERNA, PI / 2.0, 3, Vector3(10.0 / 5.5, 1.25, 8.0 / 5.0)) == null:
		C.predio(self, TAVERNA, PI / 2.0, Vector3(10, 5, 8), Color(0.84, 0.68, 0.48), Color(0.6, 0.25, 0.2))
	C.lugar(self, "Taverna do Javali Bêbado", TAVERNA, 10.0)
	if C.modelo_fixo(self, "quadro", TAVERNA + Vector3(-8, 0, -6.5), PI / 2.0, [C.forma_caixa(Vector3(2.3, 2.4, 0.3), Vector3(0, 1.2, 0))]) == null:
		C.caixa(self, Vector3(0.2, 1.6, 2.4), TAVERNA + Vector3(-8, 1.2, -6.5), Color(0.55, 0.38, 0.24), PI / 2.0)
	C.placa(self, "PROCURA-SE GRUPO", TAVERNA + Vector3(-8.2, 2.75, -6.5), -PI / 2.0, 40)
	_area(TAVERNA + Vector3(-8, 2, -5), Vector3(8, 4, 8), _chegou_na_taverna)
	colina = C.solido(self, _esfera_mesh(20.0), _esfera_forma(20.0), Color(0.36, 0.62, 0.32), COLINA, 0.0, 0.05)
	for k in range(5):
		var ang := TAU * k / 5.0
		var arv := Node3D.new()
		colina.add_child(arv)
		arv.position = Vector3(cos(ang) * 7.0, 18.5, sin(ang) * 7.0)
		var copa := C.visual(arv, _esfera_mesh(1.4), Color(0.3, 0.55, 0.3), Vector3(0, 2.2, 0), 0.04)
		copa.scale = Vector3(1, 1.2, 1)
		var tronco := CylinderMesh.new()
		tronco.top_radius = 0.25
		tronco.bottom_radius = 0.35
		tronco.height = 2.0
		C.visual(arv, tronco, Color(0.5, 0.33, 0.22), Vector3(0, 1.0, 0), 0.03)
	# quartel do exército (paliçada com tendas)
	var cor_pau := Color(0.55, 0.38, 0.24)
	var muros := [
		[Vector3(-13, 0, -11), Vector3(13, 0, -11)],
		[Vector3(-13, 0, 11), Vector3(13, 0, 11)],
		[Vector3(-13, 0, -11), Vector3(-13, 0, 11)],
		[Vector3(13, 0, -11), Vector3(13, 0, -3)],
		[Vector3(13, 0, 3), Vector3(13, 0, 11)],
	]
	for m in muros:
		var a2: Vector3 = QUARTEL + m[0]
		var b2: Vector3 = QUARTEL + m[1]
		var dd2 := b2 - a2
		var tam2 := Vector3(dd2.length(), 3, 0.8) if abs(dd2.x) > abs(dd2.z) else Vector3(0.8, 3, dd2.length())
		if C.fileira(self, "palicada", a2, b2, 4.0):
			C.colisao(self, tam2, (a2 + b2) / 2.0 + Vector3(0, 1.5, 0))
		else:
			C.caixa(self, tam2, (a2 + b2) / 2.0 + Vector3(0, 1.5, 0), cor_pau)
	C.piso(self, Vector2(26, 22), QUARTEL, Color(0.72, 0.66, 0.56))
	C.piso(self, Vector2(16, 4), QUARTEL + Vector3(21, 0, 0), Color(0.72, 0.64, 0.5))
	C.lugar(self, "Quartel de Pedraluz", QUARTEL, 14.0)
	for t in [Vector3(-8, 0, -6), Vector3(-8, 0, 6), Vector3(0, 0, -7), Vector3(0, 0, 7)]:
		if C.modelo_fixo(self, "tenda", QUARTEL + t, PI / 2.0, [C.forma_caixa(Vector3(3.4, 2.4, 4.0), Vector3(0, 1.2, 0))]) == null:
			var tenda := PrismMesh.new()
			tenda.size = Vector3(3.6, 2.6, 4.0)
			C.visual(self, tenda, Color(0.78, 0.74, 0.62), QUARTEL + t + Vector3(0, 1.3, 0), 0.04)
	_area(QUARTEL + Vector3(4, 2, 0), Vector3(14, 4, 14), _chegou_no_quartel)
	for adereco in [["barril", QUARTEL + Vector3(10, 0, -9)], ["barril", QUARTEL + Vector3(10.9, 0, -8.4)], ["caixote", QUARTEL + Vector3(-11, 0, 9)], ["caixote", QUARTEL + Vector3(-11, 0, 7.9)], ["barril", TAVERNA + Vector3(-5, 0, 4.5)], ["barril", TAVERNA + Vector3(-5.6, 0, 5.4)], ["caixote", TAVERNA + Vector3(-4.8, 0, -5.2)]]:
		var forma2: Array = C.forma_cilindro(0.42, 1.0, Vector3(0, 0.5, 0)) if adereco[0] == "barril" else C.forma_caixa(Vector3(0.9, 0.9, 0.9), Vector3(0, 0.45, 0))
		C.modelo_fixo(self, adereco[0], adereco[1], randf() * TAU, [forma2], 1.0, 0.015)
	# clareira do acampamento
	C.disco(self, 7.0, CLAREIRA, Color(0.5, 0.62, 0.36))
	_area(CLAREIRA + Vector3(0, 2, 0), Vector3(12, 4, 12), _chegou_na_clareira)
	# árvores em volta da área de fora
	for i in range(70):
		var p := Vector3(rng.randf_range(-75, 75), 0, rng.randf_range(50, 200))
		if abs(p.x) < 6.0:
			continue
		if p.distance_to(CAMPO) < 24.0 or p.distance_to(TAVERNA) < 10.0 or p.distance_to(QUARTEL) < 18.0 or p.distance_to(CLAREIRA) < 10.0 or p.distance_to(Vector3(COLINA.x, 0, COLINA.z)) < 20.0:
			continue
		C.arvore(self, p, rng.randf_range(0.9, 1.6))

func _esfera_mesh(r: float) -> SphereMesh:
	var sm := SphereMesh.new()
	sm.radius = r
	sm.height = r * 2.0
	return sm

func _esfera_forma(r: float) -> SphereShape3D:
	var ss := SphereShape3D.new()
	ss.radius = r
	return ss

func _novo_inimigo(tipo: String, pos: Vector3) -> Node3D:
	var e := Inimigo.new()
	e.tipo = tipo
	e.position = pos
	add_child(e)
	return e

func _esperar_todos(inimigos: Array) -> void:
	while true:
		var vivos := 0
		for e in inimigos:
			if is_instance_valid(e) and not bool(e.get("morto")):
				vivos += 1
		if vivos == 0:
			return
		await get_tree().create_timer(0.3).timeout

# ------------------------------------------------------------------ Cena 5: primeira luta
func _entrou_no_campo() -> void:
	if Jogo.etapa != 5:
		return
	Jogo.etapa = 51
	_cena_luta()

func _cena_luta() -> void:
	Jogo.bloqueado = true
	Jogo.aviso("TUTORIAL DE COMBATE", Color(1, 0.86, 0.45), 64, 1.6)
	var javalis := []
	for p in [CAMPO + Vector3(-6, 0.5, -6), CAMPO + Vector3(-10, 0.5, 5), CAMPO + Vector3(-2, 0.5, 9)]:
		javalis.append(_novo_inimigo("javali", p))
	await get_tree().create_timer(1.4).timeout
	await Dialogo.falar([
		L("", "Atacar: clique esquerdo / X (Xbox) ou Quadrado (PS).  Esquivar: clique direito / B ou Círculo."),
		L("", "Os javalis de pedra investem em linha reta. Desvie bem na frente da cerca e eles batem a cabeça!"),
	])
	Jogo.bloqueado = false
	Jogo.combate = true
	Jogo.objetivo("Derrote os javalis de pedra (faça eles baterem na cerca!)")
	Jogo.fala_rapida("Dario", "Javalis de pedra. Tudo bem, é só bater... ai. Minha espada entortou.", "DAR_P_018")
	var primeira_batida := [false]
	for j in javalis:
		j.atordoado.connect(func():
			if not primeira_batida[0]:
				primeira_batida[0] = true
				Jogo.fala_rapida("Dario", "Eles só correm em linha reta... Isso! Cabeça de pedra contra cerca de pedra!", "DAR_P_019"))
	await _esperar_todos(javalis)
	Jogo.combate = false
	await get_tree().create_timer(1.0).timeout
	Jogo.bloqueado = true
	await Dialogo.falar([
		L("Dario", "Opa, uma bolsinha de moedas no meio do trigo. Que sorte!", "DAR_P_021"),
	])
	Jogo.ganhar_moedas(15)
	await Dialogo.falar([
		L("Celestina", "Engraçado, eu tinha uma bolsinha igualzinha a essa...", "CEL_P_009"),
		L("Dario", "Coincidência. Vamos pra taverna.", "DAR_P_022"),
	])
	Jogo.bloqueado = false
	Jogo.etapa = 6
	Jogo.objetivo("Vá até a Taverna do Javali Bêbado (leste da estrada)")

# ------------------------------------------------------------------ Cena 6: a maga expulsa
func _chegou_na_taverna() -> void:
	if Jogo.etapa != 6:
		return
	Jogo.etapa = 61
	_cena_lira()

func _cena_lira() -> void:
	Jogo.bloqueado = true
	lira = _npc("Lira", {"cor_pele": Color(0.99, 0.89, 0.83), "cor_cabelo": Color(0.67, 0.84, 0.84), "cor_roupa": Color(0.16, 0.24, 0.51), "cor_detalhe": Color(0.35, 0.43, 0.75), "cor_olhos": Color(0.35, 0.31, 0.78), "cabelo_longo": true, "arma": "cajado", "personagem": "lira"}, TAVERNA + Vector3(-9.5, 0, -1.5), PI / 2.0, false)
	lira.olhar_para(jogador.global_position)
	await Dialogo.falar([
		L("Dario", "\"Procura-se grupo. Qualquer um, menos o do herói sorteado.\" Pronto, já sabem de mim.", "DAR_P_023"),
		L("Lira", "Finalmente! O destino nos uniu, Herói da Loteria!", "LIR_P_001"),
		L("Dario", "E você é...?", "DAR_P_024"),
		L("Lira", "Lira! A maior maga que a Academia de Magia já expulsou!", "LIR_P_002"),
		L("Dario", "Expulsou?", "DAR_P_025"),
		L("Lira", "Um pequeno incidente na prova final. A ala leste da Academia não existe mais. A oeste está bem. Quase toda.", "LIR_P_003"),
		L("Lira", "Meu poder é o mais devastador do reino, mas só posso usar uma vez por dia. Quer ver?", "LIR_P_004"),
		L("Dario", "Aqui dentro, não!", "DAR_P_026"),
		L("Lira", "Lá fora, então! Tá vendo aquela colina? Ninguém mora nela. Ainda.", "LIR_P_013"),
		L("", "A Lira decide sozinha quando usar o Cataclisma Estelar: ela carrega, marca o chão em vermelho e lança no maior grupo de inimigos. Depois fica muda até o dia seguinte."),
	])
	lira.entrar_no_grupo(jogador, 3.2)
	grupo.registrar("Lira", lira)
	Jogo.aviso("Lira entrou no grupo!", Color(0.67, 0.63, 1.0), 48, 1.6)
	Jogo.bloqueado = false
	Jogo.etapa = 7
	Jogo.objetivo("Fique longe da colina atrás da taverna: a Lira vai mostrar o Cataclisma")
	# no tutorial ela mira na colina e carrega rápido
	grupo.tempo_carga = 5.0
	grupo.alvo_forcado = Vector3(COLINA.x, 6.0, COLINA.z)
	await get_tree().create_timer(1.0).timeout
	grupo.carregar()
	Jogo.fala_rapida("Dario", "Lira, espera, a gente nem combinou— ...tá bom, mira na colina!", "DAR_P_027")

func _apos_cataclisma() -> void:
	await get_tree().create_timer(2.6).timeout
	Jogo.bloqueado = true
	await Dialogo.falar([
		L("", "A colina desaparece. Silêncio. Lira abre a boca e não sai som nenhum."),
		L("Lira", "(só sons) Hmm! Hm-hm! Hmmmm!", "LIR_P_009"),
		L("Dario", "Você tá... com fome?", "DAR_P_029"),
		L("Celestina", "Ela está pedindo uma cura. Cura de garganta: cinco moedas.", "CEL_P_010"),
		L("Lira", "(só sons) HM! Hm-hm-hmmm!", "LIR_P_010"),
		L("Dario", "Ninguém entendeu nada. Bem-vinda ao grupo.", "DAR_P_030"),
	])
	grupo.tempo_carga = 15.0
	Jogo.bloqueado = false
	Jogo.etapa = 8
	Jogo.objetivo("Vá ao Quartel de Pedraluz (oeste da estrada, depois dos campos)")

# ------------------------------------------------------------------ Cena 7: a tank que dormiu na fila
func _chegou_no_quartel() -> void:
	if Jogo.etapa != 8:
		return
	Jogo.etapa = 81
	_cena_hilda()

func _cena_hilda() -> void:
	Jogo.bloqueado = true
	hilda = _npc("Hilda", {"cor_pele": Color(0.95, 0.82, 0.72), "cor_cabelo": Color(0.67, 0.27, 0.18), "cor_roupa": Color(0.43, 0.49, 0.59), "cor_detalhe": Color(0.31, 0.36, 0.45), "cor_olhos": Color(0.47, 0.31, 0.2), "largura": 1.45, "dormindo": true, "personagem": "hilda"}, QUARTEL + Vector3(-1, 0, 0), -PI / 2.0, false)
	if hilda.modelo._vrm == null:
		hilda.modelo.scale = Vector3.ONE * 1.18
	await Dialogo.falar([
		L("", "Uma mulher enorme, de armadura completa, dorme em pé no meio do pátio."),
		L("Hilda", "(ronco longo e alto)", "HIL_P_001"),
		L("Dario", "Com licença... moça? Moça da armadura?", "DAR_P_031"),
	])
	hilda.modelo.dormindo = false
	hilda.olhar_para(jogador.global_position)
	await Dialogo.falar([
		L("Hilda", "Hm? Já chegou minha vez na fila?", "HIL_P_002"),
		L("Dario", "Que fila? Isso aqui é o pátio do quartel.", "DAR_P_032"),
		L("Hilda", "Hilda Travesseiro... alistada como... guarda-costas do Herói Oficial. Ué. Eu tava na fila do exército.", "HIL_P_003"),
		L("Dario", "Pelo jeito você dormiu e entrou na fila errada.", "DAR_P_033"),
		L("Hilda", "Acontece toda semana. Semana passada acordei de padeira. Fiz pão por três dias.", "HIL_P_004"),
	])
	hilda.entrar_no_grupo(jogador, 3.8)
	grupo.registrar("Hilda", hilda)
	Jogo.aviso("Hilda entrou no grupo!", Color(0.96, 0.57, 0.39), 48, 1.6)
	var lobos := []
	for p in [QUARTEL + Vector3(12, 0.5, -3), QUARTEL + Vector3(12, 0.5, 3), QUARTEL + Vector3(15, 0.5, 0), QUARTEL + Vector3(16, 0.5, -5)]:
		lobos.append(_novo_inimigo("lobo", p))
	await Dialogo.falar([
		L("", "Lobos invadem o pátio!"),
		L("Hilda", "Muitos lobos... Ótimo. Vou tirar um cochilo bem no meio deles.", "HIL_P_010"),
		L("", "Quando o grupo fica cercado, a Hilda cochila sozinha: o ronco puxa os inimigos pra cima dela por 8 segundos. Aproveite pra atacar pelas costas."),
	])
	grupo.ronco_cd = 0.0
	Jogo.bloqueado = false
	Jogo.combate = true
	Jogo.objetivo("Derrote os lobos (a Hilda ronca sozinha e segura eles)")
	await _esperar_todos(lobos)
	Jogo.combate = false
	await get_tree().create_timer(1.0).timeout
	Jogo.bloqueado = true
	if hilda.roncando > 0.0:
		hilda.roncando = 0.01
	await Dialogo.falar([
		L("Hilda", "Ganhamos? Que bom. Eu tava sonhando com sopa.", "HIL_P_007"),
		L("Celestina", "Que maravilha ter alguém pra proteger o grupo. Menos gente pra curar... quer dizer, menos sofrimento!", "CEL_P_011"),
	])
	Jogo.bloqueado = false
	Jogo.etapa = 9
	Jogo.objetivo("Siga a estrada pro sul e acampe na clareira antes de anoitecer")

# ------------------------------------------------------------------ Cena 8: o acampamento e a carta
func _chegou_na_clareira() -> void:
	if Jogo.etapa != 9:
		return
	Jogo.etapa = 91
	_cena_acampamento()

func _noite() -> void:
	var sol: DirectionalLight3D = _amb["sol"]
	var ceu: ProceduralSkyMaterial = _amb["ceu"]
	var env: Environment = _amb["env"]
	sol.light_energy = 0.25
	sol.light_color = Color(0.55, 0.62, 1.0)
	sol.rotation_degrees = Vector3(-60, 150, 0)
	ceu.sky_top_color = Color(0.04, 0.06, 0.18)
	ceu.sky_horizon_color = Color(0.16, 0.18, 0.36)
	ceu.ground_horizon_color = Color(0.16, 0.18, 0.36)
	ceu.ground_bottom_color = Color(0.05, 0.07, 0.1)
	env.fog_light_color = Color(0.12, 0.14, 0.28)
	env.ambient_light_energy = 0.35
	# lua e fogueira
	var lua := C.visual(self, _esfera_mesh(6.0), Color(1.0, 0.97, 0.82), CLAREIRA + Vector3(60, 70, 120), 0.0)
	lua.material_override = Efeitos._mat_brilho(Color(1.0, 0.97, 0.85, 1.0))
	var fogo := OmniLight3D.new()
	fogo.light_color = Color(1.0, 0.6, 0.25)
	fogo.light_energy = 3.0
	fogo.omni_range = 9.0
	fogo.position = CLAREIRA + Vector3(0, 1.2, 0)
	add_child(fogo)
	for k in range(4):
		var chama := CylinderMesh.new()
		chama.top_radius = 0.0
		chama.bottom_radius = 0.3 - k * 0.04
		chama.height = 0.9 + k * 0.15
		var c := C.visual(self, chama, Color(1.0, 0.55 + k * 0.1, 0.2), CLAREIRA + Vector3(cos(k * 1.7) * 0.18, 0.5, sin(k * 1.7) * 0.18), 0.0)
		c.material_override = Efeitos._mat_brilho(Color(1.0, 0.55 + k * 0.1, 0.2, 0.95))
		var tw := c.create_tween().set_loops()
		tw.tween_property(c, "scale", Vector3(1.1, 1.25, 1.1), 0.15 + k * 0.05)
		tw.tween_property(c, "scale", Vector3(0.9, 0.85, 0.9), 0.15 + k * 0.05)
	for k in range(2):
		var lenha := CylinderMesh.new()
		lenha.top_radius = 0.1
		lenha.bottom_radius = 0.1
		lenha.height = 1.2
		var l := C.visual(self, lenha, Color(0.4, 0.27, 0.16), CLAREIRA + Vector3(0, 0.1, 0), 0.02)
		l.rotation = Vector3(PI / 2.0, k * 1.2, 0)

func _cena_acampamento() -> void:
	Jogo.bloqueado = true
	await Jogo.escurecer(0.8)
	_noite()
	jogador.teleportar(CLAREIRA + Vector3(-3.2, 0.1, 0), -PI / 2.0)
	var lugares := {celestina: Vector3(-1.6, 0, -2.6), lira: Vector3(2.4, 0, -2.0), hilda: Vector3(3.0, 0, 2.0)}
	for membro in lugares:
		var m: Npc = membro
		m.parado = true
		m.global_position = CLAREIRA + lugares[membro]
		m.olhar_para(CLAREIRA)
	hilda.modelo.dormindo = true
	jogador.modelo.rotation.y = -PI / 2.0
	await get_tree().create_timer(0.3).timeout
	Jogo.aviso("Noite, na estrada", Color(0.8, 0.85, 1.0), 44, 1.6)
	await Jogo.clarear(0.8)
	await Dialogo.falar([
		L("Celestina", "O jantar fica três moedas por pessoa. O Herói paga, claro.", "CEL_P_012"),
		L("Dario", "Quem caçou o coelho fui eu!", "DAR_P_036"),
		L("Celestina", "Mas quem rezou pela alma do coelho fui eu.", "CEL_P_013"),
		L("Lira", "(só sons) Hm! Hm-hm! Mmmm-hm!", "LIR_P_011"),
		L("Hilda", "Acho que ela quer o pedaço maior. Ou tá dizendo que vai chover. Ou os dois.", "HIL_P_008"),
		L("Dario", "Uma santa gananciosa, uma maga de um tiro só e uma muralha que dorme. Tô ferrado.", "DAR_P_037"),
		L("Dario", "...Pelo menos achei mais umas moedas aqui do lado da fogueira.", "DAR_P_038"),
	])
	Jogo.ganhar_moedas(3)
	await Dialogo.falar([
		L("Celestina", "Essas são minhas!", "CEL_P_014"),
		L("Dario", "Prova.", "DAR_P_039"),
	])
	# a coruja
	var coruja := _coruja()
	coruja.global_position = CLAREIRA + Vector3(30, 22, 25)
	var tw := create_tween()
	tw.tween_property(coruja, "global_position", jogador.global_position + Vector3(0.8, 2.4, 0), 2.2).set_trans(Tween.TRANS_SINE)
	await tw.finished
	var carta := Jogo.quadro("Ao Senhor Herói Oficial", ["Prezado Herói,", "solicito o agendamento de nossa batalha.", "Quinta-feira, às 15h, no Moinho Velho.", "Favor confirmar em três vias.", "", "                         (selo roxo)"])
	await Dialogo.falar([
		L("", "Uma coruja negra pousa e entrega uma carta com selo de cera roxa."),
		L("Dario", "\"Ao Senhor Herói Oficial...\"", "DAR_P_040"),
		L("Sir Protocolo", "Prezado Herói. Eu, Sir Protocolo, General do Exército de Malgrath, venho por meio desta solicitar o agendamento de nossa batalha.", "PRO_P_001"),
		L("Sir Protocolo", "Sugiro quinta-feira, às quinze horas, no Moinho Velho. Favor confirmar presença em três vias. Atenciosamente.", "PRO_P_002"),
		L("Dario", "Um general do Rei Demônio marcou horário pra me matar. E ainda quer em três vias.", "DAR_P_041"),
		L("Hilda", "(ronco curto)", "HIL_P_009"),
		L("Lira", "(só sons, apontando a carta) Hmm-hm!", "LIR_P_012"),
	])
	Jogo.fechar_quadro(carta)
	var tw2 := create_tween()
	tw2.tween_property(coruja, "global_position", CLAREIRA + Vector3(-40, 30, -30), 2.0)
	tw2.tween_callback(coruja.queue_free)
	Jogo.aviso("FIM DO PRÓLOGO", Color(1, 0.86, 0.45), 84, 3.5)
	await get_tree().create_timer(4.2).timeout
	await Dialogo.falar([L("", "Próximo: Capítulo 1 — Sir Protocolo marca a batalha.")])
	for membro in [celestina, lira, hilda]:
		membro.parado = false
	hilda.modelo.dormindo = false
	grupo.novo_dia()
	Jogo.etapa = 10
	_hub()
	Progresso.missao("viagem", "Os cinco reinos", "Abra o mapa (Esc → Mapa) e escolha um dos cinco reinos livres", true, 0)
	Progresso.salvar(0)
	Jogo.objetivo("Prólogo concluído! Explore à vontade.")
	Jogo.bloqueado = false
	print("TESTE: prologo concluido")

func _coruja() -> Node3D:
	var c := Node3D.new()
	add_child(c)
	var corpo := C.visual(c, _esfera_mesh(0.3), Color(0.2, 0.18, 0.24), Vector3.ZERO, 0.02)
	corpo.scale = Vector3(1, 1.25, 1)
	for lado in [-1.0, 1.0]:
		var asa := C.visual(c, _esfera_mesh(0.25), Color(0.26, 0.24, 0.3), Vector3(0.32 * lado, 0.05, 0), 0.02)
		asa.scale = Vector3(1.6, 0.3, 0.9)
		var tw := asa.create_tween().set_loops()
		tw.tween_property(asa, "rotation:z", 0.7 * lado, 0.15)
		tw.tween_property(asa, "rotation:z", -0.5 * lado, 0.15)
		C.visual(c, _esfera_mesh(0.07), Color(1, 0.8, 0.2), Vector3(0.11 * lado, 0.18, -0.25), 0.0)
	var carta := BoxMesh.new()
	carta.size = Vector3(0.35, 0.03, 0.25)
	C.visual(c, carta, Color(0.96, 0.92, 0.8), Vector3(0, -0.4, 0), 0.01)
	return c

# ------------------------------------------------------------------ depois do prólogo
## Voltou para Pedraluz (ou carregou um save): grupo pronto, cidade com loja, pousada e placa de viagem.
func _pos_prologo() -> void:
	grupo.montar(self, jogador)
	_hub()
	if Progresso.flags.get("epilogo", "") != "" or (Progresso.cap_feito(10) and Progresso.cap_feito(11)):
		_capitulo_aqui("epilogo")
	elif Progresso.cap_feito(1) and Progresso.cap_feito(2) and Progresso.cap_feito(3) and Progresso.cap_feito(4) and Progresso.cap_feito(5) and not Progresso.cap_feito(6):
		_capitulo_aqui("cap6")
	else:
		Jogo.objetivo("Abra o mapa (Esc → Mapa) e escolha para onde ir.")

var _hub_feito := false
func _hub() -> void:
	if _hub_feito:
		return
	_hub_feito = true
	var Cap = load("res://scripts/capitulo.gd")
	var aux: Node = Cap.new()
	aux.mundo = self
	add_child(aux)
	aux.preparar(jogador, grupo)
	aux.mercador("Mercadora Dalva", {"cor_roupa": Color(0.55, 0.4, 0.6), "cor_cabelo": Color(0.6, 0.35, 0.2), "acessorios": ["coque"]}, Vector3(-9, 0, -4), PI / 2.0,
		["pocao", "pao", "espada_ferro", "gibao", "trevo"], "Preços justos! Mais ou menos justos. Justos pra mim.")
	aux.pousada("Taverneiro", {"cor_roupa": Color(0.7, 0.55, 0.35), "cor_cabelo": Color(0.25, 0.18, 0.12)}, TAVERNA + Vector3(-9, 0, 2), PI / 2.0, 8)
	aux.placa_viagem(Vector3(6, 0, 12), PI)

## Capítulo que acontece em Pedraluz (cap. 6 e o epílogo).
func _capitulo_aqui(qual: String) -> void:
	var cap: Node = (load("res://scripts/capitulos/pedraluz.gd") as GDScript).new()
	cap.mundo = self
	cap.set("modo", qual)
	add_child(cap)
	cap.preparar(jogador, grupo)
	cap.montar()
	cap.iniciar()

# ------------------------------------------------------------------ habilidades do grupo
func _process(_delta: float) -> void:
	_checar_celestina()
	_objetivo_na_bussola()

## No prólogo, o objetivo escrito vira ponto na bússola e no minimapa.
func _objetivo_na_bussola() -> void:
	var t: String = Jogo._objetivo.text.to_lower()
	var lugares := [["cartório", CARTORIO], ["palácio", PALACIO + Vector3(0, 0, 8)], ["portão sul", Vector3(0, 0, 60)],
		["campos de trigo", CAMPO], ["taverna", TAVERNA], ["colina", COLINA], ["quartel", QUARTEL], ["clareira", CLAREIRA]]
	Jogo.objetivo_pos = null
	for l in lugares:
		if t.contains(l[0]):
			Jogo.objetivo_pos = l[1]
			return

## O Cataclisma caiu: no tutorial, some com a colina.
func _cataclisma_caiu(_alvo: Vector3) -> void:
	if Jogo.etapa == 7 and colina:
		var tw := create_tween()
		tw.tween_interval(0.4)
		tw.tween_property(colina, "scale", Vector3.ONE * 0.01, 0.5)
		tw.tween_callback(colina.queue_free)
		C.disco(self, 14.0, Vector3(COLINA.x, 0.0, COLINA.z), Color(0.36, 0.28, 0.22))
		Jogo.etapa = 71
		_apos_cataclisma()

# ================================================================== modo de teste automático
func _rodar_teste() -> void:
	print("TESTE: inicio")
	await get_tree().create_timer(0.5).timeout
	await _teste_combate()
	porco = Porco.new()
	porco.position = Vector3(1, 0, 6)
	add_child(porco)
	jogador.global_position = porco.global_position + Vector3(0.5, 0.1, 0)
	await porco.pego
	print("TESTE: porco pego")
	Jogo.etapa = 1
	await _falar_escriva()
	print("TESTE: cartorio ok, etapa ", Jogo.etapa)
	await _cena_sorteio()
	print("TESTE: sorteio ok, moedas ", Jogo.moedas)
	_saiu_do_palacio()
	await _cena_celestina()
	print("TESTE: celestina ok, etapa ", Jogo.etapa)
	await _fim_da_etapa()
	jogador.teleportar(CAMPO + Vector3(8, 0.2, 0), PI / 2.0)
	await get_tree().create_timer(0.5).timeout
	print("TESTE: etapa no campo ", Jogo.etapa)
	await get_tree().create_timer(4.0).timeout
	var antes := Jogo.moedas
	for e in get_tree().get_nodes_in_group("inimigo"):
		e.call("receber_dano", 999.0, false)
	while Jogo.etapa != 6:
		await get_tree().create_timer(0.3).timeout
	print("TESTE: luta ok, moedas ", antes, " -> ", Jogo.moedas, ", vida dario ", jogador.vida)
	jogador.teleportar(TAVERNA + Vector3(-7, 0.2, -4), PI / 2.0)
	while Jogo.etapa != 7:
		await get_tree().create_timer(0.3).timeout
	print("TESTE: lira entrou")
	while Jogo.etapa != 8:
		await get_tree().create_timer(0.3).timeout
	print("TESTE: cataclisma ok, colina removida ", not is_instance_valid(colina))
	jogador.teleportar(QUARTEL + Vector3(6, 0.2, 0), -PI / 2.0)
	while not Jogo.combate:
		await get_tree().create_timer(0.3).timeout
	print("TESTE: hilda entrou, lobos: ", get_tree().get_nodes_in_group("inimigo").size())
	var t_ronco := 0.0
	while hilda.roncando <= 0.0 and t_ronco < 6.0:
		await get_tree().create_timer(0.2).timeout
		t_ronco += 0.2
	print("TESTE: hilda roncou sozinha ", hilda.roncando > 0.0, " (", snappedf(t_ronco, 0.1), "s)")
	await get_tree().create_timer(3.0).timeout
	print("TESTE: vida hilda ", hilda.vida, " / dario ", jogador.vida)
	for e in get_tree().get_nodes_in_group("inimigo"):
		e.call("receber_dano", 999.0, false)
	while Jogo.etapa != 9:
		await get_tree().create_timer(0.3).timeout
	print("TESTE: lobos ok")
	jogador.teleportar(CLAREIRA + Vector3(0, 0.2, -4), 0.0)
	while Jogo.etapa != 10:
		await get_tree().create_timer(0.3).timeout
	# grupo autônomo numa luta comum: Lira decide o Cataclisma, Celestina revive
	var bando := []
	for k in range(4):
		bando.append(_novo_inimigo("lobo", jogador.global_position + Vector3(8 + k, 0.5, 6)))
	Jogo.combate = true
	grupo.tempo_carga_base = 1.5
	var tl := 0.0
	while grupo.magia_estado != "usada" and tl < 8.0:
		await get_tree().create_timer(0.2).timeout
		tl += 0.2
	print("TESTE GRUPO: Lira decidiu e lançou sozinha ", grupo.magia_estado == "usada", " (", snappedf(tl, 0.1), "s), lobos vivos ", bando.filter(func(x): return is_instance_valid(x) and not x.morto).size())
	var m0 := Jogo.moedas
	jogador.vida = 1.0
	jogador._invulneravel = 0.0
	jogador.chance_esquivar = 0.0
	jogador.receber_dano(50.0, null)
	await get_tree().create_timer(3.5).timeout
	print("TESTE GRUPO: Dario caiu e foi revivido ", not jogador.morto, ", vida ", jogador.vida, ", moedas ", m0, " -> ", Jogo.moedas)
	Jogo.combate = false
	# menu: abre todas as abas, e salvar/carregar ida e volta
	if Progresso.pontos["Dario"] > 0:
		Progresso.aprender("Dario", "corte_duplo")
	for aba in range(7):
		Menu.abrir(aba)
		await get_tree().process_frame
	Menu.fechar()
	Menu.abrir_loja("Teste", ["pocao", "espada_ferro"])
	await get_tree().process_frame
	Menu.fechar_loja()
	var antes_nv := Progresso.nivel
	var antes_m := Jogo.moedas
	Progresso.salvar(9)
	Progresso.nivel = 99
	Jogo.moedas = 0
	var d = JSON.parse_string(FileAccess.get_file_as_string(Progresso.SAVE % 9))
	Progresso.aplicar_dados(d)
	print("TESTE MENU/SAVE: abas ok, save ida e volta ", Progresso.nivel == antes_nv and Jogo.moedas == antes_m, " (nível ", Progresso.nivel, ", missões ", Progresso.missoes.size(), ", membros ", Jogo.membros, ")")
	# interiores, mapa do reino, estátuas e gráficos
	var it = Jogo.interiores
	var lojas := 0
	for d0 in it.casas:
		if d0["tipo"] != "casa":
			lojas += 1
	var casa0: Dictionary = it.casas[0]
	await it.entrar(casa0)
	var dentro: bool = jogador.global_position.x > 1500.0 and Jogo.em_interior
	await get_tree().create_timer(0.3).timeout
	await it.sair(casa0)
	await get_tree().create_timer(0.3).timeout
	print("TESTE INTERIOR: casas ", it.casas.size(), ", lojas/pousadas ", lojas, ", entrou ", dentro, ", mobiliou ", casa0["mobiliado"], ", saiu ", jogador.global_position.x < 1500.0)
	Jogo.hud_nav.abrir_mapa()
	await get_tree().process_frame
	await get_tree().process_frame
	Jogo.hud_nav.fechar_mapa()
	var est: Array = get_tree().get_nodes_in_group("estatua")
	jogador.teleportar(est[1].global_position + Vector3(2, 0.3, 0), 0.0)
	await get_tree().create_timer(0.4).timeout
	var ativou: bool = est[1].ativa
	await est[1].viajar_ate()
	print("TESTE NAVEGAÇÃO: formas no mapa ", Jogo.formas_mapa.size(), ", estátuas ", est.size(), ", ativou ", ativou, ", viajou ", jogador.global_position.distance_to(est[1].global_position) < 4.0)
	for pre in Config.PREDEF:
		Config.predefinicao(pre)
		await get_tree().process_frame
	Config.predefinicao("Médio")
	print("TESTE GRÁFICOS: predefinições aplicadas, grama ", Config.v("grama"), ", sombras ", Config.v("sombras"))
	print("TESTE: FIM, moedas ", Jogo.moedas)
	get_tree().quit()

## Testa o combate novo nos bonecos da praça e num javali.
func _teste_combate() -> void:
	var bonecos := get_tree().get_nodes_in_group("boneco")
	var b: Node3D = bonecos[0]
	jogador.teleportar(b.global_position + Vector3(0, 0.2, 2.2), 0.0)
	await get_tree().create_timer(0.3).timeout
	# sequência de 3 golpes
	var vistos := []
	for i in range(3):
		var antes: String = vistos[i - 1] if i > 0 else ""
		jogador.comando_atacar()
		jogador.soltar_ataque()
		for k in range(60):
			await get_tree().physics_frame
			if jogador.estado_combate() == "golpe" and jogador.golpe_atual() != antes:
				break
		vistos.append(jogador.golpe_atual())
		while jogador.estado_combate() == "golpe" and jogador._t < jogador._dur * 0.6:
			await get_tree().physics_frame
	print("TESTE COMBATE: sequência ", vistos, " acertos no boneco ", b.get("_acertos"))
	while jogador.estado_combate() != "livre":
		await get_tree().physics_frame
	# golpe pesado carregado
	jogador.comando_atacar()
	await get_tree().create_timer(1.4).timeout
	var carregou := jogador.estado_combate() == "carregar"
	jogador.soltar_ataque()
	await get_tree().physics_frame
	await get_tree().physics_frame
	print("TESTE COMBATE: carregou ", carregou, ", golpe ", jogador.golpe_atual(), ", força x", snappedf(jogador._mult_dano, 0.01))
	while jogador.estado_combate() != "livre":
		await get_tree().physics_frame
	# trava de alvo
	jogador.comando_travar()
	print("TESTE COMBATE: alvo travado ", jogador.alvo_travado != null and jogador.alvo_travado.is_in_group("boneco"))
	jogador.comando_travar()
	# estocada correndo
	Input.action_press("correr")
	jogador.velocity = Vector3(0, 0, -8.5)
	jogador.comando_atacar()
	jogador.soltar_ataque()
	await get_tree().physics_frame
	print("TESTE COMBATE: correndo -> ", jogador.golpe_atual())
	Input.action_release("correr")
	while jogador.estado_combate() != "livre":
		await get_tree().physics_frame
	# rolamento e esquiva perfeita
	var vida_antes: float = jogador.vida
	jogador.comando_esquivar()
	await get_tree().physics_frame
	await get_tree().physics_frame
	var rolou := jogador.estado_combate() == "rolar"
	jogador.receber_dano(12.0, b)
	print("TESTE COMBATE: rolou ", rolou, ", vida ", vida_antes, " -> ", jogador.vida, ", critico garantido ", jogador._critico_garantido, ", tempo ", snappedf(Engine.time_scale, 0.01))
	while jogador.estado_combate() != "livre":
		await get_tree().physics_frame
	# javali: golpe empurra e pisca
	var jv := _novo_inimigo("javali", b.global_position + Vector3(4, 0.3, 0))
	await get_tree().create_timer(0.2).timeout
	jogador.teleportar(jv.global_position + Vector3(0, 0.2, 2.0), 0.0)
	var vj: float = jv.get("vida")
	jogador.comando_atacar()
	jogador.soltar_ataque()
	await get_tree().create_timer(0.35).timeout
	print("TESTE COMBATE: javali vida ", vj, " -> ", jv.get("vida"), ", estado ", jv.get("estado"))
	jv.call("receber_dano", 999.0, false)
	await get_tree().create_timer(1.6).timeout
	jogador.vida = jogador.vida_max
	Jogo.vida("Dario", jogador.vida, jogador.vida_max, Color(0.5, 0.85, 0.5))
	print("TESTE COMBATE: ok")

# ================================================================== capturas de tela (pra eu conferir o visual)
func _capturas() -> void:
	var pontos := [
		[Vector3(6, 0.2, 10), PI * 0.85, "praca"],
		[Vector3(-12, 0.2, 2), -PI / 2.0 + 0.3, "cartorio"],
		[CAMPO + Vector3(14, 0.2, 6), PI / 2.0, "campo"],
		[TAVERNA + Vector3(-14, 0.2, -6), -PI / 2.0 - 0.4, "taverna"],
		[Vector3(0, 0.2, -14), 0.0, "palacio"],
		[Vector3(0, 0.2, 34), PI, "portao"],
		[QUARTEL + Vector3(20, 0.2, 2), PI / 2.0, "quartel"],
		[SALA_TRONO + Vector3(0, 0.2, 2), 0.0, "trono"],
		[SALA_TRONO + Vector3(0, 0.8, -6.5), 0.0, "rei"],
		[SALA_CARTORIO + Vector3(0, 0.2, 4), 0.0, "cartorio_dentro"],
	]
	await get_tree().create_timer(5.0).timeout
	var pedido := FileAccess.get_file_as_string("res://_tmp/capturar.txt").strip_edges()
	if pedido.begins_with("ui"):
		await _capturas_ui()
		get_tree().quit()
		return
	# fila de personagens pra conferir os modelos
	var fila := []
	var cfgs := [VISUAL["celestina"], {"personagem": "lira"}, {"personagem": "hilda", "largura": 1.45}, VISUAL["rei"], VISUAL["arauto"], VISUAL["escriva"]]
	for i in range(cfgs.size()):
		var n := _npc("teste", cfgs[i], Vector3(-4.0 + i * 1.6, 0, 26.5), 0.0, false)
		n.olhar_para(Vector3(-4.0 + i * 1.6, 0, 40))
		fila.append(n)
	jogador.teleportar(Vector3(1.0, 0.2, 30.5), 0.0)
	jogador._pitch = -0.05
	await get_tree().create_timer(1.5).timeout
	get_viewport().get_texture().get_image().save_png("res://_tmp/captura_personagens.png")
	jogador.teleportar(Vector3(-2.4, 0.2, 28.3), 0.0)
	jogador._pitch = 0.0
	jogador._yaw = 0.0
	await get_tree().create_timer(1.0).timeout
	get_viewport().get_texture().get_image().save_png("res://_tmp/captura_rosto.png")
	# Dario de frente, parado e atacando
	jogador.teleportar(Vector3(8.0, 0.2, 20.0), 0.0)
	jogador._yaw = PI
	jogador._pitch = -0.1
	await get_tree().create_timer(1.0).timeout
	get_viewport().get_texture().get_image().save_png("res://_tmp/captura_dario_frente.png")
	jogador.modelo.golpe()
	await get_tree().create_timer(0.25).timeout
	get_viewport().get_texture().get_image().save_png("res://_tmp/captura_dario_golpe.png")
	jogador._yaw = 0.0
	for n in fila:
		n.queue_free()
	for p in pontos:
		jogador.teleportar(p[0], p[1])
		jogador._pitch = -0.15
		if p[2] == "campo":
			for k in range(2):
				_novo_inimigo("javali" if k == 0 else "lobo", p[0] + Vector3(-4, 0.5, -2 + k * 3))
		await get_tree().create_timer(1.5).timeout
		var img := get_viewport().get_texture().get_image()
		img.save_png("res://_tmp/captura_%s.png" % p[2])
		print("captura ", p[2])

## Capturas da interface (HUD, menu, carregamento) para conferir o visual.
func _capturas_ui() -> void:
	var pedido := FileAccess.get_file_as_string("res://_tmp/capturar.txt").strip_edges()
	var foto := func(nome: String):
		await get_tree().process_frame
		await get_tree().process_frame
		get_viewport().get_texture().get_image().save_png("res://_tmp/ui_%s.png" % nome)
		print("captura ui ", nome)
	Dialogo.modo_teste = true
	if pedido == "ui_monstros":
		Jogo.bloqueado = true
		var tipos := ["sapo", "golem", "morcego", "caranguejo", "espirito", "salamandra", "diabrete", "boneco_neve", "morcego_rubro", "morto_vivo", "sombra", "javali"]
		for i in tipos.size():
			var e := _novo_inimigo(tipos[i], Vector3(-6.0 + (i % 6) * 2.4, 0.5, 21.0 + (i / 6) * 3.0))
			e.rotation.y = PI
		jogador.teleportar(Vector3(0, 0.2, 31.0), 0.0)
		jogador._yaw = 0.0
		jogador._pitch = -0.2
		await get_tree().create_timer(3.0).timeout
		await foto.call("monstros")
		return
	Jogo.membros = ["Celestina", "Lira", "Hilda"]
	Jogo.objetivo("Vá ao Palácio Real (norte da praça): o sorteio é ao meio-dia")
	Jogo.objetivo_pos = PALACIO
	Jogo.vida("Dario", 72, 100)
	Jogo.vida("Hilda", 180, 250)
	Jogo.habilidades("Lira: carregando... 9s     Hilda: ronco pronto")
	Jogo.vida("Sir Protocolo", 340, 500, Color(0.9, 0.35, 0.45))
	Jogo.toast("Celestina: Isso vai custar 2 moedas.", Dialogo.CORES["Celestina"])
	jogador.teleportar(Vector3(4, 0.2, 14), PI * 0.9)
	jogador._pitch = -0.12
	await get_tree().create_timer(2.5).timeout
	Jogo.prompt("[E] Conversar")
	Jogo.ganhar_moedas(5)
	Jogo.hud_nav.banner("Praça de Pedraluz")
	await get_tree().create_timer(0.8).timeout
	await foto.call("hud")
	Jogo.prompt("")
	Jogo.remover_vida("Sir Protocolo")
	var papel := Jogo.quadro("", ["            DARIO            "])
	await get_tree().create_timer(0.5).timeout
	await foto.call("bilhete")
	Jogo.fechar_quadro(papel)
	for aba in [0, 6]:
		Menu.abrir(aba)
		await get_tree().create_timer(0.5).timeout
		await foto.call("menu_%d" % aba)
		Menu.fechar()
	Jogo.carregar("Cartório de Aventureiros")
	await get_tree().create_timer(0.6).timeout
	await foto.call("carregando")
	await Jogo.carregado(0.1)
	jogador.teleportar(SALA_CARTORIO + Vector3(0, 0.2, 2), 0.0)
	jogador._yaw = 0.0
	await get_tree().create_timer(1.5).timeout
	await foto.call("cartorio_porta")
	jogador.teleportar(Vector3(0, 0.2, 40), 0.0)
	jogador._yaw = 0.0
	await get_tree().create_timer(1.5).timeout
	await foto.call("portao")
	jogador.teleportar(Vector3(6, 0.2, 10), PI * 0.8)
	jogador._yaw = PI * 0.8
	await get_tree().create_timer(1.5).timeout
	await foto.call("praca")
	jogador.teleportar(SALA_TRONO + Vector3(0, 0.2, 8), 0.0)
	jogador._yaw = 0.0
	await get_tree().create_timer(1.5).timeout
	await foto.call("trono")
	var ints = Jogo.interiores
	if ints and ints.casas.size() > 0:
		for tipo in ["loja", "casa"]:
			for d in ints.casas:
				if d["tipo"] == tipo:
					await ints.entrar(d)
					jogador._yaw = PI
					jogador._pitch = -0.25
					await get_tree().create_timer(1.5).timeout
					await foto.call("interior_" + tipo)
					await ints.sair(d)
					break

func _exit_tree() -> void:
	C.Modelos.limpar()
	preload("res://scripts/modelo_chibi.gd").limpar_cache()

# ================================================================== capricho visual
func _decorar() -> void:
	var env: Environment = _amb["env"]
	env.ssao_enabled = false   # pesado demais pra placa de notebook
	env.ssao_radius = 1.2
	env.ssao_intensity = 1.4
	env.adjustment_enabled = true
	env.adjustment_saturation = 1.15
	env.adjustment_contrast = 1.05
	env.fog_density = 0.0022
	var sol: DirectionalLight3D = _amb["sol"]
	sol.light_color = Color(1.0, 0.94, 0.84)
	var d := Decoracao.new()
	d.alvo = jogador
	add_child(d)
	var evitar := [
		[Vector3.ZERO, 14.5], [CARTORIO, 7.0], [PALACIO, 15.0], [Vector3(0, 0, -24), 3.0],
		[CAMPO, 26.0], [TAVERNA, 8.0], [QUARTEL, 15.0], [CLAREIRA, 7.5], [Vector3(COLINA.x, 0, COLINA.z), 15.0],
	]
	for z in range(-14, 200, 4):
		evitar.append([Vector3(0, 0, z), 3.2])
	d.grama_e_flores([
		[Vector3.ZERO, 14.0, 43.0, 2600],
		[Vector3(0, 0, 120), 0.0, 85.0, 4800],
	], evitar, 3)
	# arbustos, pedras, samambaias, cogumelos e pedrinhas (MegaKit)
	var rng_d := RandomNumberGenerator.new()
	rng_d.seed = 77
	var fora := [[Vector3(0, 0, 120), 10.0, 85.0, 0]]
	fora[0][3] = 70
	d.objetos(["Bush_Common", "Bush_Common_Flowers", "Bush_Large", "Bush_Large_Flowers", "Bush_Long_1"], Decoracao.pontos(fora, evitar, rng_d), 0.8, 1.2, 0.0, 5)
	fora[0][3] = 26
	d.objetos(["Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Rock_Medium_4", "Rock_Big_1"], Decoracao.pontos(fora, evitar, rng_d), 0.6, 1.1, 0.8, 6)
	fora[0][3] = 160
	d.espalhar(["Fern_1", "Fern_2", "Plant_1_Big", "Plant_7_Big", "Mushroom_RedCap", "Mushroom_Common"], Decoracao.pontos(fora, evitar, rng_d), 0.25, 0.45, 7)
	var cidade := [[Vector3.ZERO, 15.0, 42.0, 45]]
	d.objetos(["Bush_Common_Flowers", "Bush_Common", "Bush_Large_Flowers"], Decoracao.pontos(cidade, evitar, rng_d), 0.7, 1.0, 0.0, 8)
	var beira := []
	for z in range(16, 190, 1):
		for lado in [-1.0, 1.0]:
			if rng_d.randf() < 0.55:
				beira.append(Vector3(lado * rng_d.randf_range(2.4, 3.4), 0.0, z + rng_d.randf()))
	d.espalhar(["Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Square_1", "Pebble_Square_2"], beira, 0.8, 1.4, 9)
	d.nuvens(18, 220.0)
	d.petalas()
	# teto e luzes nas salas de dentro
	for sala in [[SALA_CARTORIO, Vector3(15, 0.3, 13), 5.0], [SALA_TRONO, Vector3(23, 0.3, 31), 7.0]]:
		var centro: Vector3 = sala[0]
		var tam: Vector3 = sala[1]
		var alt: float = sala[2]
		C.caixa(self, tam, centro + Vector3(0, alt + 0.15, 0), Color(0.5, 0.38, 0.3), 0.0, 0.0)
		var nx := 2 if tam.x < 20 else 3
		var nz := 2 if tam.z < 20 else 4
		for ix in range(nx):
			for iz in range(nz):
				var luz := OmniLight3D.new()
				luz.light_color = Color(1.0, 0.82, 0.55)
				luz.light_energy = 2.2
				luz.omni_range = 9.0
				luz.position = centro + Vector3((ix + 0.5) / nx * tam.x - tam.x / 2.0, alt - 1.0, (iz + 0.5) / nz * tam.z - tam.z / 2.0)
				add_child(luz)
				var lampada := C.visual(self, _esfera_mesh(0.22), Color(1, 0.9, 0.6), luz.position, 0.0)
				lampada.material_override = Efeitos._mat_brilho(Color(1, 0.92, 0.65, 1))
