extends Node
## O grupo do Dario: as três companheiras decidem tudo sozinhas.
##   Celestina: cura quem está mal, revive o Dario (cobrando) e perde a bolsa pelo caminho.
##   Lira: carrega o Cataclisma Estelar quando a luta vale a pena e lança no maior bolo de inimigos.
##        Depois fica muda (mímicas) até o dia seguinte.
##   Hilda: bate em quem estiver perto e solta o Ronco quando o grupo está apertado.
## Vale para qualquer reino: o mundo cria um Grupo e chama montar().

const Npc = preload("res://scripts/npc.gd")
const Efeitos = preload("res://scripts/efeitos.gd")

signal cataclisma_lancado(alvo: Vector3)
signal ronco_comecou

## Visual de cada companheira (mesmo do prólogo).
const VISUAL := {
	"Celestina": {"cor_pele": Color(0.99, 0.89, 0.83), "cor_cabelo": Color(0.98, 0.9, 0.62), "cor_roupa": Color(0.97, 0.96, 0.93), "cor_detalhe": Color(0.85, 0.7, 0.35), "cor_olhos": Color(0.31, 0.55, 0.78), "cabelo_longo": true, "personagem": "celestina"},
	"Lira": {"cor_pele": Color(0.99, 0.89, 0.83), "cor_cabelo": Color(0.67, 0.84, 0.84), "cor_roupa": Color(0.16, 0.24, 0.51), "cor_detalhe": Color(0.35, 0.43, 0.75), "cor_olhos": Color(0.35, 0.31, 0.78), "cabelo_longo": true, "arma": "cajado", "personagem": "lira"},
	"Hilda": {"cor_pele": Color(0.95, 0.82, 0.72), "cor_cabelo": Color(0.67, 0.27, 0.18), "cor_roupa": Color(0.43, 0.49, 0.59), "cor_detalhe": Color(0.31, 0.36, 0.45), "cor_olhos": Color(0.47, 0.31, 0.2), "largura": 1.45, "personagem": "hilda"},
}
const DISTANCIA := {"Celestina": 2.6, "Lira": 3.2, "Hilda": 3.8}
const PAPEL := {"Celestina": "curandeira", "Lira": "maga", "Hilda": "tanque"}

const MIMICAS := [
	["(Lira desenha um círculo no ar e aponta pra barriga)", "Dario", "Fome? Tontura? Você engoliu um planeta?"],
	["(Lira bate o pé, cruza os braços e aponta pro sol)", "Celestina", "Ela quer protetor solar. Três moedas."],
	["(Lira finge dormir e aponta pra Hilda)", "Hilda", "Concordo. Cochilo em grupo."],
	["(Lira abre os braços e faz BUM sem som)", "Dario", "Sim, Lira. Todo mundo viu a explosão."],
	["(Lira imita um passarinho e depois um sapo)", "Celestina", "Ela está... com saudade da natureza? Cobrando consulta."],
	["(Lira conta nos dedos: um, dois, três... e desiste)", "Hilda", "Três horas de sono. Eu também acho pouco."],
]

var celestina: Npc = null
var lira: Npc = null
var hilda: Npc = null
var jogador: Node3D = null

# Cataclisma: bloqueada / pronta / carregando / aguardando / usada
var magia_estado := "bloqueada"
var magia_t := 0.0
var tempo_carga := 15.0
var tempo_carga_base := 15.0
var alvo_forcado = null            # Vector3 do tutorial; null = a Lira escolhe
var _circulo: MeshInstance3D = null
var _aviso_chao: MeshInstance3D = null
var _falou_meio := false
var _t_mimica := 30.0
var ronco_cd := 0.0
var ronco_duracao := 8.0
var _ronco_usado := false
var _t_bolsa := 150.0
var revivendo := false
var autonomo := true                # cenas podem desligar as decisões por um tempo
var guardar_cataclisma := false     # a Lira guarda a magia (luta final)

func _ready() -> void:
	Jogo.grupo_no = self

## Cria as companheiras que já entraram no grupo (Jogo.membros) ao lado do jogador.
func montar(mundo: Node3D, j: Node3D) -> void:
	jogador = j
	if not j.is_connected("caiu", _dario_caiu):
		j.connect("caiu", _dario_caiu)
	var i := 0
	for nome in Jogo.membros:
		var n := criar(mundo, nome, j.global_position + Vector3(1.5 + i, 0, 2.0 + i * 0.8))
		n.entrar_no_grupo(j, DISTANCIA[nome])
		i += 1
	if Jogo.cataclisma_usado:
		magia_estado = "usada"
	elif lira:
		magia_estado = "pronta"

## Cria uma companheira (ainda fora do grupo) e devolve o Npc.
func criar(mundo: Node3D, nome: String, pos: Vector3) -> Npc:
	var n := Npc.new()
	n.nome = nome
	n.cfg = VISUAL[nome]
	n.position = pos
	n.conversavel = false
	mundo.add_child(n)
	registrar(nome, n)
	return n

## Liga um Npc já existente ao grupo (cenas do prólogo criam as companheiras do jeito delas).
func registrar(nome: String, n: Npc) -> void:
	n.papel = PAPEL[nome]
	match nome:
		"Celestina":
			celestina = n
		"Lira":
			lira = n
			if magia_estado == "bloqueada":
				magia_estado = "usada" if Jogo.cataclisma_usado else "pronta"
		"Hilda":
			hilda = n
			n.vida_max = 260.0
			n.vida = 260.0
			Jogo.tanque = n
			Jogo.vida("Hilda", n.vida, n.vida_max, Color(0.95, 0.6, 0.4))
	if not nome in Jogo.membros:
		Jogo.membros.append(nome)

func _process(delta: float) -> void:
	ronco_cd -= delta
	if jogador == null and Jogo.jogador:
		jogador = Jogo.jogador
	_lira(delta)
	_hilda()
	_bolsa(delta)
	_mostrar()

# ------------------------------------------------------------------ Lira
func _inimigos() -> Array:
	var r := []
	for e in get_tree().get_nodes_in_group("inimigo"):
		if e is Node3D and not bool(e.get("morto")):
			r.append(e)
	return r

## Centro do maior bolo de inimigos e quanto ele vale (chefe conta como 4).
func _melhor_alvo() -> Array:
	var melhor := Vector3.ZERO
	var nota := 0.0
	var lista := _inimigos()
	for a in lista:
		var soma := Vector3.ZERO
		var qtd := 0
		var n := 0.0
		for b in lista:
			if (a as Node3D).global_position.distance_to((b as Node3D).global_position) < 7.0:
				soma += (b as Node3D).global_position
				qtd += 1
				n += 4.0 if (b as Node3D).is_in_group("chefe") else 1.0
		if n > nota:
			nota = n
			melhor = soma / float(qtd)
	return [melhor, nota]

func _lira(delta: float) -> void:
	if lira == null or not is_instance_valid(lira):
		return
	match magia_estado:
		"pronta":
			if not autonomo or guardar_cataclisma or not Jogo.combate or not Jogo.pode_controlar():
				return
			var m := _melhor_alvo()
			# vale a pena: 3 ou mais inimigos juntos, ou um chefe já cansado
			var chefe_fraco := false
			for e in _inimigos():
				if (e as Node3D).is_in_group("chefe") and float(e.get("vida")) < float(e.get("vida_max")) * 0.5:
					chefe_fraco = true
			if float(m[1]) >= 3.0 or chefe_fraco:
				carregar()
		"carregando":
			magia_t += delta
			if _circulo:
				_circulo.rotation.y += delta * 2.0
				_circulo.scale = Vector3.ONE * (1.0 + 0.25 * magia_t / tempo_carga)
			if not _falou_meio and magia_t > tempo_carga * 0.5:
				_falou_meio = true
				Jogo.fala_rapida("Lira", "Ainda não tá pronta! Para de olhar pra mim!", "LIR_P_006")
			if not Jogo.combate and alvo_forcado == null:
				# a luta acabou antes: guarda a magia pra depois
				_cancelar()
				Jogo.fala_rapida("Lira", "Acabou?! Eu tava QUASE! ...Tá, guardo pra próxima.")
				return
			if magia_t >= tempo_carga:
				magia_estado = "aguardando"
				magia_t = 0.0
				Jogo.fala_rapida("Lira", "Pronta! Saiam da frente!", "LIR_P_007")
				_marcar_chao()
		"aguardando":
			magia_t += delta
			if _aviso_chao:
				_aviso_chao.global_position = _alvo_atual() + Vector3(0, 0.08, 0)
				_aviso_chao.rotation.y += delta * 4.0
			if magia_t >= 1.3:
				lancar()
		"usada":
			_t_mimica -= delta
			if _t_mimica <= 0.0 and not Jogo.combate and Jogo.pode_controlar():
				_t_mimica = randf_range(45.0, 80.0)
				var mm: Array = MIMICAS[randi() % MIMICAS.size()]
				Jogo.toast(mm[0], Color(0.75, 0.72, 1.0))
				Jogo.fala_rapida(mm[1], mm[2])

func carregar() -> void:
	if lira == null or magia_estado != "pronta":
		return
	magia_estado = "carregando"
	magia_t = 0.0
	if alvo_forcado == null:
		tempo_carga = tempo_carga_base * (0.7 if Progresso.tem("Lira", "carga_veloz") else 1.0)
	_falou_meio = false
	lira.parado = true
	_circulo = Efeitos.circulo_magico(lira)
	Jogo.fala_rapida("Lira", "Ó forças primordiais, rasguem o céu e ouçam o meu chamado!", "LIR_P_005")

func _cancelar() -> void:
	magia_estado = "pronta"
	lira.parado = false
	if _circulo:
		_circulo.queue_free()
		_circulo = null

func _alvo_atual() -> Vector3:
	if alvo_forcado != null:
		return alvo_forcado
	var m := _melhor_alvo()
	if float(m[1]) > 0.0:
		return m[0]
	return jogador.global_position + (jogador.call("frente") as Vector3) * 12.0

## Círculo vermelho no chão avisando onde vai cair.
func _marcar_chao() -> void:
	var t := TorusMesh.new()
	t.inner_radius = 6.2
	t.outer_radius = 7.0
	t.rings = 48
	_aviso_chao = MeshInstance3D.new()
	_aviso_chao.mesh = t
	var m := Efeitos._mat_brilho(Color(1.0, 0.35, 0.3, 0.75))
	_aviso_chao.material_override = m
	_aviso_chao.scale = Vector3(1, 0.05, 1)
	get_parent().add_child(_aviso_chao)
	_aviso_chao.global_position = _alvo_atual()

func lancar() -> void:
	var alvo := _alvo_atual()
	magia_estado = "usada"
	Jogo.cataclisma_usado = true
	_t_mimica = 25.0
	Jogo.aviso("CATACLISMA ESTELAR!", Color(1, 0.94, 0.6), 76, 1.4)
	Dialogo.tocar_rapida("LIR_P_008")
	if _circulo:
		_circulo.queue_free()
		_circulo = null
	if _aviso_chao:
		_aviso_chao.queue_free()
		_aviso_chao = null
	lira.parado = false
	Jogo.piscar(Color(1, 1, 0.95), 0.6)
	if jogador:
		jogador.call("tremer", 1.0)
	var raio := 20.0 if Progresso.tem("Lira", "cataclisma_maior") else 15.0
	Efeitos.explosao(get_parent(), alvo, 22.0 if alvo_forcado != null else raio - 1.0)
	for e in _inimigos():
		var e3 := e as Node3D
		if e3.global_position.distance_to(alvo) < raio:
			var dano := 300.0 if e3.is_in_group("chefe") else 999.0
			e3.call("receber_dano", dano, true)
	alvo_forcado = null
	cataclisma_lancado.emit(alvo)

## Um novo dia (descansar na pousada / acampamento): a Lira recupera a voz e a magia.
func novo_dia() -> void:
	Jogo.cataclisma_usado = false
	if lira:
		magia_estado = "pronta"
		Jogo.fala_rapida("Lira", "Bom dia! Voltei a falar! Ninguém entendeu NADA ontem, né?")

# ------------------------------------------------------------------ Hilda
func _hilda() -> void:
	if hilda == null or not is_instance_valid(hilda) or hilda.roncando > 0.0:
		return
	if not autonomo or not Jogo.combate or ronco_cd > 0.0 or not Jogo.pode_controlar() or jogador == null:
		return
	var perto := 0
	var em_cima_do_dario := false
	for e in _inimigos():
		var e3 := e as Node3D
		if e3.global_position.distance_to(hilda.global_position) < 12.0:
			perto += 1
		if e3.global_position.distance_to(jogador.global_position) < 5.0:
			em_cima_do_dario = true
	var dario_mal := float(jogador.get("vida")) < float(jogador.get("vida_max")) * 0.4
	if perto >= 3 or (dario_mal and em_cima_do_dario):
		roncar()

func roncar() -> void:
	ronco_cd = 11.0 if Progresso.tem("Hilda", "sono_leve") else 16.0
	hilda.roncar(ronco_duracao + (3.0 if Progresso.tem("Hilda", "ronco_profundo") else 0.0))
	Dialogo.tocar_rapida("HIL_P_005")
	ronco_comecou.emit()
	if not _ronco_usado:
		_ronco_usado = true
		Jogo.fala_rapida("Hilda", "Deixa comigo... zzz...")
		await get_tree().create_timer(1.6).timeout
		Jogo.fala_rapida("Dario", "Ela dormiu... e os inimigos foram todos pra cima dela?!", "DAR_P_035")
		await get_tree().create_timer(2.0).timeout
		Jogo.fala_rapida("Hilda", "Mais cinco minutinhos, mãe...", "HIL_P_006")
	else:
		var frases := ["Zzz... podem bater... zzz...", "Hmm... isso, mais forte... zzz", "Zzz... só um cochilinho tático..."]
		Jogo.fala_rapida("Hilda", frases[randi() % frases.size()])

# ------------------------------------------------------------------ Celestina
func _dario_caiu() -> void:
	if revivendo:
		return
	revivendo = true
	await get_tree().create_timer(1.0).timeout
	if celestina and is_instance_valid(celestina):
		# corre até o Dario e reza
		celestina.parado = true
		var tw := create_tween()
		tw.tween_property(celestina, "global_position", jogador.global_position + Vector3(1.0, 0, 0.6), 0.6)
		await tw.finished
		celestina.olhar_para(jogador.global_position)
		celestina.modelo.magia()
		Efeitos.cura(get_parent(), jogador.global_position)
		await get_tree().create_timer(0.8).timeout
		var preco := 10 + Jogo.nivel * 2
		if Progresso.tem("Celestina", "ressurreicao_expressa"):
			preco = int(preco / 2.0)
		Jogo.fala_rapida("Celestina", "Ressurreição com desconto de colega: %d moedas." % preco)
		Jogo.ganhar_moedas(-mini(preco, Jogo.moedas))
		celestina.parado = false
		jogador.call("reviver")
	else:
		# sem curandeira: volta ao último ponto seguro
		await Jogo.escurecer(0.6)
		jogador.call("reviver")
		var p = Jogo.ponto_seguro
		if p != null:
			jogador.call("teleportar", p, 0.0)
		await Jogo.clarear(0.6)
	revivendo = false

## De vez em quando a Celestina perde a bolsa no caminho. O Dario acha.
func _bolsa(delta: float) -> void:
	if celestina == null or not is_instance_valid(celestina) or Jogo.combate or not Jogo.pode_controlar():
		return
	_t_bolsa -= delta
	if _t_bolsa > 0.0:
		return
	_t_bolsa = randf_range(140.0, 220.0)
	var b := Area3D.new()
	b.collision_mask = 1
	b.collision_layer = 0
	var col := CollisionShape3D.new()
	var s := SphereShape3D.new()
	s.radius = 0.9
	col.shape = s
	b.add_child(col)
	var saco := SphereMesh.new()
	saco.radius = 0.16
	saco.height = 0.3
	var mi := MeshInstance3D.new()
	mi.mesh = saco
	mi.material_override = Efeitos._mat_brilho(Color(0.85, 0.65, 0.3, 1.0))
	mi.position.y = 0.2
	b.add_child(mi)
	var brilho := Label3D.new()
	brilho.text = "✦"
	brilho.font_size = 64
	brilho.pixel_size = 0.005
	brilho.modulate = Color(1, 0.9, 0.4)
	brilho.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	brilho.position.y = 0.55
	b.add_child(brilho)
	get_parent().add_child(b)
	b.global_position = celestina.global_position - Vector3(0, celestina.global_position.y, 0) + Vector3(0, jogador.global_position.y, 0)
	b.body_entered.connect(func(corpo):
		if corpo == jogador and is_instance_valid(b):
			b.queue_free()
			var n := randi_range(5, 12) + Jogo.nivel
			Jogo.fala_rapida("Dario", "Opa, uma bolsinha no chão! Que sorte!")
			Jogo.ganhar_moedas(n)
			await get_tree().create_timer(1.2).timeout
			var reacoes := ["Ei! Essa bolsa é igualzinha à minha... que eu NÃO perdi.", "Fui roubada! De novo! Alguém viu um ladrão?", "Devolve! ...Não? Então é dízimo. Fico com a metade em oração."]
			Jogo.fala_rapida("Celestina", reacoes[randi() % reacoes.size()]))

# ------------------------------------------------------------------ painel
func _mostrar() -> void:
	var partes := []
	if lira and is_instance_valid(lira):
		match magia_estado:
			"pronta": partes.append("Lira: Cataclisma pronto")
			"carregando": partes.append("Lira: carregando... %ds" % int(ceil(tempo_carga - magia_t)))
			"aguardando": partes.append("Lira: LANÇANDO!")
			"usada": partes.append("Lira: muda até amanhã")
	if hilda and is_instance_valid(hilda):
		if hilda.roncando > 0.0:
			partes.append("Hilda: RONCANDO (%ds)" % int(ceil(hilda.roncando)))
		elif ronco_cd > 0.0:
			partes.append("Hilda: acordando (%ds)" % int(ceil(ronco_cd)))
		else:
			partes.append("Hilda: ronco pronto")
	Jogo.habilidades("     ".join(partes))
