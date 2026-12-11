extends Node
## Registra os controles: teclado e mouse + controle de Xbox / PlayStation.

func _ready() -> void:
	_acao("mover_frente", [KEY_W, KEY_UP], [], [[JOY_AXIS_LEFT_Y, -1.0]])
	_acao("mover_tras", [KEY_S, KEY_DOWN], [], [[JOY_AXIS_LEFT_Y, 1.0]])
	_acao("mover_esquerda", [KEY_A, KEY_LEFT], [], [[JOY_AXIS_LEFT_X, -1.0]])
	_acao("mover_direita", [KEY_D, KEY_RIGHT], [], [[JOY_AXIS_LEFT_X, 1.0]])
	_acao("pular", [KEY_SPACE], [JOY_BUTTON_A], [])
	_acao("correr", [KEY_SHIFT], [JOY_BUTTON_LEFT_STICK], [])
	_acao("interagir", [KEY_E, KEY_F], [JOY_BUTTON_Y], [])
	_acao("atacar", [KEY_J], [JOY_BUTTON_X], [], [MOUSE_BUTTON_LEFT])
	_acao("esquivar", [KEY_K], [JOY_BUTTON_B], [], [MOUSE_BUTTON_RIGHT])
	_acao("magia_lira", [KEY_Q], [JOY_BUTTON_LEFT_SHOULDER], [])
	_acao("ronco_hilda", [KEY_R], [JOY_BUTTON_RIGHT_SHOULDER], [])
	_acao("travar_alvo", [KEY_TAB], [JOY_BUTTON_RIGHT_STICK], [], [MOUSE_BUTTON_MIDDLE])
	_acao("camera_esquerda", [], [], [[JOY_AXIS_RIGHT_X, -1.0]])
	_acao("camera_direita", [], [], [[JOY_AXIS_RIGHT_X, 1.0]])
	_acao("camera_cima", [], [], [[JOY_AXIS_RIGHT_Y, -1.0]])
	_acao("camera_baixo", [], [], [[JOY_AXIS_RIGHT_Y, 1.0]])
	_acao("pausar", [KEY_ESCAPE], [JOY_BUTTON_START], [])

func _acao(nome: StringName, teclas: Array, botoes: Array, eixos: Array, mouse: Array = []) -> void:
	if InputMap.has_action(nome):
		return
	InputMap.add_action(nome, 0.25)
	for k in teclas:
		var ev := InputEventKey.new()
		ev.physical_keycode = k
		InputMap.action_add_event(nome, ev)
	for b in botoes:
		var evb := InputEventJoypadButton.new()
		evb.button_index = b
		InputMap.action_add_event(nome, evb)
	for m in mouse:
		var evmo := InputEventMouseButton.new()
		evmo.button_index = m
		InputMap.action_add_event(nome, evmo)
	for e in eixos:
		var evm := InputEventJoypadMotion.new()
		evm.axis = e[0]
		evm.axis_value = e[1]
		InputMap.action_add_event(nome, evm)
