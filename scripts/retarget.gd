extends RefCounted
## Retarget das animações da Universal Animation Library (Quaternius, CC0) para os personagens VRM (VRoid).
## As duas bases estão em T-pose, então copio a rotação de cada osso em espaço global:
##   G_alvo = (G_origem_anim * G_origem_rest⁻¹) * G_alvo_rest

const ARQUIVOS := ["res://assets/animacoes/UAL1.glb", "res://assets/animacoes/UAL2.glb"]

## nome do osso humanoide (perfil do Godot) -> osso da UAL
const MAPA := {
	"Hips": "pelvis", "Spine": "spine_01", "Chest": "spine_02", "UpperChest": "spine_03", "Neck": "neck_01", "Head": "Head",
	"LeftShoulder": "clavicle_l", "LeftUpperArm": "upperarm_l", "LeftLowerArm": "lowerarm_l", "LeftHand": "hand_l",
	"RightShoulder": "clavicle_r", "RightUpperArm": "upperarm_r", "RightLowerArm": "lowerarm_r", "RightHand": "hand_r",
	"LeftUpperLeg": "thigh_l", "LeftLowerLeg": "calf_l", "LeftFoot": "foot_l", "LeftToes": "ball_l",
	"RightUpperLeg": "thigh_r", "RightLowerLeg": "calf_r", "RightFoot": "foot_r", "RightToes": "ball_r",
	"LeftThumbMetacarpal": "thumb_01_l", "LeftThumbProximal": "thumb_02_l", "LeftThumbDistal": "thumb_03_l",
	"LeftIndexProximal": "index_01_l", "LeftIndexIntermediate": "index_02_l", "LeftIndexDistal": "index_03_l",
	"LeftMiddleProximal": "middle_01_l", "LeftMiddleIntermediate": "middle_02_l", "LeftMiddleDistal": "middle_03_l",
	"LeftRingProximal": "ring_01_l", "LeftRingIntermediate": "ring_02_l", "LeftRingDistal": "ring_03_l",
	"LeftLittleProximal": "pinky_01_l", "LeftLittleIntermediate": "pinky_02_l", "LeftLittleDistal": "pinky_03_l",
	"RightThumbMetacarpal": "thumb_01_r", "RightThumbProximal": "thumb_02_r", "RightThumbDistal": "thumb_03_r",
	"RightIndexProximal": "index_01_r", "RightIndexIntermediate": "index_02_r", "RightIndexDistal": "index_03_r",
	"RightMiddleProximal": "middle_01_r", "RightMiddleIntermediate": "middle_02_r", "RightMiddleDistal": "middle_03_r",
	"RightRingProximal": "ring_01_r", "RightRingIntermediate": "ring_02_r", "RightRingDistal": "ring_03_r",
	"RightLittleProximal": "pinky_01_r", "RightLittleIntermediate": "pinky_02_r", "RightLittleDistal": "pinky_03_r",
}

static var _fontes := []   # [{esqueleto, player}] das bibliotecas carregadas

## Nome do osso VRoid original (J_Bip_...) para quando o importador não renomeia para o perfil.
static func _nome_vroid(perfil: String) -> String:
	var lado := ""
	var resto := perfil
	if perfil.begins_with("Left"):
		lado = "L"
		resto = perfil.substr(4)
	elif perfil.begins_with("Right"):
		lado = "R"
		resto = perfil.substr(5)
	else:
		return "J_Bip_C_" + perfil
	const DEDOS := {"Thumb": ["Metacarpal", "Proximal", "Distal"], "Index": ["Proximal", "Intermediate", "Distal"],
		"Middle": ["Proximal", "Intermediate", "Distal"], "Ring": ["Proximal", "Intermediate", "Distal"],
		"Little": ["Proximal", "Intermediate", "Distal"]}
	for d in DEDOS:
		if resto.begins_with(d):
			var parte := resto.substr(String(d).length())
			return "J_Bip_%s_%s%d" % [lado, d, (DEDOS[d] as Array).find(parte) + 1]
	if resto == "Toes":
		resto = "ToeBase"
	return "J_Bip_%s_%s" % [lado, resto]

static func _carregar_fontes() -> void:
	if not _fontes.is_empty():
		return
	for arq in ARQUIVOS:
		var raiz: Node = null
		if ResourceLoader.exists(arq):
			var cena := load(arq) as PackedScene
			if cena:
				raiz = cena.instantiate()
		if raiz == null and FileAccess.file_exists(arq):
			var doc := GLTFDocument.new()
			var est := GLTFState.new()
			if doc.append_from_file(ProjectSettings.globalize_path(arq), est) == OK:
				raiz = doc.generate_scene(est)
		if raiz == null:
			push_warning("retarget: não achei " + arq)
			continue
		var esq := _achar(raiz, "Skeleton3D") as Skeleton3D
		var ap := _achar(raiz, "AnimationPlayer") as AnimationPlayer
		if esq and ap:
			_fontes.append({"raiz": raiz, "esq": esq, "ap": ap})

static func _achar(n: Node, classe: String) -> Node:
	if n.is_class(classe):
		return n
	for c in n.get_children():
		var r := _achar(c, classe)
		if r:
			return r
	return null

static func limpar() -> void:
	for f in _fontes:
		(f["raiz"] as Node).free()
	_fontes.clear()

## Gera uma AnimationLibrary para o esqueleto alvo. nomes: {"nome_no_jogo": "Nome_na_UAL"}.
## caminho_esq: caminho do esqueleto relativo ao root_node do AnimationPlayer.
static func biblioteca(alvo: Skeleton3D, caminho_esq: String, nomes: Dictionary, fps: float = 30.0) -> AnimationLibrary:
	_carregar_fontes()
	var lib := AnimationLibrary.new()
	# ossos do alvo: perfil -> índice
	var alvo_idx := {}
	for perfil in MAPA:
		var i := alvo.find_bone(perfil)
		if i < 0:
			i = alvo.find_bone(_nome_vroid(perfil))
		if i >= 0:
			alvo_idx[perfil] = i
	var n_alvo := alvo.get_bone_count()
	var rest_g_alvo := []
	for b in range(n_alvo):
		rest_g_alvo.append(alvo.get_bone_global_rest(b).basis.get_rotation_quaternion())
	var quadril_alvo: int = alvo_idx.get("Hips", -1)
	for nome_jogo in nomes:
		var nome_ual: String = nomes[nome_jogo]
		var fonte = null
		for f in _fontes:
			var ap_f := f["ap"] as AnimationPlayer
			if ap_f.has_animation(nome_ual):
				fonte = f
				break
			if ap_f.has_animation(nome_ual + "_Loop"):
				nome_ual += "_Loop"
				fonte = f
				break
		if fonte == null:
			push_warning("retarget: animação não encontrada " + nome_ual)
			continue
		var esq: Skeleton3D = fonte["esq"]
		var anim_o: Animation = (fonte["ap"] as AnimationPlayer).get_animation(nome_ual)
		var n_o := esq.get_bone_count()
		var faixa_rot := {}
		var faixa_pos := {}
		for t in range(anim_o.get_track_count()):
			var osso := String(anim_o.track_get_path(t).get_concatenated_subnames())
			var bi := esq.find_bone(osso)
			if bi < 0:
				continue
			if anim_o.track_get_type(t) == Animation.TYPE_ROTATION_3D:
				faixa_rot[bi] = t
			elif anim_o.track_get_type(t) == Animation.TYPE_POSITION_3D:
				faixa_pos[bi] = t
		var rest_g_o := []
		for b in range(n_o):
			rest_g_o.append(esq.get_bone_global_rest(b).basis.get_rotation_quaternion())
		var pelvis := esq.find_bone("pelvis")
		var alt_o := esq.get_bone_global_rest(pelvis).origin.y
		var alt_a: float = alvo.get_bone_global_rest(quadril_alvo).origin.y if quadril_alvo >= 0 else alt_o
		var escala_pos: float = alt_a / maxf(alt_o, 0.001)
		var nova := Animation.new()
		nova.length = anim_o.length
		nova.loop_mode = Animation.LOOP_LINEAR if (anim_o.loop_mode != Animation.LOOP_NONE or nome_ual.ends_with("_Loop")) else Animation.LOOP_NONE
		var faixas := {}
		for perfil in alvo_idx:
			var faixa_nova := nova.add_track(Animation.TYPE_ROTATION_3D)
			nova.track_set_path(faixa_nova, NodePath("%s:%s" % [caminho_esq, alvo.get_bone_name(alvo_idx[perfil])]))
			faixas[perfil] = faixa_nova
		var tr_pos := -1
		if quadril_alvo >= 0:
			tr_pos = nova.add_track(Animation.TYPE_POSITION_3D)
			nova.track_set_path(tr_pos, NodePath("%s:%s" % [caminho_esq, alvo.get_bone_name(quadril_alvo)]))
		var passos := int(ceil(anim_o.length * fps))
		for k in range(passos + 1):
			var tempo: float = min(k / fps, anim_o.length)
			# poses globais da origem
			var g_o := []
			g_o.resize(n_o)
			var p_o := Vector3.ZERO
			for b in range(n_o):
				var local: Quaternion
				if faixa_rot.has(b):
					local = anim_o.rotation_track_interpolate(faixa_rot[b], tempo)
				else:
					local = esq.get_bone_rest(b).basis.get_rotation_quaternion()
				var pai := esq.get_bone_parent(b)
				g_o[b] = (g_o[pai] * local) if pai >= 0 else local
			if faixa_pos.has(pelvis):
				var lp := anim_o.position_track_interpolate(faixa_pos[pelvis], tempo)
				var pai_p := esq.get_bone_parent(pelvis)
				var base := esq.get_bone_global_rest(pai_p) if pai_p >= 0 else Transform3D()
				# posição do quadril no espaço do esqueleto (pai em rest; a raiz da UAL não anda)
				p_o = base * lp
			else:
				p_o = esq.get_bone_global_rest(pelvis).origin
			# poses globais do alvo
			var g_a := []
			g_a.resize(n_alvo)
			var por_indice := {}
			for perfil in alvo_idx:
				por_indice[alvo_idx[perfil]] = perfil
			for b in range(n_alvo):
				var pai_a := alvo.get_bone_parent(b)
				var g_pai: Quaternion = g_a[pai_a] if pai_a >= 0 else Quaternion.IDENTITY
				if por_indice.has(b):
					var bo := esq.find_bone(MAPA[por_indice[b]])
					var delta: Quaternion = g_o[bo] * (rest_g_o[bo] as Quaternion).inverse()
					g_a[b] = delta * rest_g_alvo[b]
					var local_a: Quaternion = g_pai.inverse() * g_a[b]
					nova.rotation_track_insert_key(faixas[por_indice[b]], tempo, local_a.normalized())
				else:
					g_a[b] = g_pai * alvo.get_bone_rest(b).basis.get_rotation_quaternion()
			if tr_pos >= 0:
				var rest_o := esq.get_bone_global_rest(pelvis).origin
				var desloc: Vector3 = (p_o - rest_o) * escala_pos
				var pai_q := alvo.get_bone_parent(quadril_alvo)
				var rest_q: Vector3 = alvo.get_bone_global_rest(quadril_alvo).origin + desloc
				var local_p: Vector3 = (alvo.get_bone_global_rest(pai_q).affine_inverse() * rest_q) if pai_q >= 0 else rest_q
				nova.position_track_insert_key(tr_pos, tempo, local_p)
		lib.add_animation(nome_jogo, nova)
	return lib
