extends "res://scripts/capitulo.gd"
## Capítulo 8 — O inverno atrasado (Gelo-Eterno)
## O inverno não acaba porque a Madame Ponteira atrasou as estações.

const VILA := Vector3(0, 0, 55)
const ENTRADA := Vector3(0, 0, 95)
const TORRE := Vector3(0, 0, -60)
const FAROIS := [Vector3(-45, 0, 10), Vector3(45, 0, 0), Vector3(-10, 0, -30)]

var guia: Npc
var tropeiro: Npc

func config() -> Dictionary:
	cap = 8
	return {
		"ceu_topo": Color(0.55, 0.65, 0.8), "ceu_horizonte": Color(0.88, 0.92, 0.97),
		"chao": Color(0.92, 0.94, 0.98), "neblina": 0.016, "neblina_cor": Color(0.88, 0.92, 0.97),
		"sol_cor": Color(0.9, 0.95, 1.0), "sol_energia": 0.8, "ambiente": 0.45, "saturacao": 0.95,
		"arvores": ["Pine_1", "Pine_2", "Pine_4", "Pine_5", "GiantPine_2", "GiantPine_4"], "n_arvores": 90,
		"pedras": ["Rock_Medium_1", "Rock_Big_1"], "n_pedras": 30,
		"miudos": ["Pebble_Round_1", "Pebble_Round_5"], "n_miudos": 60, "grama": false, "nuvens": false,
		"morros": Color(0.9, 0.93, 0.97), "altura_morros": 1.6, "entrada": ENTRADA, "raio": 105.0,
		"cidade": VILA, "casas": 6, "raio_cidade": 15.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.8, 0.82, 0.86), "parede": Color(0.7, 0.55, 0.4), "telhado": Color(0.92, 0.95, 1.0),
	}

func montar() -> void:
	# torre do relógio
	C.cilindro(mundo, 4.5, 5.0, 18.0, TORRE + Vector3(0, 9.0, -14), Color(0.55, 0.55, 0.62), 0.03)
	var relogio := C.cilindro(mundo, 2.6, 2.6, 0.3, TORRE + Vector3(0, 15.0, -9.4), Color(0.98, 0.95, 0.85), 0.02)
	relogio.rotation.x = PI / 2.0
	C.disco(mundo, 16.0, TORRE + Vector3(0, 0.05, 0), Color(0.75, 0.82, 0.9))
	livre(TORRE, 20.0)
	for f in FAROIS:
		C.cilindro(mundo, 0.8, 1.1, 4.5, f + Vector3(0, 2.25, 0), Color(0.6, 0.7, 0.85), 0.03)
		livre(f, 6.0)
	# fogueira da vila
	var fogo := OmniLight3D.new()
	fogo.light_color = Color(1.0, 0.6, 0.3)
	fogo.light_energy = 2.5
	fogo.omni_range = 10.0
	fogo.position = VILA + Vector3(0, 1.2, 0)
	mundo.add_child(fogo)
	var chama := C.cone(mundo, 0.5, 1.2, VILA + Vector3(0, 0.6, 0), Color(1, 0.55, 0.2))
	chama.material_override = Efeitos._mat_brilho(Color(1.0, 0.55, 0.2, 0.95))
	_moradores()

func _moradores() -> void:
	guia = npc("Guia Nevasca", visual(Color(0.35, 0.45, 0.65), Color(0.9, 0.9, 0.92), {"acessorios": ["capuz"]}), VILA + Vector3(0, 0, -6), PI)
	tropeiro = npc("Tropeiro Floco", visual(Color(0.6, 0.4, 0.3), Color(0.4, 0.3, 0.2)), VILA + Vector3(8, 0, 3), -PI / 2.0)
	mercador("Peleteira Geada", visual(Color(0.8, 0.8, 0.85), Color(0.3, 0.25, 0.25)), VILA + Vector3(-8, 0, 3), PI / 2.0, ["pocao", "elixir", "armadura_gelo", "espada_solar", "trevo"], "Casaco? Não. Armadura? Sim. Quentinha? Não.")
	pousada("Iglu-Pousada", visual(Color(0.5, 0.6, 0.75), Color(0.2, 0.15, 0.1)), VILA + Vector3(-4, 0, 9), 0.0, 20)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(guia, "treno", "Corrida de trenó", "Fale com a Guia Nevasca para a corrida de trenó", [
		L("Guia Nevasca", "Corrida de trenó! Passa por todas as bandeiras antes do sino.", "NEV_C8_001"),
		L("Hilda", "Trenó é cama com patins. Já gostei.", "HIL_C8_001"),
	], _treno)
	secundaria(tropeiro, "caravana", "A caravana congelada", "Resgate os 3 viajantes presos no gelo (leste)", [
		L("Tropeiro Floco", "Minha caravana ficou presa no gelo a leste. Três viajantes lá fora, e bonecos de neve atacando!", "FLO_C8_001"),
		L("Celestina", "Resgate na neve: taxa de frio. Dez moedas.", "CEL_C8_001"),
	], _caravana)

func historia() -> void:
	await titulo_capitulo()
	principal("Atravesse a nevasca até a vila")
	await falar([
		L("Dario", "Gelo-Eterno. O inverno que atrasou e veio parar até no vulcão.", "DAR_C8_001"),
		L("Celestina", "Meus dedos congelaram. Contar moedas vai ficar difícil. Mas não impossível.", "CEL_C8_002"),
	])
	await ir_ate(VILA + Vector3(0, 0, 18), "Atravesse a nevasca até a vila", 8.0)
	await derrotar(bando(["lobo_neve", "lobo_neve", "boneco_neve"], 4, VILA + Vector3(0, 0, 28), 7.0), "Lobos da nevasca!")
	# a Hilda vira estátua de gelo
	await falar([
		L("Dario", "Hilda? Hilda, cadê você?", "DAR_C8_002"),
		L("", "A Hilda dormiu em pé no meio da nevasca. Agora é uma estátua de gelo perfeita, roncando por dentro."),
		L("Lira", "(só sons, batendo no gelo) Hm! HM!", "LIR_C8_001"),
		L("Celestina", "Descongelamento milagroso: quinze moedas. Ou a gente carrega ela até a fogueira de graça.", "CEL_C8_003"),
		L("Dario", "De graça. A gente carrega.", "DAR_C8_003"),
	])
	if grupo.hilda:
		grupo.hilda.modelo.dormindo = true
		grupo.hilda.parado = true
	await ir_ate(VILA + Vector3(0, 0, 2), "Leve a Hilda congelada até a fogueira da vila", 4.0)
	if grupo.hilda:
		grupo.hilda.global_position = VILA + Vector3(1.5, 0, 1)
		await espera(1.0)
		grupo.hilda.modelo.dormindo = false
		grupo.hilda.parado = false
	await falar([
		L("Hilda", "(derretendo) ...Ué. Por que tá todo mundo me olhando? Foi só um cochilo.", "HIL_C8_002"),
		L("Dario", "Você virou PICOLÉ.", "DAR_C8_004"),
		L("Hilda", "Picolé que dorme bem. Recomendo.", "HIL_C8_003"),
	])
	await falar_com(guia, "Fale com a Guia Nevasca")
	await falar([
		L("Guia Nevasca", "O inverno devia ter acabado há meses. Mas a Madame Ponteira, a bruxa do tempo, prendeu as estações na torre do relógio.", "NEV_C8_002"),
		L("Guia Nevasca", "Acendam os três faróis de gelo. Eles abrem o caminho pela nevasca até a torre.", "NEV_C8_003"),
	])
	principal("Acenda os 3 faróis de gelo")
	for i in FAROIS.size():
		await ir_ate(FAROIS[i], "Acenda os faróis de gelo (%d/3)" % i, 4.0)
		await derrotar(bando(["boneco_neve", "lobo_neve"], 3, FAROIS[i] + Vector3(0, 0, -7), 6.0), "Defenda o farol!")
		var luz := OmniLight3D.new()
		luz.light_color = Color(0.6, 0.85, 1.0)
		luz.light_energy = 4.0
		luz.omni_range = 14.0
		luz.position = FAROIS[i] + Vector3(0, 5.2, 0)
		mundo.add_child(luz)
		var brilho := C.cone(mundo, 0.9, 1.4, FAROIS[i] + Vector3(0, 5.2, 0), Color(0.6, 0.9, 1.0))
		brilho.material_override = Efeitos._mat_brilho(Color(0.65, 0.9, 1.0, 0.95))
		fala("Dario", "Farol aceso! Faltam %d." % (FAROIS.size() - i - 1))
	var env: Environment = mundo.amb["env"]
	env.fog_density = 0.007
	principal("Chegue à torre do relógio")
	await ir_ate(TORRE + Vector3(0, 0, 10), "Chegue à torre do relógio")
	await _luta_ponteira()
	await fim_capitulo("O Vale Rubro está liberado (Esc → Mapa).")

func _luta_ponteira() -> void:
	await falar([
		L("Dario", "Chegamos. Cadê ela?", "DAR_C8_005"),
		L("", "Silêncio. Um minuto. Dois minutos. O vento assobia."),
		L("Celestina", "Atrasada pra própria luta. Isso é falta de respeito com o cliente.", "CEL_C8_004"),
		L("Hilda", "Ótimo. Dá tempo de cochilar.", "HIL_C8_004"),
	])
	await espera(2.0)
	var mp := MadamePonteira.new()
	mp.nivel = nivel_inimigo()
	mp.position = TORRE + Vector3(0, 0.3, -6)
	mundo.add_child(mp)
	Efeitos.clarao(mundo, mp.global_position + Vector3(0, 1.5, 0), 3.0, Color(0.7, 0.85, 1.0))
	await falar([
		L("Madame Ponteira", "Desculpem o atraso! O relógio adiantou, depois atrasou, depois eu esqueci de olhar!", "PON_C8_001"),
		L("Madame Ponteira", "E o chefe mudou a reunião DE NOVO, \"por causa do expediente no palácio\". Que palácio tem expediente à noite?!", "PON_C8_002"),
		L("Dario", "...Que palácio, hein?", "DAR_C8_006"),
		L("", "Os feitiços da Madame Ponteira caem com ATRASO: veja onde vão cair e saia. Quando ela para pra dar corda no relógio, ataque!"),
	])
	Progresso.flags["pista_8"] = true
	await lutar_chefe(mp, "Derrote a Madame Ponteira (desvie dos feitiços atrasados)")
	await falar([
		L("Madame Ponteira", "Tá bom, tá bom... eu solto as estações. A primavera chega... na terça. Ou quarta. Mais ou menos.", "PON_C8_003"),
		L("", "O gelo começa a derreter. Lá no sul, o vulcão ferve de novo."),
	])
	var env: Environment = mundo.amb["env"]
	env.fog_density = 0.003
	mp.queue_free()

func _treno() -> void:
	var ok: bool = await corrida([VILA + Vector3(30, 0, -5), Vector3(50, 0, 40), Vector3(15, 0, 80), Vector3(-30, 0, 70), VILA + Vector3(-12, 0, 4)], 50.0, "CORRIDA DE TRENÓ")
	if ok:
		await falar([L("Guia Nevasca", "Recorde! Toma, prêmio dos campeões.", "NEV_C8_004")])
		Progresso.dar_item("elixir", 2)
		Progresso.concluir(_id("treno"), 120, 50)
	else:
		await falar([L("Guia Nevasca", "O sino tocou antes. Tenta de novo!", "NEV_C8_005")])
		Progresso.missoes.erase(_id("treno"))

func _caravana() -> void:
	var leste := Vector3(70, 0, 30)
	var b := bando(["boneco_neve", "lobo_neve"], 4, leste, 7.0)
	derrotar(b)
	await coletar([leste + Vector3(-5, 0, 3), leste + Vector3(4, 0, -4), leste + Vector3(2, 0, 6)], "viajante resgatado", "", "", Color(0.7, 0.85, 1.0))
	await derrotar(b)
	await falar_com(tropeiro)
	await falar([L("Tropeiro Floco", "Todo mundo vivo e descongelado! Leva isso, Herói.", "FLO_C8_002")])
	Progresso.concluir(_id("caravana"), 130, 70)

class MadamePonteira extends "res://scripts/chefe.gd":
	## Bruxa do tempo sempre atrasada: os feitiços marcam o chão e só caem bem depois.
	## De tempos em tempos para e dá corda no relógio de bolso: janela de dano.
	var _t_corda := 9.0

	func montar() -> void:
		nome = "Madame Ponteira"
		vida_max = 820.0
		dano_base = 22.0
		chibi({"cor_roupa": Color(0.3, 0.35, 0.6), "cor_detalhe": Color(0.85, 0.75, 0.35), "cor_cabelo": Color(0.85, 0.85, 0.9), "cabelo_longo": true, "arma": "cajado", "acessorios": ["oculos", "coque"]}, 1.5)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		_t_corda -= delta
		if _t_corda <= 0.0:
			_t_corda = randf_range(10.0, 13.0) - fase
			Jogo.fala_rapida("Madame Ponteira", ["Opa, o relógio parou! Um minutinho...", "Corda, corda, corda...", "Que horas são? Que DIA é hoje?"][randi() % 3])
			abrir_janela(4.5, "DANDO CORDA!")
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			return
		var dist := global_position.distance_to(a.global_position)
		if dist < 6.0:
			andar_ate(global_position + (global_position - a.global_position).normalized() * 5.0, 3.0, delta, 0.5)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta)
		if _cd <= 0.0:
			_cd = 1.6 - fase * 0.2
			if modelo:
				modelo.call("golpe")
			# feitiço atrasado: muitos círculos com atraso longo
			var n := 3 + fase * 2
			for i in range(n):
				var p := a.global_position + Vector3(randf_range(-6, 6), 0, randf_range(-6, 6))
				if i == 0:
					p = a.global_position
				area(p, 2.4, 2.4 + randf_range(0.0, 0.8), dano_base, Color(0.55, 0.7, 1.0))

	func forcar_vitoria() -> void:
		_t_corda = 0.0
		await get_tree().create_timer(0.2).timeout
		await super.forcar_vitoria()
