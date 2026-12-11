extends RefCounted
## Visual da interface: fontes (Nunito para texto, Cinzel para títulos), cores e o tema
## aplicado em todos os menus, botões, abas e controles.
## Uso: const UI := preload("res://scripts/tema.gd")

const OURO := Color(1.0, 0.84, 0.5)
const OURO_ESCURO := Color(0.62, 0.48, 0.24)
const TINTA := Color(0.94, 0.92, 0.98)       # texto principal (claro)
const TINTA_2 := Color(0.72, 0.7, 0.82)      # texto secundário
const FUNDO := Color(0.06, 0.07, 0.13, 0.82) # painéis
const FUNDO_2 := Color(0.12, 0.13, 0.22, 0.95)
const CONTORNO := Color(0.04, 0.03, 0.08)
const VERDE := Color(0.55, 0.88, 0.55)
const VERMELHO := Color(1.0, 0.45, 0.42)

static var _cache := {}

## Carrega a fonte importada; se ainda não foi importada pelo Godot, lê o .ttf direto.
static func _arquivo_fonte(p: String) -> Font:
	if ResourceLoader.exists(p):
		return load(p)
	if FileAccess.file_exists(p):
		var f := FontFile.new()
		if f.load_dynamic_font(p) == OK:
			return f
	return null

static func fonte(peso: int = 600) -> Font:
	var k := "n%d" % peso
	if _cache.has(k):
		return _cache[k]
	var base = _arquivo_fonte("res://assets/fontes/Nunito.ttf")
	if base == null:
		return ThemeDB.fallback_font
	var f := FontVariation.new()
	f.base_font = base
	f.variation_opentype = {TextServerManager.get_primary_interface().name_to_tag("wght"): peso}
	_cache[k] = f
	return f

static func fonte_titulo(peso: int = 700) -> Font:
	var k := "c%d" % peso
	if _cache.has(k):
		return _cache[k]
	var base = _arquivo_fonte("res://assets/fontes/Cinzel.ttf")
	if base == null:
		return fonte(800)
	var f := FontVariation.new()
	f.base_font = base
	f.variation_opentype = {TextServerManager.get_primary_interface().name_to_tag("wght"): peso}
	_cache[k] = f
	return f

## Painel escuro translúcido com fio dourado.
static func painel(alfa: float = 0.82, raio: int = 12, borda: float = 0.55, margem: int = 18) -> StyleBoxFlat:
	var e := StyleBoxFlat.new()
	e.bg_color = Color(FUNDO.r, FUNDO.g, FUNDO.b, alfa)
	e.border_color = Color(OURO.r, OURO.g, OURO.b, borda)
	e.set_border_width_all(2 if borda > 0.0 else 0)
	e.set_corner_radius_all(raio)
	e.set_content_margin_all(margem)
	e.shadow_color = Color(0, 0, 0, 0.25)
	e.shadow_size = 8
	e.anti_aliasing = true
	return e

static func _caixa(fundo: Color, borda: Color, largura: int = 2, raio: int = 8, mh: int = 16, mv: int = 8) -> StyleBoxFlat:
	var e := StyleBoxFlat.new()
	e.bg_color = fundo
	e.border_color = borda
	e.set_border_width_all(largura)
	e.set_corner_radius_all(raio)
	e.content_margin_left = mh
	e.content_margin_right = mh
	e.content_margin_top = mv
	e.content_margin_bottom = mv
	e.anti_aliasing = true
	return e

## Rótulo pronto (texto claro com contorno leve, para ficar legível sobre o mundo).
static func rotulo(tam: int = 20, cor: Color = TINTA, titulo: bool = false, contorno: int = 0) -> Label:
	var l := Label.new()
	l.add_theme_font_override("font", fonte_titulo() if titulo else fonte(700))
	l.add_theme_font_size_override("font_size", tam)
	l.add_theme_color_override("font_color", cor)
	if contorno > 0:
		l.add_theme_color_override("font_outline_color", CONTORNO)
		l.add_theme_constant_override("outline_size", contorno)
	return l

static func tema() -> Theme:
	if _cache.has("tema"):
		return _cache["tema"]
	var t := Theme.new()
	t.default_font = fonte(600)
	t.default_font_size = 19
	t.set_color("font_color", "Label", TINTA)
	# botões
	t.set_stylebox("normal", "Button", _caixa(Color(0.13, 0.14, 0.24, 0.92), Color(OURO.r, OURO.g, OURO.b, 0.35)))
	t.set_stylebox("hover", "Button", _caixa(Color(0.2, 0.2, 0.33, 0.95), Color(OURO.r, OURO.g, OURO.b, 0.85)))
	t.set_stylebox("pressed", "Button", _caixa(Color(OURO.r * 0.9, OURO.g * 0.85, OURO.b * 0.7), OURO))
	t.set_stylebox("hover_pressed", "Button", _caixa(OURO, OURO))
	t.set_stylebox("disabled", "Button", _caixa(Color(0.1, 0.1, 0.16, 0.6), Color(1, 1, 1, 0.08)))
	t.set_stylebox("focus", "Button", _caixa(Color(0, 0, 0, 0), Color(1, 0.95, 0.75, 0.9), 2))
	t.set_color("font_color", "Button", TINTA)
	t.set_color("font_hover_color", "Button", Color(1, 0.97, 0.88))
	t.set_color("font_pressed_color", "Button", Color(0.15, 0.1, 0.05))
	t.set_color("font_hover_pressed_color", "Button", Color(0.15, 0.1, 0.05))
	t.set_color("font_focus_color", "Button", Color(1, 0.97, 0.88))
	t.set_color("font_disabled_color", "Button", Color(0.6, 0.6, 0.7, 0.5))
	t.set_font("font", "Button", fonte(700))
	# listas (OptionButton e menus)
	for k in ["normal", "hover", "pressed", "focus", "disabled"]:
		t.set_stylebox(k, "OptionButton", t.get_stylebox(k, "Button"))
	t.set_color("font_color", "OptionButton", TINTA)
	t.set_color("font_pressed_color", "OptionButton", Color(0.15, 0.1, 0.05))
	t.set_stylebox("panel", "PopupMenu", _caixa(FUNDO_2, Color(OURO.r, OURO.g, OURO.b, 0.6), 2, 8, 6, 6))
	t.set_stylebox("hover", "PopupMenu", _caixa(Color(OURO.r, OURO.g, OURO.b, 0.25), Color(0, 0, 0, 0), 0, 6))
	t.set_color("font_color", "PopupMenu", TINTA)
	t.set_color("font_hover_color", "PopupMenu", Color(1, 0.97, 0.88))
	# controle deslizante
	var trilho := _caixa(Color(0.2, 0.2, 0.3), Color(0, 0, 0, 0), 0, 4, 0, 3)
	t.set_stylebox("slider", "HSlider", trilho)
	t.set_stylebox("grabber_area", "HSlider", _caixa(OURO_ESCURO, Color(0, 0, 0, 0), 0, 4, 0, 3))
	t.set_stylebox("grabber_area_highlight", "HSlider", _caixa(OURO, Color(0, 0, 0, 0), 0, 4, 0, 3))
	t.set_icon("grabber", "HSlider", _bolinha(18, OURO))
	t.set_icon("grabber_highlight", "HSlider", _bolinha(20, Color(1, 0.95, 0.75)))
	# barras
	t.set_stylebox("background", "ProgressBar", _caixa(Color(0.05, 0.05, 0.1, 0.85), Color(0, 0, 0, 0), 0, 5, 0, 0))
	t.set_stylebox("fill", "ProgressBar", _caixa(VERDE, Color(0, 0, 0, 0), 0, 5, 0, 0))
	# rolagem fininha
	t.set_stylebox("scroll", "VScrollBar", _caixa(Color(1, 1, 1, 0.04), Color(0, 0, 0, 0), 0, 4, 4, 0))
	t.set_stylebox("grabber", "VScrollBar", _caixa(Color(OURO.r, OURO.g, OURO.b, 0.45), Color(0, 0, 0, 0), 0, 4, 4, 0))
	t.set_stylebox("grabber_highlight", "VScrollBar", _caixa(OURO, Color(0, 0, 0, 0), 0, 4, 4, 0))
	t.set_stylebox("grabber_pressed", "VScrollBar", _caixa(OURO, Color(0, 0, 0, 0), 0, 4, 4, 0))
	t.set_stylebox("panel", "PanelContainer", painel())
	t.set_stylebox("panel", "TooltipPanel", _caixa(FUNDO_2, OURO, 1, 6, 10, 6))
	_cache["tema"] = t
	return t

static func _bolinha(tam: int, cor: Color) -> ImageTexture:
	var img := Image.create(tam, tam, false, Image.FORMAT_RGBA8)
	var c := (tam - 1) / 2.0
	for y in range(tam):
		for x in range(tam):
			var d := Vector2(x - c, y - c).length()
			var a := clampf(c - d + 0.5, 0.0, 1.0)
			var borda := clampf(c - 2.0 - d + 0.5, 0.0, 1.0)
			var col := Color(0.15, 0.1, 0.05).lerp(cor, borda)
			img.set_pixel(x, y, Color(col.r, col.g, col.b, a))
	return ImageTexture.create_from_image(img)

## Desenha uma moeda (ícone) num Control, centrada em p.
static func desenhar_moeda(c: CanvasItem, p: Vector2, r: float) -> void:
	c.draw_circle(p + Vector2(0, 1.5), r, Color(0.35, 0.22, 0.05))
	c.draw_circle(p, r, Color(0.98, 0.78, 0.28))
	c.draw_circle(p, r * 0.72, Color(1.0, 0.88, 0.45))
	c.draw_arc(p, r * 0.72, 0, TAU, 24, Color(0.8, 0.55, 0.15), 1.5, true)
	c.draw_line(p + Vector2(-r * 0.25, -r * 0.4), p + Vector2(-r * 0.25, r * 0.4), Color(0.8, 0.55, 0.15), 2.0, true)

## Losango (ícone de missão).
static func desenhar_losango(c: CanvasItem, p: Vector2, r: float, cor: Color) -> void:
	c.draw_colored_polygon(PackedVector2Array([p + Vector2(0, -r), p + Vector2(r * 0.75, 0), p + Vector2(0, r), p + Vector2(-r * 0.75, 0)]), cor)
	c.draw_polyline(PackedVector2Array([p + Vector2(0, -r - 3), p + Vector2(r * 0.75 + 3, 0), p + Vector2(0, r + 3), p + Vector2(-r * 0.75 - 3, 0), p + Vector2(0, -r - 3)]), Color(cor.r, cor.g, cor.b, 0.5), 1.5, true)
