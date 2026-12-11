extends Control

const UI := preload("res://scripts/tema.gd")
## Navegação na tela: minimapa (canto superior direito, gira com a câmera), bússola no topo
## (direção e distância do objetivo e do ponto marcado), nome do lugar ao chegar perto,
## e o mapa do reino em tela cheia (tecla M / Select) com ponto marcado e viagem rápida pelas estátuas.

const TAM := 180.0          # diâmetro do minimapa em pixels
const ESCALA_MINI := 2.4    # pixels por metro no minimapa
const COR_OBJETIVO := Color(1.0, 0.82, 0.3)
const COR_MARCA := Color(0.45, 1.0, 0.55)

var mapa_aberto := false
var _mini: Control
var _mini_moldura: Control
var _mini_anel: Control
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
	# minimapa redondo: a moldura desenha o círculo e recorta o mapa (clip_children)
	_mini_moldura = Control.new()
	_mini_moldura.anchor_left = 1.0
	_mini_moldura.anchor_right = 1.0
	_mini_moldura.offset_left = -TAM - 26
	_mini_moldura.offset_right = -26
	_mini_moldura.offset_top = 22
	_mini_moldura.offset_bottom = 22 + TAM
	_mini_moldura.clip_children = CanvasItem.CLIP_CHILDREN_ONLY
	_mini_moldura.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_mini_moldura.draw.connect(func(): _mini_moldura.draw_circle(Vector2(TAM, TAM) / 2.0, TAM / 2.0, Color.WHITE))
	add_child(_mini_moldura)
	_mini = Control.new()
	_mini.set_anchors_preset(Control.PRESET_FULL_RECT)
	_mini.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_mini.draw.connect(_desenhar_mini)
	_mini_moldura.add_child(_mini)
	_mini_anel = Control.new()
	_mini_anel.anchor_left = 1.0
	_mini_anel.anchor_right = 1.0
	_mini_anel.offset_left = -TAM - 26
	_mini_anel.offset_right = -26
	_mini_anel.offset_top = 22
	_mini_anel.offset_bottom = 22 + TAM
	_mini_anel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_mini_anel.draw.connect(_desenhar_anel)
	add_child(_mini_anel)
	_bussola = Control.new()
	_bussola.anchor_left = 0.5
	_bussola.anchor_right = 0.5
	_bussola.offset_left = -260
	_bussola.offset_right = 260
	_bussola.offset_top = 16
	_bussola.offset_bottom = 70
	_bussola.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bussola.draw.connect(_desenhar_bussola)
	add_child(_bussola)
	_banner = UI.rotulo(38, Color(1, 0.95, 0.84), true, 10)
	_banner.anchor_left = 0.5
	_banner.anchor_right = 0.5
	_banner.anchor_top = 0.23
	_banner.offset_left = -500
	_banner.offset_right = 500
	_banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	var enfeite := Control.new()
	enfeite.set_anchors_preset(Control.PRESET_FULL_RECT)
	enfeite.draw.connect(func():
		var w := _banner.size.x
		var y := _banner.size.y + 6
		var meio := w / 2.0
		enfeite.draw_line(Vector2(meio - 170, y), Vector2(meio - 14, y), Color(1, 0.85, 0.5, 0.8), 2.0, true)
		enfeite.draw_line(Vector2(meio + 14, y), Vector2(meio + 170, y), Color(1, 0.85, 0.5, 0.8), 2.0, true)
		UI.desenhar_losango(enfeite, Vector2(meio, y), 6.0, UI.OURO))
	_banner.add_child(enfeite)
	_banner.modulate.a = 0.0
	add_child(_banner)
	_mapa = Control.new()
	_mapa.set_anchors_preset(Control.PRESET_FULL_RECT)
	_mapa.visible = false
	_mapa.mouse_filter = Control.MOUSE_FILTER_STOP
	_mapa.draw.connect(_desenhar_mapa)
	_mapa.gui_input.connect(_clique_mapa)
	add_child(_mapa)
	_legenda = UI.rotulo(17, UI.TINTA)
	_legenda.position = Vector2(30, 90)
	_legenda.text = "LEGENDA\n▲ você\n◆ objetivo (dourado)\n◆ ponto marcado (verde)\n▲ estátua de viagem (azul)\n$ loja\nZ pousada\n! missão\n● inimigo (vermelho)\n\nClique: marcar ponto\nBotão direito: apagar marca\nClique numa estátua ativa: viajar\nM / Select / Esc: fechar"
	_mapa.add_child(_legenda)

func _jogo_ativo() -> bool:
	return Jogo.jogador != null and is_instance_valid(Jogo.jogador) and Jogo.jogador.is_inside_tree()

func _process(delta: float) -> void:
	var tela := get_viewport_rect().size
	if size != tela or position != Vector2.ZERO:
		position = Vector2.ZERO
		size = tela
	var ativo := _jogo_ativo()
	if ativo:
		Jogo.em_interior = absf(Jogo.jogador.global_position.x) > 300.0 or absf(Jogo.jogador.global_position.z) > 1000.0
	_mini_moldura.visible = ativo and not Jogo.em_interior and int(Config.v("minimapa")) == 1 and not mapa_aberto and Jogo.visible
	_mini_anel.visible = _mini_moldura.visible
	_bussola.visible = ativo and not Jogo.em_interior and not mapa_aberto
	if ativo:
		_mini.queue_redraw()
		_mini_anel.queue_redraw()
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

func _alfinete(alvo: Control, s: Vector2, _simbolo: String, cor: Color) -> void:
	alvo.draw_circle(s, 11.0, Color(0.06, 0.05, 0.1, 0.85))
	UI.desenhar_losango(alvo, s, 7.0, cor)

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
	_mini.draw_rect(Rect2(Vector2.ZERO, Vector2(TAM, TAM)), Jogo.cor_chao.darkened(0.25))
	# borda do reino
	var borda := _para_tela(Vector3.ZERO, j.global_position, ESCALA_MINI, meio, true)
	_mini.draw_arc(borda, Jogo.raio_mapa * ESCALA_MINI, 0, TAU, 96, Color(0.1, 0.08, 0.1, 0.6), 4.0)
	_desenhar_formas(_mini, j.global_position, ESCALA_MINI, meio, true)
	_icones(_mini, j.global_position, ESCALA_MINI, meio, true, TAM * 0.5)
	var modelo: Node3D = j.get("modelo")
	var ang := -(modelo.rotation.y - float(j.get("_yaw")))
	_seta_jogador(_mini, meio, ang, 10.0)

## Anel dourado do minimapa, com o "N" girando junto com a câmera.
func _desenhar_anel() -> void:
	if not _jogo_ativo():
		return
	var meio := Vector2(TAM, TAM) / 2.0
	var r := TAM / 2.0
	_mini_anel.draw_arc(meio, r - 1.0, 0, TAU, 96, Color(0.04, 0.03, 0.08, 0.9), 5.0, true)
	_mini_anel.draw_arc(meio, r - 2.0, 0, TAU, 96, Color(UI.OURO.r, UI.OURO.g, UI.OURO.b, 0.85), 2.0, true)
	_mini_anel.draw_arc(meio, r - 7.0, 0, TAU, 96, Color(1, 1, 1, 0.12), 1.0, true)
	var yaw: float = Jogo.jogador.get("_yaw")
	var dn := Vector2(0, -1).rotated(yaw)
	var pn := meio + dn * (r - 2.0)
	_mini_anel.draw_circle(pn, 11.0, Color(0.06, 0.05, 0.1, 0.95))
	_mini_anel.draw_arc(pn, 11.0, 0, TAU, 24, UI.OURO, 1.5, true)
	_mini_anel.draw_string(UI.fonte_titulo(), pn + Vector2(-11, 6), "N", HORIZONTAL_ALIGNMENT_CENTER, 22, 15, UI.OURO)

# ------------------------------------------------------------------ bússola
func _desenhar_bussola() -> void:
	if not _jogo_ativo():
		return
	var j: Node3D = Jogo.jogador
	var w := _bussola.size.x
	var yaw: float = j.get("_yaw")
	var fonte := UI.fonte(800)
	var faixa := StyleBoxFlat.new()
	faixa.bg_color = Color(0.04, 0.03, 0.08, 0.38)
	faixa.set_corner_radius_all(13)
	faixa.anti_aliasing = true
	_bussola.draw_style_box(faixa, Rect2(Vector2(0, 2), Vector2(w, 26)))
	# risquinhos a cada 15°
	for k in range(24):
		var ang := k * PI / 12.0
		var d := angle_difference(yaw, -ang)
		if absf(d) < PI / 2.0:
			var x := w / 2.0 - d / (PI / 2.0) * (w / 2.0 - 14.0)
			var a := 1.0 - absf(d) / (PI / 2.0)
			_bussola.draw_line(Vector2(x, 20), Vector2(x, 25), Color(1, 1, 1, 0.35 * a), 1.0)
	var pontos := {"N": 0.0, "NE": -PI / 4.0, "L": -PI / 2.0, "SE": -PI * 0.75, "S": PI, "SO": PI * 0.75, "O": PI / 2.0, "NO": PI / 4.0}
	for nome in pontos:
		var d := angle_difference(yaw, float(pontos[nome]))
		if absf(d) < PI / 2.0:
			var x := w / 2.0 - d / (PI / 2.0) * (w / 2.0 - 14.0)
			var grande := String(nome).length() == 1
			var a := 1.0 - absf(d) / (PI / 2.0) * 0.7
			var cor := (UI.OURO if nome == "N" else Color(1, 0.97, 0.9)) if grande else Color(0.85, 0.84, 0.9)
			_bussola.draw_string(fonte, Vector2(x - 20, 21), nome, HORIZONTAL_ALIGNMENT_CENTER, 40, 16 if grande else 12, Color(cor.r, cor.g, cor.b, a))
	_bussola.draw_line(Vector2(w / 2.0, 0), Vector2(w / 2.0, 6), UI.OURO, 2.0)
	for par in [[Jogo.objetivo_pos, COR_OBJETIVO], [Jogo.marcador_pessoal, COR_MARCA]]:
		if par[0] == null or Jogo.em_interior:
			continue
		var alvo: Vector3 = par[0]
		var v := alvo - j.global_position
		var ang := atan2(-v.x, -v.z)
		var d := angle_difference(yaw, ang)
		var x := w / 2.0 - clampf(d / (PI / 2.0), -1.0, 1.0) * (w / 2.0 - 14.0)
		UI.desenhar_losango(_bussola, Vector2(x, 15), 7.0, par[1])
		_bussola.draw_string(fonte, Vector2(x - 40, 46), "%d m" % int(Vector2(v.x, v.z).length()), HORIZONTAL_ALIGNMENT_CENTER, 80, 13, par[1])

# ------------------------------------------------------------------ mapa do reino
func _desenhar_mapa() -> void:
	if not _jogo_ativo():
		return
	var tela := _mapa.size
	_mapa.draw_rect(Rect2(Vector2.ZERO, tela), Color(0.03, 0.03, 0.07, 0.86))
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
	_mapa.draw_string(UI.fonte_titulo(), Vector2(meio.x - 300, meio.y - lado / 2.0 - 30), Jogo.nome_lugar, HORIZONTAL_ALIGNMENT_CENTER, 600, 32, UI.OURO)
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
