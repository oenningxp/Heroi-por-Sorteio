extends "res://scripts/capitulo.gd"
## Capítulos que acontecem em Pedraluz (o mundo do prólogo):
##   modo "cap6": Pedraluz em pânico — o gigante Gorgo ataca a cidade.
##   modo "epilogo": o fim do jogo, conforme a escolha sobre o destino do Rei.

const Porco = preload("res://scripts/porco.gd")

const PRACA := Vector3(0, 0, 0)
const PALACIO := Vector3(0, 0, -38)
const TAVERNA := Vector3(22, 0, 75)
const TORRES := [Vector3(11, 0, 12), Vector3(-12, 0, 9), Vector3(10, 0, -11)]

var modo := "cap6"
var carpinteiro: Npc
var fazendeira: Npc
var rei: Npc

func montar() -> void:
	cap = 6 if modo == "cap6" else 11
	if modo == "cap6":
		for t in TORRES:
			_torre(t)

## Torre de vigia de madeira com escada (dá para subir andando).
func _torre(base: Vector3) -> void:
	var dir := (PRACA - base)
	dir.y = 0.0
	dir = dir.normalized()
	var lado := dir.cross(Vector3.UP)
	for i in range(9):
		C.caixa(mundo, Vector3(1.6, 0.4 * (i + 1), 0.8), base + dir * (6.0 - i * 0.8) - lado * 0.0 + Vector3(0, 0.2 * (i + 1), 0), Color(0.6, 0.45, 0.3), C.direcao_para_yaw(dir), 0.02)
	C.caixa(mundo, Vector3(4, 0.4, 4), base + Vector3(0, 3.8, 0), Color(0.55, 0.4, 0.26), 0.0, 0.02)
	for x in [-1.7, 1.7]:
		for z in [-1.7, 1.7]:
			C.cilindro(mundo, 0.15, 0.15, 3.8, base + Vector3(x, 1.9, z), Color(0.45, 0.32, 0.2), 0.02)
	C.placa(mundo, "TORRE DE VIGIA", base + Vector3(0, 5.0, 0), C.direcao_para_yaw(dir) + PI, 36, Color(0.98, 0.9, 0.7), 1.0)

func iniciar() -> void:
	testando = Progresso.flags.has("teste_cap")
	if modo == "epilogo":
		await epilogo()
		if testando:
			print("TESTE EPILOGO: FIM")
			get_tree().quit()
		return
	await super.iniciar()

# ------------------------------------------------------------------ capítulo 6
func historia() -> void:
	await titulo_capitulo()
	principal("Defenda a praça de Pedraluz!")
	jogador.call("teleportar", PRACA + Vector3(0, 0.3, 16), PI)
	await falar([
		L("", "Pedraluz está em chamas. Soldados demônios na praça. E, ao fundo, passos enormes fazendo o chão tremer."),
		L("Dario", "A gente sai pra salvar cinco reinos e atacam a NOSSA cidade?", "DAR_C6_001"),
		L("Celestina", "Minhas economias estão aqui! As que sobraram!", "CEL_C6_001"),
	])
	await derrotar(bando(["soldado", "soldado", "diabrete"], 4, PRACA + Vector3(0, 0, 4), 7.0), "Defenda a praça dos soldados demônios")
	await derrotar(bando(["soldado", "golem", "soldado", "diabrete"], 5, PRACA + Vector3(0, 0, -4), 8.0), "Mais soldados! Segure a praça")
	var g := Gorgo.new()
	g.nivel = nivel_inimigo()
	g.position = PALACIO + Vector3(0, 0.3, 18)
	g.torres = TORRES
	mundo.add_child(g)
	await falar([
		L("Gorgo", "EU SOU GORGO! EU VOU ESMAGAR PEDRALUZ!", "GOR_C6_001"),
		L("Dario", "Por que ele só olha pro chão?", "DAR_C6_002"),
		L("Hilda", "Eu também olho pro chão. É onde a gente deita.", "HIL_C6_001"),
		L("Gorgo", "EU NÃO OLHO PRA CIMA. NUNCA. LÁ EM CIMA É ALTO. ALTO É HORRÍVEL.", "GOR_C6_002"),
		L("Dario", "Um gigante com medo de altura. Torres de vigia, aí vou eu.", "DAR_C6_003"),
		L("", "Suba numa TORRE DE VIGIA perto do Gorgo: ele entra em pânico e fica vulnerável."),
	])
	await lutar_chefe(g, "Suba nas torres para assustar o Gorgo e ataque!")
	await falar([
		L("Gorgo", "Tá bom... tá bom... eu volto pro vale. Lá é baixinho. Baixinho é bom.", "GOR_C6_003"),
	])
	g.queue_free()
	principal("Ache o Rei, que sumiu durante o ataque")
	await falar([
		L("Guarda", "Herói! O Rei sumiu! Ninguém viu ele durante o ataque inteiro!", "GUA_C6_001"),
	])
	rei = npc("Rei Aldemar III", {"cor_roupa": Color(0.45, 0.25, 0.55), "cor_cabelo": Color(0.75, 0.72, 0.7), "acessorios": ["coroa", "olheiras"], "personagem": "rei"}, PALACIO + Vector3(14, 0, 6), -PI / 2.0)
	await falar_com(rei, "Procure o Rei (atrás do palácio)")
	await falar([
		L("Rei Aldemar III", "(ofegante) Herói! Que... que bom ver você. Eu estava... no porão. Escondido. Corajosamente.", "REI_C6_001"),
		L("Dario", "Majestade, o senhor está suado. E com cheiro de... enxofre?", "DAR_C6_004"),
		L("Rei Aldemar III", "Enxofre? É o meu perfume. Importado. Muito caro.", "REI_C6_002"),
		L("Celestina", "Perfume caro. Sabia que esse homem tinha bom gosto.", "CEL_C6_002"),
	])
	Progresso.flags["pista_6"] = true
	principal("Audiência com o Rei no palácio")
	await falar([
		L("Rei Aldemar III", "Venham ao palácio. Vou dar uma audiência ao meu Herói. Rápida. Estou... cansado.", "REI_C6_003"),
	])
	await Jogo.escurecer(0.5)
	jogador.call("teleportar", PALACIO + Vector3(0, 0.3, 12), PI)
	rei.global_position = PALACIO + Vector3(0, 0, 6)
	rei.olhar_para(jogador.global_position)
	await Jogo.clarear(0.5)
	await falar([
		L("Rei Aldemar III", "Herói. Cinco generais derrotados. O reino está... impressionado.", "REI_C6_004"),
		L("Rei Aldemar III", "(boceja) Os próximos são mais perigosos. Picos de Cinza, Gelo-Eterno, Vale Rubro. E o castelo.", "REI_C6_005"),
		L("Dario", "Majestade, o senhor dorme quando? Essas olheiras...", "DAR_C6_005"),
		L("Rei Aldemar III", "Dormir? Ah, sim. Dormir. Um dia eu experimento.", "REI_C6_006"),
		L("Rei Aldemar III", "Boa sorte, Herói. Sinceramente. De verdade. Mesmo.", "REI_C6_007"),
	])
	rei.queue_free()
	await falar([
		L("Dario", "Tem alguma coisa errada com esse rei. O carimbo, as moedas, o papel timbrado, a cópia, o enxofre...", "DAR_C6_006"),
		L("Celestina", "Ele só é velho e cansado. Rei é tudo assim. E paga em dia. Gosto dele.", "CEL_C6_003"),
		L("Lira", "(só sons, fazendo uma coroa com as mãos e depois chifres) Hm... hm-hm.", "LIR_C6_001"),
		L("Hilda", "Ela tá dizendo que o rei precisa de um cochilo. Concordo.", "HIL_C6_002"),
	])
	_secundarias_cap6()
	await fim_capitulo("O caminho para Picos de Cinza está aberto (Esc → Mapa).")

func _secundarias_cap6() -> void:
	fazendeira = npc("Fazendeira Nina", visual(Color(0.75, 0.6, 0.4), Color(0.6, 0.35, 0.15)), PRACA + Vector3(-6, 0, 12), PI)
	carpinteiro = npc("Carpinteiro Toco", visual(Color(0.55, 0.45, 0.3), Color(0.3, 0.2, 0.12)), TAVERNA + Vector3(-12, 0, -4), PI / 2.0)
	secundaria(fazendeira, "porco", "O porco, de novo", "Pegue o porco fugido (de novo)", [
		L("Fazendeira Nina", "Herói! O porco fugiu de novo! O mesmo porco!", "NIN_C6_001"),
		L("Dario", "Aquele porco me persegue desde antes de eu ser herói.", "DAR_C6_007"),
	], _porco)
	secundaria(carpinteiro, "taverna", "Reconstruir a taverna", "Junte 5 tábuas pela cidade para a taverna", [
		L("Carpinteiro Toco", "O Gorgo pisou na Taverna do Javali Bêbado. Preciso de tábuas pra reconstruir.", "TOC_C6_001"),
		L("Hilda", "A taverna tinha o melhor banco pra dormir do reino. Isso é pessoal.", "HIL_C6_003"),
	], _taverna)

func _porco() -> void:
	var p := Porco.new()
	p.position = PRACA + Vector3(3, 0, 8)
	mundo.add_child(p)
	if testando:
		jogador.call("teleportar", p.global_position + Vector3(0.5, 0.1, 0), 0.0)
	await p.pego
	p.fugir_de_vez(Vector3(0, 0, 80))
	await falar([
		L("Dario", "Peguei! ...Não, peguei a perna da MESMA senhora. Desculpa de novo, senhora!", "DAR_C6_008"),
		L("Fazendeira Nina", "Ele fugiu de novo, mas pelo menos agora vocês já são velhos conhecidos. Toma.", "NIN_C6_002"),
	])
	Progresso.concluir(_id("porco"), 100, 30)

func _taverna() -> void:
	await coletar([PRACA + Vector3(18, 0, 4), PRACA + Vector3(-18, 0, -6), Vector3(5, 0, 40), Vector3(-10, 0, 60), TAVERNA + Vector3(-6, 0, 8)], "tábua", "", "", Color(0.85, 0.65, 0.4))
	await falar_com(carpinteiro)
	await falar([
		L("Carpinteiro Toco", "Tábua suficiente! A Taverna do Javali Bêbado vai voltar mais torta que nunca!", "TOC_C6_002"),
	])
	Progresso.concluir(_id("taverna"), 100, 50)

# ------------------------------------------------------------------ epílogo
func epilogo() -> void:
	var escolha: String = Progresso.flags.get("epilogo", "perdoar")
	Jogo.bloqueado = true
	jogador.call("teleportar", PRACA + Vector3(0, 0.3, 10), PI)
	await espera(0.5)
	Jogo.aviso("EPÍLOGO", Color(1, 0.86, 0.45), 72, 1.6)
	await espera(2.0)
	var rei_e := npc("Aldemar", {"cor_roupa": Color(0.45, 0.25, 0.55), "cor_cabelo": Color(0.75, 0.72, 0.7), "acessorios": ["olheiras"] + ([] if escolha == "prender" else ["coroa"]), "personagem": "rei"}, PRACA + Vector3(0, 0, 3), 0.0)
	rei_e.conversavel = false
	match escolha:
		"perdoar":
			rei_e.modelo.dormindo = true
			await falar([
				L("", "O Rei Aldemar abdicou do trono. Na primeira noite, dormiu dezesseis horas seguidas."),
				L("Hilda", "(roncando ao lado dele) ZZZ...", "HIL_EP_001"),
				L("Aldemar", "(roncando em dueto) ZZZ...", "REI_EP_001"),
				L("Dario", "Conselheiro do novo governo. Eu. O cara do porco.", "DAR_EP_001"),
				L("Celestina", "Conselheiro ganha salário? Quanto? Eu cuido das finanças.", "CEL_EP_001"),
			])
		"prender":
			await falar([
				L("", "O Rei Aldemar foi a julgamento. O processo está no volume 412."),
				L("Sir Protocolo", "Faltam apenas os anexos de 1 a 9.000. Em três vias. Previsão de sentença: daqui a quarenta anos.", "PRO_EP_001"),
				L("Aldemar", "(deitado na cela, feliz) Quarenta anos de descanso? É o melhor dia da minha vida.", "REI_EP_002"),
				L("Dario", "Acho que ele gostou da prisão.", "DAR_EP_002"),
			])
		_:
			await falar([
				L("", "O Rei Aldemar dissolveu o exército demônio e continua rei. Só de dia."),
				L("Hilda", "Dez da noite, Majestade. Cama.", "HIL_EP_002"),
				L("Aldemar", "Mas eu só ia assinar mais um documen—", "REI_EP_003"),
				L("Hilda", "CAMA.", "HIL_EP_003"),
				L("Aldemar", "Sim, senhora.", "REI_EP_004"),
			])
	await falar([
		L("", "Os generais viraram funcionários do reino."),
		L("", "Sir Protocolo cuida do cartório. Mestre Bordão abriu uma loja de cajados. Os mortos-vivos do Mortimer fundaram um sindicato. Ouraxes doa o tesouro de longe, por correio."),
		L("Lira", "Gente. GENTE. Eu voltei a falar e preciso dizer: NINGUÉM entendeu NENHUMA mímica minha. NENHUMA!", "LIR_EP_001"),
		L("Hilda", "Eu entendi todas. Era tudo sobre cochilo.", "HIL_EP_004"),
		L("Lira", "NÃO ERA SOBRE COCHILO!", "LIR_EP_002"),
		L("Dario", "Olha só. Uma moeda no chão. Que sorte.", "DAR_EP_003"),
		L("Celestina", "ESSA MOEDA É MINHA!", "CEL_EP_002"),
	])
	Jogo.ganhar_moedas(1)
	Jogo.aviso("FIM", Color(1, 0.86, 0.45), 110, 4.0)
	await espera(4.5)
	await _creditos()
	Progresso.flags["epilogo"] = ""
	Progresso.flags["zerado"] = true
	Progresso.concluir_capitulo(11)
	Jogo.bloqueado = false
	Jogo.objetivo("Obrigado por jogar! O mundo continua aberto para explorar.")

func _creditos() -> void:
	var linhas := [
		"HERÓI POR SORTEIO",
		"",
		"Direção, história e vozes: Everaldo Oenning e amigos",
		"Programação, roteiro e montagem: Claude (Anthropic)",
		"",
		"Motor: Godot Engine",
		"Modelos e animações: Quaternius (CC0)",
		"Personagens: VRoid Studio",
		"Addons: Terrain3D, LimboAI, Phantom Camera, Godot VRM",
		"",
		"E o porco. O porco nunca foi pego.",
	]
	var q := Jogo.quadro("Créditos", linhas)
	await espera(7.0)
	Jogo.fechar_quadro(q)

class Gorgo extends "res://scripts/chefe.gd":
	## Gigante que só olha pro chão: pisadas e ondas de choque. Se o Dario estiver em cima
	## de uma torre (alto) perto dele, o Gorgo entra em pânico: janela de dano.
	var torres: Array = []
	var panico := 0.0

	func montar() -> void:
		nome = "Gorgo"
		vida_max = 880.0
		dano_base = 18.0
		raio_colisao = 1.8
		altura = 6.0
		chibi({"cor_roupa": Color(0.5, 0.45, 0.4), "cor_detalhe": Color(0.35, 0.3, 0.28), "cor_cabelo": Color(0.3, 0.25, 0.2), "cor_pele": Color(0.75, 0.7, 0.62), "largura": 1.5}, 3.8)

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		if panico > 0.0:
			panico -= delta
			velocity.x = 0.0
			velocity.z = 0.0
			if modelo:
				modelo.rotation.z = sin(_t * 18.0) * 0.06
			return
		if modelo:
			modelo.rotation.z = 0.0
		var j := Jogo.jogador
		if j and j.global_position.y > 2.8 and j.global_position.distance_to(global_position) < 16.0:
			_entrar_em_panico()
			return
		var dist := Vector2(a.global_position.x - global_position.x, a.global_position.z - global_position.z).length()
		if dist > 6.0:
			andar_ate(a.global_position, 2.6, delta, 5.0)
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			olhar(a.global_position, delta, 3.0)
		if _cd <= 0.0:
			if randf() < 0.55:
				_cd = 2.2
				area(a.global_position, 3.5, 1.1, dano_base, Color(0.7, 0.55, 0.35))
				if fase >= 2:
					area(a.global_position + Vector3(randf_range(-5, 5), 0, randf_range(-5, 5)), 3.0, 1.4, dano_base, Color(0.7, 0.55, 0.35))
			else:
				_cd = 3.0
				Jogo.fala_rapida("Gorgo", "PISADÃO!")
				for r in [4.0, 7.5, 11.0]:
					area(global_position, r, 0.9 + r * 0.08, dano_base * 0.8, Color(0.75, 0.6, 0.4))

	func _entrar_em_panico() -> void:
		panico = 5.0
		Jogo.fala_rapida("Gorgo", ["TÁ ALTO! TÁ MUITO ALTO! DESCE DAÍ!", "NÃO OLHA PRA BAIXO! QUER DIZER, PRA CIMA!", "MAMÃÃÃE!"][randi() % 3])
		abrir_janela(5.0, "PÂNICO!")

	func forcar_vitoria() -> void:
		_entrar_em_panico()
		await super.forcar_vitoria()
