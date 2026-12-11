extends "res://scripts/capitulo.gd"
## Capítulo 4 — O tesouro que dá alergia (Areias de Solcaldo)
## Um reino de deserto onde o dragão Ouraxes guarda o tesouro roubado das cidades, espirrando sem parar.

const OASIS := Vector3(0, 0, 45)
const ENTRADA := Vector3(0, 0, 95)
const RUINAS := Vector3(-45, 0, -20)
const COVIL := Vector3(35, 0, -60)

var caravaneira: Npc
var joqueta: Npc

func config() -> Dictionary:
	cap = 4
	return {
		"ceu_topo": Color(0.35, 0.6, 0.95), "ceu_horizonte": Color(0.98, 0.9, 0.72),
		"chao": Color(0.92, 0.78, 0.52), "neblina": 0.005, "neblina_cor": Color(0.98, 0.9, 0.72),
		"sol_cor": Color(1.0, 0.92, 0.75), "sol_energia": 1.25, "sol_angulo": Vector3(-62, -20, 0), "ambiente": 0.35,
		"arvores": ["DeadTree_3", "DeadTree_4", "TwistedTree_4"], "n_arvores": 18,
		"pedras": ["Rock_Big_1", "Rock_Big_2", "Rock_Medium_2", "Rock_Medium_3"], "n_pedras": 50,
		"miudos": ["Grass_Wispy_Tall", "Pebble_Round_2", "Pebble_Square_4"], "n_miudos": 60, "grama": false,
		"morros": Color(0.88, 0.7, 0.45), "altura_morros": 0.7, "entrada": ENTRADA, "raio": 115.0,
		"cidade": OASIS, "casas": 6, "raio_cidade": 16.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.85, 0.72, 0.5), "parede": Color(0.95, 0.85, 0.65), "telhado": Color(0.8, 0.45, 0.25),
	}

func montar() -> void:
	# lago do oásis com palmeiras improvisadas
	var lago := C.disco(mundo, 5.0, OASIS + Vector3(0, 0.04, 0), Color(0.3, 0.65, 0.75))
	lago.material_override = Efeitos._mat_brilho(Color(0.3, 0.65, 0.78, 0.95))
	for i in range(6):
		var a := TAU * i / 6.0
		var p := OASIS + Vector3(cos(a), 0, sin(a)) * 7.0
		C.cilindro(mundo, 0.22, 0.3, 5.0, p + Vector3(0, 2.5, 0), Color(0.6, 0.45, 0.28), 0.02)
		for k in range(5):
			var folha := C.visual(mundo, _caixa_mesh(Vector3(0.5, 0.08, 2.6)), Color(0.35, 0.6, 0.25), p + Vector3(0, 5.0, 0), 0.02)
			folha.rotation = Vector3(0.4, TAU * k / 5.0, 0)
	# ruínas: colunas quebradas
	for i in range(10):
		var a := TAU * i / 10.0
		var alt := randf_range(1.5, 5.5)
		C.cilindro(mundo, 0.8, 0.9, alt, RUINAS + Vector3(cos(a) * 11.0, alt / 2.0, sin(a) * 11.0), Color(0.85, 0.75, 0.6), 0.03)
	livre(RUINAS, 14.0)
	# covil: anel de rochas e montes de ouro
	for i in range(14):
		var a := TAU * i / 14.0
		if absf(angle_difference(a, PI / 2.0)) < 0.35:
			continue
		C.caixa(mundo, Vector3(5, 7, 4), COVIL + Vector3(cos(a) * 19.0, 3.5, sin(a) * 19.0), Color(0.7, 0.55, 0.38), -a, 0.03)
	for i in range(5):
		var a := TAU * i / 5.0 + 0.3
		var monte := CylinderMesh.new()
		monte.top_radius = 0.3
		monte.bottom_radius = 1.8
		monte.height = 1.2
		C.visual(mundo, monte, Color(1.0, 0.82, 0.25), COVIL + Vector3(cos(a) * 12.0, 0.6, sin(a) * 12.0), 0.02)
	livre(COVIL, 22.0)
	_moradores()

func _moradores() -> void:
	caravaneira = npc("Caravaneira Duna", visual(Color(0.85, 0.55, 0.3), Color(0.15, 0.1, 0.08), {"acessorios": ["capuz"]}), OASIS + Vector3(0, 0, -9), PI)
	joqueta = npc("Joqueta Miragem", visual(Color(0.4, 0.6, 0.85), Color(0.3, 0.2, 0.15)), OASIS + Vector3(9, 0, 2), -PI / 2.0)
	mercador("Vendedor de Areia", visual(Color(0.7, 0.3, 0.4), Color(0.2, 0.15, 0.1)), OASIS + Vector3(-9, 0, 3), PI / 2.0, ["pocao", "elixir", "espada_solar", "cota_malha", "trevo"], "Vendo de tudo. Até areia. Principalmente areia.")
	pousada("Tenda do Descanso", visual(Color(0.9, 0.85, 0.7), Color(0.4, 0.3, 0.2)), OASIS + Vector3(-5, 0, 10), 0.0, 15)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(joqueta, "camelos", "Corrida de camelos", "Fale com a Joqueta Miragem para correr", [
		L("Joqueta Miragem", "Corrida de camelos! Cinco bandeiras antes de o sol mexer. Topa?", "MIR_C4_001"),
		L("Dario", "Eu não tenho camelo.", "DAR_C4_001"),
		L("Joqueta Miragem", "Você corre a pé. Os camelos também. É uma corrida justa.", "MIR_C4_002"),
	], _corrida)

func historia() -> void:
	await titulo_capitulo()
	principal("Chegue ao oásis de Solcaldo")
	await falar([
		L("Celestina", "Que calor. Bênção de sombra: duas moedas por minuto.", "CEL_C4_001"),
		L("Hilda", "Areia quente. Parece cama de pedra aquecida. Gostei.", "HIL_C4_001"),
	])
	await falar_com(caravaneira, "Fale com a Caravaneira Duna no oásis")
	await falar([
		L("Caravaneira Duna", "Um dragão roubou o ouro de todas as cidades do deserto e se escondeu.", "DUN_C4_001"),
		L("Caravaneira Duna", "O estranho é que ele espirra o tempo todo. Dá pra ouvir de longe: ATCHIM!", "DUN_C4_002"),
		L("Dario", "Um dragão alérgico... a quê?", "DAR_C4_002"),
		L("Caravaneira Duna", "Ninguém sabe. Minha caravana vai até as ruínas. Me escolta e eu mostro o caminho.", "DUN_C4_003"),
	])
	principal("Escolte a caravana pelo deserto até as ruínas")
	var camelo := veiculo(OASIS + Vector3(-6, 0, -12), Color(0.82, 0.65, 0.4), Vector3(1.4, 1.4, 2.6))
	var bichos := bando(["escorpiao", "mumia"], 3, Vector3(-20, 0, 15), 6.0)
	bichos.append_array(bando(["escorpiao", "escorpiao", "mumia"], 3, RUINAS + Vector3(10, 0, 18), 6.0))
	derrotar(bichos)
	Jogo.objetivo("Fique perto da caravana (ela só anda com você por perto)")
	await escolta(camelo, [Vector3(-20, 0, 15), RUINAS + Vector3(8, 0, 16), RUINAS + Vector3(4, 0, 10)], 3.2)
	await derrotar(bichos)
	await falar([
		L("Caravaneira Duna", "Chegamos às ruínas! Daqui pra frente vocês seguem sozinhos.", "DUN_C4_004"),
		L("", "Ao longe, ecoando nas pedras: ATCHIIIIM!"),
		L("Lira", "(só sons, imitando um espirro enorme) Hm... HMM-CHIM!", "LIR_C4_001"),
	])
	principal("Siga o rastro de espirros até o covil")
	var marcas := [RUINAS + Vector3(15, 0, -15), Vector3(10, 0, -40), COVIL + Vector3(0, 0, 24)]
	for i in marcas.size():
		C.disco(mundo, 2.5, marcas[i] + Vector3(0, 0.05, 0), Color(0.3, 0.25, 0.2))
	for i in marcas.size():
		await ir_ate(marcas[i], "Siga as marcas de espirro (%d/3)" % (i + 1), 4.0)
		fala("Dario", ["Areia queimada... e moedas espalhadas. Ele espirrou aqui.", "Mais uma. Esse dragão espirra ouro?", "Tá perto. Dá pra sentir o cheiro de... moeda velha."][i])
		Jogo.ganhar_moedas(8)
		if i == 1:
			await derrotar(bando(["mumia", "escorpiao"], 3, marcas[i] + Vector3(0, 0, -6), 5.0), "Defenda-se!")
	await falar([
		L("Dario", "Um mapa do tesouro jogado na entrada. Olha o papel... tem o timbre do palácio de Pedraluz.", "DAR_C4_003"),
		L("Celestina", "Papel de rico. Deixa eu guardar, vale alguma coisa.", "CEL_C4_002"),
	])
	Progresso.flags["pista_4"] = true
	await ir_ate(COVIL + Vector3(0, 0, 12), "Entre no covil do tesouro")
	await _luta_ouraxes()
	await fim_capitulo()
	if not Progresso.feita(_id("tesouro")):
		secundaria(caravaneira, "tesouro", "Devolver o tesouro", "Leve os 3 baús do covil para a Caravaneira Duna", [
			L("Caravaneira Duna", "O tesouro! As cidades vão poder respirar. Me ajuda a levar os baús?", "DUN_C4_005"),
		], _tesouro)

func _luta_ouraxes() -> void:
	var d := Ouraxes.new()
	d.nivel = nivel_inimigo()
	d.position = COVIL + Vector3(0, 0.3, -4)
	d.covil = COVIL
	mundo.add_child(d)
	await falar([
		L("Ouraxes", "Quem invade o covil do grande Ouraxes, senhor do tesou— ATCHIIIM!", "OUR_C4_001"),
		L("Dario", "Saúde.", "DAR_C4_004"),
		L("Ouraxes", "Obrigado. Quer dizer: MORRAM! (fungada)", "OUR_C4_002"),
		L("Dario", "Ele espirra perto do ouro... É alérgico a OURO!", "DAR_C4_005"),
		L("", "Aperte [E] perto do dragão para jogar 5 moedas nele: ele espirra e fica vulnerável. Pise nos montes de ouro para pegar mais \"munição\"."),
		L("Celestina", "Jogar... MOEDAS? Fora. Fora de cogitação. Absurdo.", "CEL_C4_003"),
	])
	_municao(d)
	d.fase_mudou.connect(func(f):
		if f == 3 and not Progresso.flags.has("celestina_jogou"):
			_celestina_joga(d))
	await lutar_chefe(d, "Derrote o Ouraxes (jogue moedas nele com [E])")
	await falar([
		L("Ouraxes", "Chega... chega de ouro... eu nunca quis esse tesouro, eu só... ATCHIM... fui mandado guardar.", "OUR_C4_003"),
		L("Ouraxes", "Podem levar tudo. Eu vou morar numa caverna de prata. Prata eu tolero.", "OUR_C4_004"),
	])
	d.queue_free()

## Montes de ouro do covil: pisar dá moedas para jogar no dragão (renasce depois).
func _municao(d: Node3D) -> void:
	for i in range(5):
		var a := TAU * i / 5.0 + 0.3
		_monte(COVIL + Vector3(cos(a) * 12.0, 0, sin(a) * 12.0), d)

func _monte(p: Vector3, d: Node3D) -> void:
	while is_instance_valid(d) and not bool(d.get("morto")):
		await coletar([p], "punhado de ouro", "", "", Color(1, 0.85, 0.3))
		Jogo.ganhar_moedas(10)
		await get_tree().create_timer(8.0).timeout

func _celestina_joga(d: Node3D) -> void:
	Progresso.flags["celestina_jogou"] = true
	await falar([
		L("Celestina", "...Tá bom. TÁ BOM! Se é pra salvar o deserto...", "CEL_C4_004"),
		L("Celestina", "Adeus, minhas economias. Adeus, minha aposentadoria. Adeus, minha bolsinha de veludo.", "CEL_C4_005"),
		L("Celestina", "TOMA, SEU LAGARTO ALÉRGICO!", "CEL_C4_006"),
	])
	if is_instance_valid(d):
		d.call("espirrar", 9.0, true)
	await espera(2.0)
	fala("Celestina", "(chorando baixinho) Eu vou pedir reembolso pro reino.")

func _corrida() -> void:
	var pontos := [OASIS + Vector3(25, 0, 10), Vector3(40, 0, 50), Vector3(20, 0, 75), Vector3(-25, 0, 70), OASIS + Vector3(-12, 0, 12)]
	var ok: bool = await corrida(pontos, 55.0, "CORRIDA DE CAMELOS")
	if ok:
		await falar([
			L("Joqueta Miragem", "Você ganhou dos camelos! A pé! Leva o prêmio.", "MIR_C4_003"),
			L("Hilda", "Os camelos dormiram no meio da corrida. Me identifiquei.", "HIL_C4_002"),
		])
		Progresso.concluir(_id("camelos"), 80, 60)
	else:
		await falar([L("Joqueta Miragem", "Os camelos ganharam. Eles sempre ganham. Tenta de novo!", "MIR_C4_004")])
		Progresso.missoes.erase(_id("camelos"))

func _tesouro() -> void:
	await coletar([COVIL + Vector3(-6, 0, -6), COVIL + Vector3(6, 0, -8), COVIL + Vector3(0, 0, -12)], "baú do tesouro", "", "", Color(1, 0.8, 0.2))
	await falar_com(caravaneira)
	var r: int = await Menu.escolha("A Celestina quer ficar com \"só uma partezinha\" do tesouro.", ["Devolver tudo", "Deixar ela pegar uma moedinha"])
	if r == 0:
		await falar([
			L("Caravaneira Duna", "Tudo devolvido! As cidades do deserto agradecem, Herói honesto.", "DUN_C4_006"),
			L("Celestina", "Honesto. Que palavra feia.", "CEL_C4_007"),
		])
		Progresso.concluir(_id("tesouro"), 140, 40)
	else:
		await falar([
			L("Celestina", "Só uma moedinha... de cada baú... das grandes...", "CEL_C4_008"),
			L("Caravaneira Duna", "Vou fingir que não vi. Leva isso também, vai.", "DUN_C4_007"),
		])
		Progresso.concluir(_id("tesouro"), 90, 120)

class Ouraxes extends "res://scripts/chefe.gd":
	## Dragão alérgico a ouro. [E] perto dele joga 5 moedas: espirro = janela de dano.
	## Ataques: bafo de fogo em cone (fila de áreas), rabada em volta, e voo com pancada no chão.
	var covil := Vector3.ZERO
	var espirrando := 0.0
	var _cabeca: Node3D

	func montar() -> void:
		nome = "Ouraxes"
		vida_max = 760.0
		dano_base = 16.0
		raio_colisao = 1.6
		altura = 3.6
		var verm := Color(0.75, 0.2, 0.15)
		var b := _esf(1.6, verm, Vector3(0, 1.8, 0))
		b.scale = Vector3(1.2, 1.0, 1.8)
		_esf(1.1, Color(0.95, 0.75, 0.45), Vector3(0, 1.5, -0.8)).scale = Vector3(1, 0.8, 1.2)
		_cabeca = Node3D.new()
		_cabeca.position = Vector3(0, 3.6, -2.6)
		corpo.add_child(_cabeca)
		var c := _esf(0.9, verm, Vector3.ZERO, _cabeca)
		c.scale = Vector3(1, 0.85, 1.3)
		for lado in [-1.0, 1.0]:
			_esf(0.18, Color(1, 0.9, 0.2), Vector3(0.4 * lado, 0.35, -0.6), _cabeca)
			var chifre := CylinderMesh.new()
			chifre.top_radius = 0.0
			chifre.bottom_radius = 0.18
			chifre.height = 0.9
			var ch := MeshInstance3D.new()
			ch.mesh = chifre
			ch.material_override = Toon.material(Color(0.95, 0.9, 0.8), 0.02)
			ch.position = Vector3(0.45 * lado, 0.8, 0.3)
			ch.rotation.x = -0.5
			_cabeca.add_child(ch)
			var asa := _esf(1.2, verm.darkened(0.2), Vector3(2.0 * lado, 3.0, 0.2))
			asa.scale = Vector3(1.8, 0.15, 1.2)
			var tw := asa.create_tween().set_loops()
			tw.tween_property(asa, "rotation:z", 0.35 * lado, 0.6)
			tw.tween_property(asa, "rotation:z", -0.2 * lado, 0.6)
		var rabo := _esf(0.5, verm, Vector3(0, 1.4, 3.2))
		rabo.scale = Vector3(1, 1, 3)
		_esf(0.35, Color(1.0, 0.6, 0.6), Vector3(0, 3.4, -3.7))

	func _esf(r: float, cor: Color, pos: Vector3, pai: Node3D = null) -> MeshInstance3D:
		var s := SphereMesh.new()
		s.radius = r
		s.height = r * 2.0
		var mi := MeshInstance3D.new()
		mi.mesh = s
		mi.material_override = Toon.material(cor, 0.03)
		mi.position = pos
		(pai if pai else corpo).add_child(mi)
		return mi

	func _process(_d: float) -> void:
		if morto or not Jogo.combate or Jogo.jogador == null:
			return
		if Input.is_action_just_pressed("interagir") and Jogo.pode_controlar():
			jogar_moedas()

	func jogar_moedas() -> void:
		var j: Node3D = Jogo.jogador
		if j.global_position.distance_to(global_position) > 14.0:
			Jogo.toast("Chegue mais perto do dragão para jogar moedas!", Color(1, 0.8, 0.5))
			return
		if Jogo.moedas < 5:
			Jogo.toast("Sem moedas! Pise nos montes de ouro.", Color(1, 0.6, 0.5))
			return
		Jogo.ganhar_moedas(-5)
		Efeitos.faiscas(get_parent(), global_position + Vector3(0, 3, 0), Vector3.UP, true)
		var reclama := ["Minhas moedas!", "Isso é dinheiro do GRUPO!", "Cada moeda é um pedaço do meu coração!"]
		if randf() < 0.5:
			Jogo.fala_rapida("Celestina", reclama[randi() % reclama.size()])
		espirrar(4.5, false)

	func espirrar(seg: float, grande: bool) -> void:
		espirrando = seg
		Jogo.aviso("ATCHIIIIM!" if not grande else "ATCHIIIIIIIIIIIIM!!!", Color(1, 0.9, 0.5), 64 if not grande else 90, 1.0)
		if Jogo.jogador:
			Jogo.jogador.call("tremer", 0.4 if not grande else 1.0)
		abrir_janela(seg, "")

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if espirrando > 0.0:
			espirrando -= delta
			velocity.x = 0.0
			velocity.z = 0.0
			_cabeca.rotation.x = sin(_t * 14.0) * 0.3
			return
		_cabeca.rotation.x = 0.0
		var dist := global_position.distance_to(a.global_position)
		if dist > 8.0:
			andar_ate(a.global_position, 3.0, delta, 7.0)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta, 3.0)
		if _cd <= 0.0:
			var r := randf()
			var frente := (a.global_position - global_position)
			frente.y = 0.0
			frente = frente.normalized()
			if r < 0.45:
				_cd = 2.6
				Jogo.fala_rapida("Ouraxes", "Bafo de fogo!")
				for i in range(4 + fase):
					area(global_position + frente * (3.5 + i * 2.6), 1.8 + i * 0.25, 0.8 + i * 0.12, dano_base, Color(1.0, 0.45, 0.1))
			elif r < 0.75:
				_cd = 2.0
				area(global_position, 6.0, 1.1, dano_base * 1.2, Color(0.8, 0.25, 0.15))
			else:
				_cd = 3.2
				# levanta voo e cai em cima do alvo
				var tw := create_tween()
				tw.tween_property(corpo, "position:y", 6.0, 0.6)
				tw.tween_property(corpo, "position:y", 0.0, 0.4)
				area(a.global_position, 4.0, 1.0, dano_base * 1.5, Color(0.9, 0.3, 0.2))
				global_position = global_position.lerp(Vector3(a.global_position.x, global_position.y, a.global_position.z), 0.6)

	func forcar_vitoria() -> void:
		Jogo.moedas += 10
		jogar_moedas()
		await super.forcar_vitoria()
