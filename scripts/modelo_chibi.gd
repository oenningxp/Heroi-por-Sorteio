extends Node3D
## Modelo provisório estilo chibi, feito com formas simples.
## Depois troca pelos modelos do VRoid sem mexer no resto do jogo.

const Toon = preload("res://scripts/toon.gd")
const Modelos = preload("res://scripts/modelos.gd")
const Retarget = preload("res://scripts/retarget.gd")

## animações usadas pelos personagens VRM: nome no jogo -> animação da UAL
const ANIMS := {
	"parado": "Idle", "andar": "Walk", "correr": "Jog_Fwd", "no_ar": "Jump",
	"espada": "Sword_Attack", "soco": "Punch_Jab", "magia": "Spell_Simple_Shoot", "caido": "Death01",
	"cochilo": "Idle_Tired", "falando": "Idle_Talking", "sentado": "Sitting_Idle",
}
## combate de espada (só quem usa espada): golpes, rolamento e reações
const ANIMS_ESPADA := {
	"leve_a": "Sword_Light_A", "leve_a_rec": "Sword_Light_A_Rec",
	"leve_b": "Sword_Light_B", "leve_b_rec": "Sword_Light_B_Rec",
	"leve_c": "Sword_Light_C", "leve_c_rec": "Sword_Light_C_Rec",
	"pesado": "Sword_Heavy_A", "pesado_rec": "Sword_Heavy_A_Rec",
	"estocada": "Sword_Dash", "rolar": "Roll", "dano": "Hit_Chest", "recuo": "Hit_Knockback",
	"guarda": "Sword_Idle",
}
static var _libs := {}
static var _tex_cinza := {}

var _vrm: Node3D
var _ap: AnimationPlayer
var _anim_atual := ""

var cor_pele := Color(0.98, 0.87, 0.78)
var cor_cabelo := Color(0.43, 0.27, 0.18)
var cor_roupa := Color(0.27, 0.47, 0.31)
var cor_detalhe := Color(0.59, 0.43, 0.27)
var cor_olhos := Color(0.27, 0.51, 0.27)
var cabelo_longo := false
var cachecol := false
## Acessórios: "cachecol", "coroa", "capuz", "oculos", "coque", "chapeu", "olheiras", "moeda"
var acessorios: Array = []
## Modelo do Blender: "dario", "celestina", "lira", "hilda", "rei", "npc_h", "npc_m".
## Vazio = escolhe npc_h/npc_m e pinta com as cores acima.
var personagem := ""
var largura := 1.0

## 0 = parado, 1 = correndo. O jogador atualiza isso.
var andando := 0.0
var no_ar := false
var arma := ""          # "espada" ou "cajado"
var deitado := false    # caído no chão
var sentado := false   # sentado (o Rei no trono)
var dormindo := false   # cochilando em pé (cabeça caída)
var _golpe := 0.0
## Ação de combate tocando (golpe, rolamento...). Enquanto tiver, o andar/parado não interfere.
var _acao := ""
## Postura de luta: parado com a espada em guarda.
var em_guarda := false
## Pontos da lâmina (base e ponta), para o rastro do golpe.
var lamina_base: Node3D
var lamina_ponta: Node3D
var _brilho: MeshInstance3D

var _raiz: Node3D
var _cabeca: Node3D
var _braco_e: Node3D
var _braco_d: Node3D
var _perna_e: Node3D
var _perna_d: Node3D
var _t := 0.0

func _ready() -> void:
	if not _montar_vrm():
		_montar()

static func limpar_cache() -> void:
	_libs.clear()
	_tex_cinza.clear()
	Retarget.limpar()

func _nome_vrm() -> String:
	if personagem != "":
		return personagem
	# figurantes: aldeã (npc_m1), aldeão de colete (npc_h1) e de túnica vermelha (npc_h2)
	if "coque" in acessorios or cabelo_longo:
		return "npc_m1"
	if "chapeu" in acessorios:
		return "npc_h2"
	var h := int(cor_roupa.r * 97.0 + cor_roupa.g * 57.0 + cor_roupa.b * 31.0 + cor_cabelo.r * 13.0)
	return "npc_h1" if h % 2 == 0 else "npc_h2"

## Figurantes: a roupa e o cabelo do VRoid viram tons de cinza e são pintados com as cores
## deste morador, assim a multidão não parece um monte de clones.
func _pintar_figurante(n: Node) -> void:
	var mi := n as MeshInstance3D
	if mi and mi.mesh:
		for i in range(mi.mesh.get_surface_count()):
			var m := mi.get_active_material(i) as ShaderMaterial
			if m == null:
				continue
			var nome := m.resource_name
			var alvo := Color.WHITE
			if nome.contains("Tops"):
				alvo = cor_roupa
			elif nome.contains("Bottoms"):
				alvo = cor_detalhe.darkened(0.15)
			elif nome.contains("Shoes"):
				alvo = cor_detalhe.darkened(0.45)
			elif nome.contains("HAIR"):
				alvo = cor_cabelo
			else:
				continue
			var tex = m.get_shader_parameter("_MainTex")
			if not (tex is Texture2D):
				continue
			var cinza := _cinza(tex)
			if cinza == null:
				continue
			var novo := m.duplicate() as ShaderMaterial
			novo.set_shader_parameter("_MainTex", cinza)
			novo.set_shader_parameter("_ShadeTexture", cinza)
			var c := alvo.lightened(0.12)
			novo.set_shader_parameter("_Color", Color(c.r, c.g, c.b, 1.0))
			var sc := alvo.darkened(0.3).lerp(Color(0.55, 0.45, 0.7), 0.25)
			novo.set_shader_parameter("_ShadeColor", Color(sc.r, sc.g, sc.b, 1.0))
			mi.set_surface_override_material(i, novo)
	for c in n.get_children():
		_pintar_figurante(c)

static func _cinza(tex: Texture2D) -> Texture2D:
	var k := tex.get_rid().get_id()
	if _tex_cinza.has(k):
		return _tex_cinza[k]
	var img := tex.get_image()
	if img == null:
		return null
	img = img.duplicate() as Image
	if img.is_compressed():
		img.decompress()
	img.adjust_bcs(1.0, 1.1, 0.0)
	# deixa o cinza com brilho médio ~0,8 (roupa vermelha escura não vira preta)
	var media := img.duplicate() as Image
	media.resize(1, 1, Image.INTERPOLATE_BILINEAR)
	var lum := media.get_pixel(0, 0).get_luminance()
	if lum > 0.02:
		img.adjust_bcs(clampf(0.8 / lum, 0.8, 4.0), 1.0, 1.0)
	img.generate_mipmaps()
	var t := ImageTexture.create_from_image(img)
	_tex_cinza[k] = t
	return t

func _caminho_vrm() -> String:
	return "res://assets/personagens/%s.vrm" % _nome_vrm()

## Personagem anime feito no VRoid (assets/personagens/<nome>.vrm), animado com a UAL.
func _montar_vrm() -> bool:
	if _nome_vrm() == "" or not ResourceLoader.exists(_caminho_vrm()):
		return false
	var cena := load(_caminho_vrm()) as PackedScene
	if cena == null:
		return false
	_vrm = cena.instantiate() as Node3D
	var esq := Retarget._achar(_vrm, "Skeleton3D") as Skeleton3D
	if esq == null:
		_vrm.free()
		_vrm = null
		return false
	_raiz = Node3D.new()
	add_child(_raiz)
	_raiz.add_child(_vrm)
	_vrm.rotation.y = PI   # VRM olha para +Z; no jogo a frente é -Z
	if personagem == "":
		_pintar_figurante(_vrm)
	_vrm.scale = Vector3.ONE * 0.95
	_ap = AnimationPlayer.new()
	_ap.name = "AnimJogo"
	_vrm.add_child(_ap)
	_ap.root_node = NodePath("..")
	var caminho := str(_vrm.get_path_to(esq))
	var lib: AnimationLibrary
	var nomes := ANIMS.duplicate()
	if arma == "espada":
		nomes.merge(ANIMS_ESPADA)
	var chave := _nome_vrm() + ("+espada" if arma == "espada" else "")
	if _libs.has(chave):
		lib = _libs[chave]
	else:
		lib = Retarget.biblioteca(esq, caminho, nomes)
		_libs[chave] = lib
	_ap.add_animation_library("", lib)
	_arma_vrm(esq)
	if "coroa" in acessorios:
		_coroa_vrm(esq)
	_tocar("parado", 0.0)
	return true

func _arma_vrm(esq: Skeleton3D) -> void:
	if arma == "":
		return
	var mao := BoneAttachment3D.new()
	mao.bone_name = "RightHand" if esq.find_bone("RightHand") >= 0 else "J_Bip_R_Hand"
	esq.add_child(mao)
	# no perfil humanoide do Godot o Y do osso da mão aponta para os dedos e o X para o polegar
	var segura := Node3D.new()
	segura.position = Vector3(0.0, 0.075, -0.015)
	segura.rotation.y = PI / 2.0
	mao.add_child(segura)
	if arma == "espada":
		var lamina := BoxMesh.new()
		lamina.size = Vector3(0.035, 0.09, 0.8)
		_parte(lamina, Color(0.82, 0.8, 0.74), Vector3(0, 0, 0.5), segura, 0.006)
		lamina_base = Node3D.new()
		lamina_base.position = Vector3(0, 0, 0.16)
		segura.add_child(lamina_base)
		lamina_ponta = Node3D.new()
		lamina_ponta.position = Vector3(0, 0, 0.9)
		segura.add_child(lamina_ponta)
		# brilho da lâmina (ataque carregado)
		var bm := BoxMesh.new()
		bm.size = Vector3(0.09, 0.16, 0.86)
		_brilho = MeshInstance3D.new()
		_brilho.mesh = bm
		var mb := StandardMaterial3D.new()
		mb.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		mb.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		mb.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
		mb.albedo_color = Color(1.0, 0.8, 0.35, 0.0)
		mb.cull_mode = BaseMaterial3D.CULL_DISABLED
		_brilho.material_override = mb
		_brilho.position = Vector3(0, 0, 0.5)
		_brilho.visible = false
		_brilho.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		segura.add_child(_brilho)
		var guarda := BoxMesh.new()
		guarda.size = Vector3(0.22, 0.04, 0.05)
		_parte(guarda, Color(0.55, 0.4, 0.22), Vector3(0, 0, 0.09), segura, 0.005)
		var cabo := CylinderMesh.new()
		cabo.top_radius = 0.02
		cabo.bottom_radius = 0.02
		cabo.height = 0.16
		var c := _parte(cabo, Color(0.35, 0.22, 0.14), Vector3(0, 0, 0.0), segura, 0.004)
		c.rotation.x = PI / 2.0
	elif arma == "cajado":
		var bastao := CylinderMesh.new()
		bastao.top_radius = 0.022
		bastao.bottom_radius = 0.026
		bastao.height = 1.4
		var b := _parte(bastao, Color(0.45, 0.3, 0.2), Vector3(0, 0, 0.1), segura, 0.006)
		b.rotation.x = PI / 2.0
		var pedra := _parte(_esfera(0.07), Color(0.65, 0.55, 1.0), Vector3(0, 0, 0.82), segura, 0.006)
		pedra.scale = Vector3(1, 1, 1.3)

func _coroa_vrm(esq: Skeleton3D) -> void:
	var cab := BoneAttachment3D.new()
	cab.bone_name = "Head" if esq.find_bone("Head") >= 0 else "J_Bip_C_Head"
	esq.add_child(cab)
	var aro := CylinderMesh.new()
	aro.top_radius = 0.095
	aro.bottom_radius = 0.085
	aro.height = 0.06
	aro.radial_segments = 16
	var ouro := Color(0.98, 0.8, 0.28)
	var base := _parte(aro, ouro, Vector3(0, 0.2, -0.01), cab, 0.004)
	for i in range(5):
		var ponta := CylinderMesh.new()
		ponta.top_radius = 0.0
		ponta.bottom_radius = 0.022
		ponta.height = 0.07
		ponta.radial_segments = 4
		var a := TAU * i / 5.0
		_parte(ponta, ouro, Vector3(sin(a) * 0.088, 0.06, cos(a) * 0.088), base, 0.0)

func _tocar(nome: String, mistura: float = 0.2, velocidade: float = 1.0) -> void:
	if _ap == null or not _ap.has_animation(nome):
		return
	_ap.speed_scale = velocidade
	if _anim_atual == nome:
		return
	_anim_atual = nome
	_ap.play(nome, mistura)

var _checagem := 0.0
const DIST_LONGE := 40.0

## Figurantes longe da câmera: esconde e pausa a animação (economiza muito em notebook).
func _longe() -> bool:
	if personagem != "":
		return false
	_checagem -= get_process_delta_time()
	if _checagem > 0.0:
		return not _vrm.visible
	_checagem = 0.4 + randf() * 0.2
	var cam := get_viewport().get_camera_3d()
	var longe := cam != null and cam.global_position.distance_to(global_position) > float(Config.v("figurantes"))
	_vrm.visible = not longe
	_ap.active = not longe
	return longe

## Toca uma ação de combate. Devolve a duração (em segundos de jogo) ou 0 se não tiver a animação.
func acao(nome: String, velocidade: float = 1.0, mistura: float = 0.06, inicio: float = 0.0) -> float:
	if _ap == null or not _ap.has_animation(nome):
		if nome.begins_with("leve") or nome == "pesado" or nome == "estocada":
			golpe()
		return 0.0
	_acao = nome
	_anim_atual = nome
	_ap.play(nome, mistura, 1.0)
	_ap.speed_scale = velocidade
	if inicio > 0.0:
		_ap.seek(inicio, true)
	return (_ap.get_animation(nome).length - inicio) / maxf(velocidade, 0.01)

func tem_acao(nome: String) -> bool:
	return _ap != null and _ap.has_animation(nome)

## Segura a ação parada num ponto (pose de carga).
func pausar_acao(tempo: float) -> void:
	if _ap and _acao != "":
		_ap.seek(tempo, true)
		_ap.speed_scale = 0.0

func continuar_acao(velocidade: float = 1.0) -> void:
	if _ap:
		_ap.speed_scale = velocidade

## Libera o corpo para voltar a andar / ficar parado.
func soltar_acao() -> void:
	_acao = ""
	_anim_atual = ""

func brilho_lamina(intensidade: float) -> void:
	if _brilho == null:
		return
	_brilho.visible = intensidade > 0.01
	(_brilho.material_override as StandardMaterial3D).albedo_color.a = clampf(intensidade, 0.0, 1.0) * 0.8

func _process_vrm(delta: float) -> void:
	if _longe():
		return
	if _acao != "":
		return
	if _golpe > 0.0:
		_golpe -= delta
		_tocar("espada" if arma == "espada" else ("magia" if arma == "cajado" else "soco"), 0.08, 1.5)
		return
	if deitado:
		_tocar("caido", 0.15)
	elif no_ar:
		_tocar("no_ar", 0.15)
	elif andando > 0.62:
		_tocar("correr", 0.2, lerp(0.9, 1.25, (andando - 0.62) / 0.38))
	elif andando > 0.05:
		_tocar("andar", 0.2, lerp(0.8, 1.5, andando / 0.62))
	elif sentado:
		_tocar("sentado", 0.4)
	elif dormindo:
		_tocar("cochilo", 0.4)
	elif em_guarda and _ap.has_animation("guarda"):
		_tocar("guarda", 0.3)
	else:
		_tocar("parado", 0.3)

func _parte(mesh: Mesh, cor: Color, pos: Vector3, pai: Node3D, contorno: float = 0.012) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, contorno)
	mi.position = pos
	pai.add_child(mi)
	return mi

func _esfera(r: float) -> SphereMesh:
	var s := SphereMesh.new()
	s.radius = r
	s.height = r * 2.0
	return s

func _capsula(r: float, h: float) -> CapsuleMesh:
	var c := CapsuleMesh.new()
	c.radius = r
	c.height = h
	return c

func _pivo(pos: Vector3, pai: Node3D) -> Node3D:
	var n := Node3D.new()
	n.position = pos
	pai.add_child(n)
	return n

func _montar() -> void:
	_raiz = _pivo(Vector3.ZERO, self)
	if _montar_modelo():
		return
	var w := largura
	# pernas
	_perna_e = _pivo(Vector3(-0.1 * w, 0.3, 0), _raiz)
	_perna_d = _pivo(Vector3(0.1 * w, 0.3, 0), _raiz)
	for p in [_perna_e, _perna_d]:
		_parte(_capsula(0.085, 0.34), cor_detalhe.darkened(0.3), Vector3(0, -0.15, 0), p)
	# corpo (vestido / túnica)
	var corpo := CylinderMesh.new()
	corpo.top_radius = 0.19 * w
	corpo.bottom_radius = 0.3 * w
	corpo.height = 0.5
	_parte(corpo, cor_roupa, Vector3(0, 0.52, 0), _raiz)
	var cinto := CylinderMesh.new()
	cinto.top_radius = 0.255 * w
	cinto.bottom_radius = 0.255 * w
	cinto.height = 0.06
	_parte(cinto, cor_detalhe, Vector3(0, 0.5, 0), _raiz, 0.006)
	# braços
	_braco_e = _pivo(Vector3(-0.25 * w, 0.72, 0), _raiz)
	_braco_d = _pivo(Vector3(0.25 * w, 0.72, 0), _raiz)
	for b in [_braco_e, _braco_d]:
		_parte(_capsula(0.07 * w, 0.36), cor_detalhe, Vector3(0, -0.15, 0), b)
		_parte(_esfera(0.065), cor_pele, Vector3(0, -0.33, 0), b, 0.008)
	if cachecol or "cachecol" in acessorios:
		var c := TorusMesh.new()
		c.inner_radius = 0.12
		c.outer_radius = 0.22
		_parte(c, Color(0.24, 0.6, 0.36), Vector3(0, 0.8, 0), _raiz, 0.008)
	# cabeça grande (proporção chibi)
	_cabeca = _pivo(Vector3(0, 1.08, 0), _raiz)
	_parte(_esfera(0.33), cor_pele, Vector3.ZERO, _cabeca, 0.014)
	var topo := _parte(_esfera(0.355), cor_cabelo, Vector3(0, 0.07, 0.04), _cabeca, 0.014)
	topo.scale = Vector3(1.0, 0.86, 1.0)
	# franja
	for i in range(5):
		var x := -0.2 + i * 0.1
		var mecha := _parte(_esfera(0.075), cor_cabelo, Vector3(x, 0.12, -0.27), _cabeca, 0.0)
		mecha.scale = Vector3(1.0, 1.3, 0.6)
	if cabelo_longo:
		_parte(_capsula(0.3, 0.95), cor_cabelo, Vector3(0, -0.28, 0.16), _cabeca, 0.014)
	# olhos grandes de anime
	for lado in [-1.0, 1.0]:
		var olho := _parte(_esfera(0.065), cor_olhos, Vector3(0.12 * lado, -0.02, -0.29), _cabeca, 0.0)
		olho.scale = Vector3(0.85, 1.25, 0.45)
		var pupila := _parte(_esfera(0.035), Color(0.08, 0.06, 0.1), Vector3(0.12 * lado, -0.03, -0.317), _cabeca, 0.0)
		pupila.scale = Vector3(1.0, 1.3, 0.4)
		var brilho := _parte(_esfera(0.016), Color(1, 1, 1), Vector3(0.12 * lado - 0.02, 0.01, -0.327), _cabeca, 0.0)
		brilho.scale = Vector3(1, 1, 0.5)
		var bochecha := _parte(_esfera(0.04), Color(0.97, 0.62, 0.62), Vector3(0.19 * lado, -0.1, -0.25), _cabeca, 0.0)
		bochecha.scale = Vector3(1.0, 0.5, 0.3)
	_acessorios()
	_arma()

func _arma() -> void:
	if arma == "":
		return
	var mao := _pivo(Vector3(0, -0.33, 0), _braco_d)
	if arma == "espada":
		var lamina := BoxMesh.new()
		lamina.size = Vector3(0.05, 0.12, 0.85)
		_parte(lamina, Color(0.78, 0.74, 0.66), Vector3(0, 0, -0.48), mao, 0.008)
		var guarda := BoxMesh.new()
		guarda.size = Vector3(0.28, 0.06, 0.06)
		_parte(guarda, Color(0.5, 0.35, 0.2), Vector3(0, 0, -0.06), mao, 0.006)
	elif arma == "cajado":
		var cabo := CylinderMesh.new()
		cabo.top_radius = 0.03
		cabo.bottom_radius = 0.035
		cabo.height = 1.5
		_parte(cabo, Color(0.45, 0.3, 0.2), Vector3(0, 0.35, 0), mao, 0.008)
		var pedra := _parte(_esfera(0.09), Color(0.65, 0.55, 1.0), Vector3(0, 1.12, 0), mao, 0.008)
		pedra.scale = Vector3(1, 1.3, 1)

## Usa o personagem modelado no Blender (em partes) se existir.
func _montar_modelo() -> bool:
	var nome := personagem
	var npc := false
	if nome == "":
		npc = true
		nome = "npc_m" if ("coque" in acessorios or cabelo_longo) else "npc_h"
	if not Modelos.existe("personagem_" + nome):
		return false
	var cena := Modelos.instanciar("personagem_" + nome, 0.012)
	if cena == null:
		return false
	if npc:
		Modelos.recolorir(cena, {"cabelo": cor_cabelo, "roupa": cor_roupa, "manga": cor_roupa, "detalhe": cor_detalhe, "pele": cor_pele, "olhos": cor_olhos, "calca": cor_detalhe.darkened(0.25)})
	var w := largura
	_perna_e = _pivo(Vector3(-0.1 * w, 0.3, 0), _raiz)
	_perna_d = _pivo(Vector3(0.1 * w, 0.3, 0), _raiz)
	_braco_e = _pivo(Vector3(-0.25 * w, 0.72, 0), _raiz)
	_braco_d = _pivo(Vector3(0.25 * w, 0.72, 0), _raiz)
	_cabeca = _pivo(Vector3(0, 1.08, 0), _raiz)
	var destinos := {"corpo": _raiz, "cabeca": _cabeca, "braco_e": _braco_e, "braco_d": _braco_d, "perna_e": _perna_e, "perna_d": _perna_d}
	for filho in cena.get_children():
		var chave := String(filho.name).get_slice(".", 0).get_slice("_0", 0)
		var alvo: Node3D = destinos.get(chave, null)
		if alvo == null:
			continue
		var f3 := filho as Node3D
		cena.remove_child(f3)
		f3.position = Vector3.ZERO
		alvo.add_child(f3)
	cena.queue_free()
	if npc:
		_acessorios()
	return true

## Gesto de magia (cura, reza). Volta sozinho para o normal.
func magia() -> void:
	var d := acao("magia", 1.2, 0.1)
	if d > 0.0:
		get_tree().create_timer(d).timeout.connect(func():
			if _acao == "magia":
				soltar_acao())
	else:
		golpe()

## Animação de ataque (balança o braço direito).
func golpe() -> void:
	_golpe = 0.55 if _vrm else 0.28
	if _vrm:
		_anim_atual = ""

func _acessorios() -> void:
	if "moeda" in acessorios:
		var m := CylinderMesh.new()
		m.top_radius = 0.075
		m.bottom_radius = 0.075
		m.height = 0.025
		var moeda := _parte(m, Color(0.98, 0.8, 0.25), Vector3(0, 0.66, -0.2), _raiz, 0.006)
		moeda.rotation.x = PI / 2.0 - 0.3
	if "capuz" in acessorios:
		var capuz := _parte(_esfera(0.39), Color(0.97, 0.97, 1.0), Vector3(0, 0.03, 0.09), _cabeca, 0.014)
		capuz.scale = Vector3(1.05, 1.0, 0.95)
	if "coque" in acessorios:
		_parte(_esfera(0.13), cor_cabelo, Vector3(0, 0.33, 0.12), _cabeca, 0.01)
	if "coroa" in acessorios:
		var c := CylinderMesh.new()
		c.top_radius = 0.2
		c.bottom_radius = 0.17
		c.height = 0.16
		_parte(c, Color(0.98, 0.8, 0.25), Vector3(0, 0.36, 0.02), _cabeca, 0.008)
		for i in range(5):
			var ang := TAU * i / 5.0
			var ponta := CylinderMesh.new()
			ponta.top_radius = 0.0
			ponta.bottom_radius = 0.045
			ponta.height = 0.1
			_parte(ponta, Color(0.98, 0.8, 0.25), Vector3(cos(ang) * 0.17, 0.48, sin(ang) * 0.17 + 0.02), _cabeca, 0.0)
	if "chapeu" in acessorios:
		var aba := CylinderMesh.new()
		aba.top_radius = 0.42
		aba.bottom_radius = 0.42
		aba.height = 0.04
		_parte(aba, cor_roupa, Vector3(0, 0.24, 0.02), _cabeca, 0.01)
		var copa := CylinderMesh.new()
		copa.top_radius = 0.24
		copa.bottom_radius = 0.27
		copa.height = 0.22
		_parte(copa, cor_roupa, Vector3(0, 0.36, 0.02), _cabeca, 0.01)
		var pena := _parte(_capsula(0.04, 0.4), cor_detalhe, Vector3(0.22, 0.48, 0.1), _cabeca, 0.006)
		pena.rotation.z = -0.6
	if "oculos" in acessorios:
		for lado in [-1.0, 1.0]:
			var t := TorusMesh.new()
			t.inner_radius = 0.06
			t.outer_radius = 0.078
			var aro := _parte(t, Color(0.2, 0.15, 0.2), Vector3(0.12 * lado, -0.02, -0.34), _cabeca, 0.0)
			aro.rotation.x = PI / 2.0
	if "olheiras" in acessorios:
		for lado in [-1.0, 1.0]:
			var o := _parte(_esfera(0.05), Color(0.55, 0.42, 0.65), Vector3(0.12 * lado, -0.11, -0.3), _cabeca, 0.0)
			o.scale = Vector3(1.1, 0.35, 0.3)

func _process(delta: float) -> void:
	if _vrm:
		_process_vrm(delta)
		return
	if _raiz == null:
		return
	_t += delta
	var passo := _t * (8.0 + 6.0 * andando)
	var balanco := sin(passo) * 0.75 * andando
	_braco_e.rotation.x = balanco
	_braco_d.rotation.x = -balanco
	_perna_e.rotation.x = -balanco * 0.9
	_perna_d.rotation.x = balanco * 0.9
	_raiz.position.y = abs(sin(passo)) * 0.05 * andando
	_raiz.rotation.x = lerp(_raiz.rotation.x, -0.12 * andando, delta * 8.0)
	_cabeca.rotation.z = sin(_t * 1.6) * 0.03 * (1.0 - andando)
	var respiro := 1.0 + sin(_t * 2.2) * 0.012 * (1.0 - andando)
	_raiz.scale = Vector3(1.0, respiro, 1.0)
	if _golpe > 0.0:
		_golpe -= delta
		var k := 1.0 - _golpe / 0.28
		_braco_d.rotation.x = lerp(-2.6, 0.9, k)
	_raiz.rotation.z = lerp(_raiz.rotation.z, (PI / 2.0) if deitado else 0.0, delta * 8.0)
	_cabeca.rotation.x = lerp(_cabeca.rotation.x, 0.35 if dormindo else 0.0, delta * 4.0)
	if no_ar:
		_braco_e.rotation.z = lerp(_braco_e.rotation.z, -0.9, delta * 10.0)
		_braco_d.rotation.z = lerp(_braco_d.rotation.z, 0.9, delta * 10.0)
	else:
		_braco_e.rotation.z = lerp(_braco_e.rotation.z, 0.0, delta * 10.0)
		_braco_d.rotation.z = lerp(_braco_d.rotation.z, 0.0, delta * 10.0)
