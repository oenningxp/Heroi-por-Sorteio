extends RefCounted
## Funções pra montar cenário com formas simples no estilo toon.

const Toon = preload("res://scripts/toon.gd")
const Modelos = preload("res://scripts/modelos.gd")

## Modelo do Blender parado no cenário, com colisões simples.
## formas: lista de [Shape3D, Vector3 posição local]. Retorna null se o modelo não existir.
static func modelo_fixo(pai: Node3D, nome: String, pos: Vector3, rot_y: float, formas: Array, escala: float = 1.0, contorno: float = 0.03) -> StaticBody3D:
	var modelo := Modelos.instanciar(nome, contorno)
	if modelo == null:
		return null
	var corpo := StaticBody3D.new()
	corpo.position = pos
	corpo.rotation.y = rot_y
	modelo.scale = Vector3.ONE * escala
	corpo.add_child(modelo)
	for f in formas:
		var col := CollisionShape3D.new()
		col.shape = f[0]
		col.position = f[1]
		corpo.add_child(col)
	pai.add_child(corpo)
	return corpo

## Objeto do Fantasy Props MegaKit (assets/props). "col" = tamanho da caixa de colisão (zero = sem).
## Os objetos do kit olham para +Z; aqui rot_y = 0 deixa a frente virada para +Z também.
static func prop(pai: Node3D, nome: String, pos: Vector3, rot_y: float = 0.0, col: Vector3 = Vector3.ZERO, escala: float = 1.0) -> Node3D:
	var m := Modelos.kit("props", nome)
	if m == null:
		return null
	m.scale = Vector3.ONE * escala
	# objetos pequenos: sem sombra e somem de longe (mais leve)
	var pequeno := col == Vector3.ZERO or col.length() < 1.2
	for mi in m.find_children("*", "MeshInstance3D", true, false):
		var g := mi as GeometryInstance3D
		g.visibility_range_end = 35.0 if pequeno else 90.0
		g.visibility_range_end_margin = 4.0
		g.visibility_range_fade_mode = GeometryInstance3D.VISIBILITY_RANGE_FADE_SELF
		if pequeno:
			g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	if col == Vector3.ZERO:
		m.position = pos
		m.rotation.y = rot_y
		pai.add_child(m)
		return m
	var corpo := StaticBody3D.new()
	corpo.position = pos
	corpo.rotation.y = rot_y
	corpo.add_child(m)
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = col * escala
	cs.shape = bs
	cs.position.y = col.y * escala / 2.0
	corpo.add_child(cs)
	pai.add_child(corpo)
	return corpo

## Colisão invisível (caixa).
static func colisao(pai: Node3D, tam: Vector3, pos: Vector3, rot_y: float = 0.0) -> void:
	var corpo := StaticBody3D.new()
	corpo.position = pos
	corpo.rotation.y = rot_y
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = tam
	col.shape = bs
	corpo.add_child(col)
	pai.add_child(corpo)

## Enfileira um modelo de segmento (muro, cerca) de a até b. Retorna false se o modelo não existir.
static func fileira(pai: Node3D, nome: String, a: Vector3, b: Vector3, comprimento_seg: float = 4.0) -> bool:
	if not Modelos.existe(nome):
		return false
	var d := b - a
	d.y = 0.0
	var total := d.length()
	var n := maxi(1, int(ceil(total / comprimento_seg)))
	var esc := total / (n * comprimento_seg)
	var rot := atan2(-d.z, d.x)
	for i in range(n):
		var m := Modelos.instanciar(nome, 0.02)
		m.position = a + d.normalized() * (comprimento_seg * esc * (i + 0.5))
		m.rotation.y = rot
		m.scale = Vector3(esc, 1, 1)
		pai.add_child(m)
	return true

static func forma_caixa(tam: Vector3, centro: Vector3) -> Array:
	var bs := BoxShape3D.new()
	bs.size = tam
	return [bs, centro]

static func forma_cilindro(raio: float, altura: float, centro: Vector3) -> Array:
	var cs := CylinderShape3D.new()
	cs.radius = raio
	cs.height = altura
	return [cs, centro]

## Casa do Medieval Village MegaKit (Quaternius, CC0) montada peça por peça. Frente = -Z local.
## larg e prof em metros (múltiplos de 2), andares 1 ou 2.
static func casa_vila(pai: Node3D, centro: Vector3, rot_y: float, larg: int, prof: int, andares: int, semente: int, opc: Dictionary = {}) -> StaticBody3D:
	if not Modelos.existe_kit("vila", "Wall_Plaster_Straight"):
		return null
	var rng := RandomNumberGenerator.new()
	rng.seed = semente
	var corpo := StaticBody3D.new()
	corpo.position = centro
	corpo.rotation.y = rot_y
	pai.add_child(corpo)
	var casa := Node3D.new()
	corpo.add_child(casa)
	const ALT := 3.12
	var hx := larg / 2.0
	var hz := prof / 2.0
	var tijolo := rng.randf() < 0.6
	if opc.has("tijolo"):
		tijolo = opc["tijolo"]
	var com_porta: bool = opc.get("porta", true)
	var torre: bool = opc.get("torre", false)
	# lados: [origem do lado, direção ao longo do lado, yaw da peça, nº de módulos, é a frente?]
	var lados := [
		[Vector3(-hx, 0, -hz), Vector3.RIGHT, PI, larg >> 1, true],
		[Vector3(-hx, 0, hz), Vector3.RIGHT, 0.0, larg >> 1, false],
		[Vector3(-hx, 0, -hz), Vector3.BACK, -PI / 2.0, prof >> 1, false],
		[Vector3(hx, 0, -hz), Vector3.BACK, PI / 2.0, prof >> 1, false],
	]
	for andar in range(andares):
		var y := andar * ALT
		var mat := "UnevenBrick" if (andar == 0 and tijolo) else "Plaster"
		for l in lados:
			var origem: Vector3 = l[0]
			var dir: Vector3 = l[1]
			var n: int = l[3]
			for i in range(n):
				var nome := "Wall_%s_Straight" % mat
				var porta := false
				if com_porta and andar == 0 and l[4] and i == (n >> 1):
					nome = "Wall_%s_Door_Round" % mat
					porta = true
				elif (i + andar) % 2 == 1 or (andar > 0 and rng.randf() < 0.5):
					nome = "Wall_%s_Window_Wide_Round" % mat if rng.randf() < 0.5 else "Wall_%s_Window_Thin_Round" % mat
				var peca := Modelos.vila(nome)
				if peca == null:
					peca = Modelos.vila("Wall_Plaster_Straight")
				peca.position = origem + dir * (1.0 + 2.0 * i) + Vector3(0, y, 0)
				peca.rotation.y = l[2]
				casa.add_child(peca)
				# vidro e venezianas nas janelas
				var extras := []
				if nome.contains("Window_Thin"):
					extras = ["Window_Thin_Round1", "WindowShutters_Thin_Round_Open"]
				elif nome.contains("Window_Wide"):
					extras = ["WindowShutters_Wide_Round_Open" if rng.randf() < 0.7 else "WindowShutters_Wide_Round_Closed"]
				for e in extras:
					var x := Modelos.vila(e)
					if x:
						x.position = peca.position
						x.rotation.y = l[2]
						casa.add_child(x)
				if porta:
					var p := Modelos.vila("Door_1_Round")
					if p:
						p.position = peca.position + Basis(Vector3.UP, l[2]) * Vector3(-0.55, 0, 0)
						p.rotation.y = l[2]
						casa.add_child(p)
						corpo.set_meta("porta_no", p)
					corpo.set_meta("porta_local", peca.position)
					_enfeitar_porta(casa, peca.position, l[2])
		for cx in [-hx, hx]:
			for cz in [-hz, hz]:
				var canto := Modelos.vila("Corner_Exterior_Wood")
				if canto:
					canto.position = Vector3(cx, y, cz)
					casa.add_child(canto)
	# telhado + empenas
	var topo := andares * ALT
	var telhado := Modelos.vila("Roof_Tower_RoundTiles" if torre else "Roof_RoundTiles_%dx%d" % [larg, prof])
	if telhado:
		telhado.position = Vector3(0, topo, 0)
		casa.add_child(telhado)
	for lado in ([] if torre else [-1.0, 1.0]):
		var emp := Modelos.vila("Roof_Front_Brick%d" % larg)
		if emp:
			emp.position = Vector3(0, topo, lado * hz)
			emp.rotation.y = 0.0 if lado > 0 else PI
			casa.add_child(emp)
	var chamine := Modelos.vila("Prop_Chimney") if not torre and opc.get("chamine", true) else null
	if chamine:
		chamine.position = Vector3(hx * 0.5, topo + 1.0, hz * 0.3)
		casa.add_child(chamine)
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	var alt_col := topo + (6.0 if torre else 3.0)
	bs.size = Vector3(larg + 0.2, alt_col, prof + 0.2)
	col.shape = bs
	col.position = Vector3(0, alt_col / 2.0, 0)
	corpo.add_child(col)
	corpo.add_to_group("casa_vila")
	if pai.is_inside_tree():
		Jogo.mapa_forma("ret", pai.global_transform * centro, Vector2(larg + 0.4, prof + 0.4), rot_y, Color(0.62, 0.36, 0.28))
	return corpo

## Moldura, degrau, lanterna acesa e maçaneta na porta da frente (que fica virada para -Z).
static func _enfeitar_porta(casa: Node3D, pos: Vector3, yaw: float) -> void:
	var b := Basis(Vector3.UP, yaw)
	var moldura := Modelos.vila("DoorFrame_Round_WoodDark")
	if moldura:
		moldura.position = pos
		moldura.rotation.y = yaw
		casa.add_child(moldura)
	var degrau := MeshInstance3D.new()
	var dm := BoxMesh.new()
	dm.size = Vector3(1.8, 0.14, 0.7)
	degrau.mesh = dm
	degrau.material_override = Toon.material(Color(0.62, 0.6, 0.58), 0.015)
	degrau.position = pos + b * Vector3(0, 0.07, 0.45)
	degrau.rotation.y = yaw
	casa.add_child(degrau)
	# lanterna: suporte de ferro + caixinha de vidro que brilha
	var suporte := MeshInstance3D.new()
	var sm := BoxMesh.new()
	sm.size = Vector3(0.06, 0.06, 0.4)
	suporte.mesh = sm
	suporte.material_override = Toon.material(Color(0.15, 0.13, 0.13), 0.0)
	suporte.position = pos + b * Vector3(-0.95, 2.35, 0.25)
	suporte.rotation.y = yaw
	casa.add_child(suporte)
	var vidro := MeshInstance3D.new()
	var vm := BoxMesh.new()
	vm.size = Vector3(0.2, 0.3, 0.2)
	vidro.mesh = vm
	var mv := StandardMaterial3D.new()
	mv.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mv.albedo_color = Color(1.0, 0.8, 0.45)
	vidro.material_override = mv
	vidro.position = pos + b * Vector3(-0.95, 2.15, 0.45)
	casa.add_child(vidro)
	var tampa := MeshInstance3D.new()
	var tm := CylinderMesh.new()
	tm.top_radius = 0.0
	tm.bottom_radius = 0.18
	tm.height = 0.14
	tampa.mesh = tm
	tampa.material_override = Toon.material(Color(0.15, 0.13, 0.13), 0.0)
	tampa.position = vidro.position + Vector3(0, 0.22, 0)
	casa.add_child(tampa)

## Casa do Blender (casa1..casa4) com colisão de caixa. Frente = -Z local.
static func casa_modelo(pai: Node3D, centro: Vector3, rot_y: float, variante: int, escala: Vector3 = Vector3.ONE) -> StaticBody3D:
	# preferir a casa montada com o kit medieval
	var larg := clampi(int(round(5.5 * escala.x / 2.0)) * 2, 6, 8)
	var prof := clampi(int(round(5.0 * escala.z / 2.0)) * 2, 6, 10)
	var kit := casa_vila(pai, centro, rot_y, larg, prof, 2 if variante % 2 == 0 else 1 + int(escala.y > 1.1), variante * 31 + int(centro.x * 7.0 + centro.z * 3.0))
	if kit:
		return kit
	var modelo := Modelos.instanciar("casa%d" % variante)
	if modelo == null:
		return null
	var corpo := StaticBody3D.new()
	corpo.position = centro
	corpo.rotation.y = rot_y
	modelo.scale = escala
	corpo.add_child(modelo)
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = Vector3(5.8, 4.2, 5.3) * escala
	col.shape = bs
	col.position = Vector3(0, 2.1 * escala.y, 0)
	corpo.add_child(col)
	pai.add_child(corpo)
	return corpo

static func direcao_para_yaw(d: Vector3) -> float:
	return atan2(-d.x, -d.z)

## Ponto na frente de um prédio (a frente de cada prédio é o seu -Z local).
static func frente(centro: Vector3, rot_y: float, dist: float) -> Vector3:
	return centro + Basis(Vector3.UP, rot_y) * Vector3(0, 0, -dist)

static func ambiente(pai: Node3D) -> Dictionary:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var ceu := ProceduralSkyMaterial.new()
	ceu.sky_top_color = Color(0.3, 0.58, 0.95)
	ceu.sky_horizon_color = Color(0.74, 0.87, 0.98)
	ceu.ground_horizon_color = Color(0.74, 0.87, 0.98)
	ceu.ground_bottom_color = Color(0.42, 0.58, 0.42)
	var sky := Sky.new()
	sky.sky_material = ceu
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 0.22
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.tonemap_exposure = 1.0
	env.tonemap_white = 3.0
	env.glow_enabled = true
	env.glow_intensity = 0.3
	env.glow_hdr_threshold = 1.3
	env.fog_enabled = true
	env.fog_light_color = Color(0.78, 0.88, 0.98)
	env.fog_density = 0.003
	var we := WorldEnvironment.new()
	we.environment = env
	pai.add_child(we)
	var sol := DirectionalLight3D.new()
	sol.rotation_degrees = Vector3(-48, -35, 0)
	sol.light_energy = 0.85
	sol.light_color = Color(1.0, 0.96, 0.88)
	sol.shadow_enabled = true
	sol.shadow_bias = 0.05
	sol.directional_shadow_max_distance = 55.0
	sol.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	pai.add_child(sol)
	return {"env": env, "ceu": ceu, "sol": sol}

static func chao(pai: Node3D, tamanho: float, cor: Color) -> void:
	var corpo := StaticBody3D.new()
	var forma := CollisionShape3D.new()
	forma.shape = WorldBoundaryShape3D.new()
	corpo.add_child(forma)
	var mi := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(tamanho, tamanho)
	mi.mesh = pm
	# chão muito claro (areia, neve) estoura no sol: limita o brilho
	var c := cor
	if c.v > 0.66:
		c = Color.from_hsv(c.h, minf(c.s * 1.15, 1.0), 0.66)
	var mat := Toon.material_novo(c * 0.92, 0.0, Color(0.5, 0.56, 0.74))
	mat.set_shader_parameter("brilho_borda", 0.0)
	mat.set_shader_parameter("manchas", 0.45)
	mi.material_override = mat
	corpo.add_child(mi)
	pai.add_child(corpo)

## Só visual (sem colisão).
static func visual(pai: Node3D, mesh: Mesh, cor: Color, pos: Vector3, contorno: float = 0.02, rot_y: float = 0.0) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, contorno)
	mi.position = pos
	mi.rotation.y = rot_y
	pai.add_child(mi)
	return mi

static func piso(pai: Node3D, tam: Vector2, pos: Vector3, cor: Color, rot_y: float = 0.0) -> MeshInstance3D:
	var bm := BoxMesh.new()
	bm.size = Vector3(tam.x, 0.04, tam.y)
	if tam.x < 300.0 and pai.is_inside_tree():
		Jogo.mapa_forma("ret", pai.global_transform * pos, tam, rot_y, cor.darkened(0.1))
	return visual(pai, bm, cor, pos + Vector3(0, 0.02, 0), 0.0, rot_y)

## Pavimento de pedras (textura do Medieval Village MegaKit) projetado no mundo.
static func calcada(mi: MeshInstance3D, escala: float = 0.33, tom: Color = Color(1.0, 0.96, 0.9)) -> void:
	var tex := Modelos._textura("res://assets/vila/T_UnevenBrick_BaseColor.png")
	if tex == null or mi == null:
		return
	var m := StandardMaterial3D.new()
	m.albedo_texture = tex
	m.albedo_color = tom
	m.uv1_triplanar = true
	m.uv1_world_triplanar = true
	m.uv1_scale = Vector3.ONE * escala
	m.diffuse_mode = BaseMaterial3D.DIFFUSE_TOON
	m.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	m.roughness = 1.0
	var nrm := Modelos._textura("res://assets/vila/T_UnevenBrick_Normal.png")
	if nrm:
		m.normal_enabled = true
		m.normal_texture = nrm
	mi.material_override = m

## Troca o material de um modelo inteiro por uma textura de pedra projetada no mundo.
static func texturizar(n: Node, textura: String, escala: float = 0.5, tom: Color = Color.WHITE) -> void:
	if n == null:
		return
	var tex := Modelos._textura("res://assets/vila/%s_BaseColor.png" % textura)
	if tex == null:
		return
	var m := StandardMaterial3D.new()
	m.albedo_texture = tex
	m.albedo_color = tom
	m.uv1_triplanar = true
	m.uv1_world_triplanar = true
	m.uv1_scale = Vector3.ONE * escala
	m.diffuse_mode = BaseMaterial3D.DIFFUSE_TOON
	m.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	var nrm := Modelos._textura("res://assets/vila/%s_Normal.png" % textura)
	if nrm:
		m.normal_enabled = true
		m.normal_texture = nrm
	_aplicar_mat(n, m)

static func _aplicar_mat(n: Node, m: Material) -> void:
	var mi := n as MeshInstance3D
	if mi:
		mi.material_override = m
	for c in n.get_children():
		_aplicar_mat(c, m)

static func disco(pai: Node3D, raio: float, pos: Vector3, cor: Color) -> MeshInstance3D:
	var cm := CylinderMesh.new()
	cm.top_radius = raio
	cm.bottom_radius = raio
	cm.height = 0.05
	if pai.is_inside_tree():
		Jogo.mapa_forma("circ", pai.global_transform * pos, raio, 0.0, cor.darkened(0.1))
	return visual(pai, cm, cor, pos + Vector3(0, 0.025, 0), 0.0)

static func solido(pai: Node3D, mesh: Mesh, forma: Shape3D, cor: Color, pos: Vector3, rot_y: float = 0.0, contorno: float = 0.03) -> StaticBody3D:
	var corpo := StaticBody3D.new()
	corpo.position = pos
	corpo.rotation.y = rot_y
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = material_auto(cor, contorno)
	corpo.add_child(mi)
	var col := CollisionShape3D.new()
	col.shape = forma
	corpo.add_child(col)
	pai.add_child(corpo)
	return corpo

## Material com textura escolhida pela cor: cinza claro vira pedra, marrom vira madeira,
## bege claro vira reboco. Assim os blocos simples não ficam lisos e brancos.
static func material_auto(cor: Color, contorno: float = 0.03) -> Material:
	var nome := ""
	var escala := 0.5
	var tom := cor
	if cor.s < 0.16 and cor.v > 0.5 and cor.v <= 0.92:
		nome = "T_RockTrim"
		escala = 0.45
		tom = cor * 0.92
	elif cor.h > 0.02 and cor.h < 0.14 and cor.s > 0.3 and cor.v < 0.72:
		nome = "T_WoodTrim"
		escala = 0.7
		tom = cor.lightened(0.25)
	elif cor.h > 0.04 and cor.h < 0.16 and cor.s < 0.45 and cor.v >= 0.72:
		nome = "T_Plaster"
		escala = 0.35
		tom = cor * 0.9
	if nome == "":
		return Toon.material(cor, contorno)
	var tex := Modelos._textura("res://assets/vila/%s_BaseColor.png" % nome)
	tom.a = 1.0
	return Toon.material_textura(Color(tom.r, tom.g, tom.b), tex, escala, contorno)

static func caixa(pai: Node3D, tam: Vector3, pos: Vector3, cor: Color, rot_y: float = 0.0, contorno: float = 0.03) -> StaticBody3D:
	var bm := BoxMesh.new()
	bm.size = tam
	var bs := BoxShape3D.new()
	bs.size = tam
	if tam.y > 1.5 and tam.x * tam.z > 2.0 and pai.is_inside_tree():
		Jogo.mapa_forma("ret", pai.global_transform * pos, Vector2(tam.x, tam.z), rot_y, cor.darkened(0.35))
	return solido(pai, bm, bs, cor, pos, rot_y, contorno)

static func cilindro(pai: Node3D, raio_cima: float, raio_baixo: float, altura: float, pos: Vector3, cor: Color, contorno: float = 0.03) -> StaticBody3D:
	var cm := CylinderMesh.new()
	cm.top_radius = raio_cima
	cm.bottom_radius = raio_baixo
	cm.height = altura
	var cs := CylinderShape3D.new()
	cs.radius = max(raio_cima, raio_baixo)
	cs.height = altura
	return solido(pai, cm, cs, cor, pos, 0.0, contorno)

static func cone(pai: Node3D, raio: float, altura: float, pos: Vector3, cor: Color) -> MeshInstance3D:
	var cm := CylinderMesh.new()
	cm.top_radius = 0.0
	cm.bottom_radius = raio
	cm.height = altura
	return visual(pai, cm, cor, pos, 0.04)

## Placa de madeira com o texto pintado (não flutua: tem tábua atrás e, se "poste" > 0, um poste até o chão).
## Placas grandes também dão nome ao lugar (aparece no topo da tela quando o Dario chega perto).
static func placa(pai: Node3D, texto: String, pos: Vector3, rot_y: float, tamanho: int = 64, cor: Color = Color(0.98, 0.9, 0.7), poste: float = 0.0) -> Label3D:
	var l := Label3D.new()
	l.text = texto
	l.font_size = tamanho
	l.pixel_size = 0.006
	l.modulate = Color(0.24, 0.14, 0.08)
	l.outline_size = 0
	l.double_sided = false
	l.position = pos
	l.rotation.y = rot_y
	pai.add_child(l)
	var linhas := texto.split("\n")
	var maior := 0
	for ln in linhas:
		maior = maxi(maior, ln.length())
	var larg := maior * tamanho * 0.006 * 0.58 + 0.5
	var alt := linhas.size() * tamanho * 0.006 * 1.25 + 0.3
	var tabua := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(larg, alt, 0.08)
	tabua.mesh = bm
	tabua.material_override = Toon.material(cor.lerp(Color(0.72, 0.52, 0.32), 0.7), 0.015)
	tabua.position = Vector3(0, 0, -0.06)
	l.add_child(tabua)
	var borda := MeshInstance3D.new()
	var bb := BoxMesh.new()
	bb.size = Vector3(larg + 0.12, alt + 0.12, 0.05)
	borda.mesh = bb
	borda.material_override = Toon.material(Color(0.4, 0.27, 0.16), 0.0)
	borda.position = Vector3(0, 0, -0.11)
	l.add_child(borda)
	if poste > 0.0:
		for x in ([0.0] if larg < 1.6 else [-larg * 0.35, larg * 0.35]):
			var cm := CylinderMesh.new()
			cm.top_radius = 0.06
			cm.bottom_radius = 0.07
			cm.height = poste
			var pm := MeshInstance3D.new()
			pm.mesh = cm
			pm.material_override = Toon.material(Color(0.42, 0.29, 0.18), 0.015)
			pm.position = Vector3(x, -alt / 2.0 - poste / 2.0 + alt / 2.0, -0.16)
			pm.position.y = -poste / 2.0
			l.add_child(pm)
	return l

## Nome de um lugar sem placa: aparece no topo da tela (e no mapa) quando o Dario chega perto.
static func lugar(pai: Node3D, nome: String, pos: Vector3, raio: float = 10.0) -> Node3D:
	var n := Node3D.new()
	n.name = "Lugar"
	n.position = pos
	n.add_to_group("lugar")
	n.set_meta("nome", nome)
	n.set_meta("raio", raio)
	pai.add_child(n)
	return n

## Prédio com telhado, porta e janelas viradas pro -Z local.
static func predio(pai: Node3D, centro: Vector3, rot_y: float, tam: Vector3, parede: Color, telhado: Color) -> StaticBody3D:
	var p := caixa(pai, tam, centro + Vector3(0, tam.y / 2.0, 0), parede, rot_y)
	var pm := PrismMesh.new()
	pm.size = Vector3(tam.z + 0.8, tam.y * 0.6, tam.x + 0.8)
	var teto := MeshInstance3D.new()
	teto.mesh = pm
	teto.material_override = Toon.material(telhado, 0.04)
	teto.position = Vector3(0, tam.y / 2.0 + tam.y * 0.3 + 0.03, 0)
	teto.rotation.y = PI / 2.0
	p.add_child(teto)
	var porta := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(1.2, 2.0, 0.12)
	porta.mesh = bm
	porta.material_override = Toon.material(Color(0.45, 0.29, 0.2), 0.02)
	porta.position = Vector3(0, -tam.y / 2.0 + 1.0, -tam.z / 2.0 - 0.04)
	p.add_child(porta)
	for x in [-tam.x * 0.3, tam.x * 0.3]:
		var jan := MeshInstance3D.new()
		var jm := BoxMesh.new()
		jm.size = Vector3(0.85, 0.85, 0.1)
		jan.mesh = jm
		jan.material_override = Toon.material(Color(1.0, 0.9, 0.6), 0.02)
		jan.position = Vector3(x, 0.15 * tam.y, -tam.z / 2.0 - 0.04)
		p.add_child(jan)
	return p

static var _n_arvore := 0

static func arvore(pai: Node3D, pos: Vector3, escala: float) -> void:
	_n_arvore += 1
	const TIPOS := ["CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5",
		"CherryBlossom_1", "Birch_2", "CommonTree_2", "CherryBlossom_3", "TallThick_1", "Birch_4", "CommonTree_4"]
	var modelo := Modelos.natureza(TIPOS[_n_arvore % TIPOS.size()])
	if modelo:
		escala *= 0.8
	else:
		modelo = Modelos.instanciar("arvore%d" % (_n_arvore % 3 + 1), 0.03)
	if modelo:
		var corpo := StaticBody3D.new()
		corpo.position = pos
		corpo.rotation.y = float(_n_arvore) * 1.7
		modelo.scale = Vector3.ONE * escala
		corpo.add_child(modelo)
		var col := CollisionShape3D.new()
		var cs := CylinderShape3D.new()
		cs.radius = 0.35 * escala
		cs.height = 2.6 * escala
		col.shape = cs
		col.position.y = 1.3 * escala
		corpo.add_child(col)
		pai.add_child(corpo)
		return
	var arv := cilindro(pai, 0.22 * escala, 0.32 * escala, 2.2 * escala, pos + Vector3(0, 1.1 * escala, 0), Color(0.5, 0.33, 0.22))
	var tons := [Color(0.33, 0.62, 0.32), Color(0.4, 0.7, 0.36), Color(0.3, 0.56, 0.3)]
	var offs := [Vector3(0, 1.6, 0), Vector3(0.6, 1.2, 0.3), Vector3(-0.5, 1.3, -0.3)]
	for i in range(3):
		var sm := SphereMesh.new()
		sm.radius = (1.15 - i * 0.2) * escala
		sm.height = sm.radius * 2.0
		var copa := MeshInstance3D.new()
		copa.mesh = sm
		copa.material_override = Toon.material(tons[i], 0.04, Color(0.4, 0.5, 0.72))
		copa.position = offs[i] * escala
		arv.add_child(copa)

## Sala sem teto (paredes + piso) com abertura de porta no lado +Z.
static func sala(pai: Node3D, centro: Vector3, largura: float, prof: float, altura: float, parede: Color, piso_cor: Color) -> void:
	var chao := caixa(pai, Vector3(largura, 0.2, prof), centro + Vector3(0, -0.1, 0), piso_cor, 0.0, 0.0)
	(chao.get_child(0) as MeshInstance3D).material_override = Toon.material(piso_cor, 0.0)
	# tábuas do assoalho (só desenho)
	for k in range(int(largura / 1.2)):
		var x := -largura / 2.0 + (k + 1) * 1.2
		var bm := BoxMesh.new()
		bm.size = Vector3(0.04, 0.01, prof)
		visual(pai, bm, piso_cor.darkened(0.25), centro + Vector3(x, 0.005, 0), 0.0)
	var e := 0.5
	caixa(pai, Vector3(largura + e * 2, altura, e), centro + Vector3(0, altura / 2.0, -prof / 2.0 - e / 2.0), parede)
	caixa(pai, Vector3(e, altura, prof), centro + Vector3(-largura / 2.0 - e / 2.0, altura / 2.0, 0), parede)
	caixa(pai, Vector3(e, altura, prof), centro + Vector3(largura / 2.0 + e / 2.0, altura / 2.0, 0), parede)
	var lado := (largura - 2.6) / 2.0
	caixa(pai, Vector3(lado, altura, e), centro + Vector3(-largura / 2.0 + lado / 2.0, altura / 2.0, prof / 2.0 + e / 2.0), parede)
	caixa(pai, Vector3(lado, altura, e), centro + Vector3(largura / 2.0 - lado / 2.0, altura / 2.0, prof / 2.0 + e / 2.0), parede)
	caixa(pai, Vector3(2.6, altura - 3.0, e), centro + Vector3(0, 3.0 + (altura - 3.0) / 2.0, prof / 2.0 + e / 2.0), parede)
	# porta dupla fechada no vão (por fora da sala não tem nada: assim não aparece o vazio)
	var zp := centro.z + prof / 2.0 + e * 0.75
	for lado_p in [-1.0, 1.0]:
		caixa(pai, Vector3(1.28, 2.95, 0.12), Vector3(centro.x + lado_p * 0.65, centro.y + 1.48, zp), Color(0.46, 0.3, 0.18), 0.0, 0.015)
		caixa(pai, Vector3(0.08, 0.5, 0.06), Vector3(centro.x + lado_p * 0.14, centro.y + 1.3, zp - 0.09), Color(0.85, 0.68, 0.3), 0.0, 0.0)
		for y in [0.6, 2.4]:
			caixa(pai, Vector3(1.1, 0.12, 0.05), Vector3(centro.x + lado_p * 0.65, centro.y + y, zp - 0.08), Color(0.3, 0.19, 0.11), 0.0, 0.0)
	caixa(pai, Vector3(3.0, 0.25, 0.3), Vector3(centro.x, centro.y + 3.05, zp - 0.1), Color(0.32, 0.21, 0.13), 0.0, 0.0)
	# teto com vigas (sem teto o sol entrava e deixava tudo estourado) e luz quente
	caixa(pai, Vector3(largura + 1.0, 0.3, prof + 1.0), centro + Vector3(0, altura + 0.15, 0), parede.darkened(0.35), 0.0, 0.0)
	var nv := int(prof / 3.0)
	for k in range(nv):
		caixa(pai, Vector3(largura, 0.25, 0.3), centro + Vector3(0, altura - 0.12, -prof / 2.0 + (k + 0.5) * prof / nv), Color(0.4, 0.27, 0.17), 0.0, 0.0)
	for k in range(2 if prof > 14.0 else 1):
		var luz := OmniLight3D.new()
		luz.light_color = Color(1.0, 0.84, 0.62)
		luz.light_energy = 0.9
		luz.omni_range = maxf(largura, prof) * 0.75
		luz.position = centro + Vector3(0, altura - 1.0, (k - 0.5) * prof * 0.45 if prof > 14.0 else 0.0)
		pai.add_child(luz)
	# rodapé
	caixa(pai, Vector3(largura, 0.25, 0.08), centro + Vector3(0, 0.12, -prof / 2.0 + 0.04), parede.darkened(0.45), 0.0, 0.0)
	caixa(pai, Vector3(0.08, 0.25, prof), centro + Vector3(-largura / 2.0 + 0.04, 0.12, 0), parede.darkened(0.45), 0.0, 0.0)
	caixa(pai, Vector3(0.08, 0.25, prof), centro + Vector3(largura / 2.0 - 0.04, 0.12, 0), parede.darkened(0.45), 0.0, 0.0)
