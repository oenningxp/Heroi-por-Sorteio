extends Node
## Som do jogo (autoload "Som"): música com troca suave e efeitos sonoros.
## Músicas: "RPG Orchestral Essentials", composta por Jonathan Shaw (www.jshaw.co.uk) — CC-BY / EULA com crédito.
## Efeitos: Kenney (RPG Audio, Interface Sounds), "80 CC0 RPG SFX" e "RPG Sound Pack" (OpenGameArt, CC0).

## Trilha de cada reino / situação.
const TRILHAS := {
	"titulo": "a_dream_of_first_flight",
	"pedraluz": "market_on_the_sea",
	"pedraluz_calmo": "in_tranquil_spring",
	"brumavale": "a_tale_of_wind",
	"ferrovento": "the_tread_of_war",
	"mares": "a_tale_of_water",
	"solcaldo": "heated_lands",
	"bosque": "a_tale_of_peace",
	"picos": "a_bitter_hope",
	"gelo": "morning_frost",
	"rubro": "midnight_creeping",
	"crepusculo": "land_of_misdeeds",
	"combate": "a_fight_in_the_fields",
	"chefe": "a_slave_to_no_one",
	"chefe_final": "showdown_of_misdeeds",
	"vilao": "encounter_of_misdeeds",
	"vitoria": "cant_stop_winning",
	"derrota": "the_fallen",
	"taverna": "spinning_tavern",
	"interior": "thoughts",
	"triste": "visions_of_freedom",
	"epilogo": "wipe_away_those_tears",
	"perigo": "out_of_time",
}

const GRUPOS_SFX := {
	"golpe": ["golpe1", "golpe2", "golpe3"],
	"acerto": ["acerto1", "acerto2", "acerto3"],
	"monstro_dor": ["monstro_dor1", "monstro_dor2"],
	"passo": ["passo0", "passo1", "passo2", "passo3", "passo4", "passo5"],
	"moedas": ["moedas1", "moedas2"],
	"magia": ["magia1", "magia2"],
}

var _musica_a: AudioStreamPlayer
var _musica_b: AudioStreamPlayer
var _tocando := ""
var _base := ""            # música do lugar (volta para ela quando a luta acaba)
var _efeitos: Array = []
var _cache := {}
var _combate_antes := false
var _t_combate := 0.0

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	for b in ["Musica", "Efeitos"]:
		if AudioServer.get_bus_index(b) < 0:
			AudioServer.add_bus()
			var i := AudioServer.bus_count - 1
			AudioServer.set_bus_name(i, b)
			AudioServer.set_bus_send(i, "Master")
	_musica_a = _novo_player("Musica")
	_musica_b = _novo_player("Musica")
	for k in range(12):
		_efeitos.append(_novo_player("Efeitos"))
	aplicar_volumes()

func _novo_player(bus: String) -> AudioStreamPlayer:
	var p := AudioStreamPlayer.new()
	p.bus = bus
	add_child(p)
	return p

func aplicar_volumes() -> void:
	var vm := float(Config.v("vol_musica")) if Config else 0.7
	var ve := float(Config.v("vol_efeitos")) if Config else 0.8
	AudioServer.set_bus_volume_db(AudioServer.get_bus_index("Musica"), linear_to_db(maxf(vm, 0.0001)))
	AudioServer.set_bus_volume_db(AudioServer.get_bus_index("Efeitos"), linear_to_db(maxf(ve, 0.0001)))

func _carregar(caminho: String) -> AudioStream:
	if _cache.has(caminho):
		return _cache[caminho]
	var s: AudioStream = null
	if ResourceLoader.exists(caminho):
		s = load(caminho)
	elif FileAccess.file_exists(caminho):
		s = AudioStreamOggVorbis.load_from_file(caminho)
	_cache[caminho] = s
	return s

# ------------------------------------------------------------------ música
## Toca a trilha (chave de TRILHAS ou nome do arquivo), trocando suave. base=true marca como música do lugar.
func musica(chave: String, base: bool = true, fade: float = 1.2) -> void:
	var nome: String = TRILHAS.get(chave, chave)
	if base:
		_base = nome
	if nome == _tocando:
		return
	var s := _carregar("res://assets/musica/%s.ogg" % nome)
	if s == null:
		return
	if s is AudioStreamOggVorbis:
		(s as AudioStreamOggVorbis).loop = true
	_tocando = nome
	var sai := _musica_a if _musica_a.playing else _musica_b
	var entra := _musica_b if sai == _musica_a else _musica_a
	entra.stream = s
	entra.volume_db = -40.0
	entra.play()
	var tw := create_tween().set_parallel(true)
	tw.tween_property(entra, "volume_db", 0.0, fade)
	if sai.playing:
		tw.tween_property(sai, "volume_db", -40.0, fade)
		tw.chain().tween_callback(sai.stop)

## Volta para a música do lugar.
func musica_base() -> void:
	if _base != "":
		musica(_base, true)

func parar_musica(fade: float = 1.0) -> void:
	_tocando = ""
	for p in [_musica_a, _musica_b]:
		if p.playing:
			var tw := create_tween()
			tw.tween_property(p, "volume_db", -40.0, fade)
			tw.tween_callback(p.stop)

# ------------------------------------------------------------------ efeitos
## Toca um efeito (nome do arquivo em assets/sons ou grupo de GRUPOS_SFX), com variação de tom.
func efeito(nome: String, volume_db: float = 0.0, variacao: float = 0.08) -> void:
	var arq := nome
	if GRUPOS_SFX.has(nome):
		var g: Array = GRUPOS_SFX[nome]
		arq = g[randi() % g.size()]
	var s := _carregar("res://assets/sons/%s.ogg" % arq)
	if s == null:
		return
	var livre: AudioStreamPlayer = null
	for p in _efeitos:
		if not (p as AudioStreamPlayer).playing:
			livre = p
			break
	if livre == null:
		livre = _efeitos[randi() % _efeitos.size()]
	livre.stream = s
	livre.volume_db = volume_db
	livre.pitch_scale = 1.0 + randf_range(-variacao, variacao)
	livre.play()

## Música de luta entra quando começa um combate e sai depois que ele acaba.
func _process(delta: float) -> void:
	var em_luta: bool = Jogo.combate if Jogo else false
	if em_luta and not _combate_antes:
		_t_combate = 0.0
		if not _tocando in [TRILHAS["chefe"], TRILHAS["chefe_final"]]:
			musica("combate", false, 0.6)
	elif not em_luta and _combate_antes:
		_t_combate = 1.5
	if _t_combate > 0.0:
		_t_combate -= delta
		if _t_combate <= 0.0 and not Jogo.combate:
			musica_base()
	_combate_antes = em_luta
