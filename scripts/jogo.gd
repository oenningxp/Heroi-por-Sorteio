extends CanvasLayer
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
var _vidas_caixa: VBoxContainer
var _habilidades: Label
var _feed: VBoxContainer
var _flash: ColorRect

var _objetivo: Label
var _moedas: Label
var _prompt: Label
var _fade: ColorRect

func _ready() -> void:
	layer = 5
	process_mode = Node.PROCESS_MODE_ALWAYS
	_objetivo = _rotulo(22, Color(1, 0.93, 0.7))
	_objetivo.position = Vector2(24, 20)
	_moedas = _rotulo(24, Color(1, 0.84, 0.35))
	_moedas.anchor_left = 1.0
	_moedas.anchor_right = 1.0
	_moedas.offset_left = -260
	_moedas.offset_right = -24
	_moedas.offset_top = 236
	_moedas.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_montar_prompt()
	_vidas_caixa = VBoxContainer.new()
	_vidas_caixa.position = Vector2(24, 64)
	_vidas_caixa.add_theme_constant_override("separation", 6)
	add_child(_vidas_caixa)
	_habilidades = _rotulo(19, Color(0.9, 0.88, 1.0))
	_habilidades.anchor_top = 1.0
	_habilidades.anchor_bottom = 1.0
	_habilidades.offset_left = 24
	_habilidades.offset_top = -64
	_feed = VBoxContainer.new()
	_feed.anchor_left = 1.0
	_feed.anchor_right = 1.0
	_feed.offset_left = -560
	_feed.offset_right = -24
	_feed.offset_top = 276
	_feed.alignment = BoxContainer.ALIGNMENT_BEGIN
	add_child(_feed)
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
	_barra_caixa.anchor_top = 0.12
	_barra_caixa.offset_left = -220
	_barra_caixa.offset_right = 220
	_barra_caixa.visible = false
	add_child(_barra_caixa)
	_barra_rotulo = Label.new()
	_barra_rotulo.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_barra_rotulo.add_theme_font_size_override("font_size", 20)
	_barra_rotulo.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	_barra_rotulo.add_theme_constant_override("outline_size", 7)
	_barra_caixa.add_child(_barra_rotulo)
	_barra = ProgressBar.new()
	_barra.custom_minimum_size = Vector2(440, 18)
	_barra.show_percentage = false
	_barra.max_value = 1.0
	_barra_caixa.add_child(_barra)
	var Nav = load("res://scripts/hud_nav.gd")
	hud_nav = Nav.new()
	add_child(hud_nav)
	move_child(hud_nav, 0)
	_atualizar_moedas()

## Botão de interação: tecla desenhada (E / A / ✕) + texto.
func _montar_prompt() -> void:
	_prompt_caixa = HBoxContainer.new()
	_prompt_caixa.anchor_left = 0.5
	_prompt_caixa.anchor_right = 0.5
	_prompt_caixa.anchor_top = 0.64
	_prompt_caixa.offset_left = -300
	_prompt_caixa.offset_right = 300
	_prompt_caixa.alignment = BoxContainer.ALIGNMENT_CENTER
	_prompt_caixa.add_theme_constant_override("separation", 10)
	_prompt_caixa.visible = false
	add_child(_prompt_caixa)
	_prompt_fundo = Panel.new()
	_prompt_fundo.custom_minimum_size = Vector2(38, 38)
	_prompt_caixa.add_child(_prompt_fundo)
	_prompt_tecla = Label.new()
	_prompt_tecla.set_anchors_preset(Control.PRESET_FULL_RECT)
	_prompt_tecla.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_prompt_tecla.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_prompt_tecla.add_theme_font_size_override("font_size", 22)
	_prompt_fundo.add_child(_prompt_tecla)
	_prompt = Label.new()
	_prompt.add_theme_font_size_override("font_size", 22)
	_prompt.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	_prompt.add_theme_constant_override("outline_size", 7)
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
	var l := Label.new()
	l.text = texto
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	l.add_theme_font_size_override("font_size", 30)
	l.add_theme_color_override("font_color", cor)
	l.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	l.add_theme_constant_override("outline_size", 9)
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
	var e := StyleBoxFlat.new()
	e.bg_color = cor
	e.set_corner_radius_all(6)
	_barra.add_theme_stylebox_override("fill", e)

# ------------------------------------------------------------------ mapa
## Limpa o que o mapa desenha (chamar no começo de cada cena de mundo).
func limpar_mapa(raio: float, cor: Color, nome: String) -> void:
	formas_mapa.clear()
	objetivo_pos = null
	marcador_pessoal = null
	raio_mapa = raio
	cor_chao = cor
	nome_lugar = nome
	em_interior = false

## Registra uma forma para o mapa. tipo: "ret" (tam = Vector2) ou "circ" (tam = raio).
func mapa_forma(tipo: String, pos: Vector3, tam, rot: float, cor: Color) -> void:
	if absf(pos.x) > 1000.0 or absf(pos.z) > 1000.0:
		return   # interiores ficam longe e não aparecem
	formas_mapa.append([tipo, pos, tam, rot, cor])

func _rotulo(tamanho: int, cor: Color) -> Label:
	var l := Label.new()
	l.add_theme_font_size_override("font_size", tamanho)
	l.add_theme_color_override("font_color", cor)
	l.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	l.add_theme_constant_override("outline_size", 7)
	add_child(l)
	return l

func pode_controlar() -> bool:
	return not bloqueado and not Dialogo.ativo and Time.get_ticks_msec() - Dialogo.fim_ms > 250

func objetivo(texto: String) -> void:
	_objetivo.text = ("Objetivo: " + texto) if texto != "" else ""

func prompt(texto: String) -> void:
	var t := texto
	var com_tecla := t.contains("[E]")
	t = t.replace("[E] / A", "").replace("[E]", "").strip_edges()
	_prompt.text = t
	_prompt_caixa.visible = t != ""
	_prompt_fundo.visible = com_tecla
	if com_tecla:
		_estilo_tecla()

func ganhar_moedas(n: int) -> void:
	moedas += n
	_atualizar_moedas()
	aviso(("+%d moedas" % n) if n >= 0 else ("%d moedas" % n), Color(1, 0.84, 0.35), 40, 1.2)

func _atualizar_moedas() -> void:
	_moedas.text = "Moedas: %d" % moedas

func escurecer(tempo: float = 0.35) -> void:
	var tw := create_tween()
	tw.tween_property(_fade, "color:a", 1.0, tempo)
	await tw.finished

func clarear(tempo: float = 0.35) -> void:
	var tw := create_tween()
	tw.tween_property(_fade, "color:a", 0.0, tempo)
	await tw.finished

## Texto grande no meio da tela que some sozinho.
func aviso(texto: String, cor: Color = Color(1, 0.86, 0.4), tamanho: int = 60, duracao: float = 1.8) -> void:
	var l := _rotulo(tamanho, cor)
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
	var e := StyleBoxFlat.new()
	e.bg_color = Color(0.96, 0.91, 0.76)
	e.border_color = Color(0.55, 0.38, 0.22)
	e.set_border_width_all(4)
	e.set_corner_radius_all(10)
	e.content_margin_left = 30
	e.content_margin_right = 30
	e.content_margin_top = 18
	e.content_margin_bottom = 18
	p.add_theme_stylebox_override("panel", e)
	p.anchor_left = 0.5
	p.anchor_right = 0.5
	p.offset_left = -260
	p.offset_right = 260
	p.offset_top = 60
	var vb := VBoxContainer.new()
	p.add_child(vb)
	var t := Label.new()
	t.text = titulo
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	t.add_theme_font_size_override("font_size", 30)
	t.add_theme_color_override("font_color", Color(0.35, 0.2, 0.1))
	vb.add_child(t)
	for linha in linhas:
		var l := Label.new()
		l.text = linha
		l.add_theme_font_size_override("font_size", 22)
		l.add_theme_color_override("font_color", Color(0.25, 0.16, 0.1))
		vb.add_child(l)
	add_child(p)
	return p

func fechar_quadro(p: Control) -> void:
	if is_instance_valid(p):
		var tw := create_tween()
		tw.tween_property(p, "modulate:a", 0.0, 0.3)
		tw.tween_callback(p.queue_free)

## Barra de vida no canto (cria na primeira vez).
func vida(nome: String, atual: float, maximo: float, cor: Color = Color(0.45, 0.85, 0.45)) -> void:
	if not _vidas.has(nome):
		var linha := HBoxContainer.new()
		var l := Label.new()
		l.text = nome
		l.custom_minimum_size = Vector2(110, 0)
		l.add_theme_font_size_override("font_size", 18)
		l.add_theme_color_override("font_color", Color.WHITE)
		l.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
		l.add_theme_constant_override("outline_size", 6)
		linha.add_child(l)
		var b := ProgressBar.new()
		b.custom_minimum_size = Vector2(240, 18)
		b.show_percentage = false
		var fundo := StyleBoxFlat.new()
		fundo.bg_color = Color(0.1, 0.06, 0.14, 0.85)
		fundo.set_corner_radius_all(6)
		var cheio := StyleBoxFlat.new()
		cheio.bg_color = cor
		cheio.set_corner_radius_all(6)
		b.add_theme_stylebox_override("background", fundo)
		b.add_theme_stylebox_override("fill", cheio)
		linha.add_child(b)
		_vidas_caixa.add_child(linha)
		_vidas[nome] = b
	var barra: ProgressBar = _vidas[nome]
	barra.max_value = maximo
	barra.value = atual

## Tira uma barra de vida do canto (ex.: chefe derrotado).
func remover_vida(nome: String) -> void:
	if _vidas.has(nome):
		(_vidas[nome] as Control).get_parent().queue_free()
		_vidas.erase(nome)

func habilidades(texto: String) -> void:
	_habilidades.text = texto

## Mensagem curta no canto (falas de combate, cobranças da Celestina...).
func toast(texto: String, cor: Color = Color.WHITE) -> void:
	var l := Label.new()
	l.text = texto
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	l.add_theme_font_size_override("font_size", 19)
	l.add_theme_color_override("font_color", cor)
	l.add_theme_color_override("font_outline_color", Color(0.1, 0.06, 0.14))
	l.add_theme_constant_override("outline_size", 6)
	_feed.add_child(l)
	if _feed.get_child_count() > 5:
		_feed.get_child(0).queue_free()
	var tw := create_tween()
	tw.tween_interval(3.5)
	tw.tween_property(l, "modulate:a", 0.0, 0.6)
	tw.tween_callback(l.queue_free)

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
	_atualizar_tempo()

func piscar(cor: Color = Color(1, 1, 1), tempo: float = 0.5) -> void:
	_flash.color = Color(cor.r, cor.g, cor.b, 1.0)
	var tw := create_tween()
	tw.tween_property(_flash, "color:a", 0.0, tempo)
