extends "res://scripts/capitulo.gd"
## Capítulo 2 — O ferreiro de cajados (Ferrovento)
## Uma cidade de anões nas montanhas é atacada por alguém que dá cajadadas nos guardas.

const VILA := Vector3(0, 0, 10)
const ENTRADA := Vector3(0, 0, 90)
const MINA := Vector3(48, 0, -30)
const FORJA := Vector3(-45, 0, -62)

var chefe_guarda: Npc
var anao_apaixonado: Npc
var mineiro: Npc
var _passagem: Array = []

func config() -> Dictionary:
	cap = 2
	return {
		"ceu_topo": Color(0.32, 0.5, 0.85), "ceu_horizonte": Color(0.78, 0.84, 0.92),
		"chao": Color(0.46, 0.44, 0.4), "neblina": 0.004, "neblina_cor": Color(0.8, 0.84, 0.9),
		"sol_cor": Color(1.0, 0.95, 0.88), "sol_energia": 0.95, "ambiente": 0.28,
		"arvores": ["Pine_1", "Pine_2", "Pine_3", "Pine_4", "GiantPine_1", "GiantPine_3"], "n_arvores": 80,
		"pedras": ["Rock_Big_1", "Rock_Big_2", "Rock_Medium_1", "Rock_Medium_3"], "n_pedras": 70,
		"miudos": ["Pebble_Round_1", "Pebble_Square_2", "Fern_1", "Grass_Wispy_Tall"], "n_miudos": 160,
		"grama": false, "morros": Color(0.5, 0.48, 0.46), "altura_morros": 1.8,
		"entrada": ENTRADA, "raio": 105.0, "cidade": VILA, "casas": 8, "raio_cidade": 18.0, "vila_livre": [PI / 2.0, -PI * 0.75],
		"piso": Color(0.55, 0.5, 0.45), "parede": Color(0.6, 0.55, 0.5), "telhado": Color(0.45, 0.3, 0.25),
	}

func montar() -> void:
	livre(MINA, 14.0)
	livre(FORJA, 18.0)
	# trilha de pedra subindo até a vila
	C.piso(mundo, Vector2(5, 60), Vector3(0, 0.01, 55), Color(0.5, 0.46, 0.4))
	# entrada da mina: um túnel de pedra
	for z in range(0, 5):
		for lado in [-1.0, 1.0]:
			C.caixa(mundo, Vector3(1.2, 4.0, 3.0), MINA + Vector3(3.0 * lado, 2.0, -z * 3.0), Color(0.38, 0.34, 0.3), 0.0, 0.02)
		C.caixa(mundo, Vector3(7.2, 1.0, 3.0), MINA + Vector3(0, 4.5, -z * 3.0), Color(0.34, 0.3, 0.27), 0.0, 0.02)
	C.placa(mundo, "MINA DO ROCHEDO", MINA + Vector3(0, 5.5, 1.6), 0.0, 48)
	# forja secreta: um salão com a parede de cajados
	for lado in [-1.0, 1.0]:
		C.caixa(mundo, Vector3(1.0, 6.0, 26.0), FORJA + Vector3(13.0 * lado, 3.0, 0), Color(0.3, 0.27, 0.25), 0.0, 0.02)
	C.caixa(mundo, Vector3(27.0, 6.0, 1.0), FORJA + Vector3(0, 3.0, -13.0), Color(0.3, 0.27, 0.25), 0.0, 0.02)
	for i in range(10):
		var c := C.cilindro(mundo, 0.07, 0.07, 2.4, FORJA + Vector3(-9.0 + i * 2.0, 1.4, -12.2), Color(0.55, 0.38, 0.22), 0.02)
		c.rotation.z = 0.15
	var brasa := OmniLight3D.new()
	brasa.light_color = Color(1.0, 0.55, 0.25)
	brasa.light_energy = 3.0
	brasa.omni_range = 16.0
	brasa.position = FORJA + Vector3(0, 3, -8)
	mundo.add_child(brasa)
	C.caixa(mundo, Vector3(3, 1.2, 2), FORJA + Vector3(6, 0.6, -9), Color(0.25, 0.22, 0.22), 0.0, 0.02)
	# pedras bloqueando a passagem para a forja (até achar o caminho)
	for i in range(3):
		_passagem.append(C.caixa(mundo, Vector3(3.5, 3.5, 3.5), FORJA + Vector3(-3.5 + i * 3.5, 1.75, 14.5), Color(0.45, 0.42, 0.4), 0.3 * i, 0.03))
	_moradores()

func _moradores() -> void:
	var anao := {"largura": 1.35, "cor_cabelo": Color(0.6, 0.3, 0.15)}
	chefe_guarda = npc("Capitã Bigorna", visual(Color(0.45, 0.45, 0.5), Color(0.75, 0.35, 0.15), anao), VILA + Vector3(0, 0, 8), PI)
	anao_apaixonado = npc("Tunico", visual(Color(0.55, 0.3, 0.3), Color(0.35, 0.22, 0.12), anao), VILA + Vector3(-7, 0, 3), PI / 2.0)
	mineiro = npc("Mineiro Cascalho", visual(Color(0.5, 0.42, 0.3), Color(0.25, 0.25, 0.25), anao), MINA + Vector3(-5, 0, 6), PI * 0.75)
	mercador("Ferreira Fagulha", visual(Color(0.4, 0.3, 0.25), Color(0.85, 0.4, 0.15), anao), VILA + Vector3(8, 0, -2), -PI / 2.0, ["pocao", "pao", "espada_anã", "cota_malha", "trevo"], "Lâmina anã: corta até desculpa esfarrapada.")
	pousada("Estalajadeiro Barba-Rala", visual(Color(0.6, 0.5, 0.3), Color(0.8, 0.75, 0.7), anao), VILA + Vector3(-6, 0, -6), PI / 4.0, 12)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(mineiro, "carrinho", "O carrinho de minério", "Escolte o carrinho de minério até a vila", [
		L("Mineiro Cascalho", "Herói! O carrinho de minério tem que chegar na vila, mas a trilha está cheia de golens!", "CAS_C2_001"),
		L("Mineiro Cascalho", "Fica perto dele que ele anda. Se você se afastar, ele para. É um carrinho medroso.", "CAS_C2_002"),
	], _carrinho)
	secundaria(anao_apaixonado, "namorada", "Um cajado para a amada", "Ache 3 cristais na mina para decorar o cajado do Tunico", [
		L("Tunico", "A Rubi me largou. Disse que eu não tenho \"brilho\".", "TUN_C2_001"),
		L("Tunico", "Se eu der a ela um cajado decorado com cristais da mina, ela volta. Tenho certeza. Mais ou menos.", "TUN_C2_002"),
		L("Hilda", "Cristal é bom. Brilha no escuro. Dá pra dormir olhando.", "HIL_C2_001"),
	], _namorada)

func pos_capitulo() -> void:
	for p in _passagem:
		if is_instance_valid(p):
			p.queue_free()

func historia() -> void:
	await titulo_capitulo()
	principal("Suba a trilha da montanha até Ferrovento")
	await falar([
		L("Dario", "Ferrovento. Cidade dos anões. Dizem que eles fazem as melhores espadas do reino.", "DAR_C2_001"),
		L("Celestina", "E os piores descontos.", "CEL_C2_001"),
	])
	await ir_ate(Vector3(0, 0, 55), "Suba a trilha da montanha", 6.0)
	await derrotar(bando(["golem", "morcego", "morcego"], 3, Vector3(0, 0, 46), 6.0), "Os golens da trilha atacam!")
	await falar_com(chefe_guarda, "Fale com a Capitã Bigorna na vila")
	await falar([
		L("Capitã Bigorna", "Herói Oficial? Que alívio. Alguém anda espancando meus guardas com um cajado.", "BIG_C2_001"),
		L("Capitã Bigorna", "Sem magia, sem feitiço. Só cajadada. Muito bem dada, aliás.", "BIG_C2_002"),
		L("Dario", "Um mago que não usa magia?", "DAR_C2_002"),
		L("Capitã Bigorna", "Os ataques sempre vêm da Mina do Rochedo. Investigue lá.", "BIG_C2_003"),
	])
	principal("Investigue a Mina do Rochedo (leste)")
	await ir_ate(MINA + Vector3(0, 0, 4), "Investigue a Mina do Rochedo")
	var pistas := [MINA + Vector3(0, 0, -6), MINA + Vector3(-1.5, 0, -11), MINA + Vector3(1.5, 0, -14)]
	var morcegos := bando(["morcego", "golem"], 4, MINA + Vector3(0, 0, -8), 4.0)
	Jogo.combate = true
	await coletar(pistas, "lasca de cajado", "Procure pistas dentro da mina", "", Color(0.85, 0.6, 0.35))
	await derrotar(morcegos, "Derrote os bichos da mina")
	await falar([
		L("Dario", "Lascas de cajado. Madeira de primeira, polida, leve... quem bate com isso sabe o que faz.", "DAR_C2_003"),
		L("Dario", "E tem um recibo aqui: \"Cajado nº 312 — pago em moedas de Pedraluz. Comprador: anônimo.\"", "DAR_C2_004"),
		L("Celestina", "Moedas de Pedraluz? Deixa eu ver se não são minhas.", "CEL_C2_002"),
	])
	Progresso.flags["pista_2"] = true
	principal("Siga o rastro de lascas até a forja secreta (noroeste)")
	await ir_ate(FORJA + Vector3(0, 0, 20), "Siga o rastro de lascas até a forja secreta")
	await falar([
		L("Hilda", "Pedra no caminho. Deixa comigo.", "HIL_C2_002"),
		L("", "A Hilda se deita contra as pedras... e o ronco faz tudo rolar ladeira abaixo."),
	])
	for p in _passagem:
		if is_instance_valid(p):
			var tw: Tween = (p as Node).create_tween()
			tw.tween_property(p, "position:y", -6.0, 1.0)
			tw.tween_callback(p.queue_free)
	await espera(1.2)
	await ir_ate(FORJA + Vector3(0, 0, 6), "Entre na forja secreta")
	await _luta_bordao()
	await fim_capitulo()

func _luta_bordao() -> void:
	var b := MestreBordao.new()
	b.nivel = nivel_inimigo()
	b.position = FORJA + Vector3(0, 0.3, -5)
	b.parede = FORJA + Vector3(0, 0, -11)
	mundo.add_child(b)
	await falar([
		L("Mestre Bordão", "Visitas! Vieram aprender magia com o grande Mestre Bordão?", "BOR_C2_001"),
		L("Dario", "Você é o mago que bate nos guardas?", "DAR_C2_005"),
		L("Mestre Bordão", "Eu lanço feitiços! O feitiço da... cajadada. Muito poderoso.", "BOR_C2_002"),
		L("Lira", "Hm-hm! (aponta pro cajado, fascinada)", "LIR_C2_001"),
		L("", "Cada cajadada gasta o cajado. Quando ele quebrar, o Bordão corre até a parede pegar outro: ataque nessa hora!"),
	])
	await lutar_chefe(b, "Derrote o Mestre Bordão (ataque quando o cajado quebrar)")
	await falar([
		L("Mestre Bordão", "Ai... ai. Tá bom. Eu não sei magia. Nunca soube.", "BOR_C2_003"),
		L("Mestre Bordão", "Só fui deixando o cajado mais leve, mais duro, mais firme... e quando vi, eram os melhores cajados do mundo.", "BOR_C2_004"),
		L("Lira", "(só sons, fazendo gestos enormes de cajado e estrela) Hm! Hmmm-hm!", "LIR_C2_002"),
		L("Mestre Bordão", "Você quer um cajado que aguente o Cataclisma Estelar sem rachar? Entendi perfeitamente.", "BOR_C2_005"),
		L("Dario", "...Você ENTENDEU a mímica dela?", "DAR_C2_006"),
		L("Mestre Bordão", "Óbvio. Ela fala igual eu penso. Toma, mocinha. O nº 1. Nunca vendi esse.", "BOR_C2_006"),
		L("Lira", "(chorando de alegria, sem som)", "LIR_C2_003"),
		L("Mestre Bordão", "Ah, e um comprador anônimo me paga em moedas de Pedraluz por cajado. Sempre à noite. Esquisito.", "BOR_C2_007"),
	])
	Progresso.dar_item("cajado_lendario")
	Progresso.flags["cajado_lendario"] = true
	Jogo.aviso("Lira ganhou o Cajado Lendário!", Color(0.67, 0.63, 1.0), 44, 1.6)
	b.queue_free()

func _carrinho() -> void:
	var c := veiculo(MINA + Vector3(-6, 0, 10), Color(0.4, 0.35, 0.3), Vector3(1.6, 0.9, 2.2))
	var caminho := [MINA + Vector3(-15, 0, 20), Vector3(25, 0, 15), VILA + Vector3(12, 0, 6)]
	var ondas := bando(["golem"], 2, MINA + Vector3(-18, 0, 24), 4.0)
	ondas.append_array(bando(["morcego", "golem"], 3, Vector3(25, 0, 15), 5.0))
	derrotar(ondas)   # a luta corre junto com a escolta
	await escolta(c, caminho, 3.0)
	await derrotar(ondas)
	await falar([
		L("Mineiro Cascalho", "O carrinho chegou inteiro! E eu achando que ele ia fugir de medo.", "CAS_C2_003"),
	])
	c.queue_free()
	Progresso.concluir(_id("carrinho"), 90, 50)

func _namorada() -> void:
	var cristais := [MINA + Vector3(-2.0, 0, -4), MINA + Vector3(2.0, 0, -9), MINA + Vector3(0, 0, -13)]
	await coletar(cristais, "cristal azul", "", "", Color(0.5, 0.8, 1.0))
	await falar_com(anao_apaixonado)
	await falar([
		L("Tunico", "Cristais! Agora o cajado brilha! A Rubi vai voltar!", "TUN_C2_003"),
		L("", "Uma anã ruiva passa, vê o cajado brilhando e para."),
		L("Rubi", "...Tunico? Isso é pra mim? É horrível. Eu amei.", "RUB_C2_001"),
		L("Celestina", "Casamento? Cerimônia completa, cinquenta moedas. Com desconto de amigos, cinquenta moedas.", "CEL_C2_003"),
	])
	Progresso.concluir(_id("namorada"), 80, 40)

class MestreBordao extends "res://scripts/chefe.gd":
	## Dá cajadadas em área. O cajado tem "durabilidade": cada cajadada gasta, e golpes pesados
	## do Dario também. Quando quebra, ele corre até a parede de cajados: janela de dano.
	var parede := Vector3.ZERO
	var durabilidade := 3
	var buscando := false
	var _pegando := 0.0

	func montar() -> void:
		nome = "Mestre Bordão"
		vida_max = 560.0
		dano_base = 13.0
		chibi({"cor_roupa": Color(0.35, 0.25, 0.55), "cor_detalhe": Color(0.85, 0.75, 0.3), "cor_cabelo": Color(0.9, 0.9, 0.92), "largura": 1.3, "arma": "cajado", "acessorios": ["capuz"]}, 1.5)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if buscando:
			if _pegando > 0.0:
				_pegando -= delta
				velocity.x = 0.0
				velocity.z = 0.0
				if _pegando <= 0.0:
					buscando = false
					durabilidade = 3 + fase
					vulneravel = false
					_anel_vulneravel(false)
					Jogo.fala_rapida("Mestre Bordão", "Cajado novo! Esse é o nº %d!" % randi_range(300, 999))
					_cd = 1.0
			elif andar_ate(parede, 4.0, delta, 1.5):
				_pegando = 2.2
			return
		var dist := global_position.distance_to(a.global_position)
		if dist > 3.0:
			andar_ate(a.global_position, 4.2 + fase * 0.4, delta, 2.5)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta)
		if _cd <= 0.0 and dist < 7.0:
			_cd = 1.8 - fase * 0.25
			_cajadada(a)

	func _cajadada(a: Node3D) -> void:
		if modelo:
			modelo.call("golpe")
		var frente := (a.global_position - global_position).normalized()
		area(global_position + frente * 2.5, 2.8, 0.75, dano_base, Color(0.85, 0.6, 0.2))
		if fase >= 2:
			area(global_position + frente.rotated(Vector3.UP, 0.9) * 3.2, 2.2, 1.0, dano_base, Color(0.85, 0.6, 0.2))
			area(global_position + frente.rotated(Vector3.UP, -0.9) * 3.2, 2.2, 1.0, dano_base, Color(0.85, 0.6, 0.2))
		_gastar()

	func _gastar() -> void:
		durabilidade -= 1
		if durabilidade <= 0 and not buscando:
			buscando = true
			vulneravel = true
			_anel_vulneravel(true)
			Efeitos.numero(get_parent(), global_position + Vector3(0, 3.5, 0), "QUEBROU O CAJADO!", Color(1, 0.85, 0.3), 60)

	func ao_apanhar(_qtd: float, pesado: bool) -> void:
		if pesado and not buscando:
			_gastar()

	func forcar_vitoria() -> void:
		durabilidade = 1
		_gastar()
		await super.forcar_vitoria()
