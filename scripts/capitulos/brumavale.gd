extends "res://scripts/capitulo.gd"
## Capítulo 1 — A ponte dos formulários (Brumavale)
## Uma vila de pântano e névoa isolada: a única ponte foi "interditada para vistoria" por Sir Protocolo.

const VILA := Vector3(0, 0, 0)
const PONTE := Vector3(0, 0, -50)
const PANTANO := Vector3(-52, 0, 18)
const ENTRADA := Vector3(0, 0, 82)

var prefeita: Npc
var curandeira: Npc
var cozinheiro: Npc
var escriturario: Npc
var _barreira: Array = []

func config() -> Dictionary:
	cap = 1
	return {
		"ceu_topo": Color(0.42, 0.5, 0.52), "ceu_horizonte": Color(0.7, 0.76, 0.72),
		"chao": Color(0.33, 0.45, 0.3), "neblina": 0.014, "neblina_cor": Color(0.66, 0.72, 0.68),
		"sol_cor": Color(0.9, 0.95, 0.9), "sol_energia": 0.6, "ambiente": 0.35, "saturacao": 0.95,
		"arvores": ["TwistedTree_1", "TwistedTree_2", "TwistedTree_3", "DeadTree_1", "DeadTree_2", "Birch_3"],
		"n_arvores": 90, "pedras": ["Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_4"],
		"miudos": ["Fern_1", "Fern_2", "Mushroom_Common", "Mushroom_Oyster", "Plant_7_Big"], "n_miudos": 220,
		"entrada": ENTRADA, "entrada_yaw": 0.0, "raio": 105.0,
		"cidade": VILA, "casas": 7, "raio_cidade": 17.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.5, 0.48, 0.42), "parede": Color(0.75, 0.72, 0.62), "telhado": Color(0.35, 0.4, 0.3),
	}

func montar() -> void:
	livre(PONTE, 16.0)
	livre(Vector3(0, 0, 40), 4.0)
	# rio largo de ponta a ponta, com parede invisível (só passa pela ponte)
	var agua := C.piso(mundo, Vector2(240, 16), Vector3(0, 0.03, PONTE.z), Color(0.3, 0.42, 0.45))
	agua.material_override = Efeitos._mat_brilho(Color(0.36, 0.5, 0.52, 0.92))
	for lado in [-1.0, 1.0]:
		C.colisao(mundo, Vector3(115, 4, 14), Vector3(lado * 62.0, 2.0, PONTE.z))
	# a ponte de madeira
	for i in range(9):
		C.caixa(mundo, Vector3(5.0, 0.25, 1.7), PONTE + Vector3(0, 0.25, -7.0 + i * 1.75), Color(0.52, 0.38, 0.24), 0.0, 0.02)
	for lado in [-1.0, 1.0]:
		for z in [-7.5, 0.0, 7.5]:
			C.cilindro(mundo, 0.15, 0.18, 1.6, PONTE + Vector3(2.6 * lado, 0.8, z), Color(0.4, 0.29, 0.18), 0.02)
	# a barreira da vistoria
	for x in [-1.6, 0.0, 1.6]:
		_barreira.append(C.caixa(mundo, Vector3(1.4, 1.1, 0.2), PONTE + Vector3(x, 0.8, 8.5), Color(0.95, 0.85, 0.3), 0.0, 0.02))
	var placa := C.placa(mundo, "INTERDITADA PARA VISTORIA\nFavor aguardar (prazo: indeterminado)", PONTE + Vector3(0, 2.4, 8.7), 0.0, 40)
	_barreira.append(placa)
	# estrada de terra da entrada até a vila
	C.piso(mundo, Vector2(5, 60), Vector3(0, 0.01, 50), Color(0.45, 0.38, 0.3))
	# lama do pântano
	C.disco(mundo, 22.0, PANTANO + Vector3(0, 0.02, 0), Color(0.3, 0.33, 0.22))
	livre(PANTANO, 10.0)
	_moradores()

func _moradores() -> void:
	prefeita = npc("Prefeita Garoa", visual(Color(0.4, 0.45, 0.55), Color(0.75, 0.75, 0.78), {"acessorios": ["oculos", "coque"]}), VILA + Vector3(3, 0, 4), PI)
	curandeira = npc("Erva-Doce", visual(Color(0.5, 0.6, 0.4), Color(0.4, 0.25, 0.15)), VILA + Vector3(-8, 0, -4), PI / 2.0)
	cozinheiro = npc("Cozinheiro Brejo", visual(Color(0.95, 0.95, 0.92), Color(0.2, 0.15, 0.12)), VILA + Vector3(8, 0, -3), -PI / 2.0)
	escriturario = npc("Escriturário", visual(Color(0.25, 0.22, 0.3), Color(0.15, 0.12, 0.12), {"acessorios": ["oculos"]}), PONTE + Vector3(3.2, 0, 11), PI)
	pousada("Dona do Albergue", visual(Color(0.6, 0.35, 0.3), Color(0.5, 0.3, 0.2)), VILA + Vector3(-4, 0, 8), 0.0, 10)
	mercador("Mascate do Brejo", visual(Color(0.45, 0.35, 0.25), Color(0.3, 0.2, 0.1)), VILA + Vector3(6, 0, 7), PI, ["pocao", "pao", "espada_ferro", "gibao", "trevo"], "Botas impermeáveis acabaram. Poção ainda tem.")
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(cozinheiro, "sapos", "Sapos para o cozinheiro", "Cace 3 sapos gigantes no pântano (oeste)", [
		L("Cozinheiro Brejo", "Sem ponte, sem comida. Mas o pântano está cheio de sapo gigante...", "BRE_C1_001"),
		L("Cozinheiro Brejo", "Me traz três e eu faço um ensopado que a vila inteira come por uma semana!", "BRE_C1_002"),
		L("Celestina", "Ensopado de sapo. Vou cobrar a bênção da panela à parte.", "CEL_C1_001"),
	], _sapos)
	secundaria(prefeita, "bolsa", "A bolsa no pântano", "Ache a bolsa da Celestina no pântano", [], _bolsa)

func pos_capitulo() -> void:
	for b in _barreira:
		if is_instance_valid(b):
			b.queue_free()

# ------------------------------------------------------------------ história
func historia() -> void:
	await titulo_capitulo()
	principal("Siga a estrada até Brumavale")
	await falar([
		L("Dario", "Brumavale. Dizem que aqui a névoa é tão grossa que dá pra cortar com faca.", "DAR_C1_001"),
		L("Celestina", "Cortar névoa com faca gasta a lâmina. Afiação: quatro moedas.", "CEL_C1_002"),
		L("Hilda", "Névoa é bom. Parece cobertor.", "HIL_C1_001"),
	])
	# emboscada na estrada
	await ir_ate(Vector3(0, 0, 48), "Siga a estrada até Brumavale", 6.0)
	fala("Dario", "Sapos! Do tamanho de cachorro! Por que tudo nesse reino é do tamanho errado?")
	await derrotar(bando(["sapo"], 4, Vector3(0, 0, 40), 6.0), "Derrote os sapos da estrada")
	principal("Fale com a Prefeita Garoa na vila")
	await falar_com(prefeita, "Fale com a Prefeita Garoa na vila")
	await falar([
		L("Prefeita Garoa", "Graças aos céus, o Herói Oficial! Estamos presos há três semanas.", "GAR_C1_001"),
		L("Prefeita Garoa", "Um cavaleiro muito educado fechou a ponte \"para vistoria\". Sem a ponte, não chega comida nem remédio.", "GAR_C1_002"),
		L("Dario", "Um cavaleiro educado que fecha pontes. Esse é novo.", "DAR_C1_002"),
		L("Prefeita Garoa", "Ele diz que reabre se alguém apresentar o Formulário de Desinterdição com sete carimbos.", "GAR_C1_003"),
		L("Prefeita Garoa", "Mas antes: a Erva-Doce precisa de ervas do brejo para os doentes. Pode ajudar?", "GAR_C1_004"),
	])
	# remédios
	principal("Colete 5 ervas do brejo para a curandeira")
	var ervas := []
	for i in range(5):
		var a := TAU * i / 5.0
		ervas.append(PANTANO + Vector3(cos(a) * 12.0, 0, sin(a) * 12.0))
	var guardas := bando(["sapo"], 3, PANTANO, 9.0)
	Jogo.combate = true
	await coletar(ervas, "erva do brejo", "Colete as ervas do brejo", "", Color(0.6, 1.0, 0.5))
	for g in guardas:
		if is_instance_valid(g) and not g.morto:
			await derrotar(guardas, "Espante os sapos do brejo")
			break
	Jogo.combate = false
	await falar_com(curandeira, "Leve as ervas para a Erva-Doce")
	await falar([
		L("Erva-Doce", "Que lindas! Com isso faço xarope pra vila toda.", "ERV_C1_001"),
		L("Celestina", "Xarope eu faço de graça... não, espera, eu nunca faço nada de graça.", "CEL_C1_003"),
		L("Erva-Doce", "Leva essas poções. Por conta da casa.", "ERV_C1_002"),
		L("Celestina", "\"Por conta da casa\"... que expressão linda e estranha.", "CEL_C1_004"),
	])
	Progresso.dar_item("pocao", 3)
	Progresso.ganhar_xp(40)
	# os sete carimbos
	principal("Fale com o Escriturário na ponte")
	await falar_com(escriturario, "Fale com o Escriturário na ponte")
	await falar([
		L("Escriturário", "Bom dia. Formulário de Desinterdição, modelo 7-B. Em três vias.", "ESC_C1_001"),
		L("Escriturário", "São necessários sete carimbos. Os guichês estão espalhados pelo vale. Alguns guichês... resistem.", "ESC_C1_002"),
		L("Dario", "Resistem como?", "DAR_C1_003"),
		L("Escriturário", "Com violência burocrática.", "ESC_C1_003"),
	])
	principal("Consiga os 7 carimbos espalhados pelo vale")
	var pontos_carimbo := [Vector3(30, 0, 20), Vector3(45, 0, -20), Vector3(-30, 0, -25), Vector3(-75, 0, 40), Vector3(60, 0, 55), Vector3(-40, 0, 70), Vector3(20, 0, -32)]
	var resistentes := []
	for k in [0, 2, 4]:
		resistentes.append_array(bando(["burocrata", "burocrata", "sapo"], 3, pontos_carimbo[k], 5.0))
	# momento do grupo: a Lira gasta a magia num inimigo à toa
	_lira_gasta_magia(pontos_carimbo[1])
	Jogo.combate = true
	await coletar(pontos_carimbo, "carimbo", "Consiga os carimbos", "carimbo", Color(0.95, 0.5, 0.45))
	await derrotar(resistentes, "Termine com os guichês que resistem")
	await falar([
		L("Dario", "Sete carimbos. Esse aqui é estranho... é igualzinho ao do Cartório Real de Pedraluz.", "DAR_C1_004"),
		L("Celestina", "Carimbo é tudo igual. Igual moeda. Aliás, cadê a minha bolsa?", "CEL_C1_005"),
	])
	Progresso.flags["pista_1"] = true
	# a luta na ponte
	principal("Leve o formulário à ponte")
	await ir_ate(PONTE + Vector3(0, 0, 11), "Leve o formulário carimbado à ponte")
	await _luta_protocolo()
	for b in _barreira:
		if is_instance_valid(b):
			b.queue_free()
	await falar([
		L("Prefeita Garoa", "A ponte está aberta! Brumavale está livre!", "GAR_C1_005"),
		L("Lira", "(só sons, pulando) Hm! Hm-hm!", "LIR_C1_001"),
		L("Hilda", "Ela tá dizendo que tá feliz. Ou que tem sapo na bota dela.", "HIL_C1_002"),
	])
	await fim_capitulo()

func _lira_gasta_magia(perto: Vector3) -> void:
	await espera(4.0)
	if grupo.magia_estado != "pronta":
		return
	var alvo := inimigo("sapo", jogador.global_position + Vector3(6, 0, -4), 1)
	await falar([
		L("Lira", "Um inimigo! Esse é meu!", "LIR_C1_002"),
		L("Dario", "Lira, é um sapinho. Um sapo pequenininho.", "DAR_C1_005"),
		L("Lira", "Ó forças primordiais...!", "LIR_C1_003"),
	])
	grupo.alvo_forcado = alvo.global_position
	grupo.tempo_carga = 2.0
	grupo.magia_estado = "pronta"
	grupo.carregar()
	grupo.tempo_carga = 2.0
	await grupo.cataclisma_lancado
	await espera(1.5)
	await falar([
		L("Dario", "...Você explodiu um sapo. Com uma estrela.", "DAR_C1_006"),
		L("Lira", "(só sons, orgulhosa) Hm-hm!", "LIR_C1_004"),
		L("Celestina", "E agora ela fica muda até amanhã. Ótimo investimento.", "CEL_C1_006"),
	])

func _luta_protocolo() -> void:
	var sir := SirProtocolo.new()
	sir.nivel = nivel_inimigo()
	sir.position = PONTE + Vector3(0, 0.3, 4)
	mundo.add_child(sir)
	await falar([
		L("Sir Protocolo", "Ah, o Herói Oficial! Pontual. Aprecio pontualidade.", "PRO_C1_001"),
		L("Sir Protocolo", "Vejo que trouxe o modelo 7-B. Infelizmente, desde ontem, exigimos o modelo 7-C.", "PRO_C1_002"),
		L("Dario", "Vocês mudaram o formulário ONTEM?", "DAR_C1_007"),
		L("Sir Protocolo", "Conforme o parágrafo terceiro, inciso doze. Mas podemos resolver isto em combate, mediante agendamento prévio...", "PRO_C1_003"),
		L("", "Quando o Sir Protocolo começa a discursar, ataque para interromper! Se o discurso terminar, o grupo \"desiste\" e todos levam dano."),
	])
	await lutar_chefe(sir, "Derrote o Sir Protocolo (interrompa os discursos atacando!)")
	await falar([
		L("Sir Protocolo", "Inaceitável... quer dizer... aceito a derrota. Vou protocolar a minha rendição.", "PRO_C1_004"),
		L("Sir Protocolo", "Saiba, Herói, que meu superior é extremamente ocupado. Trabalha de dia e de noite.", "PRO_C1_005"),
		L("Dario", "Igual a todo mundo.", "DAR_C1_008"),
		L("Sir Protocolo", "Não, não. LITERALMENTE de dia e de noite. Em dois expedientes. Enfim. Com licença.", "PRO_C1_006"),
	])
	sir.queue_free()

# ------------------------------------------------------------------ secundárias
func _sapos() -> void:
	var sapos := []
	for i in range(3):
		sapos.append(inimigo("sapo_gigante", PANTANO + Vector3(-10 + i * 10, 0, -8 + i * 6)))
	await derrotar(sapos)
	Progresso.objetivo(_id("sapos"), "Volte ao Cozinheiro Brejo")
	await falar_com(cozinheiro)
	await falar([
		L("Cozinheiro Brejo", "Três sapões! Hoje tem ensopado!", "BRE_C1_003"),
		L("Hilda", "Posso dormir dentro da panela depois? Parece quentinha.", "HIL_C1_003"),
	])
	Progresso.dar_item("pao", 4)
	Progresso.concluir(_id("sapos"), 80, 30)

func _bolsa() -> void:
	await falar([
		L("Celestina", "Prefeita, por acaso alguém entregou uma bolsa de moedas? Fui ROUBADA no pântano.", "CEL_C1_007"),
		L("Prefeita Garoa", "Roubada? No pântano só tem sapo.", "GAR_C1_006"),
		L("Celestina", "Então foi um sapo. Um sapo ladrão. Herói, recupere minha bolsa!", "CEL_C1_008"),
	])
	await coletar([PANTANO + Vector3(6, 0, 10)], "bolsa da Celestina", "", "", Color(1, 0.85, 0.3))
	await falar([
		L("Dario", "Achei. Estava em cima de uma pedra, aberta, sem nenhum sapo por perto.", "DAR_C1_009"),
		L("Celestina", "O sapo fugiu ao ver o Herói. Faz sentido. Obrigada... aqui, uma moedinha de recompensa.", "CEL_C1_009"),
		L("Dario", "Essa moeda tem um furo.", "DAR_C1_010"),
		L("Celestina", "É a minha moeda da sorte. Cuida bem dela. E devolve depois.", "CEL_C1_010"),
	])
	Progresso.dar_item("moeda_furada")
	Progresso.concluir(_id("bolsa"), 60, 0)

# ================================================================== o chefe
class SirProtocolo extends "res://scripts/chefe.gd":
	## Sir Protocolo: lança formulários e carimbos. De tempos em tempos começa um discurso:
	## a barra de "convencimento" enche; se encher, o grupo desiste (todo mundo leva dano e fica tonto).
	## Bater nele durante o discurso interrompe e abre a janela de dano.
	var discursando := false
	var convencimento := 0.0
	var _rotulo: Label3D
	var _frases := [
		"Conforme o regulamento de combate, artigo 4º...",
		"...e considerando o disposto no anexo B, parágrafo único...",
		"...fica o Herói notificado de que a sua derrota é obrigatória...",
		"...salvo disposição em contrário, que não há...",
	]

	func montar() -> void:
		nome = "Sir Protocolo"
		vida_max = 520.0
		dano_base = 12.0
		chibi({"cor_roupa": Color(0.82, 0.82, 0.86), "cor_detalhe": Color(0.6, 0.15, 0.2), "cor_cabelo": Color(0.85, 0.85, 0.88), "acessorios": ["oculos", "pena"], "arma": "espada"}, 1.5)
		_rotulo = Label3D.new()
		_rotulo.font_size = 40
		_rotulo.pixel_size = 0.006
		_rotulo.outline_size = 12
		_rotulo.modulate = Color(1, 0.9, 0.7)
		_rotulo.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		_rotulo.position.y = 4.2
		_rotulo.visible = false
		add_child(_rotulo)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if discursando:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta)
			convencimento += delta / (5.0 if fase == 1 else 4.0)
			_rotulo.text = "%s\n[%s]" % [_frases[int(_t) % _frases.size()], "■".repeat(int(convencimento * 10)) + "□".repeat(10 - int(convencimento * 10))]
			if convencimento >= 1.0:
				_terminar_discurso(true)
			return
		var dist := global_position.distance_to(a.global_position)
		if dist > 5.0:
			andar_ate(a.global_position, 3.0, delta, 4.0)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta)
		if _cd <= 0.0:
			var r := randf()
			if r < 0.3 or (fase >= 2 and r < 0.45):
				_comecar_discurso()
			elif r < 0.7:
				_cd = 1.6
				for i in range(2 + fase):
					arremesso(a.global_position + Vector3(randf_range(-2.5, 2.5), 0, randf_range(-2.5, 2.5)), dano_base, Color(0.97, 0.95, 0.88), 1.1)
			else:
				_cd = 2.2
				if modelo:
					modelo.call("golpe")
				area(global_position + (a.global_position - global_position).normalized() * 2.5, 3.2, 1.0, dano_base * 1.4, Color(0.75, 0.1, 0.2))

	func _comecar_discurso() -> void:
		discursando = true
		convencimento = 0.0
		_rotulo.visible = true
		Jogo.fala_rapida("Sir Protocolo", "Permitam-me uma breve explanação de quarenta minutos...")

	func _terminar_discurso(convenceu: bool) -> void:
		discursando = false
		_rotulo.visible = false
		_cd = 2.5
		if convenceu:
			Jogo.aviso("O grupo foi convencido a desistir!", Color(1, 0.6, 0.5), 40, 1.2)
			for v in [Jogo.jogador, Jogo.tanque]:
				if v and is_instance_valid(v):
					v.call("receber_dano", dano_base * 1.5, self)
		else:
			Jogo.fala_rapida("Sir Protocolo", "Interrompido?! Isso é extremamente irregular!")
			abrir_janela(4.5, "DESCONCENTRADO!")

	func ao_apanhar(_qtd: float, _pesado: bool) -> void:
		if discursando:
			_terminar_discurso(false)

	func forcar_vitoria() -> void:
		_comecar_discurso()
		await get_tree().create_timer(0.3).timeout
		receber_dano(10.0)
		await super.forcar_vitoria()
