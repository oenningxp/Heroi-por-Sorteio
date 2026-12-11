extends StaticBody3D
## Estátua de viagem rápida: passar perto ativa (o cristal acende). No mapa do reino,
## clicar numa estátua ativa leva o Dario até ela.

const Toon = preload("res://scripts/toon.gd")
const Efeitos = preload("res://scripts/efeitos.gd")

var id := ""
var nome := "Estátua"
var ativa := false
var _cristal: MeshInstance3D
var _luz: OmniLight3D

func _ready() -> void:
	add_to_group("estatua")
	add_to_group("lugar")
	set_meta("nome", nome)
	set_meta("raio", 6.0)
	var col := CollisionShape3D.new()
	var c := CylinderShape3D.new()
	c.radius = 0.9
	c.height = 2.4
	col.shape = c
	col.position.y = 1.2
	add_child(col)
	var base := CylinderMesh.new()
	base.top_radius = 0.9
	base.bottom_radius = 1.1
	base.height = 0.6
	_peca(base, Color(0.6, 0.6, 0.65), Vector3(0, 0.3, 0))
	var pilar := CylinderMesh.new()
	pilar.top_radius = 0.35
	pilar.bottom_radius = 0.5
	pilar.height = 1.8
	pilar.radial_segments = 6
	_peca(pilar, Color(0.7, 0.7, 0.75), Vector3(0, 1.5, 0))
	var gema := CylinderMesh.new()
	gema.top_radius = 0.0
	gema.bottom_radius = 0.35
	gema.height = 0.6
	gema.radial_segments = 6
	_cristal = MeshInstance3D.new()
	_cristal.mesh = gema
	_cristal.position.y = 2.9
	add_child(_cristal)
	var gema2 := MeshInstance3D.new()
	gema2.mesh = gema
	gema2.rotation.x = PI
	gema2.position.y = -0.6
	_cristal.add_child(gema2)
	_luz = OmniLight3D.new()
	_luz.light_color = Color(0.5, 0.8, 1.0)
	_luz.omni_range = 6.0
	_luz.position.y = 2.9
	add_child(_luz)
	var lista: Array = Progresso.flags.get("estatuas", [])
	_ligar(id in lista)

func _peca(m: Mesh, cor: Color, pos: Vector3) -> void:
	var mi := MeshInstance3D.new()
	mi.mesh = m
	mi.material_override = Toon.material(cor, 0.02)
	mi.position = pos
	add_child(mi)

func _ligar(sim: bool) -> void:
	ativa = sim
	_cristal.material_override = Efeitos._mat_brilho(Color(0.45, 0.8, 1.0, 1.0) if sim else Color(0.35, 0.35, 0.4, 1.0))
	_luz.light_energy = 2.0 if sim else 0.0

func _process(delta: float) -> void:
	_cristal.rotation.y += delta * (1.5 if ativa else 0.3)
	_cristal.position.y = 2.9 + sin(Time.get_ticks_msec() * 0.002) * 0.08
	if ativa or Jogo.jogador == null or not is_instance_valid(Jogo.jogador):
		return
	if Jogo.jogador.global_position.distance_to(global_position) < 5.0:
		var lista: Array = Progresso.flags.get("estatuas", [])
		if not id in lista:
			lista.append(id)
		Progresso.flags["estatuas"] = lista
		_ligar(true)
		Efeitos.clarao(get_parent(), global_position + Vector3(0, 2.9, 0), 2.5, Color(0.5, 0.85, 1.0))
		Jogo.grito("Estátua de viagem ativada!", Color(0.6, 0.9, 1.0))
		Jogo.toast("Abra o mapa (M / Select) e clique numa estátua para viajar até ela.", Color(0.75, 0.9, 1.0))

func viajar_ate() -> void:
	Jogo.bloqueado = true
	await Jogo.escurecer(0.4)
	var frente := Vector3(0, 0, 2.2).rotated(Vector3.UP, rotation.y)
	Jogo.jogador.call("teleportar", global_position + frente + Vector3(0, 0.3, 0), rotation.y)
	var g = Jogo.grupo_no
	if g and is_instance_valid(g):
		for m in [g.get("celestina"), g.get("lira"), g.get("hilda")]:
			if m and is_instance_valid(m):
				(m as Node3D).global_position = global_position + frente + Vector3(randf_range(-2, 2), 0.2, randf_range(1, 3))
	await Jogo.clarear(0.4)
	Jogo.bloqueado = false
