extends Node
## Base dos capítulos. Cada capítulo (scripts/capitulos/<reino>.gd) estende isto e define:
##   config()  -> céu, chão, vegetação, vila, entrada (lido pela cena de reino)
##   montar()  -> lugares especiais (ponte, forja, navio...) e moradores
##   historia() -> as missões principais, em ordem (com await)
## Os ajudantes abaixo (ir_ate, derrotar, coletar, falar_com...) também funcionam no teste automático:
## quando "testando", eles se resolvem sozinhos para o teste correr o capítulo do começo ao fim.

const Npc = preload("res://scripts/npc.gd")
const Inimigo = preload("res://scripts/inimigo.gd")
const Efeitos = preload("res://scripts/efeitos.gd")
const C = preload("res://scripts/construtor.gd")
const Modelos = preload("res://scripts/modelos.gd")
const Toon = preload("res://scripts/toon.gd")

signal _coletou

var mundo: Node3D
var jogador: Node3D
var grupo: Node
var cap := 0
var testando := false
var _marcador: Node3D = null
var _livres: Array = []

# ------------------------------------------------------------------ para sobrescrever
func config() -> Dictionary:
	return {}

func montar() -> void:
	pass

func historia() -> void:
	pass

## Já terminou este capítulo antes? (voltou para passear): só monta moradores e lojas.
func pos_capitulo() -> void:
	pass

# ------------------------------------------------------------------ começo
func preparar(j: Node3D, g: Node) -> void:
	jogador = j
	grupo = g
	cap = Progresso.capitulo_atual() if cap == 0 else cap
	testando = Progresso.flags.has("teste_cap")

func areas_livres() -> Array:
	return _livres

## Marca uma área para a decoração não colocar árvore/pedra em cima.
func livre(pos: Vector3, raio: float) -> void:
	_livres.append([pos, raio])

func iniciar() -> void:
	if Progresso.cap_feito(cap) and not testando:
		pos_capitulo()
		Jogo.objetivo("Capítulo concluído. Abra o mapa (Esc → Mapa) para viajar.")
		return
	if testando:
		print("TESTE CAP %d: início em %s" % [cap, Progresso.reino])
	await historia()
	if testando:
		await _testar_secundarias()
		print("TESTE CAP %d: FIM, nível %d, moedas %d" % [cap, Progresso.nivel, Jogo.moedas])
		get_tree().quit()

func nivel_inimigo() -> int:
	return maxi(1, cap)

# ------------------------------------------------------------------ fala
static func L(quem: String, texto: String, id: String = "") -> Dictionary:
	return {"quem": quem, "texto": texto, "id": id}

## Diálogo que para o jogo (cena).
func falar(linhas: Array) -> void:
	Jogo.bloqueado = true
	await Dialogo.falar(linhas)
	Jogo.bloqueado = false

## Fala rápida no canto, sem parar.
func fala(quem: String, texto: String) -> void:
	Jogo.fala_rapida(quem, texto)

func titulo_capitulo() -> void:
	Jogo.bloqueado = true
	Jogo.aviso("CAPÍTULO %d" % cap, Color(1, 0.86, 0.45), 72, 1.4)
	await espera(2.0)
	Jogo.aviso(Progresso.TITULOS.get(cap, ""), Color(1, 1, 1), 44, 1.6)
	await espera(1.8)
	Jogo.bloqueado = false

func espera(seg: float) -> void:
	await get_tree().create_timer(seg if not testando else minf(seg, 0.1)).timeout

# ------------------------------------------------------------------ gente
## Visual rápido para moradores: cor da roupa, do cabelo e extras.
static func visual(roupa: Color, cabelo: Color = Color(0.3, 0.2, 0.15), extras: Dictionary = {}) -> Dictionary:
	var v := {"cor_roupa": roupa, "cor_cabelo": cabelo, "cor_detalhe": roupa.darkened(0.3)}
	v.merge(extras, true)
	return v

func npc(nome: String, cfg: Dictionary, pos: Vector3, yaw: float = 0.0, falas: Array = []) -> Npc:
	var n := Npc.new()
	n.nome = nome
	n.cfg = cfg
	n.position = Jogo.no_chao(pos)
	n.virado = yaw
	n.falas = falas
	mundo.add_child(n)
	livre(pos, 2.0)
	return n

## Espera o jogador falar com o npc (com marcador em cima dele).
func falar_com(n: Npc, objetivo_txt: String = "") -> void:
	if objetivo_txt != "":
		Jogo.objetivo(objetivo_txt)
	marcar(n.global_position)
	var sinal := [false]
	var antiga: Callable = n.acao
	n.conversavel = true
	if not n.is_in_group("interagivel"):
		n.add_to_group("interagivel")
	n.acao = func(): sinal[0] = true
	if testando:
		sinal[0] = true
	while not sinal[0]:
		await get_tree().create_timer(0.1).timeout
	n.acao = antiga
	desmarcar()

## Lojinha: mercador que abre o menu de compra.
func mercador(nome: String, cfg: Dictionary, pos: Vector3, yaw: float, itens: Array, fala_inicial: String = "") -> Npc:
	var dentro = Jogo.interiores.reservar(pos, "loja") if Jogo.interiores and is_instance_valid(Jogo.interiores) else null
	var n := npc(nome, cfg, dentro if dentro != null else pos, 0.0 if dentro != null else yaw)
	if dentro == null:
		n.set_meta("icone", "$")
	n.acao = func():
		if fala_inicial != "":
			await Dialogo.falar([L(nome, fala_inicial)])
		Menu.abrir_loja(nome, itens)
	return n

## Pousada / fogueira: descansar passa o dia (a Lira recupera a magia) e salva.
func pousada(nome: String, cfg: Dictionary, pos: Vector3, yaw: float, preco: int = 10) -> Npc:
	var dentro = Jogo.interiores.reservar(pos, "pousada") if Jogo.interiores and is_instance_valid(Jogo.interiores) else null
	var n := npc(nome, cfg, dentro if dentro != null else pos, 0.0 if dentro != null else yaw)
	if dentro == null:
		n.set_meta("icone", "Z")
	n.acao = func():
		var r: int = await Menu.escolha("Descansar até amanhã por %d moedas?" % preco, ["Descansar", "Agora não"])
		if r == 0:
			if Jogo.moedas < preco:
				await Dialogo.falar([L(nome, "Sem moedas, sem cama. Regra da casa.")])
				return
			Jogo.ganhar_moedas(-preco)
			await dormir()
	return n

func dormir() -> void:
	Jogo.bloqueado = true
	await Jogo.escurecer(0.6)
	Progresso.descansar()
	Jogo.aviso("Dia %d" % Progresso.dia, Color(1, 0.95, 0.8), 52, 1.2)
	await espera(1.0)
	await Jogo.clarear(0.6)
	Jogo.bloqueado = false

## Placa de viagem: abre o mapa.
func placa_viagem(pos: Vector3, yaw: float = 0.0) -> void:
	C.cilindro(mundo, 0.1, 0.1, 2.2, pos + Vector3(0, 1.1, 0), Color(0.5, 0.35, 0.22), 0.02)
	C.placa(mundo, "VIAGEM", pos + Vector3(0, 2.0, 0.07).rotated(Vector3.UP, yaw), yaw, 40)
	var n := Npc.new()
	n.nome = "Placa"
	n.cfg = {}
	n.position = pos
	mundo.add_child(n)
	n.modelo.visible = false
	n.set("texto_override", "[E] Abrir o mapa de viagem")
	n.acao = func(): Menu.abrir(4)

# ------------------------------------------------------------------ objetivos
## Coluna de luz no destino da missão.
func marcar(pos: Vector3) -> void:
	desmarcar()
	Jogo.objetivo_pos = Vector3(pos.x, 0.0, pos.z)
	# anel dourado pulsando no chão (a bússola e o minimapa mostram a direção)
	_marcador = Node3D.new()
	mundo.add_child(_marcador)
	_marcador.global_position = Vector3(pos.x, 0.06 + Jogo.altura(pos.x, pos.z), pos.z)
	var t := TorusMesh.new()
	t.inner_radius = 1.6
	t.outer_radius = 1.9
	t.rings = 40
	var mi := MeshInstance3D.new()
	mi.mesh = t
	var m := Efeitos._mat_brilho(Color(1.0, 0.85, 0.35, 0.7))
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	mi.material_override = m
	mi.scale = Vector3(1, 0.05, 1)
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_marcador.add_child(mi)
	var tw := mi.create_tween().set_loops()
	tw.tween_property(mi, "scale", Vector3(1.25, 0.05, 1.25), 0.8).set_trans(Tween.TRANS_SINE)
	tw.tween_property(mi, "scale", Vector3(1, 0.05, 1), 0.8).set_trans(Tween.TRANS_SINE)

func desmarcar() -> void:
	Jogo.objetivo_pos = null
	if _marcador and is_instance_valid(_marcador):
		_marcador.queue_free()
	_marcador = null

## Espera o jogador chegar perto de pos.
func ir_ate(pos: Vector3, objetivo_txt: String = "", raio: float = 4.0) -> void:
	if objetivo_txt != "":
		Jogo.objetivo(objetivo_txt)
	marcar(pos)
	if testando:
		jogador.call("teleportar", pos + Vector3(0, 0.3, 0), 0.0)
		await get_tree().create_timer(0.1).timeout
	while jogador.global_position.distance_to(pos) > raio:
		await get_tree().create_timer(0.15).timeout
	desmarcar()

# ------------------------------------------------------------------ luta
func inimigo(tipo: String, pos: Vector3, nv: int = -1) -> Node3D:
	pos = Jogo.no_chao(pos)
	var e := Inimigo.new()
	e.tipo = tipo
	e.nivel = nv if nv > 0 else nivel_inimigo()
	e.position = pos + Vector3(0, 0.4, 0)
	mundo.add_child(e)
	return e

## Um bando em volta de um ponto.
func bando(tipos: Array, n: int, centro: Vector3, raio: float = 6.0) -> Array:
	var lista := []
	for i in range(n):
		var a := TAU * i / float(n) + randf_range(-0.3, 0.3)
		lista.append(inimigo(tipos[i % tipos.size()], centro + Vector3(cos(a), 0, sin(a)) * randf_range(raio * 0.5, raio)))
	return lista

## Luta até todos caírem.
func derrotar(lista: Array, objetivo_txt: String = "") -> void:
	if objetivo_txt != "":
		Jogo.objetivo(objetivo_txt)
	Jogo.combate = true
	if testando:
		await get_tree().create_timer(0.4).timeout
		for e in lista:
			if is_instance_valid(e) and not bool(e.get("morto")):
				e.call("receber_dano", 99999.0, false)
	while true:
		var vivos := 0
		for e in lista:
			if is_instance_valid(e) and not bool(e.get("morto")):
				vivos += 1
		if vivos == 0:
			break
		await get_tree().create_timer(0.3).timeout
	Jogo.combate = false

## Luta de chefe: espera ele cair.
const APELIDOS := {
	"Sir Protocolo": "O Cavaleiro Burocrata",
	"Mestre Bordão": "O Mago que Não Sabe Magia",
	"Almirante Maresia": "O Almirante que Enjoa no Mar",
	"Ouraxes": "O Dragão Alérgico a Ouro",
	"Mirabel": "A Ilusionista que se Perde nas Próprias Cópias",
	"Gorgo": "O Gigante com Medo de Altura",
	"Ignatius Atchim": "O Demônio do Fogo Resfriado",
	"Madame Ponteira": "A Bruxa do Tempo Sempre Atrasada",
	"Condessa Valéria": "A Vampira que Desmaia com Sangue",
	"Mortimer": "O Necromante com Mortos em Greve",
	"Rei Demônio": "Senhor do Castelo do Crepúsculo",
}

## Cena de entrada do chefe: faixas de cinema, câmera girando devagar em volta dele e o cartão com o nome.
func apresentar_chefe(ch: Node3D) -> void:
	var nome := String(ch.get("nome")).trim_suffix("?")
	if not APELIDOS.has(nome) or testando:
		return
	Jogo.bloqueado = true
	Jogo.cinema(true)
	var cam := Camera3D.new()
	cam.fov = 48.0
	mundo.add_child(cam)
	var alvo := ch.global_position + Vector3(0, 1.6 * maxf(ch.scale.y, 1.0), 0)
	var frente := -ch.global_transform.basis.z
	if jogador:
		var para_dario := jogador.global_position - ch.global_position
		para_dario.y = 0.0
		if para_dario.length() > 0.5:
			frente = para_dario.normalized()
	var dist := 5.5 * maxf(ch.scale.y, 1.0)
	var ang0 := atan2(frente.x, frente.z) - 0.55
	var mover := func(t: float):
		var a := ang0 + t * 0.75
		var d := dist * (1.0 - 0.25 * t)
		cam.global_position = alvo + Vector3(sin(a) * d, -0.7 + 0.9 * t, cos(a) * d)
		cam.look_at(alvo, Vector3.UP)
	mover.call(0.0)
	cam.current = true
	Som.efeito("rugido", 0.0, 0.0)
	var m = ch.get("modelo")
	if m and m.has_method("magia"):
		m.call("magia")
	var cima := "GENERAL DO REI DEMÔNIO" if nome != "Rei Demônio" else "O INIMIGO DO REINO"
	Jogo.cartao_chefe(String(ch.get("nome")), APELIDOS[nome], cima)
	var tw := create_tween()
	tw.tween_method(mover, 0.0, 1.0, 3.4).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	await tw.finished
	await Jogo.escurecer(0.2)
	cam.current = false
	if jogador and jogador.get("camera"):
		(jogador.get("camera") as Camera3D).current = true
	cam.queue_free()
	Jogo.cinema(false, 0.3)
	await Jogo.clarear(0.25)
	Jogo.bloqueado = false

func lutar_chefe(ch: Node3D, objetivo_txt: String) -> void:
	await apresentar_chefe(ch)
	Jogo.objetivo(objetivo_txt)
	Jogo.combate = true
	if jogador.get("alvo_travado") == null:
		jogador.set("alvo_travado", ch)
	if testando:
		await get_tree().create_timer(1.5).timeout
		await ch.call("forcar_vitoria")
	while not bool(ch.get("morto")):
		await get_tree().create_timer(0.3).timeout
	Jogo.combate = false
	Jogo.barra("", -1.0)
	await get_tree().create_timer(1.5).timeout
	Jogo.remover_vida(String(ch.get("nome")))

# ------------------------------------------------------------------ coletar
## Coisas brilhando no chão para pegar. Devolve quando pegou todas.
func coletar(posicoes: Array, rotulo: String, objetivo_txt: String = "", item: String = "", cor: Color = Color(1, 0.9, 0.4)) -> void:
	var faltam := [posicoes.size()]
	for p in posicoes:
		_coletavel(p, rotulo, item, cor, faltam, posicoes.size(), objetivo_txt)
	if objetivo_txt != "":
		Jogo.objetivo("%s (0/%d)" % [objetivo_txt, posicoes.size()])
	if testando:
		for p in posicoes:
			jogador.call("teleportar", p + Vector3(0, 0.3, 0), 0.0)
			await get_tree().create_timer(0.15).timeout
	while faltam[0] > 0:
		await get_tree().create_timer(0.2).timeout

func _coletavel(pos: Vector3, rotulo: String, item: String, cor: Color, faltam: Array, total: int, objetivo_txt: String) -> void:
	var a := Area3D.new()
	a.collision_mask = 1
	var col := CollisionShape3D.new()
	var s := SphereShape3D.new()
	s.radius = 1.2
	col.shape = s
	a.add_child(col)
	a.add_child(Efeitos.coletavel(rotulo, cor))
	mundo.add_child(a)
	a.global_position = Jogo.no_chao(pos)
	a.body_entered.connect(func(corpo):
		if corpo == jogador and is_instance_valid(a):
			a.queue_free()
			faltam[0] -= 1
			if item != "":
				Progresso.dar_item(item)
			else:
				Jogo.toast("Pegou: " + rotulo, Color(1, 0.95, 0.7))
			if objetivo_txt != "":
				Jogo.objetivo("%s (%d/%d)" % [objetivo_txt, total - faltam[0], total]))

# ------------------------------------------------------------------ minijogos
## Minijogo de tempo (pesca, dança, valsa): aparece "AGORA!" e o jogador aperta [E] a tempo.
## Precisa acertar "precisa" de "rodadas". Devolve se ganhou.
func minigame_tempo(titulo: String, rodadas: int, precisa: int, janela: float = 0.7) -> bool:
	Jogo.bloqueado = true
	Jogo.aviso(titulo, Color(1, 0.9, 0.5), 52, 1.2)
	var acertos := 0
	for i in range(rodadas):
		Jogo.prompt("Prepare-se... (%d/%d)" % [acertos, precisa])
		await espera(randf_range(1.0, 2.4))
		Jogo.prompt("AGORA! Aperte [E] / A")
		var t := 0.0
		var ok := testando
		var antes := Input.is_action_pressed("interagir")
		while t < janela and not ok:
			await get_tree().process_frame
			t += get_process_delta_time()
			var agora := Input.is_action_pressed("interagir")
			if agora and not antes:
				ok = true
			antes = agora
		if ok:
			acertos += 1
			Jogo.toast("Acertou! (%d/%d)" % [acertos, precisa], Color(0.7, 1, 0.7))
		else:
			Jogo.toast("Errou o tempo!", Color(1, 0.6, 0.5))
		if acertos >= precisa:
			break
	Jogo.prompt("")
	Jogo.bloqueado = false
	return acertos >= precisa

## Corrida: passar por todos os pontos antes do tempo acabar. Devolve se conseguiu.
func corrida(pontos: Array, tempo: float, titulo: String) -> bool:
	Jogo.aviso(titulo, Color(1, 0.9, 0.5), 52, 1.0)
	var inicio := Time.get_ticks_msec()
	for i in pontos.size():
		marcar(pontos[i])
		if testando:
			jogador.call("teleportar", pontos[i] + Vector3(0, 0.3, 0), 0.0)
		while jogador.global_position.distance_to(pontos[i]) > 4.0:
			var resta := tempo - (Time.get_ticks_msec() - inicio) / 1000.0
			Jogo.objetivo("%s — ponto %d/%d — %ds" % [titulo, i + 1, pontos.size(), int(ceil(resta))])
			if resta <= 0.0:
				desmarcar()
				Jogo.aviso("Tempo esgotado!", Color(1, 0.5, 0.4), 48, 1.2)
				return false
			await get_tree().create_timer(0.1).timeout
	desmarcar()
	return true

## Escolta: o "alvo" (carrinho, caravana, fugitivo) anda pelo caminho só quando o Dario está perto.
func escolta(alvo: Node3D, caminho: Array, vel: float = 3.0, perto: float = 9.0) -> void:
	for p in caminho:
		while Vector2(alvo.global_position.x - p.x, alvo.global_position.z - p.z).length() > 0.6:
			var d: Vector3 = p - alvo.global_position
			d.y = 0.0
			var passo := vel * 0.05 * (6.0 if testando else 1.0)
			if testando or jogador.global_position.distance_to(alvo.global_position) < perto:
				alvo.global_position += d.normalized() * minf(passo, d.length())
				if not (alvo is CharacterBody3D):
					alvo.global_position.y = Jogo.altura(alvo.global_position.x, alvo.global_position.z)
				if d.length() > 0.1:
					alvo.rotation.y = atan2(-d.x, -d.z)
			await get_tree().create_timer(0.05).timeout

## Algo simples para escoltar (carrinho, carroça, camelo): caixas coloridas.
func veiculo(pos: Vector3, cor: Color, tam: Vector3 = Vector3(1.6, 1.0, 2.4)) -> Node3D:
	var n := Node3D.new()
	mundo.add_child(n)
	n.global_position = Jogo.no_chao(pos)
	C.visual(n, _caixa_mesh(tam), cor, Vector3(0, 0.6 + tam.y / 2.0, 0), 0.03)
	for x in [-1.0, 1.0]:
		for z in [-1.0, 1.0]:
			var r := CylinderMesh.new()
			r.top_radius = 0.35
			r.bottom_radius = 0.35
			r.height = 0.15
			var roda := C.visual(n, r, Color(0.35, 0.25, 0.15), Vector3(x * (tam.x / 2.0 + 0.05), 0.35, z * tam.z * 0.32), 0.02)
			roda.rotation.z = PI / 2.0
	return n

static func _caixa_mesh(tam: Vector3) -> BoxMesh:
	var b := BoxMesh.new()
	b.size = tam
	return b

# ------------------------------------------------------------------ missões secundárias
var _secundarias: Array = []

## Missão secundária de um morador: começa quando o jogador fala com ele e roda sozinha
## (tarefa é uma função com await que termina quando a missão acaba).
func secundaria(n: Npc, id: String, titulo: String, objetivo_txt: String, fala_inicio: Array, tarefa: Callable) -> void:
	_secundarias.append([n, id])
	n.acao = func():
		if Progresso.feita(_id(id)):
			await Dialogo.falar([L(n.nome, "Obrigado de novo, Herói!")])
			return
		if Progresso.ativa(_id(id)):
			await Dialogo.falar([L(n.nome, "E aí? " + objetivo_txt)])
			return
		await Dialogo.falar(fala_inicio)
		Progresso.missao(_id(id), titulo, objetivo_txt, false)
		await tarefa.call()

## No teste: roda todas as secundárias do capítulo.
func _testar_secundarias() -> void:
	for par in _secundarias:
		var n: Npc = par[0]
		print("TESTE CAP %d: secundária %s" % [cap, par[1]])
		await n.acao.call()
		print("TESTE CAP %d: secundária %s feita: %s" % [cap, par[1], Progresso.feita(_id(par[1]))])

# ------------------------------------------------------------------ fim
func fim_capitulo(proximo: String = "") -> void:
	Progresso.concluir(_id("principal"), 150 + cap * 30, 40 + cap * 15)
	Progresso.concluir_capitulo(cap)
	Jogo.aviso("FIM DO CAPÍTULO %d" % cap, Color(1, 0.86, 0.45), 72, 3.0)
	await espera(3.5)
	if proximo != "":
		Jogo.objetivo(proximo)
	else:
		Jogo.objetivo("Abra o mapa (Esc → Mapa) e escolha o próximo reino.")

func _id(sufixo: String) -> String:
	return "cap%d_%s" % [cap, sufixo]

## Missão principal do capítulo (uma só, com o objetivo atualizado a cada passo).
func principal(objetivo_txt: String) -> void:
	if not Progresso.missoes.has(_id("principal")):
		Progresso.missao(_id("principal"), "Cap. %d — %s" % [cap, Progresso.TITULOS.get(cap, "")], objetivo_txt, true, cap)
	else:
		Progresso.objetivo(_id("principal"), objetivo_txt)
