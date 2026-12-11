extends Node
## Configurações do jogo (autoload "Config"): gráficos e câmera, cada item independente,
## com predefinições (Baixo / Médio / Alto / Ultra). Salvo em user://config.cfg e aplicado na hora.

signal mudou

const ARQUIVO := "user://config.cfg"

## Cada opção: [rótulo, tipo, valores/limites, padrão]. tipo: "lista" (índice) ou "faixa" (min, max, passo).
const OPCOES := {
	"vol_musica": ["Volume da música", "faixa", [0.0, 1.0, 0.05], 0.6],
	"vol_efeitos": ["Volume dos efeitos", "faixa", [0.0, 1.0, 0.05], 0.8],
	# tela
	"tela_modo": ["Modo de tela", "lista", ["Janela", "Tela cheia", "Tela cheia exclusiva"], 0],
	"vsync": ["Sincronização vertical (VSync)", "lista", ["Desligada", "Ligada", "Adaptativa"], 1],
	"fps_max": ["Limite de FPS", "lista", ["30", "60", "120", "144", "Sem limite"], 1],
	"escala": ["Escala de renderização", "faixa", [0.5, 1.0, 0.05], 1.0],
	"upscale": ["Ampliação", "lista", ["Bilinear", "FSR 1", "FSR 2"], 1],
	"mostrar_fps": ["Mostrar FPS", "lista", ["Não", "Sim"], 0],
	# texturas
	"anisotropico": ["Filtro anisotrópico", "lista", ["Desligado", "2x", "4x", "8x", "16x"], 3],
	"textura_nitidez": ["Qualidade das texturas", "lista", ["Baixa", "Média", "Alta"], 2],
	# iluminação
	"sombras": ["Qualidade das sombras", "lista", ["Desligadas", "Baixa", "Média", "Alta", "Ultra"], 2],
	"sombra_dist": ["Distância das sombras", "faixa", [25.0, 150.0, 5.0], 55.0],
	"sombra_luzes": ["Sombras de tochas e lâmpadas", "lista", ["Não", "Sim"], 0],
	"oclusao": ["Oclusão de ambiente (SSAO)", "lista", ["Desligada", "Ligada"], 0],
	"gi": ["Iluminação indireta (SSIL)", "lista", ["Desligada", "Ligada"], 0],
	"brilho": ["Brilho das luzes (bloom)", "lista", ["Desligado", "Ligado"], 1],
	"neblina_vol": ["Neblina volumétrica", "lista", ["Desligada", "Ligada"], 0],
	# antisserrilhado
	"msaa": ["Antisserrilhado MSAA", "lista", ["Desligado", "2x", "4x", "8x"], 1],
	"fxaa": ["Antisserrilhado FXAA", "lista", ["Desligado", "Ligado"], 0],
	"taa": ["Antisserrilhado TAA", "lista", ["Desligado", "Ligado"], 0],
	# mundo
	"grama": ["Densidade da grama e flores", "faixa", [0.0, 1.0, 0.1], 1.0],
	"distancia": ["Distância de desenho", "faixa", [150.0, 900.0, 50.0], 600.0],
	"figurantes": ["Distância dos figurantes", "faixa", [20.0, 90.0, 5.0], 40.0],
	"contorno": ["Contorno estilo anime", "lista", ["Desligado", "Ligado"], 1],
	"particulas": ["Quantidade de partículas", "lista", ["Poucas", "Normal", "Muitas"], 1],
	# câmera e interface
	"fov": ["Campo de visão", "faixa", [50.0, 90.0, 1.0], 62.0],
	"tremor": ["Tremor de câmera", "faixa", [0.0, 1.0, 0.1], 1.0],
	"numeros_dano": ["Números de dano", "lista", ["Não", "Sim"], 1],
	"minimapa": ["Minimapa", "lista", ["Não", "Sim"], 1],
}
const GRUPOS := [
	["Tela", ["tela_modo", "vsync", "fps_max", "escala", "upscale", "mostrar_fps"]],
	["Texturas", ["anisotropico", "textura_nitidez"]],
	["Iluminação", ["sombras", "sombra_dist", "sombra_luzes", "oclusao", "gi", "brilho", "neblina_vol"]],
	["Antisserrilhado", ["msaa", "fxaa", "taa"]],
	["Mundo", ["grama", "distancia", "figurantes", "contorno", "particulas"]],
	["Câmera e interface", ["fov", "tremor", "numeros_dano", "minimapa"]],
	["Som", ["vol_musica", "vol_efeitos"]],
]
## Predefinições: só mexem no que pesa no desempenho.
const PREDEF := {
	"Baixo": {"escala": 0.75, "upscale": 1, "anisotropico": 1, "textura_nitidez": 0, "sombras": 1, "sombra_dist": 35.0, "sombra_luzes": 0, "oclusao": 0, "gi": 0, "brilho": 0, "neblina_vol": 0, "msaa": 0, "fxaa": 1, "taa": 0, "grama": 0.3, "distancia": 300.0, "figurantes": 25.0, "particulas": 0},
	"Médio": {"escala": 1.0, "upscale": 1, "anisotropico": 2, "textura_nitidez": 1, "sombras": 2, "sombra_dist": 55.0, "sombra_luzes": 0, "oclusao": 0, "gi": 0, "brilho": 1, "neblina_vol": 0, "msaa": 1, "fxaa": 0, "taa": 0, "grama": 0.7, "distancia": 500.0, "figurantes": 40.0, "particulas": 1},
	"Alto": {"escala": 1.0, "upscale": 1, "anisotropico": 3, "textura_nitidez": 2, "sombras": 3, "sombra_dist": 80.0, "sombra_luzes": 1, "oclusao": 1, "gi": 0, "brilho": 1, "neblina_vol": 0, "msaa": 2, "fxaa": 0, "taa": 0, "grama": 1.0, "distancia": 700.0, "figurantes": 60.0, "particulas": 1},
	"Ultra": {"escala": 1.0, "upscale": 2, "anisotropico": 4, "textura_nitidez": 2, "sombras": 4, "sombra_dist": 120.0, "sombra_luzes": 1, "oclusao": 1, "gi": 1, "brilho": 1, "neblina_vol": 1, "msaa": 2, "fxaa": 0, "taa": 1, "grama": 1.0, "distancia": 900.0, "figurantes": 90.0, "particulas": 2},
}

var valores := {}
var _fps: Label

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	for k in OPCOES:
		valores[k] = OPCOES[k][3]
	carregar()
	get_tree().node_added.connect(_no_novo)
	aplicar.call_deferred()
	var cl := CanvasLayer.new()
	cl.layer = 30
	add_child(cl)
	_fps = Label.new()
	_fps.position = Vector2(8, 4)
	_fps.add_theme_font_size_override("font_size", 16)
	_fps.add_theme_color_override("font_outline_color", Color.BLACK)
	_fps.add_theme_constant_override("outline_size", 6)
	cl.add_child(_fps)

func _process(_d: float) -> void:
	_fps.visible = int(valores["mostrar_fps"]) == 1
	if _fps.visible:
		_fps.text = "%d FPS" % Engine.get_frames_per_second()

func v(chave: String):
	return valores.get(chave, OPCOES[chave][3])

func definir(chave: String, valor) -> void:
	valores[chave] = valor
	if chave.begins_with("vol_"):
		if has_node("/root/Som"):
			get_node("/root/Som").call("aplicar_volumes")
		salvar()
		return
	aplicar()
	salvar()

func predefinicao(nome: String) -> void:
	for k in PREDEF[nome]:
		valores[k] = PREDEF[nome][k]
	aplicar()
	salvar()

func salvar() -> void:
	var cf := ConfigFile.new()
	for k in valores:
		cf.set_value("graficos", k, valores[k])
	cf.save(ARQUIVO)

func carregar() -> void:
	var cf := ConfigFile.new()
	if cf.load(ARQUIVO) != OK:
		return
	for k in OPCOES:
		valores[k] = cf.get_value("graficos", k, valores[k])

# ------------------------------------------------------------------ aplicar
func aplicar() -> void:
	var vp := get_viewport()
	var sem_tela := DisplayServer.get_name() == "headless"
	if not sem_tela:
		match int(v("tela_modo")):
			0: DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)
			1: DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN)
			2: DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_EXCLUSIVE_FULLSCREEN)
		DisplayServer.window_set_vsync_mode([DisplayServer.VSYNC_DISABLED, DisplayServer.VSYNC_ENABLED, DisplayServer.VSYNC_ADAPTIVE][int(v("vsync"))])
	Engine.max_fps = [30, 60, 120, 144, 0][int(v("fps_max"))]
	vp.scaling_3d_scale = float(v("escala"))
	vp.scaling_3d_mode = [Viewport.SCALING_3D_MODE_BILINEAR, Viewport.SCALING_3D_MODE_FSR, Viewport.SCALING_3D_MODE_FSR2][int(v("upscale"))]
	vp.anisotropic_filtering_level = [Viewport.ANISOTROPY_DISABLED, Viewport.ANISOTROPY_2X, Viewport.ANISOTROPY_4X, Viewport.ANISOTROPY_8X, Viewport.ANISOTROPY_16X][int(v("anisotropico"))]
	vp.texture_mipmap_bias = [1.0, 0.4, 0.0][int(v("textura_nitidez"))]
	vp.msaa_3d = [Viewport.MSAA_DISABLED, Viewport.MSAA_2X, Viewport.MSAA_4X, Viewport.MSAA_8X][int(v("msaa"))]
	vp.screen_space_aa = Viewport.SCREEN_SPACE_AA_FXAA if int(v("fxaa")) == 1 else Viewport.SCREEN_SPACE_AA_DISABLED
	vp.use_taa = int(v("taa")) == 1
	var q := int(v("sombras"))
	RenderingServer.directional_shadow_atlas_set_size([1024, 1024, 2048, 4096, 8192][q], true)
	RenderingServer.directional_soft_shadow_filter_set_quality([0, 0, 1, 2, 4][q])
	RenderingServer.positional_soft_shadow_filter_set_quality([0, 0, 1, 2, 4][q])
	vp.positional_shadow_atlas_size = [1024, 1024, 2048, 4096, 8192][q]
	RenderingServer.global_shader_parameter_set("contorno_global", float(v("contorno")))
	_aplicar_cena(get_tree().root)
	mudou.emit()

## Aplica em tudo que já está na cena (ambiente, sol, luzes, câmera, grama, figurantes).
func _aplicar_cena(raiz: Node) -> void:
	for n in raiz.find_children("*", "WorldEnvironment", true, false):
		_ambiente((n as WorldEnvironment).environment)
	for n in raiz.find_children("*", "Light3D", true, false):
		_luz(n)
	for n in raiz.find_children("*", "Camera3D", true, false):
		_camera(n)
	for n in raiz.find_children("*", "MultiMeshInstance3D", true, false):
		_multimesh(n)

func _no_novo(n: Node) -> void:
	if n is WorldEnvironment:
		_ambiente.call_deferred((n as WorldEnvironment).environment)
	elif n is Light3D:
		_luz.call_deferred(n)
	elif n is Camera3D:
		_camera.call_deferred(n)
	elif n is MultiMeshInstance3D:
		_multimesh.call_deferred(n)

func _ambiente(env: Environment) -> void:
	if env == null:
		return
	env.ssao_enabled = int(v("oclusao")) == 1
	env.ssil_enabled = int(v("gi")) == 1
	env.glow_enabled = int(v("brilho")) == 1
	env.volumetric_fog_enabled = int(v("neblina_vol")) == 1
	if env.volumetric_fog_enabled:
		env.volumetric_fog_density = env.fog_density * 2.0
		env.volumetric_fog_albedo = env.fog_light_color

func _luz(l: Light3D) -> void:
	if not is_instance_valid(l):
		return
	if l is DirectionalLight3D:
		l.shadow_enabled = int(v("sombras")) > 0
		(l as DirectionalLight3D).directional_shadow_max_distance = float(v("sombra_dist"))
		(l as DirectionalLight3D).directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL if int(v("sombras")) <= 1 else (DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if int(v("sombras")) <= 2 else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS)
	else:
		l.shadow_enabled = int(v("sombra_luzes")) == 1 and int(v("sombras")) > 0

func _camera(c: Camera3D) -> void:
	if is_instance_valid(c):
		c.far = float(v("distancia"))

## Grama e flores: mostra só uma parte das instâncias (sem refazer nada).
func _multimesh(m: MultiMeshInstance3D) -> void:
	if not is_instance_valid(m) or m.multimesh == null or not m.has_meta("mato"):
		return
	var total := m.multimesh.instance_count
	m.multimesh.visible_instance_count = int(total * float(v("grama")))

## Multiplicador de quantidade de partículas.
func particulas() -> float:
	return [0.5, 1.0, 1.6][int(v("particulas"))]
