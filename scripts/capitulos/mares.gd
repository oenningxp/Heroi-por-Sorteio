extends "res://scripts/capitulo.gd"
## Capítulo 3 — Mar de enjoo (Marés de Coral)
## Um porto bloqueado por navios demônios. O grupo precisa de um barco para cruzar o mar.

const VILA := Vector3(0, 0, 30)
const ENTRADA := Vector3(0, 0, 92)
const CAIS := Vector3(0, 0, -18)
const PRAIA_LESTE := Vector3(70, 0, 0)
const ILHOTA := Vector3(-72, 0, -8)
const NAVIO_GRUPO := Vector3(60, 0, -70)
const NAVIO_ALMIRANTE := Vector3(-30, 0, -78)

var capitao: Npc
var armador: Npc
var pescadora: Npc
var _ceu_tempestade := false

func config() -> Dictionary:
	cap = 3
	return {
		"ceu_topo": Color(0.25, 0.58, 0.95), "ceu_horizonte": Color(0.75, 0.9, 0.98),
		"chao": Color(0.88, 0.8, 0.6), "neblina": 0.0025, "neblina_cor": Color(0.8, 0.9, 0.98),
		"sol_cor": Color(1.0, 0.96, 0.85), "sol_energia": 1.05, "ambiente": 0.3, "saturacao": 1.2,
		"arvores": ["CommonTree_4", "Bush_Large", "Bush_Long_1"], "n_arvores": 30,
		"pedras": ["Rock_Medium_2", "Pebble_Round_3", "Rock_Big_2"], "n_pedras": 25,
		"miudos": ["Grass_Wispy_Tall", "Pebble_Round_1", "Plant_2"], "n_miudos": 80, "grama": false,
		"morros": Color(0.55, 0.62, 0.5), "entrada": ENTRADA, "entrada_yaw": 0.0, "raio": 110.0,
		"cidade": VILA, "casas": 7, "raio_cidade": 17.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.7, 0.62, 0.5), "parede": Color(0.95, 0.93, 0.88), "telhado": Color(0.25, 0.45, 0.7),
	}

func montar() -> void:
	# o mar: tudo ao norte do cais é água (parede invisível na beira, menos no cais)
	var mar := C.piso(mundo, Vector2(260, 120), Vector3(0, 0.04, -75), Color(0.2, 0.5, 0.7))
	mar.material_override = Efeitos._mat_brilho(Color(0.22, 0.55, 0.75, 0.95))
	for lado in [-1.0, 1.0]:
		C.colisao(mundo, Vector3(120, 5, 2), Vector3(lado * 63.0, 2.5, -15.0))
	C.colisao(mundo, Vector3(6, 5, 2), Vector3(0, 2.5, -36.0))
	# cais de madeira
	for i in range(10):
		C.caixa(mundo, Vector3(5.0, 0.3, 2.0), CAIS + Vector3(0, 0.3, -i * 2.0 + 4.0), Color(0.55, 0.4, 0.25), 0.0, 0.02)
	livre(CAIS, 6.0)
	livre(PRAIA_LESTE, 8.0)
	livre(ILHOTA, 10.0)
	C.disco(mundo, 11.0, ILHOTA + Vector3(0, 0.05, 0), Color(0.9, 0.85, 0.65))
	_navio(NAVIO_GRUPO, Color(0.55, 0.4, 0.25), "Lambari")
	_navio(NAVIO_ALMIRANTE, Color(0.28, 0.18, 0.25), "Vômito Negro")
	_moradores()

## Convés de navio (chão com parede invisível em volta) + mastro e vela.
func _navio(centro: Vector3, cor: Color, nome: String) -> void:
	C.caixa(mundo, Vector3(14, 0.4, 26), centro + Vector3(0, 0.2, 0), cor, 0.0, 0.03)
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(0.4, 1.2, 26), centro + Vector3(7.0 * lado, 1.0, 0), cor.darkened(0.2), 0.0, 0.02)
	for z in [-13.0, 13.0]:
		C.caixa(mundo, Vector3(14, 1.2, 0.4), centro + Vector3(0, 1.0, z), cor.darkened(0.2), 0.0, 0.02)
	C.cilindro(mundo, 0.3, 0.35, 14.0, centro + Vector3(0, 7.2, -2), Color(0.45, 0.32, 0.2), 0.02)
	var vela := C.visual(mundo, _caixa_mesh(Vector3(9, 7, 0.1)), Color(0.95, 0.93, 0.85), centro + Vector3(0, 9.0, -2.2), 0.02)
	vela.rotation.y = 0.0
	C.placa(mundo, nome, centro + Vector3(0, 2.2, 13.3), 0.0, 48)
	livre(centro, 16.0)

func _moradores() -> void:
	capitao = npc("Capitão do Porto", visual(Color(0.2, 0.3, 0.5), Color(0.85, 0.85, 0.85)), VILA + Vector3(0, 0, -12), PI)
	armador = npc("Armador Quilha", visual(Color(0.5, 0.35, 0.2), Color(0.3, 0.2, 0.1)), CAIS + Vector3(4, 0, 6), -PI / 2.0)
	pescadora = npc("Pescadora Maré", visual(Color(0.3, 0.55, 0.6), Color(0.6, 0.4, 0.2), {"cabelo_longo": true}), CAIS + Vector3(-4, 0, 0), PI / 2.0)
	mercador("Mercador Corais", visual(Color(0.8, 0.5, 0.4), Color(0.2, 0.2, 0.2)), VILA + Vector3(8, 0, -6), -PI / 2.0, ["pocao", "pao", "elixir", "espada_coral", "cota_malha"], "Sabre de coral! Corta e perfuma.")
	pousada("Hospedeira Concha", visual(Color(0.9, 0.7, 0.75), Color(0.5, 0.3, 0.2)), VILA + Vector3(-8, 0, -6), PI / 2.0, 14)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(pescadora, "pesca", "Torneio de pesca", "Fale com a Pescadora Maré no cais para pescar", [
		L("Pescadora Maré", "Torneio de pesca do porto! Quem pescar três peixes antes de eu terminar a cantiga, ganha.", "MAR_C3_001"),
		L("Hilda", "Pescar é dormir com uma vara na mão. Sou ótima nisso.", "HIL_C3_001"),
	], _pesca)
	secundaria(capitao, "marinheiros", "Marinheiros na ilhota", "Resgate os 3 marinheiros na ilhota a oeste", [
		L("Capitão do Porto", "Três marinheiros meus estão presos na ilhota oeste, cercados de caranguejos gigantes.", "CAP_C3_001"),
		L("Celestina", "Resgate com seguro? Doze moedas por marinheiro.", "CEL_C3_001"),
	], _marinheiros)

func historia() -> void:
	await titulo_capitulo()
	principal("Chegue ao porto de Marés de Coral")
	await ir_ate(VILA + Vector3(0, 0, 14), "Chegue ao porto de Marés de Coral", 8.0)
	await falar_com(capitao, "Fale com o Capitão do Porto")
	await falar([
		L("Capitão do Porto", "Ninguém sai, ninguém entra. Os navios do Almirante Maresia cercaram a baía.", "CAP_C3_002"),
		L("Dario", "E se a gente for até o navio dele?", "DAR_C3_001"),
		L("Capitão do Porto", "Precisa de barco. O Armador Quilha tem um. Mas ele é... difícil de negociar.", "CAP_C3_003"),
		L("Celestina", "Difícil de negociar? Deixa comigo.", "CEL_C3_002"),
	])
	principal("Consiga um barco com o Armador Quilha (no cais)")
	await falar_com(armador, "Consiga um barco com o Armador Quilha")
	var perdeu := mini(40, Jogo.moedas)
	await falar([
		L("Armador Quilha", "O Lambari? Barco bom. Oitenta moedas.", "QUI_C3_001"),
		L("Celestina", "Oitenta? Ofereço vinte e uma bênção.", "CEL_C3_003"),
		L("Armador Quilha", "Setenta.", "QUI_C3_002"),
		L("Celestina", "Vinte e cinco e eu rezo pelo seu barco.", "CEL_C3_004"),
		L("Armador Quilha", "Fechado em quarenta, e você para de rezar.", "QUI_C3_003"),
		L("Celestina", "Ótimo! Pago com a bolsa do grupo... que... onde está a bolsa do grupo?", "CEL_C3_005"),
		L("Dario", "Você estava segurando.", "DAR_C3_002"),
		L("Celestina", "Caiu no mar. Mas o negócio está fechado! Pagamos com o que sobrou.", "CEL_C3_006"),
	])
	Jogo.ganhar_moedas(-perdeu)
	var piratas := bando(["pirata", "caranguejo", "pirata", "caranguejo"], 4, CAIS + Vector3(0, 0, 10), 6.0)
	await derrotar(piratas, "Piratas no cais! Defenda o barco")
	await falar([
		L("Dario", "Olha só: uma bolsa boiando aqui no cais. Que sorte.", "DAR_C3_003"),
		L("Celestina", "ESSA É A BOLSA DO GRUPO!", "CEL_C3_007"),
		L("Dario", "Era. Agora é a bolsa que eu achei.", "DAR_C3_004"),
	])
	Jogo.ganhar_moedas(perdeu / 2)
	# a travessia
	principal("Atravesse o mar no Lambari")
	await ir_ate(CAIS + Vector3(0, 0, -12), "Embarque no Lambari (ponta do cais)", 4.0)
	await _travessia()
	principal("Aborde o navio do Almirante Maresia")
	await falar([
		L("Dario", "Lá está ele. O Vômito Negro. O navio do Almirante.", "DAR_C3_007"),
		L("Celestina", "Que nome horroroso pra um navio.", "CEL_C3_011"),
		L("Hilda", "Que navio? Cochilei.", "HIL_C3_004"),
	])
	await Jogo.escurecer(0.4)
	jogador.call("teleportar", NAVIO_ALMIRANTE + Vector3(0, 0.6, 9), 0.0)
	for m in [grupo.celestina, grupo.lira, grupo.hilda]:
		if m:
			m.global_position = NAVIO_ALMIRANTE + Vector3(randf_range(-3, 3), 0.5, 10)
	await Jogo.clarear(0.4)
	await _luta_almirante()
	await fim_capitulo()

func _travessia() -> void:
	await Jogo.escurecer(0.5)
	jogador.call("teleportar", NAVIO_GRUPO + Vector3(0, 0.6, 8), 0.0)
	for m in [grupo.celestina, grupo.lira, grupo.hilda]:
		if m:
			m.global_position = NAVIO_GRUPO + Vector3(randf_range(-3, 3), 0.5, randf_range(4, 9))
	_tempestade(true)
	await Jogo.clarear(0.5)
	await falar([
		L("", "No meio do mar, o céu fecha. Trovão. Ondas do tamanho de casas."),
		L("Dario", "Tempestade! E... piratas pulando no convés. No meio da tempestade. Que dedicação.", "DAR_C3_005"),
	])
	await derrotar(bando(["pirata", "pirata", "caranguejo"], 3, NAVIO_GRUPO + Vector3(0, 0, -4), 4.0), "Defenda o Lambari na tempestade")
	await derrotar(bando(["pirata", "caranguejo", "pirata", "pirata"], 4, NAVIO_GRUPO + Vector3(0, 0, -4), 4.0), "Mais piratas! Segure o convés")
	await falar([L("", "Uma onda gigante cobre o Lambari...")])
	await Jogo.escurecer(0.8)
	_tempestade(false)
	jogador.call("teleportar", PRAIA_LESTE + Vector3(0, 0.3, 0), -PI / 2.0)
	for m in [grupo.celestina, grupo.lira, grupo.hilda]:
		if m:
			m.global_position = PRAIA_LESTE + Vector3(randf_range(-3, 3), 0.1, randf_range(2, 5))
	if grupo.hilda:
		grupo.hilda.modelo.dormindo = true
	await espera(0.6)
	await Jogo.clarear(1.0)
	await falar([
		L("Dario", "Praia... Estamos vivos. O Lambari afundou.", "DAR_C3_006"),
		L("Celestina", "Quarenta moedas no fundo do mar. Eu vou chorar.", "CEL_C3_008"),
		L("Hilda", "(acordando, se espreguiçando) Ahh... que cochilo bom. Balançou um pouquinho, né?", "HIL_C3_002"),
		L("Lira", "(só sons, apontando o mar, depois a Hilda, desesperada) HM! HM-HM!", "LIR_C3_001"),
		L("Hilda", "Naufrágio? Que naufrágio? Foi um ótimo cochilo.", "HIL_C3_003"),
	])
	if grupo.hilda:
		grupo.hilda.modelo.dormindo = false

func _tempestade(ligar: bool) -> void:
	var env: Environment = mundo.amb["env"]
	var ceu: ProceduralSkyMaterial = mundo.amb["ceu"]
	var sol: DirectionalLight3D = mundo.amb["sol"]
	if ligar:
		ceu.sky_top_color = Color(0.12, 0.14, 0.2)
		ceu.sky_horizon_color = Color(0.3, 0.33, 0.38)
		env.fog_density = 0.02
		env.fog_light_color = Color(0.3, 0.33, 0.38)
		sol.light_energy = 0.3
	else:
		ceu.sky_top_color = mundo.cfg["ceu_topo"]
		ceu.sky_horizon_color = mundo.cfg["ceu_horizonte"]
		env.fog_density = mundo.cfg["neblina"]
		env.fog_light_color = mundo.cfg["neblina_cor"]
		sol.light_energy = mundo.cfg["sol_energia"]

func _luta_almirante() -> void:
	var a := AlmiranteMaresia.new()
	a.nivel = nivel_inimigo()
	a.position = NAVIO_ALMIRANTE + Vector3(0, 0.6, -5)
	a.centro = NAVIO_ALMIRANTE
	mundo.add_child(a)
	await falar([
		L("Almirante Maresia", "Quem ousa subir no Vômito Negro?! Eu sou o Almirante Mares— (urgh)", "MAS_C3_001"),
		L("Dario", "Você tá verde.", "DAR_C3_008"),
		L("Almirante Maresia", "Estou ÓTIMO. O mar é minha casa. Minha casa só... balança muito. (urgh)", "MAS_C3_002"),
		L("Almirante Maresia", "E o meu chefe nunca está de dia pra me dar folga! Só à noite! Quem trabalha só à noite?!", "MAS_C3_003"),
		L("", "Quando uma ONDA bate no navio, o Almirante passa mal e fica vulnerável. Role para não ser jogado longe!"),
	])
	Progresso.flags["pista_3"] = true
	await lutar_chefe(a, "Derrote o Almirante Maresia (ataque quando a onda bater)")
	await falar([
		L("Almirante Maresia", "Chega... eu me rendo... só me leva pra terra firme... (BLEEEH)", "MAS_C3_004"),
		L("Celestina", "Cura de enjoo: oito moedas.", "CEL_C3_009"),
		L("Almirante Maresia", "PAGO! PAGO O QUE FOR!", "MAS_C3_005"),
		L("Celestina", "(contando as moedas, radiante) O mar é lindo.", "CEL_C3_010"),
	])
	Jogo.ganhar_moedas(8)
	a.queue_free()

func _pesca() -> void:
	await ir_ate(CAIS + Vector3(-2, 0, -6), "", 3.0)
	var ganhou: bool = await minigame_tempo("TORNEIO DE PESCA", 6, 3, 0.8)
	if ganhou:
		await falar([
			L("Pescadora Maré", "Três peixes! Campeão do porto!", "MAR_C3_002"),
			L("Hilda", "Eu dormi e pesquei uma bota. Conta?", "HIL_C3_005"),
		])
		Progresso.dar_item("elixir")
		Progresso.concluir(_id("pesca"), 70, 40)
	else:
		await falar([L("Pescadora Maré", "Os peixes riram de você. Tenta de novo outra hora!", "MAR_C3_003")])
		Progresso.missoes.erase(_id("pesca"))

func _marinheiros() -> void:
	var guardas := bando(["caranguejo"], 4, ILHOTA, 6.0)
	derrotar(guardas)
	await coletar([ILHOTA + Vector3(-4, 0, 2), ILHOTA + Vector3(3, 0, -3), ILHOTA + Vector3(0, 0, 5)], "marinheiro resgatado", "", "", Color(0.6, 0.85, 1.0))
	await derrotar(guardas)
	await falar_com(capitao)
	await falar([
		L("Capitão do Porto", "Todos voltaram! Toma, uma carta náutica... e umas moedas.", "CAP_C3_004"),
		L("Celestina", "E o seguro? Trinta e seis moedas.", "CEL_C3_012"),
		L("Capitão do Porto", "Que seguro?!", "CAP_C3_005"),
	])
	Progresso.concluir(_id("marinheiros"), 90, 50)

class AlmiranteMaresia extends "res://scripts/chefe.gd":
	## Luta no convés: a cada tanto vem uma ONDA (aviso antes). Ela joga todo mundo de lado
	## (rolar evita) e deixa o Almirante enjoado: janela de dano.
	var centro := Vector3.ZERO
	var _t_onda := 7.0
	var _avisou := false

	func montar() -> void:
		nome = "Almirante Maresia"
		vida_max = 620.0
		dano_base = 14.0
		chibi({"cor_roupa": Color(0.15, 0.2, 0.4), "cor_detalhe": Color(0.85, 0.7, 0.3), "cor_cabelo": Color(0.2, 0.2, 0.22), "cor_pele": Color(0.72, 0.85, 0.68), "arma": "espada", "acessorios": ["pena"]}, 1.5)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		_t_onda -= delta
		if _t_onda < 1.8 and not _avisou:
			_avisou = true
			Jogo.aviso("ONDA VINDO!", Color(0.6, 0.85, 1.0), 56, 1.0)
		if _t_onda <= 0.0:
			_onda()
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			if modelo:
				modelo.rotation.z = sin(_t * 6.0) * 0.15
			return
		if modelo:
			modelo.rotation.z = 0.0
		var dist := global_position.distance_to(a.global_position)
		if dist > 3.0:
			andar_ate(a.global_position, 3.8, delta, 2.5)
		else:
			olhar(a.global_position, delta)
			velocity.x = 0.0
			velocity.z = 0.0
		if _cd <= 0.0:
			if randf() < 0.5 and dist < 6.0:
				_cd = 1.5
				if modelo:
					modelo.call("golpe")
				area(global_position + (a.global_position - global_position).normalized() * 2.2, 2.6, 0.7, dano_base)
			else:
				_cd = 2.4
				# canhões: tiros espalhados pelo convés
				for i in range(2 + fase):
					arremesso(centro + Vector3(randf_range(-6, 6), 0, randf_range(-11, 11)), dano_base * 1.2, Color(0.2, 0.2, 0.22), 1.2)
				arremesso(a.global_position, dano_base * 1.2, Color(0.2, 0.2, 0.22), 1.2)

	func _onda() -> void:
		_t_onda = randf_range(9.0, 12.0) - fase
		_avisou = false
		Jogo.piscar(Color(0.6, 0.85, 1.0), 0.4)
		var lado := Vector3(1 if randf() < 0.5 else -1, 0, 0)
		for v in [Jogo.jogador]:
			if v and is_instance_valid(v) and v.call("estado_combate") != "rolar":
				(v as CharacterBody3D).velocity += lado * 9.0 + Vector3(0, 4, 0)
				v.call("receber_dano", dano_base * 0.5, null)
		if Jogo.jogador:
			Jogo.jogador.call("tremer", 0.5)
		Jogo.fala_rapida("Almirante Maresia", ["BLEEEH!", "Ai, meu estômago...", "Para o mundo que eu quero descer!"][randi() % 3])
		abrir_janela(5.0, "ENJOADO!")

	func forcar_vitoria() -> void:
		_t_onda = 0.0
		await get_tree().create_timer(0.3).timeout
		await super.forcar_vitoria()
