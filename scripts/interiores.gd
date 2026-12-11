extends Node
## Interiores: toda casa da vila (C.casa_vila) vira entrável. A porta de fora abre girando,
## a tela escurece e o Dario aparece dentro de um cômodo montado conforme o tipo:
##   casa, loja, pousada, taverna ou ferraria (móveis, lareira, luz quente).
## Os cômodos ficam longe do mapa (x >= 2000), um ao lado do outro.

const C = preload("res://scripts/construtor.gd")
const Modelos = preload("res://scripts/modelos.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const Toon = preload("res://scripts/toon.gd")

const LARG := 10.0
const PROF := 8.0
const ALT := 3.4

var mundo: Node3D
var casas: Array = []     # {casa, fora, yaw_fora, base, tipo, mobiliado, porta_no}

## Porta: algo com que o Dario interage ([E] Entrar / [E] Sair).
class Porta extends Node3D:
	var raio := 2.2
	var texto := "[E] Entrar"
	var ao_usar: Callable
	func _ready() -> void:
		add_to_group("interagivel")
	func texto_prompt() -> String:
		return texto
	func interagir() -> void:
		if ao_usar.is_valid():
			await ao_usar.call()

func montar(m: Node3D) -> void:
	mundo = m
	Jogo.set("interiores", self)
	var i := 0
	for casa in get_tree().get_nodes_in_group("casa_vila"):
		var c3 := casa as Node3D
		if not c3.has_meta("porta_local") or not c3.is_inside_tree():
			continue
		var local: Vector3 = c3.get_meta("porta_local")
		var fora := c3.global_transform * (local + Vector3(0, 0, -1.3))
		var dir := c3.global_transform.basis * Vector3(0, 0, -1)
		var dados := {"casa": c3, "fora": fora, "yaw_fora": atan2(-dir.x, -dir.z), "base": Vector3(2000.0 + i * 40.0, 0, 0),
			"tipo": "casa", "mobiliado": false, "porta_no": c3.get_meta("porta_no", null), "dono": null}
		casas.append(dados)
		_casca(dados, i)
		var p := Porta.new()
		p.ao_usar = func(): await entrar(dados)
		mundo.add_child(p)
		p.global_position = c3.global_transform * (local + Vector3(0, 0, -0.6))
		dados["porta_fora"] = p
		i += 1

## Reserva a casa mais perto de pos para um tipo (loja, pousada...). Devolve onde pôr o dono lá dentro.
func reservar(pos: Vector3, tipo: String, raio: float = 26.0):
	var melhor = null
	var menor := raio
	for d in casas:
		if d["tipo"] != "casa":
			continue
		var dist: float = (d["fora"] as Vector3).distance_to(pos)
		if dist < menor:
			menor = dist
			melhor = d
	if melhor == null:
		return null
	melhor["tipo"] = tipo
	var porta: Porta = melhor["porta_fora"]
	porta.texto = "[E] Entrar na " + {"loja": "loja", "pousada": "pousada", "taverna": "taverna", "ferraria": "ferraria"}.get(tipo, "casa")
	porta.set_meta("icone", {"loja": "$", "pousada": "Z", "taverna": "$", "ferraria": "$"}.get(tipo, ""))
	_placa_pendurada(melhor)
	if tipo == "pousada":
		return (melhor["base"] as Vector3) + Vector3(-2.5, 0, -PROF / 2.0 + 4.0)
	return (melhor["base"] as Vector3) + Vector3(0, 0, -PROF / 2.0 + 4.3)

## Paredes, chão, teto, luz e a porta de saída do cômodo.
func _casca(d: Dictionary, i: int) -> void:
	var b: Vector3 = d["base"]
	var piso := C.piso(mundo, Vector2(LARG, PROF), b + Vector3(0, 0.01, 0), Color(0.5, 0.36, 0.24))
	piso.material_override = Toon.material(Color(0.52, 0.38, 0.25), 0.0)
	var parede := Color(0.9, 0.84, 0.72) if i % 2 == 0 else Color(0.82, 0.78, 0.7)
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(0.3, ALT, PROF), b + Vector3(lado * LARG / 2.0, ALT / 2.0, 0), parede, 0.0, 0.0)
		C.caixa(mundo, Vector3(LARG, ALT, 0.3), b + Vector3(0, ALT / 2.0, lado * PROF / 2.0), parede, 0.0, 0.0)
	# vigas de madeira nas paredes e no teto
	C.caixa(mundo, Vector3(LARG, 0.3, PROF), b + Vector3(0, ALT + 0.15, 0), Color(0.42, 0.3, 0.2), 0.0, 0.0)
	for x in [-3.0, 0.0, 3.0]:
		C.caixa(mundo, Vector3(0.25, 0.25, PROF), b + Vector3(x, ALT - 0.15, 0), Color(0.36, 0.25, 0.16), 0.0, 0.0)
	for z in [-PROF / 2.0 + 0.2, PROF / 2.0 - 0.2]:
		C.caixa(mundo, Vector3(LARG, 0.25, 0.1), b + Vector3(0, 1.0, z), Color(0.45, 0.32, 0.2), 0.0, 0.0)
	# porta de dentro (no lado da frente, -Z)
	C.caixa(mundo, Vector3(1.4, 2.4, 0.12), b + Vector3(0, 1.2, -PROF / 2.0 + 0.2), Color(0.45, 0.3, 0.18), 0.0, 0.02)
	C.caixa(mundo, Vector3(1.8, 0.2, 0.2), b + Vector3(0, 2.5, -PROF / 2.0 + 0.22), Color(0.3, 0.2, 0.12), 0.0, 0.0)
	var luz := OmniLight3D.new()
	luz.light_color = Color(1.0, 0.82, 0.6)
	luz.light_energy = 1.6
	luz.omni_range = 9.0
	luz.position = b + Vector3(0, ALT - 0.6, 0)
	mundo.add_child(luz)
	var saida := Porta.new()
	saida.texto = "[E] Sair"
	saida.raio = 1.8
	saida.ao_usar = func(): await sair(d)
	mundo.add_child(saida)
	saida.global_position = b + Vector3(0, 0, -PROF / 2.0 + 0.8)

func entrar(d: Dictionary) -> void:
	if not Jogo.pode_controlar() or Jogo.combate:
		if Jogo.combate:
			Jogo.toast("Não dá para entrar no meio de uma luta!", Color(1, 0.6, 0.5))
		return
	if not d["mobiliado"]:
		d["mobiliado"] = true
		_mobiliar(d)
	Jogo.bloqueado = true
	Som.efeito("porta_abre", -3.0)
	var porta = d["porta_no"]
	if porta and is_instance_valid(porta):
		var tw := (porta as Node3D).create_tween()
		tw.tween_property(porta, "rotation:y", (porta as Node3D).rotation.y - 1.5, 0.25).set_trans(Tween.TRANS_QUAD)
		await tw.finished
	await Jogo.carregar(_nome_local(d))
	if porta and is_instance_valid(porta):
		(porta as Node3D).rotation.y += 1.5
	var b: Vector3 = d["base"]
	Jogo.jogador.call("teleportar", b + Vector3(0, 0.3, -PROF / 2.0 + 1.6), PI)
	Jogo.em_interior = true
	_trazer_grupo(b + Vector3(0, 0.2, -PROF / 2.0 + 2.4))
	Som.musica("taverna" if d["tipo"] == "taverna" else "interior", false)
	await Jogo.carregado()
	Jogo.bloqueado = false

func sair(d: Dictionary) -> void:
	if not Jogo.pode_controlar():
		return
	Jogo.bloqueado = true
	Som.efeito("porta_fecha", -3.0)
	Som.musica_base()
	await Jogo.carregar(Jogo.nome_lugar)
	Jogo.jogador.call("teleportar", (d["fora"] as Vector3) + Vector3(0, 0.3, 0), float(d["yaw_fora"]))
	Jogo.em_interior = false
	_trazer_grupo(d["fora"])
	await Jogo.carregado(0.5)
	Jogo.bloqueado = false

func _nome_local(d: Dictionary) -> String:
	return {"loja": "Loja", "pousada": "Pousada", "taverna": "Taverna", "ferraria": "Ferraria"}.get(d["tipo"], "Casa de morador")

func _trazer_grupo(p: Vector3) -> void:
	var g = Jogo.grupo_no
	if g == null or not is_instance_valid(g):
		return
	var k := 0
	for m in [g.get("celestina"), g.get("lira"), g.get("hilda")]:
		if m and is_instance_valid(m) and not bool(m.get("parado")):
			(m as Node3D).global_position = p + Vector3(-1.5 + k * 1.5, 0.1, 0.6)
			k += 1

# ------------------------------------------------------------------ móveis
func _mobiliar(d: Dictionary) -> void:
	var b: Vector3 = d["base"]
	var tipo: String = d["tipo"]
	_lareira(b + Vector3(-LARG / 2.0 + 0.6, 0, 1.0))
	_tapete(b + Vector3(0, 0.02, 0.5), Vector2(4.0, 3.0), Color(0.6, 0.2, 0.2) if tipo != "pousada" else Color(0.25, 0.35, 0.6))
	var fundo := PROF / 2.0 - 0.5     # parede do fundo (+Z)
	var frente := -PROF / 2.0         # parede da porta (-Z)
	C.prop(mundo, "Chandelier", b + Vector3(0, ALT, 0.5), 0.0)
	match tipo:
		"loja":
			C.prop(mundo, "Table_Large", b + Vector3(0, 0, frente + 3.4), 0.0, Vector3(2.9, 0.9, 1.1), 1.2)
			for k in range(5):
				C.prop(mundo, ["Potion_1", "Potion_2", "Potion_4", "Bottle_1", "Potion_2"][k], b + Vector3(-1.4 + k * 0.7, 0.98, frente + 3.4), randf() * TAU)
			C.prop(mundo, "Coin_Pile_2", b + Vector3(1.4, 0.98, frente + 3.2), 0.3)
			for x in [-3.0, 3.0]:
				C.prop(mundo, "Bookcase_2", b + Vector3(x, 0, fundo), PI, Vector3(1.5, 2.6, 0.45))
			C.prop(mundo, "Shelf_Small_Bottles", b + Vector3(0, 1.6, fundo + 0.3), PI)
			C.prop(mundo, "Shelf_Small_Bottles", b + Vector3(0, 0.9, fundo + 0.3), PI)
			C.prop(mundo, "Crate_Wooden", b + Vector3(4.0, 0, -1.0), 0.3, Vector3(1.0, 1.0, 1.0), 0.8)
			C.prop(mundo, "Barrel_Apples", b + Vector3(4.0, 0, 1.0), 0.0, Vector3(0.7, 0.9, 0.7))
			C.prop(mundo, "Chest_Wood", b + Vector3(-4.0, 0, -1.5), PI / 2.0, Vector3(1.3, 0.7, 0.8))
		"pousada":
			for x in [-1.5, 2.5]:
				C.prop(mundo, "Bed_Twin1", b + Vector3(x, 0, fundo - 0.9), PI, Vector3(1.9, 0.8, 2.4))
				C.prop(mundo, "Nightstand_Shelf", b + Vector3(x + 1.35, 0, fundo + 0.15), PI, Vector3(0.7, 1.2, 0.4))
				C.prop(mundo, "Candle_2", b + Vector3(x + 1.35, 1.22, fundo + 0.15), 0.0)
			C.prop(mundo, "Table_Large", b + Vector3(2.5, 0, -0.5), PI / 2.0, Vector3(2.9, 0.9, 1.1), 0.7)
			C.prop(mundo, "Mug", b + Vector3(2.5, 0.58, -0.2), 0.0)
			C.prop(mundo, "Cabinet", b + Vector3(-2.5, 0, frente + 2.9), 0.0, Vector3(1.4, 1.0, 0.4))
			C.prop(mundo, "Book_Stack_1", b + Vector3(-2.8, 1.0, frente + 2.9), 0.4)
			C.prop(mundo, "CandleStick_Triple", b + Vector3(-2.1, 1.0, frente + 2.9), 0.0)
		"taverna":
			for p in [Vector3(-2, 0, 1.5), Vector3(2, 0, 1.5), Vector3(2, 0, -1.2)]:
				_mesa(b + p)
			for k in range(2):
				C.prop(mundo, "Barrel_Holder", b + Vector3(4.2, 0, -2.0 + k * 2.4), -PI / 2.0, Vector3(1.4, 1.3, 0.8))
			C.prop(mundo, "Shelf_Small_Bottles", b + Vector3(0, 1.5, fundo + 0.3), PI)
		"ferraria":
			C.prop(mundo, "Anvil_Log", b + Vector3(1.5, 0, 0), 0.4, Vector3(0.9, 1.1, 0.8))
			C.prop(mundo, "Workbench", b + Vector3(-1.5, 0, fundo - 0.3), PI, Vector3(2.0, 0.9, 1.0))
			C.prop(mundo, "WeaponStand", b + Vector3(3.5, 0, fundo - 0.4), PI, Vector3(1.4, 1.1, 1.0))
			C.prop(mundo, "Whetstone", b + Vector3(-3.5, 0, -1.0), 0.8, Vector3(1.1, 1.2, 0.9))
			C.prop(mundo, "Bucket_Metal", b + Vector3(2.4, 0, 0.6), 0.0)
		_:
			C.prop(mundo, "Bed_Twin2", b + Vector3(3.0, 0, fundo - 0.9), PI, Vector3(1.9, 0.8, 2.4))
			_mesa(b + Vector3(0.5, 0, -0.8))
			C.prop(mundo, "Bookcase_2", b + Vector3(-2.5, 0, fundo), PI, Vector3(1.5, 2.6, 0.45))
			C.prop(mundo, "Chest_Wood", b + Vector3(0.8, 0, fundo - 0.2), PI, Vector3(1.3, 0.7, 0.8))
			C.prop(mundo, "Crate_Wooden", b + Vector3(4.2, 0, -2.6), 0.5, Vector3(1.0, 1.0, 1.0), 0.8)
			C.prop(mundo, "Pot_1_Lid", b + Vector3(-LARG / 2.0 + 0.7, 0, -1.0), 0.0)

func _modelo(nome: String, pos: Vector3, rot: float) -> void:
	var m := Modelos.instanciar(nome, 0.015)
	if m == null:
		C.caixa(mundo, Vector3(0.8, 0.8, 0.8), pos + Vector3(0, 0.4, 0), Color(0.55, 0.4, 0.25), rot, 0.02)
		return
	mundo.add_child(m)
	m.global_position = pos
	m.rotation.y = rot

func _mesa(p: Vector3) -> void:
	if C.prop(mundo, "Table_Large", p, 0.0, Vector3(2.9, 0.85, 1.1), 0.6) == null:
		C.cilindro(mundo, 0.75, 0.75, 0.08, p + Vector3(0, 0.78, 0), Color(0.55, 0.38, 0.22), 0.02)
		return
	for x in [-0.6, 0.6]:
		C.prop(mundo, "Stool", p + Vector3(x, 0, 0.75), randf() * TAU)
		C.prop(mundo, "Stool", p + Vector3(x, 0, -0.75), randf() * TAU)
	C.prop(mundo, "Mug", p + Vector3(-0.3, 0.49, 0.1), randf() * TAU)
	C.prop(mundo, "Table_Plate", p + Vector3(0.3, 0.49, -0.1), 0.0)
	C.prop(mundo, "Candle_1", p + Vector3(0.0, 0.49, 0.0), 0.0)

## Cilindro só visual que brilha (vela, potes de poção).
func _brilho_cil(raio: float, alt: float, pos: Vector3, cor: Color) -> void:
	var cm := CylinderMesh.new()
	cm.top_radius = raio
	cm.bottom_radius = raio
	cm.height = alt
	var mi := C.visual(mundo, cm, cor, pos, 0.0)
	mi.material_override = Efeitos._mat_brilho(cor)

func _cama(p: Vector3) -> void:
	C.caixa(mundo, Vector3(1.3, 0.45, 2.2), p + Vector3(0, 0.25, 0), Color(0.45, 0.3, 0.2), 0.0, 0.02)
	C.caixa(mundo, Vector3(1.2, 0.18, 2.0), p + Vector3(0, 0.55, 0), Color(0.92, 0.9, 0.85), 0.0, 0.0)
	C.caixa(mundo, Vector3(1.22, 0.2, 1.2), p + Vector3(0, 0.6, -0.35), Color(0.55, 0.25, 0.3), 0.0, 0.0)
	C.caixa(mundo, Vector3(0.8, 0.15, 0.35), p + Vector3(0, 0.7, 0.75), Color(1, 1, 1), 0.0, 0.0)

func _tapete(p: Vector3, tam: Vector2, cor: Color) -> void:
	var t := C.piso(mundo, tam, p, cor)
	t.material_override = Toon.material(cor, 0.0)

func _lareira(p: Vector3) -> void:
	C.caixa(mundo, Vector3(0.9, 1.4, 2.0), p + Vector3(0, 0.7, 0), Color(0.55, 0.5, 0.48), 0.0, 0.02)
	C.caixa(mundo, Vector3(0.95, 0.5, 1.2), p + Vector3(0.05, 0.45, 0), Color(0.12, 0.08, 0.08), 0.0, 0.0)
	var fogo := C.cone(mundo, 0.3, 0.6, p + Vector3(0.25, 0.45, 0), Color(1, 0.5, 0.2))
	fogo.material_override = Efeitos._mat_brilho(Color(1.0, 0.55, 0.2, 0.95))
	var luz := OmniLight3D.new()
	luz.light_color = Color(1.0, 0.55, 0.25)
	luz.light_energy = 1.4
	luz.omni_range = 6.0
	luz.position = p + Vector3(0.8, 0.8, 0)
	mundo.add_child(luz)
	var tw := luz.create_tween().set_loops()
	tw.tween_property(luz, "light_energy", 1.8, 0.4).set_trans(Tween.TRANS_SINE)
	tw.tween_property(luz, "light_energy", 1.2, 0.5).set_trans(Tween.TRANS_SINE)

## Placa de madeira pendurada ao lado da porta de lojas e pousadas.
func _placa_pendurada(d: Dictionary) -> void:
	var casa: Node3D = d["casa"]
	var local: Vector3 = casa.get_meta("porta_local")
	var texto: String = {"loja": "LOJA", "pousada": "POUSADA", "taverna": "TAVERNA", "ferraria": "FERRARIA"}.get(d["tipo"], "")
	var pos := casa.global_transform * (local + Vector3(1.25, 2.55, -0.55))
	var yaw: float = float(d["yaw_fora"]) + PI
	C.caixa(mundo, Vector3(0.08, 0.08, 0.6), casa.global_transform * (local + Vector3(1.25, 2.95, -0.3)), Color(0.25, 0.18, 0.12), yaw, 0.0)
	C.placa(mundo, texto, pos, yaw, 34)
