extends "res://scripts/capitulo.gd"
## Capítulo 7 — O vulcão resfriado (Picos de Cinza)
## O vulcão que aquece o reino esfriou, e o demônio do fogo Ignatius Atchim pegou um resfriado.

const VILA := Vector3(0, 0, 50)
const ENTRADA := Vector3(0, 0, 95)
const CRATERA := Vector3(0, 0, -55)
const LAVA := Vector3(-40, 0, 0)

var mestre_forja: Npc
var cacadora: Npc

func config() -> Dictionary:
	cap = 7
	return {
		"ceu_topo": Color(0.35, 0.25, 0.3), "ceu_horizonte": Color(0.75, 0.5, 0.4),
		"chao": Color(0.3, 0.27, 0.27), "neblina": 0.012, "neblina_cor": Color(0.55, 0.42, 0.4),
		"sol_cor": Color(1.0, 0.75, 0.6), "sol_energia": 0.7, "ambiente": 0.3, "saturacao": 1.0,
		"arvores": ["DeadTree_1", "DeadTree_2", "DeadTree_5", "TwistedTree_5"], "n_arvores": 40,
		"pedras": ["Rock_Big_1", "Rock_Big_2", "Rock_Medium_1", "Rock_Medium_4"], "n_pedras": 80,
		"miudos": ["Pebble_Round_4", "Pebble_Square_5", "Grass_Wispy_Short"], "n_miudos": 120, "grama": false, "nuvens": false,
		"morros": Color(0.28, 0.24, 0.25), "altura_morros": 2.0, "entrada": ENTRADA, "raio": 105.0,
		"cidade": VILA, "casas": 6, "raio_cidade": 15.0, "vila_livre": [PI / 2.0, -PI / 2.0],
		"piso": Color(0.4, 0.36, 0.34), "parede": Color(0.55, 0.5, 0.48), "telhado": Color(0.25, 0.22, 0.22),
	}

func montar() -> void:
	# a cratera: anel de rocha com lava endurecida no meio
	for i in range(16):
		var a := TAU * i / 16.0
		if absf(angle_difference(a, PI / 2.0)) < 0.3:
			continue
		C.caixa(mundo, Vector3(6, 5, 3), CRATERA + Vector3(cos(a) * 20.0, 2.5, sin(a) * 20.0), Color(0.25, 0.22, 0.22), -a + PI / 2.0, 0.03)
	var lava := C.disco(mundo, 17.0, CRATERA + Vector3(0, 0.04, 0), Color(0.2, 0.17, 0.17))
	for i in range(8):
		var a := TAU * i / 8.0
		var fenda := C.visual(mundo, _caixa_mesh(Vector3(0.3, 0.05, randf_range(3, 7))), Color(1, 0.45, 0.1), CRATERA + Vector3(cos(a) * 8.0, 0.08, sin(a) * 8.0), 0.0, a)
		fenda.material_override = Efeitos._mat_brilho(Color(1.0, 0.45, 0.12, 1.0))
	livre(CRATERA, 22.0)
	# rio de lava endurecida
	C.piso(mundo, Vector2(12, 70), LAVA, Color(0.18, 0.15, 0.15))
	livre(LAVA, 10.0)
	# forjas apagadas da vila
	for i in range(3):
		var p := VILA + Vector3(-8 + i * 8, 0, -10)
		C.caixa(mundo, Vector3(2.2, 1.6, 2.2), p + Vector3(0, 0.8, 0), Color(0.3, 0.28, 0.28), 0.0, 0.02)
		C.cilindro(mundo, 0.4, 0.5, 3.0, p + Vector3(0, 3.0, 0), Color(0.35, 0.3, 0.3), 0.02)
	_moradores()

func _moradores() -> void:
	mestre_forja = npc("Mestra Brasa", visual(Color(0.6, 0.3, 0.2), Color(0.9, 0.5, 0.2)), VILA + Vector3(0, 0, -4), PI)
	cacadora = npc("Caçadora Fuligem", visual(Color(0.35, 0.3, 0.3), Color(0.15, 0.12, 0.1)), VILA + Vector3(8, 0, 4), -PI / 2.0)
	mercador("Vendedor de Carvão", visual(Color(0.25, 0.22, 0.22), Color(0.1, 0.1, 0.1)), VILA + Vector3(-8, 0, 4), PI / 2.0, ["pocao", "elixir", "espada_solar", "armadura_gelo"], "Carvão? Não tenho. Espadas tenho.")
	pousada("Termas Quentinhas", visual(Color(0.85, 0.6, 0.5), Color(0.4, 0.25, 0.2)), VILA + Vector3(-4, 0, 8), 0.0, 18)
	placa_viagem(ENTRADA + Vector3(4, 0, 2), 0.0)
	secundaria(mestre_forja, "forjas", "Reacender as forjas", "Traga 3 brasas vivas do rio de lava para as forjas", [
		L("Mestra Brasa", "Sem o vulcão, as forjas apagaram. Mas ainda tem brasa viva no rio de lava endurecida.", "BRA_C7_001"),
		L("Hilda", "Brasa é quentinha. Posso dormir em cima?", "HIL_C7_001"),
		L("Mestra Brasa", "...Não.", "BRA_C7_002"),
	], _forjas)
	secundaria(cacadora, "salamandras", "Caça às salamandras", "Cace 5 salamandras de fogo no rio de lava", [
		L("Caçadora Fuligem", "As salamandras de fogo ficaram loucas com o frio. Estão atacando quem passa.", "FUL_C7_001"),
	], _salamandras)

func historia() -> void:
	await titulo_capitulo()
	principal("Chegue à vila de Picos de Cinza")
	await falar([
		L("Dario", "Picos de Cinza. Deveria estar fervendo. Tá... frio?", "DAR_C7_001"),
		L("Celestina", "Cobertor abençoado: seis moedas.", "CEL_C7_001"),
		L("Hilda", "(encostada numa rocha) Essa pedra ainda tá quente. Fico aqui. Não sinto frio nenhum.", "HIL_C7_002"),
	])
	await falar_com(mestre_forja, "Fale com a Mestra Brasa na vila")
	await falar([
		L("Mestra Brasa", "O vulcão esfriou e a lava endureceu. O reino inteiro tá congelando.", "BRA_C7_003"),
		L("Mestra Brasa", "O guardião do vulcão é o Ignatius, um demônio do fogo. E ele... pegou um resfriado.", "BRA_C7_004"),
		L("Dario", "Um demônio do fogo gripado.", "DAR_C7_002"),
		L("Mestra Brasa", "Cada espirro dele apaga a própria chama. Por isso o vulcão apagou.", "BRA_C7_005"),
	])
	principal("Suba a montanha vulcânica")
	var subida := [Vector3(30, 0, 25), Vector3(35, 0, -15), CRATERA + Vector3(10, 0, 30)]
	for i in subida.size():
		await ir_ate(subida[i], "Suba a montanha vulcânica (%d/3)" % (i + 1), 5.0)
		await derrotar(bando(["salamandra", "diabrete", "salamandra"], 3 + i, subida[i] + Vector3(0, 0, -6), 6.0), "Criaturas do vulcão!")
	principal("Descubra por que a lava endureceu")
	await coletar([CRATERA + Vector3(-12, 0, 26), CRATERA + Vector3(12, 0, 24)], "amostra de lava fria", "Pegue amostras da lava endurecida", "", Color(0.9, 0.5, 0.3))
	await falar([
		L("Dario", "Essa lava não esfriou sozinha. Tem gelo DENTRO dela. Gelo que veio do norte.", "DAR_C7_003"),
		L("Lira", "(só sons, fazendo um relógio com o dedo e depois tremendo de frio) Hm-hm!", "LIR_C7_001"),
		L("Hilda", "Ela disse que tá com frio. Eu não tô.", "HIL_C7_003"),
	])
	await ir_ate(CRATERA + Vector3(0, 0, 16), "Entre na cratera")
	await _luta_ignatius()
	principal("Ache a pista de quem atrasou as estações")
	await falar([
		L("Ignatius Atchim", "O frio não é culpa minha! Alguém atrasou o inverno lá no norte. O inverno passou aqui e não foi embora!", "IGN_C7_001"),
		L("Ignatius Atchim", "ATCHIM! ...Ops. Caiu um papel.", "IGN_C7_002"),
		L("Dario", "\"Ordens: segurem os heróis no norte. Assinado:\" ...e só tem uma coroa desenhada.", "DAR_C7_004"),
		L("Ignatius Atchim", "Ah, isso é do chefe. Ele assina assim quando tá com pressa. Ele SEMPRE tá com pressa.", "IGN_C7_003"),
	])
	Progresso.flags["pista_7"] = true
	await fim_capitulo("Gelo-Eterno, ao norte, está liberado (Esc → Mapa).")

func _luta_ignatius() -> void:
	var ig := Ignatius.new()
	ig.nivel = nivel_inimigo()
	ig.position = CRATERA + Vector3(0, 0.3, -4)
	mundo.add_child(ig)
	var montes := []
	for i in range(5):
		var a := TAU * i / 5.0
		var m := MontePoeira.new()
		m.chefe = ig
		m.position = CRATERA + Vector3(cos(a) * 10.0, 0, sin(a) * 10.0)
		mundo.add_child(m)
		montes.append(m)
	await falar([
		L("Ignatius Atchim", "Quem... (fungada) ...quem ousa entrar na minha cratera? Eu sou Ignatius, o Terrível, o Ardente, o— ATCHIM!", "IGN_C7_004"),
		L("Dario", "Saúde.", "DAR_C7_005"),
		L("Ignatius Atchim", "OBRIGADO. QUER DIZER: QUEIMEM!", "IGN_C7_005"),
		L("", "Bata nos MONTES DE POEIRA perto do Ignatius: a poeira faz ele espirrar, a chama apaga e ele fica vulnerável."),
	])
	ig.fase_mudou.connect(func(f):
		if f == 2:
			_celestina_cura(ig))
	await lutar_chefe(ig, "Derrote o Ignatius (bata na poeira perto dele para ele espirrar)")
	for m in montes:
		if is_instance_valid(m):
			m.queue_free()
	await falar([
		L("Ignatius Atchim", "Chega... me rendo... e ainda tô gripado...", "IGN_C7_006"),
		L("Celestina", "A cura completa do resfriado sai por vinte moedas. A primeira dose você já pagou.", "CEL_C7_002"),
		L("Ignatius Atchim", "Fechado! (paga) ...Uau. Respiro! RESPIRO!", "IGN_C7_007"),
		L("", "A chama do Ignatius volta a arder. A lava amolece. O vulcão ruge, quentinho."),
	])
	Jogo.ganhar_moedas(20)
	ig.queue_free()

func _celestina_cura(ig: Node3D) -> void:
	await falar([
		L("Celestina", "Ei, demônio! Remédio pra gripe: cinco moedas a dose. Quer?", "CEL_C7_003"),
		L("Ignatius Atchim", "Você... você vende remédio NO MEIO DA LUTA?", "IGN_C7_008"),
		L("Celestina", "Negócio é negócio.", "CEL_C7_004"),
		L("Ignatius Atchim", "...Quero. (paga e toma) Ahh, melhorou! Agora eu queimo MAIS!", "IGN_C7_009"),
		L("Dario", "CELESTINA! Você deixou ele mais forte!", "DAR_C7_006"),
		L("Celestina", "Ele espirra do mesmo jeito com poeira. E agora o grupo tem mais cinco moedas.", "CEL_C7_005"),
	])
	Jogo.ganhar_moedas(5)
	if is_instance_valid(ig):
		ig.set("dano_base", float(ig.get("dano_base")) * 1.15)

func _forjas() -> void:
	await coletar([LAVA + Vector3(0, 0, -25), LAVA + Vector3(-3, 0, 5), LAVA + Vector3(2, 0, 28)], "brasa viva", "", "", Color(1, 0.55, 0.2))
	await falar_com(mestre_forja)
	await falar([
		L("Mestra Brasa", "As três forjas acesas! Ferrovento que se cuide. Toma, uma armadura forjada no capricho.", "BRA_C7_006"),
	])
	Progresso.dar_item("armadura_gelo")
	Progresso.concluir(_id("forjas"), 120, 40)

func _salamandras() -> void:
	var s := []
	for i in range(5):
		s.append(inimigo("salamandra", LAVA + Vector3(randf_range(-4, 4), 0, -30 + i * 14)))
	await derrotar(s)
	await falar_com(cacadora)
	await falar([L("Caçadora Fuligem", "Cinco salamandras! O caminho tá livre de novo. Valeu, Herói.", "FUL_C7_002")])
	Progresso.concluir(_id("salamandras"), 110, 60)

class Ignatius extends "res://scripts/chefe.gd":
	## Demônio do fogo gripado. Ataques de fogo fortes; quando espirra, a chama apaga (janela).
	## Espirra sozinho de vez em quando, e SEMPRE quando um monte de poeira é batido perto dele.
	var _chama: MeshInstance3D
	var _t_espirro := 10.0

	func montar() -> void:
		nome = "Ignatius Atchim"
		vida_max = 800.0
		dano_base = 18.0
		chibi({"cor_roupa": Color(0.55, 0.12, 0.08), "cor_detalhe": Color(1.0, 0.6, 0.15), "cor_cabelo": Color(1.0, 0.45, 0.1), "cor_pele": Color(0.85, 0.35, 0.25), "largura": 1.25}, 1.9)
		var cone := CylinderMesh.new()
		cone.top_radius = 0.0
		cone.bottom_radius = 0.7
		cone.height = 1.8
		_chama = MeshInstance3D.new()
		_chama.mesh = cone
		_chama.material_override = Efeitos._mat_brilho(Color(1.0, 0.55, 0.15, 0.85))
		_chama.position.y = 4.4
		add_child(_chama)
		var luz := OmniLight3D.new()
		luz.light_color = Color(1, 0.5, 0.2)
		luz.light_energy = 2.0
		luz.omni_range = 10.0
		luz.position.y = 3.5
		add_child(luz)

	func espirrar() -> void:
		if vulneravel:
			return
		_t_espirro = randf_range(12.0, 16.0)
		Jogo.aviso("ATCHIM!", Color(1, 0.85, 0.5), 64, 0.8)
		_chama.visible = false
		abrir_janela(5.0, "CHAMA APAGOU!")
		await get_tree().create_timer(5.0).timeout
		if is_instance_valid(_chama):
			_chama.visible = true

	func _ia(delta: float) -> void:
		var a := alvo()
		if a == null:
			return
		_chama.scale = Vector3.ONE * (1.0 + sin(_t * 9.0) * 0.12)
		_t_espirro -= delta
		if _t_espirro <= 0.0:
			espirrar()
		if vulneravel:
			velocity.x = 0.0
			velocity.z = 0.0
			return
		var dist := global_position.distance_to(a.global_position)
		if dist > 5.0:
			andar_ate(a.global_position, 3.4, delta, 4.0)
		else:
			olhar(a.global_position, delta)
			velocity.x = 0.0
			velocity.z = 0.0
		if _cd <= 0.0:
			_cd = 2.4 - fase * 0.3
			if randf() < 0.5:
				for i in range(3 + fase):
					arremesso(a.global_position + Vector3(randf_range(-3, 3), 0, randf_range(-3, 3)), dano_base, Color(1.0, 0.5, 0.15), 1.0)
			else:
				Jogo.fala_rapida("Ignatius Atchim", "Anel de fogo!")
				area(global_position, 7.0, 1.2, dano_base * 1.3, Color(1.0, 0.4, 0.1))

	func forcar_vitoria() -> void:
		espirrar()
		await super.forcar_vitoria()

class MontePoeira extends StaticBody3D:
	## Monte de poeira de cinza: bater solta uma nuvem. Se o Ignatius estiver perto, ele espirra.
	const Efeitos = preload("res://scripts/efeitos.gd")
	const Toon = preload("res://scripts/toon.gd")
	var chefe: Node3D
	var morto := false
	var _cd := 0.0

	func _ready() -> void:
		add_to_group("atingivel")
		collision_layer = 4
		var col := CollisionShape3D.new()
		var s := CylinderShape3D.new()
		s.radius = 1.0
		s.height = 1.0
		col.shape = s
		col.position.y = 0.5
		add_child(col)
		var m := CylinderMesh.new()
		m.top_radius = 0.3
		m.bottom_radius = 1.2
		m.height = 1.0
		var mi := MeshInstance3D.new()
		mi.mesh = m
		mi.material_override = Toon.material(Color(0.62, 0.58, 0.56), 0.02)
		mi.position.y = 0.5
		add_child(mi)

	func _process(delta: float) -> void:
		_cd -= delta

	func receber_dano(_qtd: float, _c: bool = false, _e: Vector3 = Vector3.ZERO, _p: bool = false) -> void:
		if _cd > 0.0:
			return
		_cd = 1.0
		Efeitos.poeira(get_parent(), global_position, 14)
		if chefe and is_instance_valid(chefe) and chefe.global_position.distance_to(global_position) < 9.0:
			chefe.call("espirrar")
		else:
			Efeitos.numero(get_parent(), global_position + Vector3(0, 1.8, 0), "Longe demais do Ignatius!", Color(0.85, 0.8, 0.75), 40)
