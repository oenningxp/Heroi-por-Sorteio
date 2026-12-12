extends CanvasLayer

const UI := preload("res://scripts/tema.gd")
## Estado do jogo (etapa da história, moedas) e a interface: objetivo, moedas, avisos, tela preta.

var etapa := 0
var moedas := 0
var bloqueado := false
var jogador: Node3D = null
var ultimo_teleporte_ms := 0
var combate := false
var isca: Node3D = null      # quem os inimigos atacam (ronco da Hilda)
var tanque: Node3D = null    # a Hilda, quando está no grupo
var membros: Array = []      # companheiras no grupo ("Celestina", "Lira", "Hilda")
var cataclisma_usado := false
var grupo_no: Node = null    # o nó Grupo do mundo atual
var nivel := 1
var ponto_seguro = null      # onde o Dario volta se cair sem a Celestina

# navegação
var objetivo_pos = null      # Vector3 do objetivo atual (bússola e minimapa), ou null
var marcador_pessoal = null  # ponto marcado pelo jogador no mapa do reino
var raio_mapa := 110.0       # tamanho do reino atual (para o mapa)
var cor_chao := Color(0.42, 0.68, 0.34)
var nome_lugar := ""         # reino atual (mostrado no mapa)
var em_interior := false
var formas_mapa: Array = []  # [tipo, pos, tamanho/raio, rot, cor] desenhadas no mapa
var dispositivo := "teclado" # teclado / xbox / ps (para mostrar a tecla certa)
var hud_nav: Control = null
var interiores: Node = null
var _prompt_caixa: HBoxContainer
var _prompt_tecla: Label
var _prompt_fundo: Panel
var _prompt_pil: PanelContainer
var _gritos: VBoxContainer
var _barra_caixa: VBoxContainer
var _barra_rotulo: Label
var _barra: ProgressBar

# tempo do jogo: congelada no acerto (hitstop) e câmera lenta (esquiva perfeita)
var _congelar_ate_ms := 0
var _lenta_ate_ms := 0
var _lenta_escala := 1.0
var _escala_aplicada := 1.0

var _vidas := {}
var _vidas_caixa: VBoxContainer   # grupo (lado direito)
var _status := {}                 # nome -> Label de status (Lira carregando, Hilda roncando...)
var _feed: VBoxContainer
var _flash: ColorRect

var _objetivo: Label              # texto do objetivo (pedraluz lê .text)
var _objetivo_card: PanelContainer
var _objetivo_dist: Label
var _moedas: Label
var _moedas_card: PanelContainer
var _hp_card: Control             # vida do Dario (embaixo, no meio)
var _hp_barra: ProgressBar
var _hp_txt: Label
var _hp_nivel: Label
var _xp_barra: ProgressBar
var _chefe_card: VBoxContainer    # vida do chefe (topo)
var _chefe_nome: Label
var _chefe_barra: ProgressBar
var _chefe_atual := ""
var _prompt: Label
var _fade: ColorRect
var terreno: Node = null    # relevo do reino atual (scripts/terreno.gd)

## Altura do chão no ponto (0 onde não tem relevo).
func altura(x: float, z: float) -> float:
	if terreno and is_instance_valid(terreno):
		return terreno.call("altura", x, z)
	return 0.0

## Põe um ponto em cima do chão.
func no_chao(p: Vector3) -> Vector3:
	return Vector3(p.x, p.y + altura(p.x, p.z), p.z)

# tela de carregamento (portas, viagens)
var _carga: CanvasLayer
var _carga_raiz: Control
var _carga_nome: Label
var _carga_dica: Label
var _carga_icone: TextureRect
var _carga_ms := 0
const DICAS := [
	"Role no último instante para uma esquiva perfeita: o tempo desacelera e o próximo golpe é crítico.",
	"Segure o ataque para carregar um golpe pesado.",
	"A Lira só lança o Cataclisma quando vale a pena. Se não quiser, mande ela guardar no menu Grupo.",
	"Quando os inimigos cercam a Hilda, ela ronca. Ninguém sabe por quê.",
	"A Celestina ressuscita você. Por um preço.",
	"Estátuas de viagem ativadas levam você de um lado ao outro do reino num instante.",
	"Aperte M para abrir o mapa e marcar um ponto.",
	"Descansar numa pousada cura o grupo e recarrega a magia da Lira.",
	"Trave a mira em um inimigo com Tab ou o botão do meio do mouse.",
	"Lojas e pousadas têm uma placa pendurada ao lado da porta.",
]

func _ready() -> void:
	layer = 5
	process_mode = Node.PROCESS_MODE_ALWAYS
	get_tree().root.theme = UI.tema()
	_montar_hud()
	_montar_prompt()
	_flash = ColorRect.new()
	_flash.color = Color(1, 1, 1, 0)
	_flash.set_anchors_preset(Control.PRESET_FULL_RECT)
	_flash.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_flash)
	_fade = ColorRect.new()
	_fade.color = Color(0, 0, 0, 0)
	_fade.set_anchors_preset(Control.PRESET_FULL_RECT)
	_fade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_fade)
	_montar_carga()
	_gritos = VBoxContainer.new()
	_gritos.anchor_left = 0.5
	_gritos.anchor_right = 0.5
	_gritos.anchor_top = 0.2
	_gritos.offset_left = -400
	_gritos.offset_right = 400
	_gritos.alignment = BoxContainer.ALIGNMENT_BEGIN
	_gritos.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_gritos)
	_barra_caixa = VBoxContainer.new()
	_barra_caixa.anchor_left = 0.5
	_barra_caixa.anchor_right = 0.5
	_barra_caixa.offset_top = 128
	_barra_caixa.offset_left = -220
	_barra_caixa.offset_right = 220
	_barra_caixa.visible = false
	add_child(_barra_caixa)
	_barra_rotulo = UI.rotulo(18, UI.TINTA, true, 6)
	_barra_rotulo.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_barra_caixa.add_child(_barra_rotulo)
	_barra = _barra_fina(Vector2(440, 12), Color(1, 0.6, 0.4), true)
	_barra.max_value = 1.0
	_barra_caixa.add_child(_barra)
	var Nav = load("res://scripts/hud_nav.gd")
	hud_nav = Nav.new()
	add_child(hud_nav)
	move_child(hud_nav, 0)
	_atualizar_moedas()


# ------------------------------------------------------------------ HUD
func _montar_hud() -> void:
	# objetivo (canto superior esquerdo)
	_objetivo_card = PanelContainer.new()
	_objetivo_card.add_theme_stylebox_override("panel", _st_card())
	_objetivo_card.position = Vector2(22, 20)
	_objetivo_card.custom_minimum_size = Vector2(320, 0)
	_objetivo_card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_objetivo_card)
	var hb := HBoxContainer.new()
	hb.add_theme_constant_override("separation", 12)
	_objetivo_card.add_child(hb)
	var ic := Control.new()
	ic.custom_minimum_size = Vector2(18, 40)
	ic.draw.connect(func(): UI.desenhar_losango(ic, Vector2(9, 20), 8.0, UI.OURO))
	hb.add_child(ic)
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 0)
	hb.add_child(vb)
	var cab := HBoxContainer.new()
	vb.add_child(cab)
	var titulo := UI.rotulo(13, UI.OURO, true)
	titulo.text = "MISSÃO"
	titulo.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cab.add_child(titulo)
	_objetivo_dist = UI.rotulo(14, UI.TINTA_2)
	cab.add_child(_objetivo_dist)
	_objetivo = UI.rotulo(18, UI.TINTA)
	_objetivo.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_objetivo.custom_minimum_size = Vector2(300, 0)
	vb.add_child(_objetivo)
	_objetivo_card.visible = false
	# mensagens (abaixo do objetivo)
	_feed = VBoxContainer.new()
	_feed.position = Vector2(22, 150)
	_feed.custom_minimum_size = Vector2(420, 0)
	_feed.add_theme_constant_override("separation", 6)
	_feed.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_feed)
	# moedas (embaixo do minimapa)
	_moedas_card = PanelContainer.new()
	_moedas_card.add_theme_stylebox_override("panel", _st_pilula())
	_moedas_card.anchor_left = 1.0
	_moedas_card.anchor_right = 1.0
	_moedas_card.offset_left = -170
	_moedas_card.offset_right = -62
	_moedas_card.offset_top = 214
	_moedas_card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_moedas_card)
	var mh := HBoxContainer.new()
	mh.add_theme_constant_override("separation", 8)
	_moedas_card.add_child(mh)
	var moeda := Control.new()
	moeda.custom_minimum_size = Vector2(22, 22)
	moeda.draw.connect(func(): UI.desenhar_moeda(moeda, Vector2(11, 11), 10.0))
	mh.add_child(moeda)
	_moedas = UI.rotulo(19, Color(1, 0.9, 0.6))
	mh.add_child(_moedas)
	# grupo (lado direito)
	_vidas_caixa = VBoxContainer.new()
	_vidas_caixa.anchor_left = 1.0
	_vidas_caixa.anchor_right = 1.0
	_vidas_caixa.anchor_top = 0.38
	_vidas_caixa.offset_left = -270
	_vidas_caixa.offset_right = -22
	_vidas_caixa.add_theme_constant_override("separation", 8)
	_vidas_caixa.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_vidas_caixa)
	# vida do Dario (embaixo, no meio)
	_hp_card = VBoxContainer.new()
	_hp_card.anchor_left = 0.5
	_hp_card.anchor_right = 0.5
	_hp_card.anchor_top = 1.0
	_hp_card.anchor_bottom = 1.0
	_hp_card.offset_left = -220
	_hp_card.offset_right = 220
	_hp_card.offset_top = -74
	_hp_card.offset_bottom = -22
	_hp_card.add_theme_constant_override("separation", 3)
	_hp_card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hp_card.visible = false
	add_child(_hp_card)
	var linha := HBoxContainer.new()
	_hp_card.add_child(linha)
	_hp_nivel = UI.rotulo(15, UI.OURO, true, 5)
	_hp_nivel.text = "Dario  ·  Nv. 1"
	_hp_nivel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	linha.add_child(_hp_nivel)
	_hp_txt = UI.rotulo(15, UI.TINTA, false, 5)
	linha.add_child(_hp_txt)
	_hp_barra = _barra_fina(Vector2(440, 12), UI.VERDE)
	_hp_card.add_child(_hp_barra)
	_xp_barra = _barra_fina(Vector2(440, 4), Color(0.6, 0.72, 1.0))
	_hp_card.add_child(_xp_barra)
	# chefe (topo, abaixo da bússola)
	_chefe_card = VBoxContainer.new()
	_chefe_card.anchor_left = 0.5
	_chefe_card.anchor_right = 0.5
	_chefe_card.offset_left = -300
	_chefe_card.offset_right = 300
	_chefe_card.offset_top = 74
	_chefe_card.add_theme_constant_override("separation", 4)
	_chefe_card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_chefe_card.visible = false
	add_child(_chefe_card)
	_chefe_nome = UI.rotulo(20, Color(1, 0.88, 0.82), true, 6)
	_chefe_nome.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_chefe_card.add_child(_chefe_nome)
	_chefe_barra = _barra_fina(Vector2(600, 14), Color(0.92, 0.3, 0.35), true)
	_chefe_card.add_child(_chefe_barra)

func _st_card() -> StyleBoxFlat:
	var e := UI.painel(0.55, 10, 0.0, 12)
	e.content_margin_left = 14
	e.content_margin_right = 16
	e.shadow_size = 0
	return e

func _st_pilula() -> StyleBoxFlat:
	var e := UI.painel(0.6, 20, 0.35, 6)
	e.content_margin_left = 12
	e.content_margin_right = 14
	e.shadow_size = 0
	return e

func _barra_fina(tam: Vector2, cor: Color, moldura: bool = false) -> ProgressBar:
	var b := ProgressBar.new()
	b.custom_minimum_size = tam
	b.show_percentage = false
	b.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var fundo := StyleBoxFlat.new()
	fundo.bg_color = Color(0.04, 0.03, 0.08, 0.75)
	fundo.set_corner_radius_all(int(tam.y / 2.0))
	if moldura:
		fundo.border_color = Color(UI.OURO.r, UI.OURO.g, UI.OURO.b, 0.6)
		fundo.set_border_width_all(2)
	fundo.anti_aliasing = true
	var cheio := StyleBoxFlat.new()
	cheio.bg_color = cor
	cheio.set_corner_radius_all(int(tam.y / 2.0))
	cheio.anti_aliasing = true
	b.add_theme_stylebox_override("background", fundo)
	b.add_theme_stylebox_override("fill", cheio)
	return b

## Uma linha do grupo no lado direito: bolinha com a inicial, nome, status e (se tiver) vida.
func _linha_membro(nome: String) -> Dictionary:
	var cor: Color = Dialogo.CORES.get(nome, Color(0.8, 0.8, 0.9))
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _st_card())
	card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_vidas_caixa.add_child(card)
	var hb := HBoxContainer.new()
	hb.add_theme_constant_override("separation", 10)
	card.add_child(hb)
	var bola := Control.new()
	bola.custom_minimum_size = Vector2(34, 34)
	bola.draw.connect(func():
		bola.draw_circle(Vector2(17, 17), 17, Color(0.04, 0.03, 0.08, 0.8))
		bola.draw_circle(Vector2(17, 17), 14, cor.darkened(0.25))
		bola.draw_arc(Vector2(17, 17), 16, 0, TAU, 32, cor.lightened(0.2), 2.0, true)
		bola.draw_string(UI.fonte_titulo(), Vector2(0, 24), nome.substr(0, 1), HORIZONTAL_ALIGNMENT_CENTER, 34, 18, Color(1, 1, 1)))
	hb.add_child(bola)
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 1)
	vb.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	hb.add_child(vb)
	var n := UI.rotulo(16, cor.lightened(0.35))
	n.text = nome
	vb.add_child(n)
	var st := UI.rotulo(13, UI.TINTA_2)
	st.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	st.visible = false
	vb.add_child(st)
	var b := _barra_fina(Vector2(150, 6), cor.lightened(0.1))
	b.visible = false
	vb.add_child(b)
	var d := {"card": card, "barra": b, "status": st}
	_vidas[nome] = d
	return d

func _linha(nome: String) -> Dictionary:
	if _vidas.has(nome):
		return _vidas[nome]
	return _linha_membro(nome)

var _interior_aplicado := false
var _amb_orig := 1.0
var _exp_orig := 1.0
## Dentro de casa a luz do céu é mais fraca (senão fica tudo estourado).
func _luz_interior() -> void:
	if em_interior == _interior_aplicado:
		return
	var w := get_viewport().find_world_3d()
	if w == null or w.environment == null:
		return
	var env := w.environment
	if em_interior:
		_amb_orig = env.ambient_light_energy
		_exp_orig = env.tonemap_exposure
		env.ambient_light_energy = _amb_orig * 0.5
		env.tonemap_exposure = _exp_orig * 0.88
	else:
		env.ambient_light_energy = _amb_orig
		env.tonemap_exposure = _exp_orig
	_interior_aplicado = em_interior

func _sincronizar_grupo() -> void:
	for m in membros:
		_linha(String(m))
	for nome in _vidas.keys():
		if not nome in membros:
			(_vidas[nome]["card"] as Control).queue_free()
			_vidas.erase(nome)

func _atualizar_xp() -> void:
	if not is_instance_valid(_xp_barra):
		return
	_hp_nivel.text = "Dario  ·  Nv. %d" % Progresso.nivel
	_xp_barra.max_value = maxf(1.0, float(Progresso.xp_para(Progresso.nivel)))
	_xp_barra.value = float(Progresso.xp)

func _distancia_objetivo() -> void:
	if not _objetivo_card.visible:
		return
	if objetivo_pos != null and jogador and is_instance_valid(jogador) and jogador.is_inside_tree() and not em_interior:
		var d := Vector2(jogador.global_position.x - objetivo_pos.x, jogador.global_position.z - objetivo_pos.z).length()
		_objetivo_dist.text = ("%d m" % int(d)) if d > 4.0 else "aqui"
	else:
		_objetivo_dist.text = ""

## Botão de interação: tecla desenhada (E / A / ✕) + texto.
func _montar_prompt() -> void:
	var pil := PanelContainer.new()
	pil.add_theme_stylebox_override("panel", _st_pilula())
	pil.anchor_left = 0.5
	pil.anchor_right = 0.5
	pil.anchor_top = 0.56
	pil.anchor_bottom = 0.56
	pil.offset_left = 90
	_prompt_pil = pil
	pil.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(pil)
	_prompt_caixa = HBoxContainer.new()
	_prompt_caixa.alignment = BoxContainer.ALIGNMENT_BEGIN
	_prompt_caixa.add_theme_constant_override("separation", 10)
	_prompt_caixa.visible = false
	pil.add_child(_prompt_caixa)
	pil.visible = false
	_prompt_fundo = Panel.new()
	_prompt_fundo.custom_minimum_size = Vector2(32, 32)
	_prompt_caixa.add_child(_prompt_fundo)
	_prompt_tecla = Label.new()
	_prompt_tecla.set_anchors_preset(Control.PRESET_FULL_RECT)
	_prompt_tecla.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_prompt_tecla.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_prompt_tecla.add_theme_font_size_override("font_size", 18)
	_prompt_tecla.add_theme_font_override("font", UI.fonte(900))
	_prompt_fundo.add_child(_prompt_tecla)
	_prompt = UI.rotulo(19, UI.TINTA)
	_prompt.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_prompt_caixa.add_child(_prompt)

func _estilo_tecla() -> void:
	var e := StyleBoxFlat.new()
	var cor_tecla := Color(1, 1, 1)
	match dispositivo:
		"xbox":
			e.bg_color = Color(0.3, 0.65, 0.25)
			e.set_corner_radius_all(19)
			_prompt_tecla.text = "A"
		"ps":
			e.bg_color = Color(0.15, 0.15, 0.2)
			e.set_corner_radius_all(19)
			_prompt_tecla.text = "✕"
			cor_tecla = Color(0.55, 0.7, 1.0)
		_:
			e.bg_color = Color(0.95, 0.93, 0.88)
			e.border_color = Color(0.35, 0.3, 0.3)
			e.set_border_width_all(2)
			e.border_width_bottom = 5
			e.set_corner_radius_all(6)
			_prompt_tecla.text = "E"
			cor_tecla = Color(0.2, 0.15, 0.15)
	_prompt_fundo.add_theme_stylebox_override("panel", e)
	_prompt_tecla.add_theme_color_override("font_color", cor_tecla)

## Descobre se o jogador está no teclado, num controle de Xbox ou num de PS.
func _input(event: InputEvent) -> void:
	var antes := dispositivo
	if event is InputEventJoypadButton or (event is InputEventJoypadMotion and absf((event as InputEventJoypadMotion).axis_value) > 0.5):
		var n := Input.get_joy_name(event.device).to_lower()
		dispositivo = "ps" if (n.contains("ps") or n.contains("dualsense") or n.contains("dualshock") or n.contains("sony")) else "xbox"
	elif event is InputEventKey or event is InputEventMouseButton:
		dispositivo = "teclado"
	if antes != dispositivo and _prompt_caixa.visible:
		_estilo_tecla()

## Grito curto na tela (substitui as palavras que flutuavam no mundo).
func grito(texto: String, cor: Color = Color(1, 0.9, 0.6)) -> void:
	if _gritos.get_child_count() > 3:
		_gritos.get_child(0).queue_free()
	var l := UI.rotulo(30, cor, true, 10)
	l.text = texto
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_gritos.add_child(l)
	var tw := l.create_tween()
	tw.tween_interval(1.3)
	tw.tween_property(l, "modulate:a", 0.0, 0.4)
	tw.tween_callback(l.queue_free)

## Barra especial no topo (ex.: convencimento do Sir Protocolo). valor < 0 esconde.
func barra(rotulo: String, valor: float, cor: Color = Color(1, 0.6, 0.4)) -> void:
	_barra_caixa.visible = valor >= 0.0
	_barra_rotulo.text = rotulo
	_barra.value = clampf(valor, 0.0, 1.0)
	(_barra.get_theme_stylebox("fill") as StyleBoxFlat).bg_color = cor

# ------------------------------------------------------------------ mapa
## Limpa o que o mapa desenha (chamar no começo de cada cena de mundo).
func limpar_mapa(raio: float, cor: Color, nome: String) -> void:
	terreno = null
	formas_mapa.clear()
	objetivo_pos = null
	marcador_pessoal = null
	raio_mapa = raio
	cor_chao = cor
	nome_lugar = nome
	em_interior = false
	_interior_aplicado = false

## Registra uma forma para o mapa. tipo: "ret" (tam = Vector2) ou "circ" (tam = raio).
func mapa_forma(tipo: String, pos: Vector3, tam, rot: float, cor: Color) -> void:
	if absf(pos.x) > 1000.0 or absf(pos.z) > 1000.0:
		return   # interiores ficam longe e não aparecem
	formas_mapa.append([tipo, pos, tam, rot, cor])

func _rotulo(tamanho: int, cor: Color) -> Label:
	var l := Label.new()
	l.add_theme_font_override("font", UI.fonte(700))
	l.add_theme_font_size_override("font_size", tamanho)
	l.add_theme_color_override("font_color", cor)
	l.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	l.add_theme_constant_override("outline_size", 7)
	add_child(l)
	return l

func pode_controlar() -> bool:
	return not bloqueado and not Dialogo.ativo and Time.get_ticks_msec() - Dialogo.fim_ms > 250

func objetivo(texto: String) -> void:
	_objetivo.text = texto
	_objetivo_card.visible = texto != ""
	if texto != "":
		_objetivo_card.modulate.a = 0.0
		create_tween().tween_property(_objetivo_card, "modulate:a", 1.0, 0.35)

func prompt(texto: String) -> void:
	var t := texto
	var com_tecla := t.contains("[E]")
	t = t.replace("[E] / A", "").replace("[E]", "").strip_edges()
	_prompt.text = t
	_prompt_caixa.visible = t != ""
	_prompt_pil.visible = t != ""
	_prompt_fundo.visible = com_tecla
	if com_tecla:
		_estilo_tecla()

func ganhar_moedas(n: int) -> void:
	moedas += n
	_atualizar_moedas()
	if n > 0:
		Som.efeito("moedas", -4.0)
	toast(("+%d moedas" % n) if n >= 0 else ("%d moedas" % n), Color(1, 0.86, 0.45))
	var tw := create_tween()
	_moedas_card.pivot_offset = _moedas_card.size / 2.0
	tw.tween_property(_moedas_card, "scale", Vector2(1.15, 1.15), 0.08)
	tw.tween_property(_moedas_card, "scale", Vector2.ONE, 0.18)

func _atualizar_moedas() -> void:
	_moedas.text = str(moedas)

func escurecer(tempo: float = 0.35) -> void:
	var tw := create_tween()
	tw.tween_property(_fade, "color:a", 1.0, tempo)
	await tw.finished

func clarear(tempo: float = 0.35) -> void:
	var tw := create_tween()
	tw.tween_property(_fade, "color:a", 0.0, tempo)
	await tw.finished

## Tela de carregamento: cobre a tela (com o nome do lugar e uma dica) enquanto o jogo troca de lugar.
## Use: await Jogo.carregar("Taverna") ... (teleporta / troca de cena) ... await Jogo.carregado()
func carregar(nome: String = "") -> void:
	_carga_nome.text = nome
	_carga_dica.text = DICAS[randi() % DICAS.size()]
	_carga_raiz.modulate.a = 0.0
	_carga.visible = true
	_carga_ms = Time.get_ticks_msec()
	var tw := create_tween()
	tw.tween_property(_carga_raiz, "modulate:a", 1.0, 0.22)
	await tw.finished
	_fade.color.a = 1.0

func carregado(minimo: float = 0.7) -> void:
	await get_tree().process_frame
	await get_tree().process_frame
	var falta := minimo - (Time.get_ticks_msec() - _carga_ms) / 1000.0
	if falta > 0.0:
		await get_tree().create_timer(falta, true, false, true).timeout
	_fade.color.a = 0.0
	var tw := create_tween()
	tw.tween_property(_carga_raiz, "modulate:a", 0.0, 0.3)
	await tw.finished
	_carga.visible = false

func _montar_carga() -> void:
	_carga = CanvasLayer.new()
	_carga.layer = 90
	_carga.process_mode = Node.PROCESS_MODE_ALWAYS
	_carga.visible = false
	add_child(_carga)
	_carga_raiz = Control.new()
	_carga_raiz.set_anchors_preset(Control.PRESET_FULL_RECT)
	_carga_raiz.mouse_filter = Control.MOUSE_FILTER_STOP
	_carga.add_child(_carga_raiz)
	var fundo := TextureRect.new()
	var g := Gradient.new()
	g.set_color(0, Color(0.09, 0.08, 0.16))
	g.set_color(1, Color(0.02, 0.02, 0.05))
	var gt := GradientTexture2D.new()
	gt.gradient = g
	gt.fill = GradientTexture2D.FILL_RADIAL
	gt.fill_from = Vector2(0.5, 0.45)
	gt.fill_to = Vector2(1.1, 1.1)
	gt.width = 256
	gt.height = 256
	fundo.texture = gt
	fundo.stretch_mode = TextureRect.STRETCH_SCALE
	fundo.set_anchors_preset(Control.PRESET_FULL_RECT)
	_carga_raiz.add_child(fundo)
	_carga_icone = TextureRect.new()
	if ResourceLoader.exists("res://icone.png"):
		_carga_icone.texture = load("res://icone.png")
	_carga_icone.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_carga_icone.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_carga_icone.custom_minimum_size = Vector2(72, 72)
	_carga_icone.size = Vector2(72, 72)
	_carga_icone.pivot_offset = Vector2(36, 36)
	_carga_icone.anchor_left = 1.0
	_carga_icone.anchor_right = 1.0
	_carga_icone.anchor_top = 1.0
	_carga_icone.anchor_bottom = 1.0
	_carga_icone.offset_left = -116
	_carga_icone.offset_top = -116
	_carga_icone.offset_right = -44
	_carga_icone.offset_bottom = -44
	_carga_raiz.add_child(_carga_icone)
	_carga_nome = Label.new()
	_carga_nome.set_anchors_preset(Control.PRESET_CENTER)
	_carga_nome.anchor_left = 0.0
	_carga_nome.anchor_right = 1.0
	_carga_nome.offset_top = -60
	_carga_nome.offset_bottom = 10
	_carga_nome.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_carga_nome.add_theme_font_size_override("font_size", 46)
	_carga_nome.add_theme_font_override("font", UI.fonte_titulo())
	_carga_nome.add_theme_color_override("font_color", Color(1.0, 0.88, 0.55))
	_carga_raiz.add_child(_carga_nome)
	var linha := ColorRect.new()
	linha.color = Color(1.0, 0.85, 0.5, 0.55)
	linha.anchor_left = 0.5
	linha.anchor_right = 0.5
	linha.anchor_top = 0.5
	linha.anchor_bottom = 0.5
	linha.offset_left = -140
	linha.offset_right = 140
	linha.offset_top = 18
	linha.offset_bottom = 20
	_carga_raiz.add_child(linha)
	_carga_dica = Label.new()
	_carga_dica.anchor_left = 0.15
	_carga_dica.anchor_right = 0.85
	_carga_dica.anchor_top = 1.0
	_carga_dica.anchor_bottom = 1.0
	_carga_dica.offset_top = -110
	_carga_dica.offset_bottom = -50
	_carga_dica.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_carga_dica.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_carga_dica.add_theme_font_size_override("font_size", 18)
	_carga_dica.add_theme_font_override("font", UI.fonte(600))
	_carga_dica.add_theme_color_override("font_color", Color(0.82, 0.8, 0.9))
	_carga_raiz.add_child(_carga_dica)

# ------------------------------------------------------------------ cinema
var _faixas: Array = []
## Faixas pretas de cinema (em cima e embaixo).
func cinema(ligar: bool, tempo: float = 0.45) -> void:
	if _faixas.is_empty():
		for k in range(2):
			var f := ColorRect.new()
			f.color = Color(0, 0, 0)
			f.anchor_right = 1.0
			f.anchor_top = float(k)
			f.anchor_bottom = float(k)
			f.mouse_filter = Control.MOUSE_FILTER_IGNORE
			add_child(f)
			_faixas.append(f)
	var alt := get_viewport().get_visible_rect().size.y * 0.11
	var tw := create_tween().set_parallel(true)
	(_faixas[0] as ColorRect).offset_top = 0.0
	tw.tween_property(_faixas[0], "offset_bottom", alt if ligar else 0.0, tempo)
	tw.tween_property(_faixas[1], "offset_top", -alt if ligar else 0.0, tempo)
	for n in [_objetivo_card, _hp_card, _vidas_caixa, _moedas_card, _feed, _chefe_card]:
		if n:
			tw.tween_property(n, "modulate:a", 0.0 if ligar else 1.0, tempo)
	if hud_nav:
		tw.tween_property(hud_nav, "modulate:a", 0.0 if ligar else 1.0, tempo)

## Cartão de apresentação do chefe: "GENERAL DO REI DEMÔNIO" / nome / apelido.
func cartao_chefe(nome: String, apelido: String, cima: String = "GENERAL DO REI DEMÔNIO", duracao: float = 2.6) -> void:
	var vb := VBoxContainer.new()
	vb.anchor_left = 0.0
	vb.anchor_right = 1.0
	vb.anchor_top = 0.6
	vb.offset_left = 20.0
	vb.add_theme_constant_override("separation", 2)
	vb.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(vb)
	var a := UI.rotulo(18, UI.OURO, true, 6)
	a.text = cima
	vb.add_child(a)
	var b := UI.rotulo(64, Color(1, 0.96, 0.9), true, 14)
	b.text = nome
	vb.add_child(b)
	var linha := ColorRect.new()
	linha.color = Color(UI.OURO.r, UI.OURO.g, UI.OURO.b, 0.8)
	linha.custom_minimum_size = Vector2(420, 2)
	linha.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	vb.add_child(linha)
	var c := UI.rotulo(24, Color(0.9, 0.88, 0.98), false, 7)
	c.text = apelido
	vb.add_child(c)
	vb.modulate.a = 0.0
	var tw := create_tween()
	tw.set_parallel(true)
	tw.tween_property(vb, "modulate:a", 1.0, 0.35)
	tw.tween_property(vb, "offset_left", 80.0, 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	tw.set_parallel(false)
	tw.tween_interval(duracao)
	tw.tween_property(vb, "modulate:a", 0.0, 0.4)
	tw.tween_callback(vb.queue_free)

## Texto grande no meio da tela que some sozinho.
func aviso(texto: String, cor: Color = Color(1, 0.86, 0.4), tamanho: int = 60, duracao: float = 1.8) -> void:
	var l := UI.rotulo(int(tamanho * 0.85), cor, true, 12)
	add_child(l)
	l.text = texto
	l.anchor_left = 0.0
	l.anchor_right = 1.0
	l.anchor_top = 0.3
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.pivot_offset = Vector2(get_viewport().get_visible_rect().size.x / 2.0, tamanho * 0.6)
	l.scale = Vector2(1.6, 1.6)
	var tw := create_tween()
	tw.tween_property(l, "scale", Vector2.ONE, 0.18).set_trans(Tween.TRANS_BACK)
	tw.tween_interval(duracao)
	tw.tween_property(l, "modulate:a", 0.0, 0.4)
	tw.tween_callback(l.queue_free)

## Quadro de pergaminho (ex.: tabela de preços). Retorna o nó; some com fechar_quadro().
func quadro(titulo: String, linhas: Array) -> Control:
	var p := PanelContainer.new()
	var e := UI.painel(0.9, 14, 0.8, 22)
	e.content_margin_left = 34
	e.content_margin_right = 34
	p.add_theme_stylebox_override("panel", e)
	p.anchor_left = 0.5
	p.anchor_right = 0.5
	p.offset_left = -260
	p.offset_right = 260
	p.offset_top = 60
	var vb := VBoxContainer.new()
	p.add_child(vb)
	vb.add_theme_constant_override("separation", 6)
	if titulo != "":
		var t := UI.rotulo(26, UI.OURO, true)
		t.text = titulo
		t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		vb.add_child(t)
	var unica := linhas.size() == 1 and titulo == ""
	for linha in linhas:
		var l := UI.rotulo(40 if unica else 20, UI.TINTA, unica)
		l.text = String(linha).strip_edges() if unica else String(linha)
		if unica:
			l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		vb.add_child(l)
	add_child(p)
	return p

func fechar_quadro(p: Control) -> void:
	if is_instance_valid(p):
		var tw := create_tween()
		tw.tween_property(p, "modulate:a", 0.0, 0.3)
		tw.tween_callback(p.queue_free)

## Barra de vida: "Dario" vai embaixo no meio, as companheiras no grupo (direita),
## qualquer outro nome é chefe/inimigo especial (barra grande no topo).
func vida(nome: String, atual: float, maximo: float, cor: Color = Color(0.45, 0.85, 0.45)) -> void:
	if nome == "Dario":
		_hp_card.visible = true
		_hp_barra.max_value = maximo
		_hp_barra.value = atual
		_hp_txt.text = "%d / %d" % [int(ceil(atual)), int(maximo)]
		var f := atual / maxf(maximo, 1.0)
		(_hp_barra.get_theme_stylebox("fill") as StyleBoxFlat).bg_color = UI.VERDE if f > 0.3 else UI.VERMELHO
		_atualizar_xp()
		return
	if nome in ["Celestina", "Lira", "Hilda"]:
		var d := _linha(nome)
		var b: ProgressBar = d["barra"]
		b.visible = true
		b.max_value = maximo
		b.value = atual
		return
	_chefe_atual = nome
	_chefe_card.visible = true
	_chefe_nome.text = nome
	_chefe_barra.max_value = maximo
	_chefe_barra.value = atual

## Tira uma barra de vida (ex.: chefe derrotado).
func remover_vida(nome: String) -> void:
	if nome == _chefe_atual:
		_chefe_card.visible = false
		_chefe_atual = ""
	elif _vidas.has(nome):
		(_vidas[nome]["card"] as Control).queue_free()
		_vidas.erase(nome)

## Linha de status de uma companheira (Lira carregando, Hilda roncando...). Texto vazio esconde.
func status_membro(nome: String, texto: String) -> void:
	var d := _linha(nome)
	var st: Label = d["status"]
	st.text = texto
	st.visible = texto != ""

## Compatibilidade: "Lira: carregando...     Hilda: ronco pronto"
func habilidades(texto: String) -> void:
	for parte in texto.split("     ", false):
		var k := parte.find(":")
		if k > 0:
			status_membro(parte.substr(0, k).strip_edges(), parte.substr(k + 1).strip_edges())

## Mensagem curta à esquerda (falas de combate, cobranças da Celestina, moedas...).
func toast(texto: String, cor: Color = Color.WHITE) -> void:
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _st_card())
	card.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var l := UI.rotulo(16, cor if cor != Color.WHITE else UI.TINTA)
	l.text = texto
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	l.custom_minimum_size = Vector2(360, 0)
	card.add_child(l)
	_feed.add_child(card)
	if _feed.get_child_count() > 4:
		_feed.get_child(0).queue_free()
	card.modulate.a = 0.0
	var tw := create_tween()
	tw.tween_property(card, "modulate:a", 1.0, 0.2)
	tw.tween_interval(3.6)
	tw.tween_property(card, "modulate:a", 0.0, 0.6)
	tw.tween_callback(card.queue_free)

## Fala de combate: aparece no canto e toca a voz, sem parar o jogo.
func fala_rapida(quem: String, texto: String, id: String = "") -> void:
	var cor: Color = Dialogo.CORES.get(quem, Color.WHITE)
	toast(quem + ": " + texto, cor)
	Dialogo.tocar_rapida(id)

## Congela o jogo por alguns milésimos (peso do golpe). Conta em tempo real.
func congelar(segundos: float) -> void:
	_congelar_ate_ms = maxi(_congelar_ate_ms, Time.get_ticks_msec() + int(segundos * 1000.0))
	_atualizar_tempo()

## Câmera lenta por um tempo (em segundos reais).
func camera_lenta(escala: float, segundos: float) -> void:
	_lenta_escala = escala
	_lenta_ate_ms = Time.get_ticks_msec() + int(segundos * 1000.0)
	_atualizar_tempo()

func em_camera_lenta() -> bool:
	return Time.get_ticks_msec() < _lenta_ate_ms

func _atualizar_tempo() -> void:
	var agora := Time.get_ticks_msec()
	var alvo := 1.0
	if agora < _congelar_ate_ms:
		alvo = 0.02
	elif agora < _lenta_ate_ms:
		alvo = _lenta_escala
	if not is_equal_approx(alvo, _escala_aplicada):
		_escala_aplicada = alvo
		Engine.time_scale = alvo

func _process(_delta: float) -> void:
	if Engine.get_process_frames() % 10 == 0 and _objetivo_card:
		_distancia_objetivo()
		_sincronizar_grupo()
		_luz_interior()
	if _carga and _carga.visible:
		_carga_icone.rotation = sin(Time.get_ticks_msec() / 260.0) * 0.25
		_carga_icone.scale = Vector2.ONE * (1.0 + sin(Time.get_ticks_msec() / 180.0) * 0.06)
	_atualizar_tempo()

func piscar(cor: Color = Color(1, 1, 1), tempo: float = 0.5) -> void:
	_flash.color = Color(cor.r, cor.g, cor.b, 1.0)
	var tw := create_tween()
	tw.tween_property(_flash, "color:a", 0.0, tempo)
