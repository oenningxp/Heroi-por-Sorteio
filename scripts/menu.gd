extends CanvasLayer
## Menu do jogo (autoload "Menu"): abre com Esc / Start e pausa tudo.
## Abas: Diário, Grupo, Habilidades, Mochila, Mapa e Sistema.
## Também mostra a loja dos mercadores e as perguntas de escolha (escolha()).

signal _escolheu(i: int)

const UI := preload("res://scripts/tema.gd")
const TINTA := Color(0.94, 0.92, 0.98)
const TINTA_2 := Color(0.72, 0.7, 0.82)
const OURO := Color(1.0, 0.84, 0.5)
const NOMES_ABAS := ["Diário", "Grupo", "Habilidades", "Mochila", "Mapa", "Sistema", "Opções"]
const DESC_ABAS := ["Missões em andamento e concluídas", "Dario, equipamento e companheiras", "Pontos e habilidades de cada um",
	"Itens, poções e equipamentos", "Viajar entre os reinos", "Salvar, carregar e sair", "Gráficos, câmera e interface"]

var aberto := false
var _raiz: Control
var _abas: TabContainer
var _diario: VBoxContainer
var _grupo: VBoxContainer
var _hab: VBoxContainer
var _mochila: VBoxContainer
var _mapa: Control
var _sistema: VBoxContainer
var _opcoes: VBoxContainer
var _quem_hab := "Dario"
var _loja: Control = null
var _pergunta: Control = null
var _botoes_abas: Array = []
var _cab_titulo: Label
var _cab_desc: Label
var _rodape: Label

func _ready() -> void:
	layer = 20
	process_mode = Node.PROCESS_MODE_ALWAYS
	_raiz = Control.new()
	_raiz.set_anchors_preset(Control.PRESET_FULL_RECT)
	_raiz.visible = false
	add_child(_raiz)
	# fundo: o jogo desfocado e escurecido atrás
	var desfoque := ColorRect.new()
	desfoque.set_anchors_preset(Control.PRESET_FULL_RECT)
	var sh := Shader.new()
	sh.code = "shader_type canvas_item;\nuniform sampler2D tela : hint_screen_texture, filter_linear_mipmap;\nvoid fragment() {\n\tvec3 c = textureLod(tela, SCREEN_UV, 3.0).rgb;\n\tfloat v = 1.0 - smoothstep(0.35, 1.0, length(SCREEN_UV - 0.5) * 1.2);\n\tCOLOR = vec4(mix(vec3(0.02, 0.02, 0.06), c * vec3(0.42, 0.42, 0.55), 0.55 + 0.45 * v), 1.0);\n}"
	var mat := ShaderMaterial.new()
	mat.shader = sh
	desfoque.material = mat
	_raiz.add_child(desfoque)
	var corpo := HBoxContainer.new()
	corpo.set_anchors_preset(Control.PRESET_FULL_RECT)
	corpo.offset_left = 48
	corpo.offset_right = -48
	corpo.offset_top = 40
	corpo.offset_bottom = -40
	corpo.add_theme_constant_override("separation", 28)
	_raiz.add_child(corpo)
	# coluna da esquerda: nome do jogo e abas
	var lateral := VBoxContainer.new()
	lateral.custom_minimum_size = Vector2(250, 0)
	lateral.add_theme_constant_override("separation", 6)
	corpo.add_child(lateral)
	var logo := UI.rotulo(26, OURO, true)
	logo.text = "HERÓI POR\nSORTEIO"
	lateral.add_child(logo)
	var fio := ColorRect.new()
	fio.color = Color(OURO.r, OURO.g, OURO.b, 0.4)
	fio.custom_minimum_size = Vector2(0, 2)
	lateral.add_child(fio)
	var espaco := Control.new()
	espaco.custom_minimum_size = Vector2(0, 10)
	lateral.add_child(espaco)
	for i in NOMES_ABAS.size():
		var b := Button.new()
		b.text = "   " + NOMES_ABAS[i]
		b.alignment = HORIZONTAL_ALIGNMENT_LEFT
		b.toggle_mode = true
		b.custom_minimum_size = Vector2(0, 46)
		b.add_theme_font_size_override("font_size", 19)
		b.add_theme_stylebox_override("normal", _estilo_aba(false))
		b.add_theme_stylebox_override("hover", _estilo_aba(false, true))
		b.add_theme_stylebox_override("pressed", _estilo_aba(true))
		b.add_theme_stylebox_override("hover_pressed", _estilo_aba(true))
		b.add_theme_color_override("font_pressed_color", Color(1, 0.95, 0.82))
		b.add_theme_color_override("font_hover_pressed_color", Color(1, 0.95, 0.82))
		b.add_theme_color_override("font_color", TINTA_2)
		b.pressed.connect(func(): _ir_aba(i))
		lateral.add_child(b)
		_botoes_abas.append(b)
	var empurra := Control.new()
	empurra.size_flags_vertical = Control.SIZE_EXPAND_FILL
	lateral.add_child(empurra)
	_rodape = UI.rotulo(15, TINTA_2)
	lateral.add_child(_rodape)
	var dica := UI.rotulo(13, Color(TINTA_2.r, TINTA_2.g, TINTA_2.b, 0.7))
	dica.text = "Esc / Start: voltar ao jogo"
	lateral.add_child(dica)
	# painel da direita: cabeçalho + conteúdo
	var painel := _painel()
	painel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	corpo.add_child(painel)
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 4)
	painel.add_child(vb)
	_cab_titulo = UI.rotulo(34, OURO, true)
	vb.add_child(_cab_titulo)
	_cab_desc = UI.rotulo(16, TINTA_2)
	vb.add_child(_cab_desc)
	var fio2 := ColorRect.new()
	fio2.color = Color(OURO.r, OURO.g, OURO.b, 0.25)
	fio2.custom_minimum_size = Vector2(0, 1)
	vb.add_child(fio2)
	var esp2 := Control.new()
	esp2.custom_minimum_size = Vector2(0, 8)
	vb.add_child(esp2)
	_abas = TabContainer.new()
	_abas.tabs_visible = false
	_abas.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_abas.add_theme_stylebox_override("panel", StyleBoxEmpty.new())
	vb.add_child(_abas)
	_diario = _aba("Diário")
	_grupo = _aba("Grupo")
	_hab = _aba("Habilidades")
	_mochila = _aba("Mochila")
	_mapa = Control.new()
	_mapa.name = "Mapa"
	_mapa.custom_minimum_size = Vector2(600, 420)
	_abas.add_child(_mapa)
	_sistema = _aba("Sistema")
	_opcoes = _aba("Opções")
	_abas.tab_changed.connect(func(_i): _atualizar())

func _estilo_aba(ativa: bool, hover: bool = false) -> StyleBoxFlat:
	var e := StyleBoxFlat.new()
	e.bg_color = Color(OURO.r, OURO.g, OURO.b, 0.16) if ativa else (Color(1, 1, 1, 0.06) if hover else Color(0, 0, 0, 0))
	e.border_color = OURO
	e.border_width_left = 4 if ativa else 0
	e.set_corner_radius_all(6)
	e.content_margin_left = 12
	e.anti_aliasing = true
	return e

func _ir_aba(i: int) -> void:
	if _abas.current_tab != i:
		Som.efeito("ui_seleciona", -6.0, 0.0)
	_abas.current_tab = i
	for k in _botoes_abas.size():
		(_botoes_abas[k] as Button).set_pressed_no_signal(k == i)
	_cab_titulo.text = NOMES_ABAS[i]
	_cab_desc.text = DESC_ABAS[i]
	_rodape.text = "Dia %d  ·  Nível %d  ·  %d moedas" % [Progresso.dia, Progresso.nivel, Jogo.moedas]

func _painel() -> PanelContainer:
	var p := PanelContainer.new()
	var e := UI.painel(0.88, 14, 0.5, 26)
	e.content_margin_top = 22
	p.add_theme_stylebox_override("panel", e)
	return p

func _aba(nome: String) -> VBoxContainer:
	var sc := ScrollContainer.new()
	sc.name = nome
	sc.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_abas.add_child(sc)
	var vb := VBoxContainer.new()
	vb.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	vb.add_theme_constant_override("separation", 8)
	sc.add_child(vb)
	return vb

func _texto(pai: Control, t: String, tam: int = 20, cor: Color = TINTA) -> Label:
	var l := Label.new()
	l.text = t
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	l.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if tam >= 24:
		l.add_theme_font_override("font", UI.fonte_titulo())
		cor = OURO if cor == TINTA else cor
	l.add_theme_font_size_override("font_size", tam)
	l.add_theme_color_override("font_color", cor)
	pai.add_child(l)
	return l

func _botao(pai: Control, t: String, acao: Callable, ativo: bool = true) -> Button:
	var b := Button.new()
	b.text = t
	b.disabled = not ativo
	b.add_theme_font_size_override("font_size", 19)
	b.pressed.connect(func(): Som.efeito("ui_clique", -5.0, 0.0))
	b.pressed.connect(acao)
	pai.add_child(b)
	return b

func _limpar(n: Node) -> void:
	for c in n.get_children():
		c.queue_free()

# ------------------------------------------------------------------ abrir / fechar
func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("pausar"):
		if _pergunta:
			return
		if _loja:
			fechar_loja()
		elif aberto:
			fechar()
		elif Jogo.jogador and not Dialogo.ativo and not (Jogo.hud_nav and Jogo.hud_nav.mapa_aberto):
			abrir()
		get_viewport().set_input_as_handled()

func abrir(aba: int = 0) -> void:
	Som.efeito("ui_abre", -4.0, 0.0)
	aberto = true
	_raiz.visible = true
	get_tree().paused = true
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	_ir_aba(aba)
	_atualizar()
	(_botoes_abas[aba] as Button).grab_focus()

func fechar() -> void:
	Som.efeito("ui_fecha", -4.0, 0.0)
	aberto = false
	_raiz.visible = false
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _atualizar() -> void:
	match _abas.current_tab:
		0: _montar_diario()
		1: _montar_grupo()
		2: _montar_hab()
		3: _montar_mochila()
		4: _montar_mapa()
		5: _montar_sistema()
		6: _montar_opcoes()

# ------------------------------------------------------------------ abas
func _montar_diario() -> void:
	_limpar(_diario)
	_texto(_diario, "Dia %d  •  Nível %d (%d / %d XP)  •  %d moedas" % [Progresso.dia, Progresso.nivel, Progresso.xp, Progresso.xp_para(Progresso.nivel), Jogo.moedas], 20, TINTA_2)
	var ativas := []
	var feitas := []
	for id in Progresso.missoes:
		var m: Dictionary = Progresso.missoes[id]
		(ativas if m["estado"] == "ativa" else feitas).append(m)
	ativas.sort_custom(func(a, b): return a["principal"] and not b["principal"])
	_texto(_diario, "Em andamento", 26)
	if ativas.is_empty():
		_texto(_diario, "Nada por agora. Abra o Mapa e escolha um reino.", 19)
	for m in ativas:
		_texto(_diario, ("★ " if m["principal"] else "• ") + String(m["titulo"]) + ("" if int(m["cap"]) <= 0 else "  (Cap. %d)" % int(m["cap"])), 21)
		_texto(_diario, "     " + String(m["objetivo"]), 18, TINTA_2)
	if not feitas.is_empty():
		_texto(_diario, "Concluídas", 24)
		for m in feitas:
			_texto(_diario, "✓ " + String(m["titulo"]), 18, Color(0.6, 0.85, 0.6))

func _montar_grupo() -> void:
	_limpar(_grupo)
	var j := Jogo.jogador
	if j:
		_texto(_grupo, "Dario — vida %d / %d  •  dano x%.2f  •  crítico %d%%" % [int(j.get("vida")), int(j.get("vida_max")), Progresso.mult_dano(), int(float(j.get("chance_critico")) * 100.0)], 21)
	for slot in ["arma", "armadura", "amuleto"]:
		var id: String = Progresso.equipado.get(slot, "")
		var nome := "(nada)" if id == "" else String(Progresso.ITENS[id]["nome"])
		_texto(_grupo, "   %s: %s" % [slot.capitalize(), nome], 19)
	_texto(_grupo, "", 8)
	for nome in Jogo.membros:
		var linha: String = String(nome) + ": "
		match nome:
			"Celestina": linha += "cura e revive sozinha (cobrando)."
			"Lira": linha += "Cataclisma Estelar " + ("disponível" if not Jogo.cataclisma_usado else "já usado hoje (muda)") + "."
			"Hilda": linha += "ronca e segura os inimigos sozinha."
		_texto(_grupo, linha, 19)
	if Jogo.membros.is_empty():
		_texto(_grupo, "O Dario ainda está sozinho.", 19)

func _montar_hab() -> void:
	_limpar(_hab)
	var linha := HBoxContainer.new()
	_hab.add_child(linha)
	for quem in ["Dario"] + Jogo.membros:
		var b := _botao(linha, "%s (%d)" % [quem, int(Progresso.pontos.get(quem, 0))], func():
			_quem_hab = quem
			_montar_hab())
		b.toggle_mode = true
		b.button_pressed = quem == _quem_hab
	var area: String = Progresso.AREA_DE.get(_quem_hab, "todas")
	_texto(_hab, "%s aprende: %s  •  pontos: %d" % [_quem_hab, "qualquer habilidade" if _quem_hab == "Dario" else area, int(Progresso.pontos.get(_quem_hab, 0))], 19, TINTA_2)
	for id in Progresso.HABILIDADES:
		var h: Dictionary = Progresso.HABILIDADES[id]
		if _quem_hab != "Dario" and h["area"] != area:
			continue
		var caixa := HBoxContainer.new()
		_hab.add_child(caixa)
		var ja := Progresso.tem(_quem_hab, id)
		var b := _botao(caixa, ("✓ " if ja else "") + String(h["nome"]) + ("" if ja else "  [%d]" % int(h["custo"])), func():
			if Progresso.aprender(_quem_hab, id):
				_montar_hab(), Progresso.pode_aprender(_quem_hab, id))
		b.custom_minimum_size = Vector2(300, 0)
		_texto(caixa, "  (%s) %s" % [h["area"], h["desc"]], 17)

func _montar_mochila() -> void:
	_limpar(_mochila)
	if Progresso.mochila.is_empty():
		_texto(_mochila, "Mochila vazia. (A Celestina jura que não pegou nada.)", 19)
	for id in Progresso.mochila:
		if not Progresso.ITENS.has(id):
			continue
		var it: Dictionary = Progresso.ITENS[id]
		var caixa := HBoxContainer.new()
		_mochila.add_child(caixa)
		var equip: bool = Progresso.equipado.get(String(it["tipo"]), "") == id
		var rotulo := "%s x%d%s" % [it["nome"], int(Progresso.mochila[id]), "  (equipado)" if equip else ""]
		var acao := "Usar" if it["tipo"] == "consumivel" else ("Equipar" if it["tipo"] in ["arma", "armadura", "amuleto"] else "")
		var l := _texto(caixa, rotulo, 19)
		l.custom_minimum_size = Vector2(330, 0)
		if acao != "":
			_botao(caixa, acao, func():
				Progresso.usar(id)
				_montar_mochila(), not equip)
		_texto(caixa, "   " + String(it["desc"]), 16, TINTA_2)

func _montar_mapa() -> void:
	_limpar(_mapa)
	var fundo := Control.new()
	fundo.set_anchors_preset(Control.PRESET_FULL_RECT)
	fundo.draw.connect(func(): _pergaminho(fundo))
	_mapa.add_child(fundo)
	var titulo := _texto(_mapa, "Mapa do Reino — escolha para onde viajar", 22)
	titulo.position = Vector2(12, 6)
	var pode_viajar := not Jogo.combate and not Jogo.bloqueado
	for id in Progresso.REINOS:
		var r: Dictionary = Progresso.REINOS[id]
		var liberado := Progresso.reino_liberado(id)
		var cap := int(r["cap"])
		var nome := String(r["nome"])
		if cap > 0:
			nome = "%s\nCap. %d%s" % [nome, cap, " ✓" if Progresso.cap_feito(cap) else ""]
		var b := Button.new()
		b.text = nome if liberado else "???"
		b.disabled = not liberado or not pode_viajar or id == Progresso.reino
		b.add_theme_font_size_override("font_size", 16)
		b.anchor_left = r["mapa"].x
		b.anchor_top = r["mapa"].y
		b.anchor_right = r["mapa"].x
		b.anchor_bottom = r["mapa"].y
		b.offset_left = -80
		b.offset_right = 80
		b.offset_top = -26
		b.offset_bottom = 26
		b.pressed.connect(func():
			fechar()
			Progresso.viajar(id))
		_mapa.add_child(b)
	if not pode_viajar:
		var l := _texto(_mapa, "Não dá para viajar agora (luta ou cena em andamento).", 18, Color(1, 0.55, 0.5))
		l.position = Vector2(12, 40)

func _montar_sistema() -> void:
	_limpar(_sistema)
	for slot in [1, 2, 3]:
		var caixa := HBoxContainer.new()
		_sistema.add_child(caixa)
		_botao(caixa, "Salvar no espaço %d" % slot, func():
			Progresso.salvar(slot)
			_montar_sistema(), not Jogo.combate and not Jogo.bloqueado)
		_botao(caixa, "Carregar", func():
			fechar()
			Progresso.carregar(slot), Progresso.existe_save(slot))
		_texto(caixa, "  " + Progresso.resumo_save(slot), 17)
	var caixa0 := HBoxContainer.new()
	_sistema.add_child(caixa0)
	_botao(caixa0, "Carregar o salvamento automático", func():
		fechar()
		Progresso.carregar(0), Progresso.existe_save(0))
	_texto(caixa0, "  " + Progresso.resumo_save(0), 17)
	_texto(_sistema, "", 8)
	_botao(_sistema, "Voltar ao jogo", fechar)
	_botao(_sistema, "Sair para a tela inicial", func():
		fechar()
		get_tree().change_scene_to_file("res://cenas/titulo.tscn"))
	_texto(_sistema, "\nControles: WASD/analógico andar • Shift correr • Espaço pular • clique/X atacar (segure para carregar) • botão direito/B rolar • Tab/R3 travar alvo • E interagir • Esc/Start menu", 16, TINTA_2)

## Mapa do mundo desenhado como pergaminho: rotas entre os reinos e rosa dos ventos.
func _pergaminho(c: Control) -> void:
	var t := c.size
	c.draw_rect(Rect2(Vector2.ZERO, t), Color(0.86, 0.77, 0.56))
	for i in range(6):
		c.draw_rect(Rect2(Vector2(i * 3, i * 3), t - Vector2(i * 6, i * 6)), Color(0.55, 0.38, 0.2, 0.12), false, 3.0)
	var pos := {}
	for id in Progresso.REINOS:
		pos[id] = Vector2(Progresso.REINOS[id]["mapa"].x * t.x, Progresso.REINOS[id]["mapa"].y * t.y)
	var tinta := Color(0.45, 0.28, 0.15, 0.7)
	for id in ["brumavale", "ferrovento", "mares", "solcaldo", "bosque"]:
		c.draw_dashed_line(pos["pedraluz"], pos[id], tinta, 3.0, 12.0)
	var linha := ["pedraluz", "picos", "gelo", "rubro", "crepusculo"]
	for i in range(linha.size() - 1):
		c.draw_dashed_line(pos[linha[i]], pos[linha[i + 1]], Color(0.6, 0.15, 0.15, 0.7), 3.0, 12.0)
	# rosa dos ventos
	var r := Vector2(t.x - 70, t.y - 70)
	for k in range(4):
		var d := Vector2.UP.rotated(k * PI / 2.0)
		c.draw_colored_polygon(PackedVector2Array([r + d * 40, r + d.rotated(PI / 2) * 8, r - d * 6, r + d.rotated(-PI / 2) * 8]), Color(0.4, 0.25, 0.12) if k == 0 else Color(0.55, 0.4, 0.25))
	c.draw_string(ThemeDB.fallback_font, r + Vector2(-6, -46), "N", HORIZONTAL_ALIGNMENT_LEFT, -1, 20, Color(0.35, 0.2, 0.1))

## Aba de opções: predefinições e cada configuração de gráfico separada.
func _montar_opcoes() -> void:
	_limpar(_opcoes)
	_texto(_opcoes, "Predefinições (dá para ajustar cada item depois):", 20, TINTA_2)
	var linha := HBoxContainer.new()
	_opcoes.add_child(linha)
	for nome in Config.PREDEF:
		_botao(linha, nome, func():
			Config.predefinicao(nome)
			_montar_opcoes())
	for g in Config.GRUPOS:
		var esp := Control.new()
		esp.custom_minimum_size = Vector2(0, 8)
		_opcoes.add_child(esp)
		_texto(_opcoes, String(g[0]), 24)
		for chave in g[1]:
			var o: Array = Config.OPCOES[chave]
			var caixa := HBoxContainer.new()
			_opcoes.add_child(caixa)
			var l := _texto(caixa, String(o[0]), 18)
			l.autowrap_mode = TextServer.AUTOWRAP_OFF
			l.size_flags_horizontal = Control.SIZE_FILL
			l.custom_minimum_size = Vector2(340, 0)
			if o[1] == "lista":
				var ob := OptionButton.new()
				for item in o[2]:
					ob.add_item(String(item))
				ob.selected = int(Config.v(chave))
				ob.add_theme_font_size_override("font_size", 17)
				ob.item_selected.connect(func(i): Config.definir(chave, i))
				caixa.add_child(ob)
			else:
				var lim: Array = o[2]
				var sl := HSlider.new()
				sl.min_value = lim[0]
				sl.max_value = lim[1]
				sl.step = lim[2]
				sl.value = float(Config.v(chave))
				sl.custom_minimum_size = Vector2(260, 24)
				sl.size_flags_vertical = Control.SIZE_SHRINK_CENTER
				var valor := _texto(caixa, "", 17)
				valor.autowrap_mode = TextServer.AUTOWRAP_OFF
				valor.custom_minimum_size = Vector2(80, 0)
				valor.size_flags_horizontal = Control.SIZE_FILL
				valor.add_theme_color_override("font_color", OURO)
				valor.text = _formatar(chave, sl.value)
				sl.value_changed.connect(func(x):
					valor.text = _formatar(chave, x)
					Config.definir(chave, x))
				caixa.add_child(sl)
				caixa.move_child(valor, caixa.get_child_count() - 1)

func _formatar(chave: String, x: float) -> String:
	match chave:
		"escala", "grama", "tremor", "vol_musica", "vol_efeitos":
			return "  %d%%" % int(round(x * 100.0))
		"sombra_dist", "distancia", "figurantes":
			return "  %d m" % int(x)
		"fov":
			return "  %d°" % int(x)
	return "  %s" % str(x)

# ------------------------------------------------------------------ loja
func abrir_loja(titulo: String, itens: Array) -> void:
	if _loja:
		return
	get_tree().paused = true
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var p := _painel()
	p.anchor_left = 0.25
	p.anchor_right = 0.75
	p.anchor_top = 0.15
	p.anchor_bottom = 0.85
	add_child(p)
	_loja = p
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 8)
	p.add_child(vb)
	_montar_loja(vb, titulo, itens)

func _montar_loja(vb: VBoxContainer, titulo: String, itens: Array) -> void:
	_limpar(vb)
	_texto(vb, titulo, 28)
	_texto(vb, "Suas moedas: %d" % Jogo.moedas, 20, OURO)
	var primeiro: Button = null
	for id in itens:
		var it: Dictionary = Progresso.ITENS[id]
		var caixa := HBoxContainer.new()
		vb.add_child(caixa)
		var b := _botao(caixa, "%s — %d moedas" % [it["nome"], int(it["preco"])], func():
			if Progresso.comprar(id):
				_montar_loja(vb, titulo, itens), Jogo.moedas >= int(it["preco"]))
		b.custom_minimum_size = Vector2(320, 0)
		if primeiro == null and not b.disabled:
			primeiro = b
		_texto(caixa, "  " + String(it["desc"]) + ("  (tem %d)" % Progresso.qtd(id) if Progresso.qtd(id) > 0 else ""), 16)
	var sair := _botao(vb, "Sair da loja", fechar_loja)
	(primeiro if primeiro else sair).grab_focus()

func fechar_loja() -> void:
	if _loja:
		_loja.queue_free()
		_loja = null
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

# ------------------------------------------------------------------ escolha
## Mostra uma pergunta com opções e devolve o índice escolhido (use com await).
func escolha(pergunta: String, opcoes: Array) -> int:
	if Dialogo.modo_teste:
		return 0
	get_tree().paused = true
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var p := _painel()
	p.anchor_left = 0.3
	p.anchor_right = 0.7
	p.anchor_top = 0.3
	p.anchor_bottom = 0.3
	add_child(p)
	_pergunta = p
	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 10)
	p.add_child(vb)
	var l := _texto(vb, pergunta, 24)
	l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	for i in opcoes.size():
		var b := _botao(vb, String(opcoes[i]), func(): _escolheu.emit(i))
		if i == 0:
			b.grab_focus()
	var r: int = await _escolheu
	p.queue_free()
	_pergunta = null
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	return r
