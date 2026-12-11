extends Node3D
## O porco fugido da Cena 1. Foge do jogador dentro da praça.

const Toon = preload("res://scripts/toon.gd")
const Modelos = preload("res://scripts/modelos.gd")

signal pego

var centro := Vector3.ZERO
var raio_area := 12.5
var raio_fonte := 3.2
var estado := "solto"   # solto / pego / fugindo
var _dir := Vector3.FORWARD
var _troca := 0.0
var _t := 0.0
var _corpo: Node3D

func _ready() -> void:
	_corpo = Node3D.new()
	add_child(_corpo)
	var modelo := Modelos.instanciar("porco", 0.012)
	if modelo:
		_corpo.add_child(modelo)
		return
	var rosa := Color(0.97, 0.67, 0.73)
	var b := _esfera(0.34, rosa, Vector3(0, 0.42, 0))
	b.scale = Vector3(0.95, 0.9, 1.35)
	_esfera(0.24, rosa, Vector3(0, 0.55, -0.45))
	var focinho := CylinderMesh.new()
	focinho.top_radius = 0.09
	focinho.bottom_radius = 0.1
	focinho.height = 0.08
	var f := _parte(focinho, Color(0.93, 0.52, 0.6), Vector3(0, 0.52, -0.68))
	f.rotation.x = PI / 2.0
	for lado in [-1.0, 1.0]:
		var orelha := _esfera(0.08, rosa, Vector3(0.14 * lado, 0.76, -0.42))
		orelha.scale = Vector3(1, 1.3, 0.5)
		_esfera(0.03, Color(0.1, 0.08, 0.1), Vector3(0.09 * lado, 0.62, -0.64))
		for z in [-0.25, 0.25]:
			var perna := CylinderMesh.new()
			perna.top_radius = 0.06
			perna.bottom_radius = 0.06
			perna.height = 0.25
			_parte(perna, Color(0.9, 0.58, 0.65), Vector3(0.18 * lado, 0.12, z))

func _parte(mesh: Mesh, cor: Color, pos: Vector3) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = Toon.material(cor, 0.012)
	mi.position = pos
	_corpo.add_child(mi)
	return mi

func _esfera(r: float, cor: Color, pos: Vector3) -> MeshInstance3D:
	var s := SphereMesh.new()
	s.radius = r
	s.height = r * 2.0
	return _parte(s, cor, pos)

func fugir_de_vez(destino: Vector3) -> void:
	estado = "fugindo"
	centro = destino

func _physics_process(delta: float) -> void:
	_t += delta
	var j: Node3D = Jogo.jogador
	if j == null:
		return
	var velocidade := 0.0
	if estado == "solto":
		var d := global_position - j.global_position
		d.y = 0.0
		var dist := d.length()
		if dist < 1.3:
			estado = "pego"
			pego.emit()
			return
		if dist < 8.0:
			_dir = (d.normalized() + Vector3(sin(_t * 3.0), 0, cos(_t * 2.3)) * 0.35).normalized()
			velocidade = 6.6
		else:
			_troca -= delta
			if _troca <= 0.0:
				_troca = randf_range(1.0, 2.0)
				_dir = Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)).normalized()
			velocidade = 1.6
	elif estado == "fugindo":
		var d2 := centro - global_position
		d2.y = 0.0
		if d2.length() < 1.0:
			queue_free()
			return
		_dir = d2.normalized()
		velocidade = 7.5
	else:
		return
	var nova := global_position + _dir * velocidade * delta
	if estado == "solto":
		var rel := nova - centro
		rel.y = 0.0
		if rel.length() > raio_area:
			rel = rel.normalized() * raio_area
			_dir = Vector3(-rel.z, 0, rel.x).normalized() * (1.0 if sin(_t) > 0.0 else -1.0)
		if rel.length() < raio_fonte:
			rel = rel.normalized() * raio_fonte
		nova = centro + rel
	global_position = Vector3(nova.x, 0.0, nova.z)
	if _dir.length() > 0.1:
		rotation.y = lerp_angle(rotation.y, atan2(-_dir.x, -_dir.z), delta * 10.0)
	_corpo.position.y = abs(sin(_t * 16.0)) * 0.08 * (velocidade / 6.6)
