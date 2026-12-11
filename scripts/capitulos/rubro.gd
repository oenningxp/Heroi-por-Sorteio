extends "res://scripts/capitulo.gd"
## Capítulo 9 — O baile sem sangue (Vale Rubro)
## A Condessa Valéria, a mais temida do exército, oferece um baile para atrair o grupo.

const VILA := Vector3(0, 0, 60)
const ENTRADA := Vector3(0, 0, 95)
const SALAO := Vector3(0, 0, -45)

var porteiro: Npc
var mestre_valsa: Npc
var governanta: Npc
var _servos: Array = []

func config() -> Dictionary:
	cap = 9
	return {
		"ceu_topo": Color(0.18, 0.08, 0.15), "ceu_horizonte": Color(0.55, 0.2, 0.25),
		"chao": Color(0.28, 0.22, 0.24), "neblina": 0.018, "neblina_cor": Color(0.5, 0.16, 0.2),
		"sol_cor": Color(1.0, 0.6, 0.6), "sol_energia": 0.45, "ambiente": 0.35, "saturacao": 1.05,
		"arvores": ["DeadTree_1", "DeadTree_3", "TwistedTree_1", "TwistedTree_3"], "n_arvores": 70,
		"pedras": ["Rock_Medium_2", "Rock_Medium_4"], "n_pedras": 25,
		"miudos": ["Mushroom_RedCap", "Fern_2", "Grass_Wispy_Tall"], "n_miudos": 120, "grama": false, "nuvens": false,
		"morros": Color(0.22, 0.14, 0.18), "altura_morros": 1.3, "entrada": ENTRADA, "raio": 105.0,
		"cidade": VILA, "casas": 5, "raio_cidade": 14.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.35, 0.3, 0.32), "parede": Color(0.4, 0.32, 0.35), "telhado": Color(0.25, 0.1, 0.15),
	}

func montar() -> void:
	# o salão de baile: chão de mármore, paredes, lustres
	var piso := C.piso(mundo, Vector2(34, 34), SALAO, Color(0.85, 0.82, 0.8))
	piso.material_override = Toon.material(Color(0.85, 0.8, 0.78), 0.0)
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(1, 8, 34), SALAO + Vector3(17.0 * lado, 4, 0), Color(0.45, 0.12, 0.18), 0.0, 0.02)
	C.caixa(mundo, Vector3(34, 8, 1), SALAO + Vector3(0, 4, -17), Color(0.45, 0.12, 0.18), 0.0, 0.02)
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(13, 8, 1), SALAO + Vector3(10.5 * lado, 4, 17), Color(0.45, 0.12, 0.18), 0.0, 0.02)
	for x in [-8.0, 8.0]:
		for z in [-8.0, 8.0]:
			var luz := OmniLight3D.new()
			luz.light_color = Color(1.0, 0.75, 0.55)
			luz.light_energy = 2.2
			luz.omni_range = 14.0
			luz.position = SALAO + Vector3(x, 6.5, z)
			mundo.add_child(luz)
			var lustre := C.cone(mundo, 0.9, 0.8, SALAO + Vector3(x, 7.0, z), Color(1, 0.85, 0.5))
			lustre.material_override = Efeitos._mat_brilho(Color(1.0, 0.85, 0.55, 1.0))
	C.placa(mundo, "GRANDE BAILE DA CONDESSA\nTraje: elegante. Sangue: proibido.", SALAO + Vector3(0, 6.0, 17.6), 0.0, 40)
	livre(SALAO, 22.0)
	_moradores()

func _moradores() -> void:
	porteiro = npc("Mordomo Sombrio", visual(Color(0.12, 0.1, 0.12), Color(0.85, 0.85, 0.88)), SALAO + Vector3(0, 0, 20), 0.0)
	mestre_valsa = npc("Mestre de Valsa", visual(Color(0.5, 0.15, 0.25), Color(0.2, 0.15, 0.12)), VILA + Vector3(7, 0, -4), -PI / 2.0)
	governanta = npc("Governanta Rosa", visual(Color(0.55, 0.35, 0.4), Color(0.6, 0.6, 0.62), {"acessorios": ["coque"]}), VILA + Vector3(-7, 0, -4), PI / 2.0)
	mercador("Boticário Noturno", visual(Color(0.25, 0.15, 0.3), Color(0.1, 0.1, 0.1)), VILA + Vector3(-7, 0, 5), PI / 2.0, ["pocao", "elixir", "armadura_gelo", "espada_solar"], "Poções. Nada de sangue. Juro.")
	pousada("Estalagem do Morcego", visual(Color(0.35, 0.2, 0.25), Color(0.3, 0.2, 0.2)), VILA + Vector3(6, 0, 7), -PI / 2.0, 22)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(mestre_valsa, "valsa", "Concurso de valsa", "Fale com o Mestre de Valsa para dançar", [
		L("Mestre de Valsa", "Concurso de valsa! Um, dois, três... e ninguém pisa no pé de ninguém.", "VAL_C9_001"),
		L("Celestina", "Danço com o Herói. Por dez moedas.", "CEL_C9_001"),
		L("Dario", "VOCÊ me cobra pra dançar COMIGO?", "DAR_C9_001"),
	], _valsa)
	secundaria(governanta, "servos", "Os servos enfeitiçados", "Desperte os 4 servos enfeitiçados pelo vale", [
		L("Governanta Rosa", "Os criados do vale foram enfeitiçados pela Condessa. Andam como sonâmbulos.", "ROS_C9_001"),
		L("Hilda", "Sonâmbulos! Meus colegas de profissão.", "HIL_C9_001"),
	], _servos_tarefa)

func historia() -> void:
	await titulo_capitulo()
	principal("Entre no vale sob a neblina vermelha")
	await falar([
		L("Dario", "Vale Rubro. Neblina vermelha, árvores mortas, morcegos. Aconchegante.", "DAR_C9_002"),
		L("Celestina", "Que lugar sinistro. Os preços aqui devem ser ótimos.", "CEL_C9_002"),
	])
	await ir_ate(VILA + Vector3(0, 0, 16), "Entre no vale sob a neblina", 8.0)
	await derrotar(bando(["morcego_rubro", "servo", "morcego_rubro"], 4, VILA + Vector3(0, 0, 26), 7.0), "Criaturas da neblina!")
	await falar([
		L("", "Uma carta lacrada cai do céu, trazida por um morcego de gravata."),
		L("Dario", "\"A Condessa Valéria convida o Herói Oficial para o Grande Baile. Traje elegante.\"", "DAR_C9_003"),
		L("Dario", "Esse papel... tem a mesma marca d'água dos convites reais de Pedraluz. Mesma gráfica.", "DAR_C9_004"),
		L("Lira", "(só sons, fazendo uma coroa, um ponto de interrogação e um X) Hm. HM.", "LIR_C9_001"),
	])
	Progresso.flags["pista_9"] = true
	principal("Infiltre-se no baile da Condessa")
	await falar_com(porteiro, "Entregue o convite ao Mordomo, na porta do salão")
	await falar([
		L("Mordomo Sombrio", "Convite... em ordem. Traje... (olha a Hilda de armadura) ...aceitável.", "MOR_C9_001"),
		L("Mordomo Sombrio", "Lembrem: é proibido sangrar no salão. A Condessa é muito... sensível.", "MOR_C9_002"),
	])
	principal("Descubra o segredo da Condessa")
	await coletar([SALAO + Vector3(-12, 0, -12), SALAO + Vector3(12, 0, -10), SALAO + Vector3(0, 0, -14)], "pista", "Investigue o salão (3 pistas)", "", Color(1, 0.6, 0.6))
	await falar([
		L("Dario", "Um diário: \"Hoje alguém cortou o dedo no jantar. Desmaiei de novo. Ninguém pode saber.\"", "DAR_C9_005"),
		L("Dario", "Garrafas de suco de tomate escondidas. E um frasco de sais pra desmaio.", "DAR_C9_006"),
		L("Dario", "A vampira mais temida do exército desmaia quando vê sangue!", "DAR_C9_007"),
		L("Hilda", "(com um brilho estranho nos olhos) Sangue, é? Eu tenho bastante.", "HIL_C9_002"),
	])
	await _luta_condessa()
	await fim_capitulo("O Castelo do Crepúsculo está liberado (Esc → Mapa). É o fim da linha.")

func _luta_condessa() -> void:
	var v := CondessaValeria.new()
	v.nivel = nivel_inimigo()
	v.position = SALAO + Vector3(0, 0.3, -8)
	mundo.add_child(v)
	await falar([
		L("Condessa Valéria", "Herói Oficial. Que prazer. Que pescoço. Vamos dançar a última valsa da sua vida?", "VLR_C9_001"),
		L("Dario", "Prefiro não.", "DAR_C9_008"),
		L("Condessa Valéria", "Ninguém prefere.", "VLR_C9_002"),
		L("", "A Condessa é rápida e letal. Mas quando a Hilda se machuca perto dela, ela DESMAIA: atraia a Condessa para perto da Hilda!"),
	])
	_hilda_sangra(v)
	await lutar_chefe(v, "Derrote a Condessa (leve ela até a Hilda)")
	await falar([
		L("Condessa Valéria", "(acordando, tonta) Ai... o tapete... tinha uma gota... no tapete...", "VLR_C9_003"),
		L("Condessa Valéria", "Tá bom, eu me rendo. Mas ninguém conta pro exército que eu desmaio. Tenho uma reputação.", "VLR_C9_004"),
		L("Hilda", "(cheia de curativos, radiante) Esse foi o MELHOR dia da minha vida.", "HIL_C9_003"),
		L("Celestina", "Cada curativo foi uma moeda. Foram quarenta e dois curativos.", "CEL_C9_003"),
	])
	v.queue_free()

## Momento do grupo: a Hilda se machuca de propósito de tempos em tempos (masoquista).
func _hilda_sangra(v: Node3D) -> void:
	var primeira := true
	while is_instance_valid(v) and not bool(v.get("morto")):
		await get_tree().create_timer(9.0 if not testando else 0.5).timeout
		if not is_instance_valid(v) or bool(v.get("morto")) or grupo.hilda == null:
			return
		var h: Node3D = grupo.hilda
		Efeitos.numero(mundo, h.global_position + Vector3(0, 2.4, 0), "*corte*", Color(1, 0.2, 0.25), 52)
		Efeitos.faiscas(mundo, h.global_position + Vector3(0, 1.2, 0), Vector3.UP, false)
		if primeira:
			primeira = false
			fala("Hilda", "Ui! Me cortei! De propósito! Que delícia!")
		else:
			fala("Hilda", ["Mais um cortezinho...", "Ai! Isso! Mais forte!", "Olha, Condessa, sangue!"][randi() % 3])
		v.call("ver_sangue", h.global_position)

func _valsa() -> void:
	var ok: bool = await minigame_tempo("CONCURSO DE VALSA", 6, 4, 0.8)
	if ok:
		await falar([
			L("Mestre de Valsa", "Um, dois, três, perfeito! O casal vencedor!", "VAL_C9_002"),
			L("Celestina", "Dez moedas. O prêmio é meu, o esforço foi seu.", "CEL_C9_003"),
		])
		Progresso.concluir(_id("valsa"), 130, 60)
	else:
		await falar([L("Mestre de Valsa", "Vocês pisaram em todos os pés do salão. Tentem de novo.", "VAL_C9_003")])
		Progresso.missoes.erase(_id("valsa"))

func _servos_tarefa() -> void:
	var lugares := [Vector3(-40, 0, 30), Vector3(40, 0, 25), Vector3(-35, 0, -10), Vector3(45, 0, -20)]
	for p in lugares:
		_servos.append(npc("Servo sonâmbulo", visual(Color(0.2, 0.15, 0.18), Color(0.4, 0.4, 0.4), {"acessorios": ["olheiras"]}), p, randf() * TAU))
	for i in _servos.size():
		var s: Npc = _servos[i]
		await falar_com(s)
		await derrotar(bando(["morcego_rubro"], 2, s.global_position + Vector3(0, 0, -4), 3.0))
		fala("Servo sonâmbulo", ["...Onde eu tô? Que roupa é essa?", "Eu sonhei que era um mordomo. Ah, eu SOU um mordomo.", "Obrigado! Eu tava limpando o mesmo prato há três semanas.", "Livre! Vou tirar férias!"][i])
		s.queue_free()
	await falar_com(governanta)
	await falar([L("Governanta Rosa", "Todos acordados! O vale agradece, Herói.", "ROS_C9_002")])
	Progresso.concluir(_id("servos"), 140, 70)

class CondessaValeria extends "res://scripts/chefe.gd":
	## Rápida: avança como um raio e corta. Quando alguém sangra perto dela (a Hilda),
	## desmaia: janela de dano longa.
	var desmaiada := 0.0
	var _investindo := 0.0
	var _dir := Vector3.ZERO

	func montar() -> void:
		nome = "Condessa Valéria"
		vida_max = 900.0
		dano_base = 24.0
		mult_fora = 0.25
		mult_dentro = 2.0
		chibi({"cor_roupa": Color(0.45, 0.05, 0.12), "cor_detalhe": Color(0.12, 0.08, 0.1), "cor_cabelo": Color(0.12, 0.08, 0.1), "cor_pele": Color(0.92, 0.88, 0.9), "cor_olhos": Color(0.85, 0.1, 0.15), "cabelo_longo": true}, 1.45)

	func ver_sangue(onde: Vector3) -> void:
		if global_position.distance_to(onde) < 9.0 and desmaiada <= 0.0:
			desmaiada = 5.5
			Jogo.fala_rapida("Condessa Valéria", ["Sangue... no meu salão... (desmaia)", "Ai, não, não olha, não olha... (desmaia)", "Que horror! Que lindo! Que horr— (desmaia)"][randi() % 3])
			if modelo:
				modelo.set("deitado", true)
			abrir_janela(5.5, "DESMAIOU!")
		else:
			Efeitos.numero(get_parent(), global_position + Vector3(0, 3, 0), "Longe demais pra ver...", Color(0.9, 0.8, 0.85), 38)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if desmaiada > 0.0:
			desmaiada -= delta
			velocity.x = 0.0
			velocity.z = 0.0
			if desmaiada <= 0.0 and modelo:
				modelo.set("deitado", false)
			return
		if _investindo > 0.0:
			_investindo -= delta
			velocity.x = _dir.x * 16.0
			velocity.z = _dir.z * 16.0
			if a.global_position.distance_to(global_position) < 1.6:
				a.call("receber_dano", dano_base, self)
				_investindo = 0.0
			return
		var dist := global_position.distance_to(a.global_position)
		andar_ate(a.global_position, 5.0 + fase * 0.6, delta, 2.2)
		if _cd <= 0.0:
			if dist > 5.0 or randf() < 0.4:
				_cd = 1.6
				_dir = (a.global_position - global_position)
				_dir.y = 0.0
				_dir = _dir.normalized()
				area(global_position + _dir * 6.0, 1.6, 0.45, dano_base * 0.6, Color(0.7, 0.05, 0.15))
				_investindo = 0.5
			else:
				_cd = 1.2
				if modelo:
					modelo.call("golpe")
				area(global_position + (a.global_position - global_position).normalized() * 1.8, 2.4, 0.5, dano_base, Color(0.7, 0.05, 0.15))

	func forcar_vitoria() -> void:
		ver_sangue(global_position)
		await super.forcar_vitoria()
