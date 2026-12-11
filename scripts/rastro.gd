extends MeshInstance3D
## Rastro da lâmina: uma fita de luz entre a base e a ponta da espada que some rápido.
## Fica no mundo (top_level) e é redesenhada a cada quadro enquanto tiver pedaços.

var base: Node3D
var ponta: Node3D
var ativo := false
var cor := Color(1.0, 0.93, 0.75)
var vida_pedaco := 0.14   # quanto tempo cada pedaço do rastro dura

var _pontos: Array = []   # [base, ponta, idade]
var _im := ImmediateMesh.new()

func _ready() -> void:
	top_level = true
	mesh = _im
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	m.vertex_color_use_as_albedo = true
	m.no_depth_test = false
	material_override = m
	global_transform = Transform3D.IDENTITY

func _process(delta: float) -> void:
	global_transform = Transform3D.IDENTITY
	for p in _pontos:
		p[2] += delta
	while _pontos.size() > 0 and _pontos[0][2] > vida_pedaco:
		_pontos.pop_front()
	if ativo and is_instance_valid(base) and is_instance_valid(ponta):
		var b := base.global_position
		var t := ponta.global_position
		# subdivide entre o quadro anterior e o atual para a curva ficar lisa mesmo em golpe rápido
		if _pontos.size() > 0:
			var ult: Array = _pontos[_pontos.size() - 1]
			var dist: float = (t - (ult[1] as Vector3)).length()
			var passos := clampi(int(dist / 0.08), 0, 6)
			for i in range(1, passos):
				var k := float(i) / passos
				_pontos.append([(ult[0] as Vector3).lerp(b, k), (ult[1] as Vector3).lerp(t, k), 0.0])
		_pontos.append([b, t, 0.0])
	_desenhar()

func _desenhar() -> void:
	_im.clear_surfaces()
	if _pontos.size() < 2:
		return
	_im.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP)
	for p in _pontos:
		var a: float = 1.0 - clampf(p[2] / vida_pedaco, 0.0, 1.0)
		a = a * a
		# perto da base fica mais fraco, a ponta brilha mais
		_im.surface_set_color(Color(cor.r, cor.g, cor.b, a * 0.15))
		_im.surface_add_vertex(p[0])
		_im.surface_set_color(Color(cor.r, cor.g, cor.b, a * 0.9))
		_im.surface_add_vertex(p[1])
	_im.surface_end()
