extends Control
## Navegação na tela: minimapa (canto superior direito, gira com a câmera), bússola no topo
## (direção e distância do objetivo e do ponto marcado), nome do lugar ao chegar perto,
## e o mapa do reino em tela cheia (tecla M / Select) com ponto marcado e viagem rápida pelas estátuas.

const TAM := 210.0          # lado do minimapa em pixels
const ESCALA_MINI := 2.4    # pixels por metro no minimapa
const COR_OBJETIVO := Color(1.0, 0.82, 0.3)
const COR_MARCA := Color(0.45, 1.0, 0.55)

var mapa_aberto := false
var _mini: Control
var _bussola: Control
var _banner: Label
var _mapa: Control
var _legenda: Label
var _ultimo_lugar := ""
var _t_lugar := 0.0
var _escala_mapa := 1.0

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	process_mode = Node.PROCESS_MODE_ALWAYS
	_mini = Control.new()
	_mini.anchor_left = 1.0
	_mini.anchor_right = 1.0
	_mini.offset_left = -TAM - 24
	_mini.offset_right = -24
	_mini.offset_top = 16
	_mini.offset_bottom = 16 + TAM
	_mini.clip_contents = true
	_mini.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_mini.draw.connect(_desenhar_mini)
	add_child(_mini)
	_bussola = Control.new()
	_bussola.anchor_left = 0.5
	_bussola.anchor_right = 0.5
	_bussola.offset_left = -280
	_bussola.offset_right = 280
	_bussola.offset_top = 14
	_bussola.offset_bottom = 64
	_bussola.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bussola.draw.connect(_desenhar_bussola)
	add_child(_bussola)
	_banner = Label.new()
	_banner.anchor_left = 0.5
	_banner.anchor_right = 0.5
	_banner.anchor_top = 0.09
	_banner.offset_left = -400
	_banner.offset_right = 400
	_banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_banner.add_theme_font_size_override("font_size", 34)
	_banner.add_theme_color_override("font_color", Color(1, 0.95, 0.82))
	_banner.add_theme_color_override("font_outline_color", Color(0.15, 0.08, 0.12))
	_banner.add_theme_constant_override("outline_size", 10)
	_banner.modulate.a = 0.0
	add_child(_banner)
	_mapa = Control.new()
	_mapa.set_anchors_preset(Control.PRESET_FULL_RECT)
	_mapa.visible = false
	_mapa.mouse_filter = Control.MOUSE_FILTER_STOP
	_mapa.draw.connect(_desenhar_mapa)
	_mapa.gui_input.connect(_clique_mapa)
	add_child(_mapa)
	_legenda = Label.new()
	_legenda.position = Vector2(30, 90)
	_legenda.add_theme_font_size_override("font_size", 18)
	_legenda.add_theme_color_override("font_color", Color(0.3, 0.2, 0.12))
	_legenda.text = "LEGENDA\n● você\n★ objetivo\n◆ ponto marcado\n▲ estátua de viagem\n$ loja\nZ pousada\n! missão\n● inimigo (vermelho)\n\nClique: marcar ponto\nBotão direito: apagar marca\nClique numa estátua ▲ ativa: viajar\nM / Select / Esc: fechar"
	_mapa.add_child(_legenda)

func _jogo_ativo() -> bool:
	return Jogo.jogador != null and is_instance_valid(Jogo.jogador) and Jogo.jogador.is_inside_tree()

func _process(delta: float) -> void:
	var ativo := _jogo_ativo()
	if ativo:
		Jogo.em_interior = absf(Jogo.jogador.global_position.x) > 300.0 or absf(Jogo.jogador.global_position.z) > 1000.0
	_mini.visible = ativo and not Jogo.em_interior and int(Config.v("minimapa")) == 1 and not mapa_aberto
	_bussola.visible = ativo and not Jogo.em_interior and not mapa_aberto
	if ativo:
		_mini.queue_redraw()
		_bussola.queue_redraw()
		_checar_lugar(delta)
	if mapa_aberto:
		_mapa.queue_redraw()

func _unhandled_input(event: InputEvent) -> void:
	if not _jogo_ativo():
		return
	if event.is_action_pressed("mapa") or (mapa_aberto and event.is_action_pressed("pausar")):
		if mapa_aberto:
			fechar_mapa()
		elif Jogo.pode_controlar() and not Jogo.em_interior and not Menu.aberto:
			abrir_mapa()
		get_viewport().set_input_as_handled()

func abrir_mapa() -> void:
	mapa_aberto = true
	_mapa.visible = true
	get_tree().paused = true
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func fechar_mapa() -> void:
	mapa_aberto = false
	_mapa.visible = false
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

## Nome do lugar em destaque por alguns segundos.
func banner(texto: String) -> void:
	_banner.text = texto
	var tw := _banner.create_tween()
	tw.tween_property(_banner, "modulate:a", 1.0, 0.4)
	tw.tween_interval(2.4)
	tw.tween_property(_banner, "modulate:a", 0.0, 0.8)

func _checar_lugar(delta: float) -> void:
	_t_lugar -= delta
	if _t_lugar > 0.0:
		return
	_t_lugar = 0.4
	var p: Vector3 = Jogo.jogador.global_position
	for n in get_tree().get_nodes_in_group("lugar"):
		var n3 := n as Node3D
		if n3 and n3.global_position.distance_to(p) < float(n3.get_meta("raio", 8.0)):
			var nome: String = n3.get_meta("nome", "")
			if nome != "" and nome != _ultimo_lugar:
				_ultimo_lugar = nome
				banner(nome)
			return

# ------------------------------------------------------------------ desenho comum
## Converte posição do mundo para a tela. Se gira, o "para cima" é para onde a câmera olha.
func _para_tela(w: Vector3, centro: Vector3, escala: float, meio: Vector2, gira: bool) -> Vector2:
	var rel := Vector2(w.x - centro.x, w.z - centro.z)
	if gira:
		var yaw: float = Jogo.jogador.get("_yaw")
		rel = rel.rotated(yaw)
	return meio + rel * escala

func _desenhar_formas(alvo: Control, centro: Vector3, escala: float, meio: Vector2, gira: bool) -> void:
	for f in Jogo.formas_mapa:
		var pos: Vector3 = f[1]
		var cor: Color = f[4]
		if f[0] == "circ":
			alvo.draw_circle(_para_tela(pos, centro, escala, meio, gira), float(f[2]) * escala, cor)
		else:
			var tam: Vector2 = f[2]
			var b := Basis(Vector3.UP, float(f[3]))
			var cantos := PackedVector2Array()
			for c in [Vector3(-1, 0, -1), Vector3(1, 0, -1), Vector3(1, 0, 1), Vector3(-1, 0, 1)]:
				var w := pos + b * Vector3(c.x * tam.x / 2.0, 0, c.z * tam.y / 2.0)
				cantos.append(_para_tela(w, centro, escala, meio, gira))
			alvo.draw_colored_polygon(cantos, cor)

func _icones(alvo: Control, centro: Vector3, escala: float, meio: Vector2, gira: bool, raio_px: float) -> void:
	var fonte := get_theme_default_font()
	# moradores com ícone (loja, pousada, missão) e estátuas
	for n in get_tree().get_nodes_in_group("interagivel"):
		var n3 := n as Node3D
		if n3 == null or not n3.is_visible_in_tree():
			continue
		var ic: String = n3.get_meta("icone", "")
		if ic == "":
			continue
		var s := _para_tela(n3.global_position, centro, escala, meio, gira)
		if (s - meio).length() > raio_px:
			continue
		var cor := Color(1, 0.85, 0.35) if ic == "$" else (Color(0.7, 0.8, 1.0) if ic == "Z" else Color(1, 0.95, 0.5))
		alvo.draw_circle(s, 9.0, Color(0.15, 0.1, 0.1, 0.85))
		alvo.draw_string(fonte, s + Vector2(-5, 6), ic, HORIZONTAL_ALIGNMENT_CENTER, -1, 15, cor)
	for e in get_tree().get_nodes_in_group("estatua"):
		var s := _para_tela((e as Node3D).global_position, centro, escala, meio, gira)
		if (s - meio).length() > raio_px:
			continue
		var ativa: bool = e.get("ativa")
		_triangulo(alvo, s, 8.0, Color(0.45, 0.8, 1.0) if ativa else Color(0.5, 0.5, 0.55))
	for e in get_tree().get_nodes_in_group("inimigo"):
		var e3 := e as Node3D
		if e3 == null or bool(e3.get("morto")):
			continue
		var s := _para_tela(e3.global_position, centro, escala, meio, gira)
		if (s - meio).length() > raio_px:
			continue
		alvo.draw_circle(s, 7.0 if e3.is_in_group("chefe") else 3.5, Color(1, 0.25, 0.25))
	# marca pessoal e objetivo (presos na borda quando longe)
	if Jogo.marcador_pessoal != null:
		_alfinete(alvo, _prender(_para_tela(Jogo.marcador_pessoal, centro, escala, meio, gira), meio, raio_px), "◆", COR_MARCA)
	if Jogo.objetivo_pos != null:
		_alfinete(alvo, _prender(_para_tela(Jogo.objetivo_pos, centro, escala, meio, gira), meio, raio_px), "★", COR_OBJETIVO)

func _prender(s: Vector2, meio: Vector2, raio_px: float) -> Vector2:
	var d := s - meio
	if d.length() > raio_px - 10.0:
		return meio + d.normalized() * (raio_px - 10.0)
	return s

func _alfinete(alvo: Control, s: Vector2, simbolo: String, cor: Color) -> void:
	alvo.draw_circle(s, 11.0, Color(0.1, 0.07, 0.1, 0.9))
	alvo.draw_string(get_theme_default_font(), s + Vector2(-7, 7), simbolo, HORIZONTAL_ALIGNMENT_CENTER, -1, 18, cor)

func _triangulo(alvo: Control, s: Vector2, r: float, cor: Color) -> void:
	alvo.draw_colored_polygon(PackedVector2Array([s + Vector2(0, -r), s + Vector2(r, r * 0.8), s + Vector2(-r, r * 0.8)]), cor)

func _seta_jogador(alvo: Control, s: Vector2, ang: float, r: float) -> void:
	var pts := PackedVector2Array()
	for v in [Vector2(0, -r), Vector2(r * 0.7, r * 0.75), Vector2(0, r * 0.35), Vector2(-r * 0.7, r * 0.75)]:
		pts.append(s + v.rotated(ang))
	alvo.draw_colored_polygon(pts, Color(1, 1, 1))
	alvo.draw_polyline(pts + PackedVector2Array([pts[0]]), Color(0.1, 0.1, 0.15), 2.0)

# ------------------------------------------------------------------ minimapa
func _desenhar_mini() -> void:
	if not _jogo_ativo():
		return
	var j: Node3D = Jogo.jogador
	var meio := Vector2(TAM, TAM) / 2.0
	_mini.draw_rect(Rect2(Vector2.ZERO, Vector2(TAM, TAM)), Jogo.cor_chao.darkened(0.15))
	# borda do reino
	var borda := _para_tela(Vector3.ZERO, j.global_position, ESCALA_MINI, meio, true)
	_mini.draw_arc(borda, Jogo.raio_mapa * ESCALA_MINI, 0, TAU, 96, Color(0.1, 0.08, 0.1, 0.6), 4.0)
	_desenhar_formas(_mini, j.global_position, ESCALA_MINI, meio, true)
	_icones(_mini, j.global_position, ESCALA_MINI, meio, true, TAM * 0.7)
	var modelo: Node3D = j.get("modelo")
	var ang := -(modelo.rotation.y - float(j.get("_yaw")))
	_seta_jogador(_mini, meio, ang, 10.0)
	# moldura
	_mini.draw_rect(Rect2(Vector2(1, 1), Vector2(TAM - 2, TAM - 2)), Color(0.95, 0.88, 0.7), false, 3.0)
	_mini.draw_string(get_theme_default_font(), Vector2(TAM / 2.0 - 6, 16), "N", HORIZONTAL_ALIGNMENT_LEFT, -1, 16, Color(1, 0.9, 0.7))

# ------------------------------------------------------------------ bússola
func _desenhar_bussola() -> void:
	if not _jogo_ativo():
		return
	var j: Node3D = Jogo.jogador
	var w := _bussola.size.x
	var yaw: float = j.get("_yaw")
	var fonte := get_theme_default_font()
	_bussola.draw_rect(Rect2(Vector2(0, 4), Vector2(w, 26)), Color(0.08, 0.06, 0.1, 0.55))
	_bussola.draw_line(Vector2(w / 2.0, 2), Vector2(w / 2.0, 32), Color(1, 1, 1, 0.8), 2.0)
	var pontos := {"N": 0.0, "NE": -PI / 4.0, "L": -PI / 2.0, "SE": -PI * 0.75, "S": PI, "SO": PI * 0.75, "O": PI / 2.0, "NO": PI / 4.0}
	for nome in pontos:
		var d := angle_difference(yaw, float(pontos[nome]))
		if absf(d) < PI / 2.0:
			var x := w / 2.0 - d / (PI / 2.0) * (w / 2.0)
			var grande := String(nome).length() == 1
			_bussola.draw_string(fonte, Vector2(x - (6 if grande else 10), 25), nome, HORIZONTAL_ALIGNMENT_LEFT, -1, 18 if grande else 14, Color(1, 0.95, 0.85) if grande else Color(0.8, 0.78, 0.75))
	for par in [[Jogo.objetivo_pos, "★", COR_OBJETIVO], [Jogo.marcador_pessoal, "◆", COR_MARCA]]:
		if par[0] == null:
			continue
		var alvo: Vector3 = par[0]
		var v := alvo - j.global_position
		var ang := atan2(-v.x, -v.z)
		var d := angle_difference(yaw, ang)
		var x := w / 2.0 - clampf(d / (PI / 2.0), -1.0, 1.0) * (w / 2.0 - 12.0)
		_bussola.draw_string(fonte, Vector2(x - 8, 26), par[1], HORIZONTAL_ALIGNMENT_LEFT, -1, 22, par[2])
		_bussola.draw_string(fonte, Vector2(x - 20, 48), "%d m" % int(Vector2(v.x, v.z).length()), HORIZONTAL_ALIGNMENT_LEFT, -1, 15, par[2])

# ------------------------------------------------------------------ mapa do reino
func _desenhar_mapa() -> void:
	if not _jogo_ativo():
		return
	var tela := _mapa.size
	_mapa.draw_rect(Rect2(Vector2.ZERO, tela), Color(0.05, 0.04, 0.06, 0.75))
	var lado := minf(tela.x, tela.y) * 0.86
	var meio := tela / 2.0
	_escala_mapa = lado / (Jogo.raio_mapa * 2.0)
	# pergaminho
	_mapa.draw_rect(Rect2(meio - Vector2(lado, lado) / 2.0 - Vector2(18, 18), Vector2(lado, lado) + Vector2(36, 36)), Color(0.88, 0.8, 0.62))
	_mapa.draw_circle(meio, Jogo.raio_mapa * _escala_mapa, Jogo.cor_chao.lerp(Color(0.85, 0.78, 0.6), 0.35))
	_desenhar_formas(_mapa, Vector3.ZERO, _escala_mapa, meio, false)
	_icones(_mapa, Vector3.ZERO, _escala_mapa, meio, false, lado)
	var j: Node3D = Jogo.jogador
	var modelo: Node3D = j.get("modelo")
	_seta_jogador(_mapa, _para_tela(j.global_position, Vector3.ZERO, _escala_mapa, meio, false), -modelo.rotation.y, 12.0)
	_mapa.draw_string(get_theme_default_font(), Vector2(meio.x - 200, meio.y - lado / 2.0 - 30), Jogo.nome_lugar, HORIZONTAL_ALIGNMENT_CENTER, 400, 32, Color(1, 0.95, 0.85))
	_legenda.position = Vector2(maxf(meio.x - lado / 2.0 - 260, 16), meio.y - lado / 2.0)

func _clique_mapa(event: InputEvent) -> void:
	if not (event is InputEventMouseButton) or not event.pressed:
		return
	var mb := event as InputEventMouseButton
	var meio := _mapa.size / 2.0
	var w := Vector3((mb.position.x - meio.x) / _escala_mapa, 0, (mb.position.y - meio.y) / _escala_mapa)
	if mb.button_index == MOUSE_BUTTON_RIGHT:
		Jogo.marcador_pessoal = null
		return
	if mb.button_index != MOUSE_BUTTON_LEFT:
		return
	# clicou numa estátua ativa? viaja
	for e in get_tree().get_nodes_in_group("estatua"):
		var e3 := e as Node3D
		var s := _para_tela(e3.global_position, Vector3.ZERO, _escala_mapa, meio, false)
		if s.distance_to(mb.position) < 16.0 and bool(e3.get("ativa")):
			if Jogo.combate:
				Jogo.toast("Não dá para viajar no meio de uma luta!", Color(1, 0.6, 0.5))
				return
			fechar_mapa()
			e3.call("viajar_ate")
			return
	if Vector2(w.x, w.z).length() <= Jogo.raio_mapa:
		Jogo.marcador_pessoal = w
