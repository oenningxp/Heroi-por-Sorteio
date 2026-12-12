extends Control

const UI := preload("res://scripts/tema.gd")
## Tela inicial: Continuar, Novo jogo, Carregar e Sair.
## Com "-- teste" vai direto para o prólogo; com "-- teste_cap=N" roda o capítulo N sozinho.

const PAPEL := Color(0.96, 0.91, 0.76)

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	size = get_viewport_rect().size
	Jogo.visible = false   # sem HUD (moedas, objetivo) na tela inicial
	var args := OS.get_cmdline_user_args()
	for a in args:
		if a.begins_with("foto_chefe="):
			_teste_capitulo(int(a.get_slice("=", 1)), false)
			Progresso.flags["foto"] = true
			Progresso.flags["foto_chefe"] = true
			return
		if a.begins_with("foto_cap="):
			Progresso.flags["foto"] = true
			_teste_capitulo(int(a.get_slice("=", 1)), false)
			Progresso.flags["foto"] = true
			return
		if a.begins_with("teste_cap="):
			_teste_capitulo(int(a.get_slice("=", 1)))
			return
	if "teste" in args or FileAccess.file_exists("res://_tmp/capturar.txt"):
		Progresso.novo_jogo()
		get_tree().change_scene_to_file.call_deferred("res://cenas/pedraluz.tscn")
		return
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	Jogo.objetivo("")
	Som.musica("titulo")
	_fundo()
	var caixa := VBoxContainer.new()
	caixa.anchor_left = 0.5
	caixa.anchor_right = 0.5
	caixa.anchor_top = 0.5
	caixa.anchor_bottom = 0.5
	caixa.offset_left = -260
	caixa.offset_right = 260
	caixa.offset_top = -40
	caixa.add_theme_constant_override("separation", 12)
	add_child(caixa)
	var primeiro: Button = null
	if Progresso.existe_save(0):
		primeiro = _botao(caixa, "Continuar", func(): Progresso.carregar(0))
		var l := Label.new()
		l.text = Progresso.resumo_save(0)
		l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		l.add_theme_font_size_override("font_size", 16)
		l.add_theme_color_override("font_color", Color(1, 0.95, 0.85))
		caixa.add_child(l)
	var novo := _botao(caixa, "Novo jogo", func():
		Progresso.novo_jogo()
		get_tree().change_scene_to_file("res://cenas/pedraluz.tscn"))
	if primeiro == null:
		primeiro = novo
	for slot in [1, 2, 3]:
		if Progresso.existe_save(slot):
			_botao(caixa, "Carregar espaço %d — %s" % [slot, Progresso.resumo_save(slot)], func(): Progresso.carregar(slot))
	_botao(caixa, "Escolher capítulo", _escolher_capitulo)
	_botao(caixa, "Sair", func(): get_tree().quit())
	primeiro.grab_focus()

func _fundo() -> void:
	var g := Gradient.new()
	g.set_color(0, Color(0.24, 0.42, 0.78))
	g.set_color(1, Color(0.98, 0.72, 0.5))
	var gt := GradientTexture2D.new()
	gt.gradient = g
	gt.fill_from = Vector2(0.5, 0)
	gt.fill_to = Vector2(0.5, 1)
	var tr := TextureRect.new()
	tr.texture = gt
	tr.set_anchors_preset(Control.PRESET_FULL_RECT)
	tr.stretch_mode = TextureRect.STRETCH_SCALE
	add_child(tr)
	var t := Label.new()
	t.text = "Herói por Sorteio"
	t.add_theme_font_size_override("font_size", 96)
	t.add_theme_font_override("font", UI.fonte_titulo(800))
	t.add_theme_color_override("font_color", Color(1, 0.9, 0.5))
	t.add_theme_color_override("font_outline_color", Color(0.25, 0.1, 0.2))
	t.add_theme_constant_override("outline_size", 22)
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	t.anchor_right = 1.0
	t.anchor_top = 0.14
	add_child(t)
	var s := Label.new()
	s.text = "Ninguém pediu pra ser herói. Muito menos ele."
	s.add_theme_font_size_override("font_size", 26)
	s.add_theme_font_override("font", UI.fonte(700))
	s.add_theme_color_override("font_color", Color(1, 1, 1))
	s.add_theme_color_override("font_outline_color", Color(0.25, 0.1, 0.2))
	s.add_theme_constant_override("outline_size", 10)
	s.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	s.anchor_right = 1.0
	s.anchor_top = 0.32
	add_child(s)
	var tw := create_tween().set_loops()
	tw.tween_property(t, "position:y", t.position.y - 8, 1.4).set_trans(Tween.TRANS_SINE)
	tw.tween_property(t, "position:y", t.position.y, 1.4).set_trans(Tween.TRANS_SINE)

func _botao(pai: Control, texto: String, acao: Callable) -> Button:
	var b := Button.new()
	b.text = texto
	b.add_theme_font_size_override("font_size", 23)
	b.custom_minimum_size = Vector2(0, 52)
	b.pressed.connect(func(): Som.efeito("ui_confirma", -4.0, 0.0))
	b.pressed.connect(acao)
	pai.add_child(b)
	return b

## Teste automático de um capítulo: grupo completo, nível adequado, capítulos anteriores feitos.
## Lista de capítulos para pular direto (começa com o grupo completo e o nível do capítulo).
func _escolher_capitulo() -> void:
	var fundo := ColorRect.new()
	fundo.color = Color(0.02, 0.02, 0.06, 0.8)
	fundo.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(fundo)
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", UI.painel(0.95, 14, 0.7, 26))
	p.anchor_left = 0.5
	p.anchor_right = 0.5
	p.anchor_top = 0.5
	p.anchor_bottom = 0.5
	p.offset_left = -330
	p.offset_right = 330
	p.offset_top = -300
	p.offset_bottom = 300
	fundo.add_child(p)
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 10)
	p.add_child(vb)
	var t := UI.rotulo(30, UI.OURO, true)
	t.text = "Escolher capítulo"
	vb.add_child(t)
	var grade := GridContainer.new()
	grade.columns = 2
	grade.add_theme_constant_override("h_separation", 10)
	grade.add_theme_constant_override("v_separation", 8)
	vb.add_child(grade)
	var nomes := {}
	for id in Progresso.REINOS:
		nomes[int(Progresso.REINOS[id]["cap"])] = String(Progresso.REINOS[id]["nome"])
	nomes[6] = "Pedraluz (cerco)"
	nomes[11] = "Final: Rei Demônio"
	nomes[12] = "Epílogo"
	var primeiro: Button = null
	for n in range(1, 13):
		var b := Button.new()
		b.text = ("Cap. %d · %s" % [n, nomes.get(n, "?")]) if n <= 10 else String(nomes[n])
		b.custom_minimum_size = Vector2(290, 44)
		b.alignment = HORIZONTAL_ALIGNMENT_LEFT
		b.pressed.connect(func(): _teste_capitulo(n, false))
		grade.add_child(b)
		if primeiro == null:
			primeiro = b
	var voltar := Button.new()
	voltar.text = "Voltar"
	voltar.pressed.connect(fundo.queue_free)
	vb.add_child(voltar)
	primeiro.grab_focus()

func _teste_capitulo(n: int, teste: bool = true) -> void:
	Progresso.novo_jogo()
	Jogo.etapa = 10
	Jogo.membros = ["Celestina", "Lira", "Hilda"]
	for c in range(1, n):
		Progresso.capitulos_feitos.append(c)
	if n > 6:
		for c in [1, 2, 3, 4, 5]:
			if not c in Progresso.capitulos_feitos:
				Progresso.capitulos_feitos.append(c)
	Progresso.nivel = 1 + n * 2
	Jogo.nivel = Progresso.nivel
	var reino := "pedraluz"
	for id in Progresso.REINOS:
		if int(Progresso.REINOS[id]["cap"]) == n:
			reino = id
	if n == 6 or n == 11:
		reino = "pedraluz" if n == 6 else "crepusculo"
	if n == 12:
		# epílogo
		reino = "pedraluz"
		Progresso.flags["epilogo"] = "perdoar"
		for c in range(1, 12):
			if not c in Progresso.capitulos_feitos:
				Progresso.capitulos_feitos.append(c)
	if teste:
		Progresso.flags["teste_cap"] = n
	Progresso.reino = reino
	if reino == "pedraluz":
		get_tree().change_scene_to_file.call_deferred("res://cenas/pedraluz.tscn")
	else:
		get_tree().change_scene_to_file.call_deferred("res://cenas/reino.tscn")
