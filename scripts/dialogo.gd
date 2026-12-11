extends CanvasLayer

const UI := preload("res://scripts/tema.gd")
## Caixa de diálogo com efeito de máquina de escrever.
## Vozes: se existir res://audio/falas/<CODIGO>.ogg (ou .mp3 / .wav), toca junto com a fala.
## Cada fala é um Dictionary: {"quem": "Dario", "texto": "...", "id": "DAR_P_001"}

signal terminou

const CORES := {
	"Dario": Color(0.51, 0.82, 0.49),
	"Celestina": Color(0.96, 0.8, 0.35),
	"Lira": Color(0.67, 0.63, 1.0),
	"Hilda": Color(0.96, 0.57, 0.39),
	"Rei Aldemar III": Color(0.8, 0.59, 0.92),
	"Arauto": Color(0.92, 0.92, 0.92),
	"Escrivã": Color(0.78, 0.78, 0.78),
	"Sir Protocolo": Color(0.94, 0.47, 0.47),
	"Mestre Bordão": Color(0.7, 0.55, 0.95),
	"Almirante Maresia": Color(0.55, 0.8, 0.6),
	"Ouraxes": Color(1.0, 0.5, 0.35),
	"Mirabel": Color(0.85, 0.6, 1.0),
	"Gorgo": Color(0.8, 0.7, 0.55),
	"Ignatius Atchim": Color(1.0, 0.55, 0.25),
	"Madame Ponteira": Color(0.6, 0.75, 1.0),
	"Condessa Valéria": Color(0.95, 0.3, 0.4),
	"Mortimer": Color(0.6, 0.9, 0.6),
	"Rei Demônio": Color(0.75, 0.4, 0.95),
	"Aldemar": Color(0.8, 0.59, 0.92),
}
const VELOCIDADE := 40.0

var ativo := false
var modo_teste := false
var fim_ms := 0

var _linhas: Array = []
var _i := 0
var _progresso := 0.0
var _caixa: PanelContainer
var _nome: Label
var _texto: Label
var _seta: Label
var _voz: AudioStreamPlayer
var _t := 0.0

func _ready() -> void:
	layer = 10
	process_mode = Node.PROCESS_MODE_ALWAYS
	_caixa = PanelContainer.new()
	var estilo := StyleBoxFlat.new()
	estilo.bg_color = Color(0.06, 0.07, 0.13, 0.88)
	estilo.border_color = Color(0.94, 0.82, 0.47, 0.75)
	estilo.set_border_width_all(2)
	estilo.shadow_color = Color(0, 0, 0, 0.3)
	estilo.shadow_size = 10
	estilo.set_corner_radius_all(16)
	estilo.content_margin_left = 30
	estilo.content_margin_right = 30
	estilo.content_margin_top = 14
	estilo.content_margin_bottom = 14
	_caixa.add_theme_stylebox_override("panel", estilo)
	_caixa.anchor_left = 0.1
	_caixa.anchor_right = 0.9
	_caixa.anchor_top = 1.0
	_caixa.anchor_bottom = 1.0
	_caixa.offset_top = -200
	_caixa.offset_bottom = -28
	add_child(_caixa)
	var vb := VBoxContainer.new()
	_caixa.add_child(vb)
	_nome = Label.new()
	_nome.add_theme_font_size_override("font_size", 22)
	_nome.add_theme_font_override("font", UI.fonte_titulo())
	vb.add_child(_nome)
	_texto = Label.new()
	_texto.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_texto.add_theme_font_size_override("font_size", 25)
	_texto.add_theme_font_override("font", UI.fonte(600))
	_texto.size_flags_vertical = Control.SIZE_EXPAND_FILL
	vb.add_child(_texto)
	_seta = Label.new()
	_seta.text = "continuar  ▸"
	_seta.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_seta.add_theme_font_size_override("font_size", 16)
	_seta.add_theme_color_override("font_color", Color(0.94, 0.82, 0.47))
	vb.add_child(_seta)
	_caixa.visible = false
	_voz = AudioStreamPlayer.new()
	add_child(_voz)

## Mostra as falas uma por uma. Use: await Dialogo.falar([...])
func falar(linhas: Array) -> void:
	if linhas.is_empty():
		return
	_linhas = linhas
	_i = 0
	ativo = true
	_caixa.visible = true
	_mostrar()
	await terminou

func _mostrar() -> void:
	var l: Dictionary = _linhas[_i]
	var quem: String = l.get("quem", "")
	_nome.text = quem
	_nome.visible = quem != ""
	_nome.add_theme_color_override("font_color", CORES.get(quem, Color.WHITE))
	_texto.text = l.get("texto", "")
	_texto.add_theme_color_override("font_color", Color.WHITE if quem != "" else Color(0.82, 0.78, 0.92))
	_texto.visible_characters = 0
	_progresso = 0.0
	_voz.stop()
	var s := carregar_voz(l.get("id", ""))
	if s:
		_voz.stream = s
		_voz.play()

## Carrega o áudio da fala (se existir). Retorna null se não tiver.
func carregar_voz(id: String) -> AudioStream:
	if id == "":
		return null
	for ext in ["ogg", "mp3", "wav"]:
		var p := "res://audio/falas/%s.%s" % [id, ext]
		if ResourceLoader.exists(p):
			return load(p)
		if not FileAccess.file_exists(p):
			continue
		if ext == "ogg":
			return AudioStreamOggVorbis.load_from_file(p)
		if ext == "mp3":
			var m := AudioStreamMP3.new()
			m.data = FileAccess.get_file_as_bytes(p)
			return m
		return AudioStreamWAV.load_from_file(p)
	return null

var _voz_rapida: AudioStreamPlayer

## Toca uma fala sem abrir a caixa de diálogo (falas de combate).
func tocar_rapida(id: String) -> void:
	if _voz_rapida == null:
		_voz_rapida = AudioStreamPlayer.new()
		add_child(_voz_rapida)
	var s := carregar_voz(id)
	if s:
		_voz_rapida.stream = s
		_voz_rapida.play()

func _process(delta: float) -> void:
	if not ativo:
		return
	_t += delta
	var total := _texto.get_total_character_count()
	if _texto.visible_characters < total:
		_progresso += delta * VELOCIDADE
		_texto.visible_characters = int(_progresso)
	if modo_teste:
		_texto.visible_characters = total
		_avancar()
		return
	var pronto := _texto.visible_characters >= total
	_seta.modulate.a = (0.55 + 0.45 * sin(_t * 6.0)) if pronto else 0.0

func _unhandled_input(event: InputEvent) -> void:
	if not ativo:
		return
	var clique := event is InputEventMouseButton and (event as InputEventMouseButton).pressed and (event as InputEventMouseButton).button_index == MOUSE_BUTTON_LEFT
	if event.is_action_pressed("interagir") or event.is_action_pressed("pular") or clique:
		get_viewport().set_input_as_handled()
		_avancar()

func _avancar() -> void:
	var total := _texto.get_total_character_count()
	if _texto.visible_characters < total:
		_texto.visible_characters = total
		_progresso = total
		return
	_i += 1
	if _i >= _linhas.size():
		ativo = false
		_caixa.visible = false
		_voz.stop()
		fim_ms = Time.get_ticks_msec()
		terminou.emit()
	else:
		_mostrar()
