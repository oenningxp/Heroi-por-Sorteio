extends "res://scripts/capitulo.gd"
## Capítulo 10 — Os portões em greve (Castelo do Crepúsculo) e o FINAL.
## Os portões do castelo do Rei Demônio estão bloqueados pelos mortos-vivos do Mortimer, em greve.
## Depois: a sala do trono, o Rei Demônio, a revelação e a escolha do destino do Rei.

const ACAMPAMENTO := Vector3(0, 0, 70)
const ENTRADA := Vector3(0, 0, 95)
const MURALHA := Vector3(0, 0, 25)
const PATIO := Vector3(0, 0, -10)
const TRONO := Vector3(0, 0, -62)

var protocolo: Npc
var cozinheiro: Npc
var _barricadas: Array = []
var _portao: Array = []
var _grevistas: Array = []

func config() -> Dictionary:
	cap = 10
	return {
		"ceu_topo": Color(0.12, 0.08, 0.25), "ceu_horizonte": Color(0.65, 0.35, 0.45),
		"chao": Color(0.25, 0.22, 0.28), "neblina": 0.01, "neblina_cor": Color(0.45, 0.28, 0.42),
		"sol_cor": Color(1.0, 0.65, 0.55), "sol_energia": 0.55, "sol_angulo": Vector3(-18, 30, 0), "ambiente": 0.35,
		"arvores": ["DeadTree_2", "DeadTree_4", "TwistedTree_2"], "n_arvores": 40,
		"pedras": ["Rock_Big_1", "Rock_Medium_3"], "n_pedras": 30,
		"miudos": ["Mushroom_Common", "Grass_Wispy_Tall"], "n_miudos": 80, "grama": false, "nuvens": false,
		"morros": Color(0.2, 0.15, 0.25), "altura_morros": 1.7, "entrada": ENTRADA, "raio": 100.0,
	}

func montar() -> void:
	var pedra := Color(0.3, 0.27, 0.34)
	# muralha com portão
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(40, 10, 3), MURALHA + Vector3(24.0 * lado, 5, 0), pedra, 0.0, 0.03)
		C.cilindro(mundo, 3.0, 3.2, 14.0, MURALHA + Vector3(5.5 * lado, 7, 0), pedra.darkened(0.1), 0.03)
	for x in [-2.5, 0.0, 2.5]:
		_portao.append(C.caixa(mundo, Vector3(2.4, 8, 0.6), MURALHA + Vector3(x, 4, 0), Color(0.35, 0.22, 0.18), 0.0, 0.02))
	# pátio e paredes laterais
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(3, 10, 90), Vector3(44.0 * lado, 5, -20), pedra, 0.0, 0.03)
	C.caixa(mundo, Vector3(90, 10, 3), Vector3(0, 5, -78), pedra, 0.0, 0.03)
	C.piso(mundo, Vector2(80, 95), Vector3(0, 0, -30), Color(0.32, 0.3, 0.36))
	# sala do trono: plataforma, trono e a almofada
	C.caixa(mundo, Vector3(30, 0.6, 22), TRONO + Vector3(0, 0.3, 0), Color(0.25, 0.18, 0.3), 0.0, 0.02)
	C.caixa(mundo, Vector3(3, 4.5, 1.5), TRONO + Vector3(0, 2.85, -9), Color(0.4, 0.2, 0.45), 0.0, 0.02)
	var almofada := C.visual(mundo, _caixa_mesh(Vector3(1.6, 0.35, 1.2)), Color(0.85, 0.75, 0.35), TRONO + Vector3(0, 1.4, -8.4), 0.01)
	almofada.rotation.y = 0.1
	for x in [-12.0, 12.0]:
		for z in [-6.0, 6.0]:
			var tocha := OmniLight3D.new()
			tocha.light_color = Color(0.75, 0.45, 1.0)
			tocha.light_energy = 2.0
			tocha.omni_range = 12.0
			tocha.position = TRONO + Vector3(x, 3.0, z)
			mundo.add_child(tocha)
	livre(MURALHA, 30.0)
	livre(PATIO, 40.0)
	livre(TRONO, 20.0)
	# acampamento do grupo (fogueira + pousada + loja)
	var fogo := OmniLight3D.new()
	fogo.light_color = Color(1, 0.6, 0.3)
	fogo.light_energy = 2.5
	fogo.omni_range = 10.0
	fogo.position = ACAMPAMENTO + Vector3(0, 1.2, 0)
	mundo.add_child(fogo)
	var chama := C.cone(mundo, 0.5, 1.2, ACAMPAMENTO + Vector3(0, 0.6, 0), Color(1, 0.55, 0.2))
	chama.material_override = Efeitos._mat_brilho(Color(1.0, 0.55, 0.2, 0.95))
	livre(ACAMPAMENTO, 8.0)
	mercador("Mercadora Fugitiva", visual(Color(0.5, 0.35, 0.5), Color(0.6, 0.3, 0.2)), ACAMPAMENTO + Vector3(5, 0, -2), -PI / 2.0, ["pocao", "elixir", "armadura_gelo", "espada_solar"], "Fugi do castelo com o estoque. Preço de liquidação!")
	pousada("Fogueira do grupo", {"cor_roupa": Color(0.98, 0.97, 0.94), "cor_cabelo": Color(0.98, 0.9, 0.62), "cabelo_longo": true}, ACAMPAMENTO + Vector3(-4, 0, -2), PI / 2.0, 0)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	cozinheiro = npc("Demônio Cozinheiro", visual(Color(0.95, 0.95, 0.92), Color(0.3, 0.1, 0.1), {"cor_pele": Color(0.85, 0.4, 0.35)}), PATIO + Vector3(-25, 0, -10), PI / 2.0)
	secundaria(cozinheiro, "fuga", "O cozinheiro que quer fugir", "Escolte o Demônio Cozinheiro até a saída do castelo", [
		L("Demônio Cozinheiro", "Psst! Herói! Eu só sei fazer sopa. Me tira daqui? Ninguém elogia minha sopa neste castelo.", "COZ_C10_001"),
		L("Hilda", "Sopa! Meu sonho do prólogo!", "HIL_C10_001"),
	], _fuga)

func pos_capitulo() -> void:
	for p in _portao:
		if is_instance_valid(p):
			p.queue_free()

# ------------------------------------------------------------------ capítulo 10
func historia() -> void:
	await titulo_capitulo()
	principal("Rompa as defesas externas do castelo")
	await falar([
		L("Dario", "O Castelo do Crepúsculo. O fim da linha.", "DAR_C10_001"),
		L("Celestina", "Se a gente morrer aqui, ninguém me reembolsa. Então ninguém morre.", "CEL_C10_001"),
		L("Lira", "(só sons, segurando o cajado lendário com as duas mãos) Hm.", "LIR_C10_001"),
		L("Hilda", "Castelo grande. Muitas camas. Vamos.", "HIL_C10_002"),
	])
	for i in range(3):
		var b := Barricada.new()
		b.position = MURALHA + Vector3(-14 + i * 14, 0, 14)
		mundo.add_child(b)
		_barricadas.append(b)
	var defensores := bando(["soldado", "morto_vivo", "diabrete"], 6, MURALHA + Vector3(0, 0, 16), 10.0)
	Jogo.combate = true
	Jogo.objetivo("Quebre as 3 barricadas (golpes pesados ajudam!)")
	while _barricadas.any(func(b): return is_instance_valid(b) and not b.morto):
		if testando:
			for b in _barricadas:
				if is_instance_valid(b):
					b.call("receber_dano", 9999.0, false, Vector3.ZERO, true)
		await get_tree().create_timer(0.3).timeout
	await derrotar(defensores, "Derrote os defensores da muralha")
	# a greve
	principal("Negocie a greve dos mortos-vivos")
	for p in _portao:
		if is_instance_valid(p):
			p.queue_free()
	for i in range(5):
		var g := npc("Morto-vivo grevista", {"cor_roupa": Color(0.55, 0.62, 0.5), "cor_detalhe": Color(0.35, 0.32, 0.3), "cor_cabelo": Color(0.3, 0.3, 0.28)}, MURALHA + Vector3(-6 + i * 3, 0, -4), PI)
		g.conversavel = false
		C.placa(mundo, ["HORA EXTRA JÁ!", "MAJESTADE, PAGUE\nA HORA EXTRA", "PLANO DENTAL\n(SOBROU POUCO DENTE)", "CAFÉ NO TURNO\nDA NOITE", "GREVE!"][i], g.global_position + Vector3(0, 2.8, 0.3), 0.0, 30, Color(0.98, 0.9, 0.7), 1.6)
		_grevistas.append(g)
	await falar([
		L("Morto-vivo grevista", "Ninguém passa! Estamos em GREVE!", "MOR_C10_001"),
		L("Dario", "\"Majestade, pague a hora extra\"? Majestade? Do Rei Demônio?", "DAR_C10_002"),
		L("Morto-vivo grevista", "Ele chama a gente de \"meus súditos\". Súdito também tem direito!", "MOR_C10_002"),
	])
	Progresso.flags["pista_10"] = true
	protocolo = npc("Sir Protocolo", {"cor_roupa": Color(0.82, 0.82, 0.86), "cor_detalhe": Color(0.6, 0.15, 0.2), "cor_cabelo": Color(0.85, 0.85, 0.88), "acessorios": ["oculos", "pena"]}, MURALHA + Vector3(6, 0, 10), PI)
	await falar([
		L("Sir Protocolo", "Pontual como sempre, Herói. Vim prestar meus serviços. Fui demitido do exército por \"excesso de formulários\".", "PRO_C10_001"),
		L("Sir Protocolo", "Uma greve é um processo. E processo é comigo. Tragam as três reivindicações e eu redijo o acordo.", "PRO_C10_002"),
		L("Dario", "Você... vai nos AJUDAR?", "DAR_C10_003"),
		L("Sir Protocolo", "Mediante formulário. Já preenchi. Em três vias.", "PRO_C10_003"),
	])
	await coletar([PATIO + Vector3(-20, 0, 5), PATIO + Vector3(18, 0, -2), PATIO + Vector3(0, 0, 15)], "reivindicação", "Ache as 3 reivindicações (café, dentadura, livro de ponto)", "", Color(0.7, 0.95, 0.7))
	await falar_com(protocolo, "Leve as reivindicações ao Sir Protocolo")
	await falar([
		L("Sir Protocolo", "Café, dentaduras e o livro de ponto. Acordo redigido. Carimbo, carimbo, carimbo.", "PRO_C10_004"),
		L("Morto-vivo grevista", "Ganhamos! Vitória da classe morta-viva! Vamos fundar um sindicato!", "MOR_C10_003"),
		L("Celestina", "Sindicato? Cobrança de contribuição? Quero participar.", "CEL_C10_002"),
	])
	for g in _grevistas:
		if is_instance_valid(g):
			g.queue_free()
	# o Mortimer sozinho
	principal("Enfrente o Mortimer, agora sem exército")
	await ir_ate(PATIO + Vector3(0, 0, -8), "Entre no pátio do castelo")
	var m := Mortimer.new()
	m.nivel = nivel_inimigo()
	m.position = PATIO + Vector3(0, 0.3, -18)
	mundo.add_child(m)
	await falar([
		L("Mortimer", "Meus mortos-vivos! Ataquem! ...Por que vocês estão sentados?", "MRT_C10_001"),
		L("Morto-vivo grevista", "(de longe) Estamos no intervalo do café!", "MOR_C10_004"),
		L("Mortimer", "Tá. TÁ BOM. Eu luto sozinho. Eu sou um necromante, eu sei fazer as coisas sozinho!", "MRT_C10_002"),
		L("", "Cada vez que o Mortimer tenta invocar os mortos-vivos, eles se recusam, e ele fica atordoado de raiva."),
	])
	await lutar_chefe(m, "Derrote o Mortimer")
	await falar([
		L("Mortimer", "Ninguém me respeita... nem os mortos...", "MRT_C10_003"),
		L("Sir Protocolo", "Mortimer, há uma vaga de tesoureiro no sindicato. Interessa?", "PRO_C10_005"),
		L("Mortimer", "...Tem plano dental?", "MRT_C10_004"),
	])
	m.queue_free()
	Progresso.concluir(_id("principal"), 300, 100)
	Progresso.concluir_capitulo(10)
	await espera(1.0)
	await final()

# ------------------------------------------------------------------ o final
func final() -> void:
	Progresso.missao("final", "Final — O Rei Demônio", "Suba à sala do trono", true, 11)
	await ir_ate(TRONO + Vector3(0, 0.6, 9), "Suba à sala do trono", 5.0)
	jogador.call("teleportar", TRONO + Vector3(0, 0.9, 9), PI)
	await falar([
		L("Dario", "Uma almofada no trono. Com o brasão de Pedraluz bordado.", "DAR_FN_001"),
		L("Dario", "O carimbo. As moedas. O papel. A cópia com coroa. O enxofre. O \"chefe que nunca está de dia\".", "DAR_FN_002"),
		L("Celestina", "Não. Não, não, não. Ele paga em dia.", "CEL_FN_001"),
	])
	# cena de coragem de cada um
	await falar([
		L("Hilda", "Gente. Antes de entrar. Eu durmo em todo lugar porque, acordada, eu tenho medo de não proteger vocês.", "HIL_FN_001"),
		L("Hilda", "Então hoje eu fico acordada. O tempo todo. ...Quase todo.", "HIL_FN_002"),
		L("Lira", "(só sons, segurando a mão de cada um, um por um, e depois apontando pro próprio peito) Hm.", "LIR_FN_001"),
		L("Dario", "Essa eu entendi, Lira. Todo mundo entendeu.", "DAR_FN_003"),
		L("Celestina", "Eu... vou curar vocês de graça hoje. Só hoje. Não se acostumem. E não contem pra ninguém.", "CEL_FN_002"),
		L("Dario", "Eu fui sorteado. Ninguém me escolheu. Mas eu escolho ficar. Vamos.", "DAR_FN_004"),
	])
	var rd := ReiDemonio.new()
	rd.nivel = nivel_inimigo()
	rd.position = TRONO + Vector3(0, 0.9, -4)
	rd.grupo = grupo
	mundo.add_child(rd)
	grupo.guardar_cataclisma = true
	await falar([
		L("Rei Demônio", "Então chegou, Herói da Loteria. Você não devia ter tanta sorte.", "RDM_FN_001"),
		L("Rei Demônio", "(a voz por trás da máscara parece... conhecida. E muito cansada.)", ""),
		L("Dario", "Eu também acho. Mas tenho.", "DAR_FN_005"),
	])
	rd.fase_mudou.connect(func(f): _falas_fase(f))
	await lutar_chefe(rd, "Derrote o Rei Demônio")
	grupo.guardar_cataclisma = false
	await _revelacao()

func _falas_fase(f: int) -> void:
	if f == 2:
		fala("Rei Demônio", "Eu... só vou fechar os olhos... um segundinho...")
		await espera(1.0)
		fala("Hilda", "Ele vai cochilar? Então eu também... zzz...")
		fala("Dario", "HILDA, NÃO!")
	elif f == 3:
		fala("Rei Demônio", "CHEGA! Toda a minha energia! Toda a noite que eu não dormi!")
		fala("Lira", "(só sons, erguendo o cajado lendário) Hm!")

func _revelacao() -> void:
	await falar([
		L("", "A máscara do Rei Demônio racha e cai no chão."),
		L("", "Por baixo dela, de olheiras enormes, dormindo em pé: o Rei Aldemar III."),
		L("Celestina", "...Ele não paga em dia. Ele É o atraso.", "CEL_FN_003"),
		L("Rei Aldemar III", "(acordando) Hm? Ah. Herói. Você me achou. Finalmente.", "REI_FN_001"),
		L("Rei Aldemar III", "De dia eu governava Pedraluz. De noite, comandava o exército. Anos assim. Sem dormir.", "REI_FN_002"),
		L("Rei Aldemar III", "Eu não conseguia mais sair de nenhum dos dois. Então criei a loteria. Pra alguém me parar sem ninguém saber.", "REI_FN_003"),
		L("Rei Aldemar III", "Sorteei o homem mais sortudo do reino. Que azar o meu. Que sorte a de todo mundo.", "REI_FN_004"),
		L("Dario", "\"Boa sorte, Herói. Sinceramente.\"", "DAR_FN_006"),
		L("Rei Aldemar III", "Era literal.", "REI_FN_005"),
	])
	var r: int = await Menu.escolha("O que o Dario faz com o Rei Aldemar?", ["Perdoar (ele abdica e finalmente dorme)", "Prender (julgamento, com o Sir Protocolo)", "Deixar governar só de dia"])
	var escolhas := ["perdoar", "prender", "dia"]
	Progresso.flags["epilogo"] = escolhas[r]
	await falar([
		L("Dario", ["Vai dormir, Majestade. O senhor merece.", "O senhor vai responder por isso. Com papelada.", "O senhor fica. Mas de dia. E às dez da noite, cama."][r], "DAR_FN_%03d" % (7 + r)),
		L("Rei Aldemar III", ["Obrigado... (já roncando)", "Justo. Tem cama na cela?", "Com toque de recolher? ...Aceito. Aceito com lágrimas."][r], "REI_FN_%03d" % (6 + r)),
	])
	Progresso.concluir("final", 500, 300)
	Progresso.concluir_capitulo(11)
	Jogo.aviso("O REI DEMÔNIO FOI DERROTADO", Color(1, 0.86, 0.45), 60, 3.0)
	await espera(3.5)
	if testando:
		print("TESTE FINAL: escolha ", Progresso.flags["epilogo"])
		return
	Progresso.viajar("pedraluz", Vector3(4, 0.3, 9))

func _fuga() -> void:
	await escolta(cozinheiro, [PATIO + Vector3(-25, 0, 10), MURALHA + Vector3(0, 0, -6), MURALHA + Vector3(0, 0, 14), ACAMPAMENTO + Vector3(3, 0, 4)], 3.4)
	await falar([
		L("Demônio Cozinheiro", "Livre! Vou abrir uma sopa-taria em Pedraluz. A primeira tigela é sua.", "COZ_C10_002"),
		L("Hilda", "(já dormindo na tigela)", "HIL_C10_003"),
	])
	Progresso.dar_item("elixir", 3)
	Progresso.concluir(_id("fuga"), 200, 80)

class Barricada extends StaticBody3D:
	## Barricada da muralha: aguenta vários golpes (pesados contam o dobro).
	const Efeitos = preload("res://scripts/efeitos.gd")
	const Toon = preload("res://scripts/toon.gd")
	var vida := 160.0
	var morto := false

	func _ready() -> void:
		add_to_group("atingivel")
		collision_layer = 4
		var col := CollisionShape3D.new()
		var b := BoxShape3D.new()
		b.size = Vector3(5, 2.5, 1.2)
		col.shape = b
		col.position.y = 1.25
		add_child(col)
		for i in range(4):
			var bm := BoxMesh.new()
			bm.size = Vector3(5.2, 0.5, 0.4)
			var mi := MeshInstance3D.new()
			mi.mesh = bm
			mi.material_override = Toon.material(Color(0.45, 0.3, 0.22), 0.02)
			mi.position = Vector3(0, 0.4 + i * 0.6, 0)
			mi.rotation.z = randf_range(-0.12, 0.12)
			add_child(mi)

	func receber_dano(qtd: float, _c: bool = false, _e: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
		if morto:
			return
		vida -= qtd * (2.0 if pesado else 1.0)
		Efeitos.poeira(get_parent(), global_position, 6)
		if vida <= 0.0:
			morto = true
			remove_from_group("atingivel")
			Efeitos.clarao(get_parent(), global_position + Vector3(0, 1.2, 0), 2.5)
			Jogo.toast("Barricada quebrada!", Color(1, 0.9, 0.6))
			queue_free()

class Mortimer extends "res://scripts/chefe.gd":
	## Necromante sem exército: tenta invocar, ninguém vem, e ele fica tonto de raiva (janela).
	func montar() -> void:
		nome = "Mortimer"
		vida_max = 640.0
		dano_base = 20.0
		chibi({"cor_roupa": Color(0.15, 0.15, 0.18), "cor_detalhe": Color(0.5, 0.8, 0.5), "cor_cabelo": Color(0.85, 0.85, 0.85), "cor_pele": Color(0.75, 0.78, 0.72), "arma": "cajado", "acessorios": ["capuz", "olheiras"]}, 1.4)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			return
		var dist := global_position.distance_to(a.global_position)
		if dist < 7.0:
			andar_ate(global_position + (global_position - a.global_position).normalized() * 4.0, 3.0, delta, 0.5)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta)
		if _cd <= 0.0:
			if randf() < 0.35:
				_cd = 3.0
				Jogo.fala_rapida("Mortimer", "Levantem-se, meus servos!")
				Jogo.fala_rapida("Morto-vivo grevista", ["Tô de folga!", "Só com hora extra!", "Volta segunda!"][randi() % 3])
				abrir_janela(4.0, "ESPUMANDO DE RAIVA!")
			else:
				_cd = 1.8
				for i in range(2 + fase):
					arremesso(a.global_position + Vector3(randf_range(-2, 2), 0, randf_range(-2, 2)), dano_base, Color(0.5, 0.95, 0.5), 1.0)

class ReiDemonio extends "res://scripts/chefe.gd":
	## Fase 1: magia sombria e sombras dos generais. Fase 2: cochila entre ataques (janelas),
	## e a Hilda tenta dormir junto. Fase 3: desespero; quando estiver quase no fim,
	## a Lira lança o Cataclisma guardado para o golpe final.
	var grupo: Node
	var _t_cochilo := 8.0
	var _lira_lancou := false
	const SOMBRAS := ["Sombra do Sir Protocolo", "Sombra do Mestre Bordão", "Sombra do Almirante", "Sombra do Ouraxes", "Sombra da Mirabel"]

	func montar() -> void:
		nome = "Rei Demônio"
		vida_max = 1500.0
		dano_base = 26.0
		mult_fora = 0.4
		mult_dentro = 1.5
		var m := chibi({"cor_roupa": Color(0.12, 0.05, 0.18), "cor_detalhe": Color(0.6, 0.15, 0.3), "cor_cabelo": Color(0.75, 0.72, 0.7), "acessorios": ["coroa"], "arma": "cajado", "personagem": "rei"}, 1.8)
		# a máscara
		var masc := MeshInstance3D.new()
		var bm := BoxMesh.new()
		bm.size = Vector3(0.45, 0.4, 0.08)
		masc.mesh = bm
		masc.material_override = Toon.material(Color(0.15, 0.1, 0.15), 0.02)
		masc.position = Vector3(0, 2.75, -0.42)
		corpo.add_child(masc)
		for lado in [-1.0, 1.0]:
			var chifre := CylinderMesh.new()
			chifre.top_radius = 0.0
			chifre.bottom_radius = 0.1
			chifre.height = 0.6
			var ch := MeshInstance3D.new()
			ch.mesh = chifre
			ch.material_override = Toon.material(Color(0.3, 0.1, 0.15), 0.02)
			ch.position = Vector3(0.22 * lado, 3.25, -0.1)
			ch.rotation.z = -0.4 * lado
			corpo.add_child(ch)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if fase >= 2:
			_t_cochilo -= delta
			if _t_cochilo <= 0.0:
				_t_cochilo = randf_range(9.0, 12.0)
				Jogo.fala_rapida("Rei Demônio", ["zzz... (acorda) EU NÃO DORMI!", "Só... descansando... os olhos...", "Cinco minutinhos... ZZZ"][randi() % 3])
				abrir_janela(4.0, "COCHILOU!")
				if grupo and grupo.hilda and randf() < 0.6:
					grupo.call("roncar")
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			return
		# golpe final da Lira
		if fase == 3 and not _lira_lancou and vida < vida_max * 0.12 and grupo and grupo.lira:
			_lira_lancou = true
			_golpe_final()
		var dist := global_position.distance_to(a.global_position)
		if dist > 6.0:
			andar_ate(a.global_position, 3.0 + fase * 0.5, delta, 5.0)
		else:
			olhar(a.global_position, delta)
			velocity.x = 0.0
			velocity.z = 0.0
		if _cd <= 0.0:
			var r := randf()
			if fase == 1 and r < 0.25:
				_cd = 4.0
				_invocar_sombras()
			elif r < 0.6:
				_cd = 2.2 - fase * 0.3
				for i in range(3 + fase * 2):
					area(a.global_position + Vector3(randf_range(-5, 5), 0, randf_range(-5, 5)), 2.2, 1.0 + i * 0.1, dano_base, Color(0.55, 0.2, 0.8))
			else:
				_cd = 2.6
				for k in range(3):
					var raio := 3.0 + k * 3.5
					area(global_position, raio, 0.9 + k * 0.35, dano_base * 0.8, Color(0.4, 0.1, 0.6))

	func _invocar_sombras() -> void:
		var Ini = load("res://scripts/inimigo.gd")
		Jogo.fala_rapida("Rei Demônio", "Venham, sombras dos meus generais!")
		for i in range(2):
			var s: Node3D = Ini.new()
			s.set("tipo", "sombra")
			s.set("nivel", nivel)
			get_parent().add_child(s)
			s.global_position = global_position + Vector3(randf_range(-6, 6), 0.4, randf_range(2, 6))
			Efeitos.numero(get_parent(), s.global_position + Vector3(0, 2.4, 0), SOMBRAS[randi() % SOMBRAS.size()], Color(0.7, 0.5, 0.9), 34)

	func _golpe_final() -> void:
		parado = true
		Jogo.fala_rapida("Lira", "(pela primeira vez em todo o capítulo, com voz) AGORA É A MINHA VEZ!")
		grupo.set("guardar_cataclisma", false)
		grupo.set("alvo_forcado", global_position)
		grupo.set("tempo_carga", 2.5)
		grupo.set("magia_estado", "pronta")
		grupo.call("carregar")
		grupo.set("tempo_carga", 2.5)
		await grupo.cataclisma_lancado
		vulneravel = true
		receber_dano(vida + 1.0, true, Vector3.ZERO, true)

	func receber_dano(qtd: float, critico: bool = false, empurrao: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
		# só o Cataclisma da Lira dá o golpe final
		if not _lira_lancou and vida - qtd * (mult_dentro if vulneravel else mult_fora) <= vida_max * 0.05:
			vida = vida_max * 0.05 + qtd * (mult_dentro if vulneravel else mult_fora)
		super.receber_dano(qtd, critico, empurrao, pesado)

	func forcar_vitoria() -> void:
		while not morto:
			vulneravel = true
			receber_dano(vida_max * 0.1, false, Vector3.ZERO, true)
			if fase == 3 and not _lira_lancou and vida < vida_max * 0.12:
				_lira_lancou = true
				await _golpe_final()
			await get_tree().create_timer(0.15).timeout
