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
## Número de dano saltando do alvo. Palavras ("ERROU!", "ATORDOADO!"...) não flutuam no mundo:
## vão para a tela como grito, com um brilho no lugar.
static func numero(pai: Node, pos: Vector3, texto: String, cor: Color, tamanho: int = 64) -> void:
	var t := texto.strip_edges()
	var critico := t.begins_with("CRÍTICO!")
	t = t.replace("CRÍTICO!", "").strip_edges()
	var e_numero := t.lstrip("+-").is_valid_int()
	if not e_numero:
		Jogo.grito(texto, cor)
		if pai and pai.is_inside_tree():
			clarao(pai, pos, 0.8, cor)
		return
	if int(Config.v("numeros_dano")) == 0:
		return
	if critico:
		cor = Color(1, 0.85, 0.3)
		tamanho = int(tamanho * 1.3)
		estrelinhas(pai, pos)
	var l := Label3D.new()
	l.text = t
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
	Som.efeito("magia_fogo", 4.0, 0.0)
	Som.efeito("rugido", -2.0, 0.0)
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

## Faíscas do acerto: riscos de luz que voam na direção do golpe.
static func faiscas(pai: Node, pos: Vector3, direcao: Vector3, forte: bool = false) -> void:
	var p := CPUParticles3D.new()
	p.one_shot = true
	p.explosiveness = 1.0
	p.amount = int((22 if forte else 12) * Config.particulas())
	p.lifetime = 0.32 if forte else 0.24
	var risco := BoxMesh.new()
	risco.size = Vector3(0.025, 0.22, 0.025)
	p.mesh = risco
	var m := _mat_brilho(Color(1.0, 0.85, 0.45))
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	m.vertex_color_use_as_albedo = true
	risco.material = m
	p.direction = direcao.normalized() if direcao.length() > 0.01 else Vector3.UP
	p.spread = 70.0
	p.initial_velocity_min = 4.0 if not forte else 6.0
	p.initial_velocity_max = 9.0 if not forte else 13.0
	p.gravity = Vector3(0, -14, 0)
	p.damping_min = 4.0
	p.damping_max = 8.0
	p.scale_amount_min = 0.6
	p.scale_amount_max = 1.3
	var g := Gradient.new()
	g.set_color(0, Color(1.0, 1.0, 0.9, 1.0))
	g.set_color(1, Color(1.0, 0.5, 0.15, 0.0))
	p.color_ramp = g
	p.local_coords = false
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	pai.add_child(p)
	p.global_position = pos
	p.particle_flag_align_y = true   # cada risco aponta para onde voa
	p.emitting = true
	p.get_tree().create_timer(1.0, false, false, true).timeout.connect(p.queue_free)

## Clarão rápido no ponto do acerto (uma estrela achatada que cresce e some).
static func clarao(pai: Node, pos: Vector3, tamanho: float = 1.0, cor: Color = Color(1, 0.95, 0.8)) -> void:
	var q := QuadMesh.new()
	q.size = Vector2(1, 1)
	var mi := MeshInstance3D.new()
	mi.mesh = q
	var m := _mat_brilho(Color(cor.r, cor.g, cor.b, 0.95))
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	m.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	m.albedo_texture = _textura_estrela()
	mi.material_override = m
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	pai.add_child(mi)
	mi.global_position = pos
	mi.scale = Vector3.ONE * 0.3 * tamanho
	mi.rotation.z = randf() * TAU
	var tw := mi.create_tween()
	tw.set_parallel(true)
	tw.tween_property(mi, "scale", Vector3.ONE * 1.6 * tamanho, 0.16).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.tween_property(m, "albedo_color:a", 0.0, 0.18).set_delay(0.04)
	tw.chain().tween_callback(mi.queue_free)

static var _estrela: Texture2D = null
## Estrela de 4 pontas desenhada uma vez (sem precisar de imagem no disco).
static func _textura_estrela() -> Texture2D:
	if _estrela:
		return _estrela
	var n := 64
	var img := Image.create(n, n, false, Image.FORMAT_RGBA8)
	for y in range(n):
		for x in range(n):
			var u := (x + 0.5) / n * 2.0 - 1.0
			var v := (y + 0.5) / n * 2.0 - 1.0
			var r := sqrt(u * u + v * v)
			var raio := maxf(0.0, 1.0 - r) * 0.6
			var cruz := maxf(0.0, 1.0 - absf(u) * 14.0) * maxf(0.0, 1.0 - absf(v)) + maxf(0.0, 1.0 - absf(v) * 14.0) * maxf(0.0, 1.0 - absf(u))
			var a := clampf(pow(raio, 1.5) * 2.2 + cruz, 0.0, 1.0)
			img.set_pixel(x, y, Color(1, 1, 1, a))
	_estrela = ImageTexture.create_from_image(img)
	return _estrela

## Poeira no chão (rolamento, pisada forte).
static func poeira(pai: Node, pos: Vector3, quantidade: int = 8) -> void:
	var p := CPUParticles3D.new()
	p.one_shot = true
	p.explosiveness = 0.9
	p.amount = maxi(2, int(quantidade * Config.particulas()))
	p.lifetime = 0.55
	var s := SphereMesh.new()
	s.radius = 0.12
	s.height = 0.24
	s.radial_segments = 6
	s.rings = 3
	var m := _mat_brilho(Color(0.85, 0.8, 0.7, 0.55))
	m.vertex_color_use_as_albedo = true
	s.material = m
	p.mesh = s
	p.direction = Vector3.UP
	p.spread = 80.0
	p.initial_velocity_min = 0.8
	p.initial_velocity_max = 2.2
	p.gravity = Vector3(0, 0.5, 0)
	p.damping_min = 2.0
	p.damping_max = 3.0
	p.scale_amount_min = 0.8
	p.scale_amount_max = 1.8
	var g := Gradient.new()
	g.set_color(0, Color(1, 1, 1, 0.7))
	g.set_color(1, Color(1, 1, 1, 0.0))
	p.color_ramp = g
	p.local_coords = false
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	pai.add_child(p)
	p.global_position = pos + Vector3(0, 0.1, 0)
	p.emitting = true
	p.get_tree().create_timer(1.2, false, false, true).timeout.connect(p.queue_free)

## Estrelinhas girando (crítico, tontura, confusão). Usa a mesma estrela desenhada do clarão.
static func estrelinhas(pai: Node, pos: Vector3, duracao: float = 0.6, cor: Color = Color(1, 0.9, 0.35)) -> Node3D:
	var n := Node3D.new()
	pai.add_child(n)
	n.global_position = pos
	for i in range(4):
		var q := QuadMesh.new()
		q.size = Vector2(0.35, 0.35)
		var mi := MeshInstance3D.new()
		mi.mesh = q
		var m := _mat_brilho(cor)
		m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
		m.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
		m.albedo_texture = _textura_estrela()
		mi.material_override = m
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		var a := TAU * i / 4.0
		mi.position = Vector3(cos(a) * 0.5, 0, sin(a) * 0.5)
		n.add_child(mi)
	var tw := n.create_tween()
	tw.set_parallel(true)
	tw.tween_property(n, "rotation:y", TAU, maxf(duracao, 0.6))
	if duracao > 0.0:
		tw.chain().tween_callback(n.queue_free)
	return n

## "Zzz" de quem está dormindo: bolinhas azuis subindo e sumindo.
static func sono(pai: Node, pos: Vector3) -> void:
	var p := CPUParticles3D.new()
	p.amount = 5
	p.lifetime = 1.6
	var s := SphereMesh.new()
	s.radius = 0.1
	s.height = 0.2
	s.radial_segments = 8
	s.rings = 4
	var m := _mat_brilho(Color(0.75, 0.85, 1.0, 0.8))
	m.vertex_color_use_as_albedo = true
	s.material = m
	p.mesh = s
	p.direction = Vector3(0.4, 1, 0)
	p.spread = 15.0
	p.gravity = Vector3.ZERO
	p.initial_velocity_min = 0.5
	p.initial_velocity_max = 0.8
	p.scale_amount_min = 0.6
	p.scale_amount_max = 1.6
	var g := Gradient.new()
	g.set_color(0, Color(1, 1, 1, 0.9))
	g.set_color(1, Color(1, 1, 1, 0.0))
	p.color_ramp = g
	p.local_coords = false
	pai.add_child(p)
	p.position = pos
	p.emitting = true

## Objeto brilhante para pegar no chão, com a cara do que é (erva, carimbo, bolsa, tábua, cristal...).
static func coletavel(rotulo: String, cor: Color) -> Node3D:
	var n := Node3D.new()
	var r := rotulo.to_lower()
	var m := _mat_brilho(Color(cor.r, cor.g, cor.b, 1.0))
	var partes: Array = []
	if r.contains("erva") or r.contains("folha"):
		for i in range(3):
			var f := SphereMesh.new()
			f.radius = 0.18
			f.height = 0.36
			partes.append([f, Vector3(cos(i * 2.1) * 0.12, 0.15 + i * 0.08, sin(i * 2.1) * 0.12), Vector3(0.5, 1.4, 0.2), i * 1.2])
	elif r.contains("carimbo"):
		var cab := CylinderMesh.new()
		cab.top_radius = 0.07
		cab.bottom_radius = 0.07
		cab.height = 0.3
		partes.append([cab, Vector3(0, 0.35, 0), Vector3.ONE, 0.0])
		var base := CylinderMesh.new()
		base.top_radius = 0.18
		base.bottom_radius = 0.2
		base.height = 0.12
		partes.append([base, Vector3(0, 0.12, 0), Vector3.ONE, 0.0])
	elif r.contains("tábua") or r.contains("tabua") or r.contains("lasca"):
		var t := BoxMesh.new()
		t.size = Vector3(0.9, 0.06, 0.22)
		partes.append([t, Vector3(0, 0.12, 0), Vector3.ONE, 0.3])
		partes.append([t, Vector3(0, 0.2, 0.05), Vector3.ONE, -0.4])
	elif r.contains("bolsa") or r.contains("baú") or r.contains("ouro") or r.contains("moeda"):
		var b := SphereMesh.new()
		b.radius = 0.25
		b.height = 0.45
		partes.append([b, Vector3(0, 0.22, 0), Vector3(1, 0.9, 1), 0.0])
	elif r.contains("marinheiro") or r.contains("viajante") or r.contains("pista") or r.contains("reivindica"):
		var corpo := CapsuleMesh.new()
		corpo.radius = 0.22
		corpo.height = 0.9
		partes.append([corpo, Vector3(0, 0.45, 0), Vector3.ONE, 0.0])
		var cab := SphereMesh.new()
		cab.radius = 0.18
		cab.height = 0.36
		partes.append([cab, Vector3(0, 1.05, 0), Vector3.ONE, 0.0])
	else:
		var g := CylinderMesh.new()
		g.top_radius = 0.0
		g.bottom_radius = 0.22
		g.height = 0.35
		g.radial_segments = 6
		partes.append([g, Vector3(0, 0.55, 0), Vector3.ONE, 0.0])
		partes.append([g, Vector3(0, 0.2, 0), Vector3(1, -1, 1), 0.0])
	var corpo_obj := Node3D.new()
	n.add_child(corpo_obj)
	for p in partes:
		var mi := MeshInstance3D.new()
		mi.mesh = p[0]
		mi.material_override = m
		mi.position = p[1]
		mi.scale = p[2]
		mi.rotation.y = p[3]
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		corpo_obj.add_child(mi)
	# anel de luz no chão
	var anel := MeshInstance3D.new()
	var tor := TorusMesh.new()
	tor.inner_radius = 0.55
	tor.outer_radius = 0.7
	anel.mesh = tor
	anel.material_override = _mat_brilho(Color(cor.r, cor.g, cor.b, 0.6))
	anel.scale = Vector3(1, 0.1, 1)
	anel.position.y = 0.04
	n.add_child(anel)
	var tw := corpo_obj.create_tween().set_loops()
	tw.tween_property(corpo_obj, "position:y", 0.25, 0.7).set_trans(Tween.TRANS_SINE)
	tw.tween_property(corpo_obj, "position:y", 0.0, 0.7).set_trans(Tween.TRANS_SINE)
	var giro := corpo_obj.create_tween().set_loops()
	giro.tween_property(corpo_obj, "rotation:y", TAU, 3.0).from(0.0)
	return n
