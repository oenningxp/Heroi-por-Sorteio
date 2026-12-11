extends "res://scripts/capitulo.gd"
## Capítulo 5 — O festival da floresta (Bosque Sussurrante)
## Os elfos fazem um festival da colheita e a ilusionista Mirabel se infiltra com dezenas de cópias.

const FESTA := Vector3(0, 0, 25)
const ENTRADA := Vector3(0, 0, 92)
const ILUSOES := Vector3(0, 0, -25)
const CLAREIRA := Vector3(0, 0, -70)

var anciã: Npc
var dancarina: Npc
var espirito_npc: Npc
var _repetidos: Array = []
const ELFO := {"cor_roupa": Color(0.45, 0.75, 0.45), "cor_cabelo": Color(0.95, 0.9, 0.6), "cor_detalhe": Color(0.9, 0.8, 0.4), "cabelo_longo": true}

func config() -> Dictionary:
	cap = 5
	return {
		"ceu_topo": Color(0.45, 0.55, 0.9), "ceu_horizonte": Color(0.98, 0.82, 0.85),
		"chao": Color(0.4, 0.66, 0.36), "neblina": 0.006, "neblina_cor": Color(0.95, 0.82, 0.88),
		"sol_cor": Color(1.0, 0.9, 0.85), "sol_energia": 0.9, "ambiente": 0.32, "saturacao": 1.2,
		"arvores": ["CherryBlossom_1", "CherryBlossom_2", "CherryBlossom_3", "CherryBlossom_4", "Birch_1", "Birch_2"], "n_arvores": 120,
		"miudos": ["Flower_3_Group", "Flower_4_Group", "Mushroom_RedCap", "Fern_1", "Plant_7_Big"], "n_miudos": 220,
		"petalas": true, "entrada": ENTRADA, "raio": 105.0,
		"cidade": FESTA, "casas": 6, "raio_cidade": 18.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.6, 0.55, 0.45), "parede": Color(0.95, 0.92, 0.82), "telhado": Color(0.55, 0.3, 0.45),
	}

func montar() -> void:
	livre(ILUSOES, 10.0)
	livre(CLAREIRA, 20.0)
	# lanternas do festival
	for i in range(12):
		var a := TAU * i / 12.0
		var p := FESTA + Vector3(cos(a), 0, sin(a)) * 11.0
		C.cilindro(mundo, 0.06, 0.06, 3.0, p + Vector3(0, 1.5, 0), Color(0.4, 0.28, 0.2), 0.02)
		var lan := C.visual(mundo, _caixa_mesh(Vector3(0.5, 0.6, 0.5)), Color(1, 0.6, 0.4), p + Vector3(0, 3.1, 0), 0.0)
		lan.material_override = Efeitos._mat_brilho(Color(1.0, [0.55, 0.75, 0.5][i % 3], [0.4, 0.5, 0.8][i % 3], 1.0))
		if i % 3 == 0:
			var luz := OmniLight3D.new()
			luz.light_color = Color(1, 0.7, 0.5)
			luz.light_energy = 1.5
			luz.omni_range = 7.0
			luz.position = p + Vector3(0, 3.0, 0)
			mundo.add_child(luz)
	# palco
	C.caixa(mundo, Vector3(8, 0.6, 5), FESTA + Vector3(0, 0.3, -6), Color(0.6, 0.42, 0.3), 0.0, 0.02)
	_moradores()

func _moradores() -> void:
	anciã = npc("Anciã Folha", visual(Color(0.5, 0.65, 0.5), Color(0.95, 0.95, 0.95), {"cabelo_longo": true}), FESTA + Vector3(0, 0, 4), PI)
	dancarina = npc("Dançarina Brisa", ELFO.merged({"cor_roupa": Color(0.85, 0.45, 0.6)}), FESTA + Vector3(-3, 0, -4), PI)
	espirito_npc = npc("Espírito do Carvalho", {"cor_roupa": Color(0.6, 0.95, 0.75), "cor_pele": Color(0.75, 1.0, 0.85), "cor_cabelo": Color(0.5, 0.9, 0.6)}, Vector3(45, 0, -10), -PI / 2.0)
	mercador("Elfo Mercador", ELFO.merged({"cor_roupa": Color(0.3, 0.5, 0.7)}), FESTA + Vector3(8, 0, 2), -PI / 2.0, ["pocao", "elixir", "espada_coral", "armadura_gelo", "trevo"], "Tudo feito à mão. Por mãos élficas. Muito caras.")
	pousada("Casa da Árvore", ELFO.merged({"cor_roupa": Color(0.7, 0.55, 0.35)}), FESTA + Vector3(-8, 0, 2), PI / 2.0, 15)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(dancarina, "danca", "Concurso de dança", "Fale com a Dançarina Brisa para dançar", [
		L("Dançarina Brisa", "Concurso de dança do festival! Siga o ritmo e impressione os jurados!", "BRI_C5_001"),
		L("Lira", "(só sons, já dançando) Hm! Hm! Hm-hm!", "LIR_C5_001"),
	], _danca)
	secundaria(espirito_npc, "espirito", "O espírito da floresta", "Acenda as 4 lanternas espirituais pelo bosque", [
		L("Espírito do Carvalho", "As ilusões apagaram minhas lanternas. Sem luz, eu esqueço quem sou...", "ESP_C5_001"),
		L("Hilda", "Esquecer quem é. Acontece comigo toda manhã.", "HIL_C5_001"),
	], _espirito)

func historia() -> void:
	await titulo_capitulo()
	principal("Participe do festival da colheita")
	await falar_com(anciã, "Fale com a Anciã Folha no festival")
	await falar([
		L("Anciã Folha", "Bem-vindos ao Festival da Colheita! Comam, dancem, celebrem!", "FOL_C5_001"),
		L("Celestina", "De graça?", "CEL_C5_001"),
		L("Anciã Folha", "De graça.", "FOL_C5_002"),
		L("Celestina", "(emocionada) Eu amo os elfos.", "CEL_C5_002"),
		L("Anciã Folha", "Só uma coisa esquisita: tem elfo repetido na festa. O mesmo rosto, em vários lugares.", "FOL_C5_003"),
	])
	principal("Ache os elfos repetidos pela festa")
	var lugares := [FESTA + Vector3(14, 0, 8), FESTA + Vector3(-15, 0, -5), FESTA + Vector3(5, 0, -16), FESTA + Vector3(-6, 0, 15)]
	for p in lugares:
		_repetidos.append(npc("Elfo Sorridente", ELFO, p, randf() * TAU))
	for i in _repetidos.size():
		var e: Npc = _repetidos[i]
		await falar_com(e, "Ache os elfos repetidos (%d/4)" % i)
		await falar([L("Elfo Sorridente", ["Olá! Eu sou um elfo normal!", "Olá! Eu sou um elfo normal! ...De novo.", "Olá! Por que todo mundo me olha assim?", "Tá bom, tá bom! Eu sou uma CÓPIA!"][i])])
		var pos := e.global_position
		e.queue_free()
		Efeitos.clarao(mundo, pos + Vector3(0, 1, 0), 2.0, Color(0.8, 0.6, 1.0))
		await derrotar(bando(["copia"], 2 + i, pos, 3.0), "As cópias atacam!")
	await falar([
		L("Dario", "Cópias. Alguém está enchendo a festa de clones.", "DAR_C5_001"),
		L("Anciã Folha", "Só pode ser a Mirabel, a ilusionista do Rei Demônio. O esconderijo dela fica além do bosque das ilusões.", "FOL_C5_004"),
	])
	principal("Atravesse o bosque das ilusões (norte)")
	await ir_ate(ILUSOES + Vector3(0, 0, 18), "Atravesse o bosque das ilusões", 5.0)
	await falar([L("", "As árvores giram... e o caminho some.")])
	await Jogo.escurecer(0.3)
	jogador.call("teleportar", ILUSOES + Vector3(0, 0.3, 30), 0.0)
	await Jogo.clarear(0.3)
	fala("Dario", "Eu já passei por aqui. Tenho certeza que já passei por aqui.")
	fala("Hilda", "Andar em círculo é ótimo. Parece cama giratória.")
	var trilha := [ILUSOES + Vector3(-12, 0, 8), ILUSOES + Vector3(10, 0, -4), ILUSOES + Vector3(-4, 0, -18)]
	for i in trilha.size():
		await ir_ate(trilha[i], "Siga as flores que brilham (%d/3)" % (i + 1), 4.0)
		if i < 2:
			await derrotar(bando(["copia", "espirito"], 3, trilha[i] + Vector3(0, 0, -6), 5.0), "Ilusões no caminho!")
	await ir_ate(CLAREIRA + Vector3(0, 0, 14), "Chegue à clareira da Mirabel")
	await _luta_mirabel()
	await fim_capitulo("Os cinco reinos estão livres? Volte a Pedraluz quando terminar os cinco (Esc → Mapa).")

func _luta_mirabel() -> void:
	var real := Mirabel.new()
	real.nivel = nivel_inimigo()
	real.position = CLAREIRA + Vector3(0, 0.3, -4)
	mundo.add_child(real)
	var falsas := []
	for i in range(4):
		var a := TAU * i / 4.0 + 0.4
		var f := Mirabel.new()
		f.falsa = true
		f.real = real
		f.nivel = nivel_inimigo()
		f.position = CLAREIRA + Vector3(cos(a) * 7.0, 0.3, sin(a) * 7.0 - 2.0)
		mundo.add_child(f)
		falsas.append(f)
	real.falsas = falsas
	await falar([
		L("Mirabel", "Bem-vindos à minha festa particular! Eu sou a Mirabel! E eu! E eu! E eu também!", "MIR_C5_001"),
		L("Dario", "Qual é a verdadeira?", "DAR_C5_002"),
		L("Mirabel", "Sou eu! Quer dizer... espera. Sou eu? Ou é aquela?", "MIR_C5_002"),
		L("", "A Mirabel verdadeira é a que fica CONFUSA olhando as cópias (aparece um \"?\" em cima dela). Ataque essa!"),
	])
	# a pista: uma cópia sai com a cara do Rei
	_copia_do_rei()
	await lutar_chefe(real, "Ache e derrote a Mirabel verdadeira (a confusa, com \"?\")")
	for f in falsas:
		if is_instance_valid(f):
			f.queue_free()
	await falar([
		L("Mirabel", "Tá bom, tá bom, eu me rendo! Todas nós nos rendemos!", "MIR_C5_003"),
		L("Mirabel", "E esquece aquela cópia. Aquela com coroa. Foi sem querer. Totalmente sem querer.", "MIR_C5_004"),
		L("Dario", "Por que você faria uma cópia do Rei Aldemar sem querer?", "DAR_C5_003"),
		L("Mirabel", "(vermelha) PORQUE EU VEJO O ROSTO DELE TODO DIA, OK? ...Digo. Nas moedas. Nas moedas!", "MIR_C5_005"),
	])
	Progresso.flags["pista_5"] = true
	real.queue_free()

func _copia_do_rei() -> void:
	await espera(8.0)
	var c := npc("???", {"cor_roupa": Color(0.45, 0.25, 0.55), "cor_cabelo": Color(0.75, 0.72, 0.7), "acessorios": ["coroa", "olheiras"], "personagem": "rei"}, CLAREIRA + Vector3(9, 0, 4), -PI / 2.0)
	c.conversavel = false
	fala("Dario", "Espera... aquela cópia tem a cara do REI ALDEMAR?!")
	await espera(0.8)
	fala("Mirabel", "NÃO OLHA PRA ESSA! Essa não conta!")
	await espera(2.0)
	Efeitos.clarao(mundo, c.global_position + Vector3(0, 1, 0), 2.0, Color(0.8, 0.6, 1.0))
	c.queue_free()

func _danca() -> void:
	await ir_ate(FESTA + Vector3(0, 0, -6), "", 4.0)
	var ok: bool = await minigame_tempo("CONCURSO DE DANÇA", 6, 4, 0.75)
	await falar([
		L("Dançarina Brisa", "E o vencedor do concurso de dança é...", "BRI_C5_002"),
		L("Dançarina Brisa", "...a moça das mímicas! Ela não disse uma palavra e contou uma história inteira!", "BRI_C5_003"),
		L("Lira", "(só sons, fazendo reverência) Hm-hm!", "LIR_C5_002"),
		L("Dario", ("E eu? Eu acertei todos os passos!" if ok else "Pelo menos eu não caí."), "DAR_C5_004"),
		L("Dançarina Brisa", "Você dançou como um javali de pedra. Com carinho.", "BRI_C5_004"),
	])
	Progresso.dar_item("trevo")
	Progresso.concluir(_id("danca"), 80, 30)

func _espirito() -> void:
	await coletar([Vector3(60, 0, 20), Vector3(55, 0, -40), Vector3(30, 0, -55), Vector3(70, 0, -15)], "lanterna espiritual", "", "", Color(0.6, 1.0, 0.8))
	await falar_com(espirito_npc)
	await falar([
		L("Espírito do Carvalho", "Lembrei! Eu sou um carvalho! Obrigado, pequeno humano sortudo.", "ESP_C5_002"),
		L("Espírito do Carvalho", "Tome uma bênção. A sacerdotisa não precisa cobrar por esta.", "ESP_C5_003"),
		L("Celestina", "Não preciso, mas posso.", "CEL_C5_003"),
	])
	Progresso.dar_item("elixir", 2)
	Progresso.concluir(_id("espirito"), 90, 20)

class Mirabel extends "res://scripts/chefe.gd":
	## Real e falsas usam esta classe. As falsas atacam e somem com um golpe (e soltam uma cópia).
	## A verdadeira não ataca: fica confusa ("?") e só leva dano cheio nesses momentos.
	var falsa := false
	var real: Node3D = null
	var falsas: Array = []
	var _interrog: Label3D
	var _t_confusa := 3.0

	func montar() -> void:
		nome = "Mirabel" if not falsa else "Mirabel?"
		vida_max = 500.0 if not falsa else 1.0
		dano_base = 13.0
		mult_fora = 0.15
		mult_dentro = 1.8
		chibi({"cor_roupa": Color(0.6, 0.35, 0.8), "cor_detalhe": Color(0.95, 0.75, 1.0), "cor_cabelo": Color(0.85, 0.55, 0.9), "cabelo_longo": true, "acessorios": ["pena"]}, 1.3)
		_interrog = Label3D.new()
		_interrog.text = "?"
		_interrog.font_size = 160
		_interrog.pixel_size = 0.006
		_interrog.outline_size = 20
		_interrog.modulate = Color(1, 0.9, 0.4)
		_interrog.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		_interrog.position.y = 3.4
		_interrog.visible = false
		add_child(_interrog)
		if falsa:
			remove_from_group("chefe")

	func _ready() -> void:
		super._ready()
		if falsa:
			Jogo.remover_vida(nome)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if falsa:
			var dist := global_position.distance_to(a.global_position)
			if dist > 4.0:
				andar_ate(a.global_position, 3.2, delta, 3.5)
			else:
				olhar(a.global_position, delta)
			if _cd <= 0.0:
				_cd = randf_range(2.2, 3.4)
				area(a.global_position, 2.2, 1.0, dano_base, Color(0.75, 0.45, 1.0))
			return
		# a verdadeira: anda devagar entre as cópias e às vezes fica confusa
		_t_confusa -= delta
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			if falsas.size() > 0 and is_instance_valid(falsas[0]):
				olhar((falsas[int(_t) % falsas.size()] as Node3D).global_position, delta, 4.0)
			return
		_interrog.visible = false
		andar_ate(a.global_position + Vector3(sin(_t * 0.7) * 6.0, 0, cos(_t * 0.5) * 6.0), 2.4, delta, 1.0)
		if _t_confusa <= 0.0:
			_t_confusa = randf_range(6.0, 9.0) - fase
			_interrog.visible = true
			Jogo.fala_rapida("Mirabel", ["Espera, qual de nós é a de verdade?", "Eu sou eu? Ou sou ela?", "Quantas eu fiz mesmo?"][randi() % 3])
			abrir_janela(4.0)
		if _cd <= 0.0:
			_cd = 5.0 - fase
			_repor_falsas()

	func _repor_falsas() -> void:
		for i in falsas.size():
			if not is_instance_valid(falsas[i]) or bool(falsas[i].get("morto")):
				var f := Mirabel.new()
				f.falsa = true
				f.real = self
				f.nivel = nivel
				get_parent().add_child(f)
				f.global_position = global_position + Vector3(randf_range(-6, 6), 0.3, randf_range(-6, 6))
				falsas[i] = f
				Efeitos.clarao(get_parent(), f.global_position + Vector3(0, 1, 0), 1.6, Color(0.8, 0.6, 1.0))
				return

	func receber_dano(qtd: float, critico: bool = false, empurrao: Vector3 = Vector3.ZERO, pesado: bool = false) -> void:
		if falsa:
			if morto:
				return
			morto = true
			remove_from_group("inimigo")
			remove_from_group("atingivel")
			Efeitos.clarao(get_parent(), global_position + Vector3(0, 1.2, 0), 2.0, Color(0.8, 0.6, 1.0))
			Efeitos.numero(get_parent(), global_position + Vector3(0, 2.5, 0), "Era uma cópia!", Color(0.85, 0.7, 1.0), 48)
			queue_free()
			return
		super.receber_dano(qtd, critico, empurrao, pesado)

	func forcar_vitoria() -> void:
		_t_confusa = 0.0
		await get_tree().create_timer(0.3).timeout
		await super.forcar_vitoria()
