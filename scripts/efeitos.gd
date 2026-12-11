extends RefCounted
## Efeitos visuais simples: números de dano, explosão, ondas do ronco, estrelinhas.

static func _mat_brilho(cor: Color) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.albedo_color = cor
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	return m

## Texto que sobe e some (dano, "ERROU!", "+2 moedas"...)
static func numero(pai: Node, pos: Vector3, texto: String, cor: Color, tamanho: int = 64) -> void:
	var l := Label3D.new()
	l.text = texto
	l.font_size = tamanho
	l.pixel_size = 0.006
	l.modulate = cor
	l.outline_modulate = Color(0.12, 0.06, 0.12)
	l.outline_size = 16
	l.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	l.no_depth_test = true
	l.render_priority = 10
	pai.add_child(l)
	l.global_position = pos + Vector3(randf_range(-0.3, 0.3), 0, randf_range(-0.3, 0.3))
	var tw := l.create_tween()
	tw.set_parallel(true)
	tw.tween_property(l, "global_position", l.global_position + Vector3(0, 1.2, 0), 0.9)
	tw.tween_property(l, "modulate:a", 0.0, 0.9).set_delay(0.35)
	tw.chain().tween_callback(l.queue_free)

## Explosão grande do Cataclisma Estrelar.
static func explosao(pai: Node, pos: Vector3, raio: float) -> void:
	var cores := [Color(1, 0.98, 0.85, 0.95), Color(1, 0.8, 0.35, 0.85), Color(1, 0.45, 0.25, 0.7), Color(0.75, 0.6, 1.0, 0.6)]
	for i in range(cores.size()):
		var s := SphereMesh.new()
		s.radius = 1.0
		s.height = 2.0
		var mi := MeshInstance3D.new()
		mi.mesh = s
		var mat := _mat_brilho(cores[i])
		mi.material_override = mat
		pai.add_child(mi)
		mi.global_position = pos
		mi.scale = Vector3.ONE * 0.2
		var alvo := raio * (1.0 - i * 0.18)
		var tw := mi.create_tween()
		tw.set_parallel(true)
		tw.tween_property(mi, "scale", Vector3(alvo, alvo * 0.75, alvo), 0.9 + i * 0.15).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
		tw.tween_property(mat, "albedo_color:a", 0.0, 1.6 + i * 0.2).set_delay(0.5)
		tw.chain().tween_callback(mi.queue_free)
	# anel de choque
	var t := TorusMesh.new()
	t.inner_radius = 0.9
	t.outer_radius = 1.0
	var anel := MeshInstance3D.new()
	anel.mesh = t
	var ma := _mat_brilho(Color(1, 0.95, 0.75, 0.9))
	anel.material_override = ma
	pai.add_child(anel)
	anel.global_position = pos + Vector3(0, 0.3, 0)
	var tw2 := anel.create_tween()
	tw2.set_parallel(true)
	tw2.tween_property(anel, "scale", Vector3.ONE * raio * 1.8, 1.2).set_ease(Tween.EASE_OUT)
	tw2.tween_property(ma, "albedo_color:a", 0.0, 1.2)
	tw2.chain().tween_callback(anel.queue_free)

## Ondas saindo da Hilda quando ela ronca.
static func ondas(pai: Node, pos: Vector3) -> void:
	for i in range(3):
		var t := TorusMesh.new()
		t.inner_radius = 0.95
		t.outer_radius = 1.0
		var mi := MeshInstance3D.new()
		mi.mesh = t
		var m := _mat_brilho(Color(1, 0.94, 0.75, 0.8))
		mi.material_override = m
		pai.add_child(mi)
		mi.global_position = pos + Vector3(0, 1.0, 0)
		mi.scale = Vector3.ONE * 0.5
		var tw := mi.create_tween()
		tw.set_parallel(true)
		tw.tween_property(mi, "scale", Vector3.ONE * 9.0, 1.3).set_delay(i * 0.25)
		tw.tween_property(m, "albedo_color:a", 0.0, 1.3).set_delay(i * 0.25)
		tw.chain().tween_callback(mi.queue_free)

## Círculo mágico girando (enquanto a Lira carrega).
static func circulo_magico(pai: Node3D) -> MeshInstance3D:
	var t := TorusMesh.new()
	t.inner_radius = 1.25
	t.outer_radius = 1.4
	t.rings = 48
	var mi := MeshInstance3D.new()
	mi.mesh = t
	mi.material_override = _mat_brilho(Color(0.75, 0.62, 1.0, 0.85))
	mi.position = Vector3(0, 0.06, 0)
	pai.add_child(mi)
	return mi

## Cura (cruzinhas verdes subindo).
static func cura(pai: Node, pos: Vector3) -> void:
	for i in range(6):
		numero(pai, pos + Vector3(randf_range(-0.5, 0.5), 0.4 + i * 0.15, randf_range(-0.5, 0.5)), "+", Color(0.5, 1.0, 0.6), 72)
