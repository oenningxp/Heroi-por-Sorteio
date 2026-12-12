extends Node3D
## Relevo dos reinos: morros suaves por todo o mapa, mas o chão fica plano onde o capítulo
## construiu alguma coisa (casas, rios, pontes, áreas livres...), para nada flutuar ou afundar.
## Na borda o terreno sobe e vira encosta até as montanhas.
## Jogo.altura(x, z) devolve a altura do chão em qualquer ponto.

const Toon = preload("res://scripts/toon.gd")

const CELULA := 2.0

var n := 0                 # vértices por lado
var meio := 0.0            # metade do lado em metros
var alturas := PackedFloat32Array()

## protegidos: lista de Rect2 (em metros, plano XZ) onde o chão deve ficar plano.
func montar(raio: float, cor: Color, protegidos: Array, relevo: float, semente: int) -> void:
	meio = raio + 64.0
	n = int(ceil(meio * 2.0 / CELULA)) + 1
	meio = (n - 1) * CELULA / 2.0
	var total := n * n
	# 1) células protegidas
	var dist := PackedFloat32Array()
	dist.resize(total)
	var grande := 1e6
	dist.fill(grande)
	for r in protegidos:
		var rr: Rect2 = r
		var i0 := clampi(int(floor((rr.position.x + meio) / CELULA)), 0, n - 1)
		var i1 := clampi(int(ceil((rr.end.x + meio) / CELULA)), 0, n - 1)
		var j0 := clampi(int(floor((rr.position.y + meio) / CELULA)), 0, n - 1)
		var j1 := clampi(int(ceil((rr.end.y + meio) / CELULA)), 0, n - 1)
		for j in range(j0, j1 + 1):
			var base := j * n
			for i in range(i0, i1 + 1):
				dist[base + i] = 0.0
	# 2) distância até o protegido mais perto (chanfro em duas passadas)
	var a := CELULA
	var b := CELULA * 1.414
	for j in range(n):
		for i in range(n):
			var k := j * n + i
			var d := dist[k]
			if i > 0: d = minf(d, dist[k - 1] + a)
			if j > 0:
				d = minf(d, dist[k - n] + a)
				if i > 0: d = minf(d, dist[k - n - 1] + b)
				if i < n - 1: d = minf(d, dist[k - n + 1] + b)
			dist[k] = d
	for j in range(n - 1, -1, -1):
		for i in range(n - 1, -1, -1):
			var k := j * n + i
			var d := dist[k]
			if i < n - 1: d = minf(d, dist[k + 1] + a)
			if j < n - 1:
				d = minf(d, dist[k + n] + a)
				if i < n - 1: d = minf(d, dist[k + n + 1] + b)
				if i > 0: d = minf(d, dist[k + n - 1] + b)
			dist[k] = d
	# 3) altura
	var ruido := FastNoiseLite.new()
	ruido.seed = semente
	ruido.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	ruido.frequency = 0.016
	ruido.fractal_octaves = 3
	alturas.resize(total)
	for j in range(n):
		var z := -meio + j * CELULA
		for i in range(n):
			var x := -meio + i * CELULA
			var k := j * n + i
			var morro := maxf(ruido.get_noise_2d(x, z) + 0.12, 0.0) * 5.5 * relevo
			var mascara := smoothstep(5.0, 22.0, dist[k])
			var r := sqrt(x * x + z * z)
			var encosta := smoothstep(raio + 2.0, raio + 60.0, r) * 16.0 * maxf(relevo, 0.5)
			alturas[k] = morro * mascara + encosta
	# 4) malha
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for j in range(n):
		for i in range(n):
			st.add_vertex(Vector3(-meio + i * CELULA, alturas[j * n + i], -meio + j * CELULA))
	for j in range(n - 1):
		for i in range(n - 1):
			var k := j * n + i
			st.add_index(k)
			st.add_index(k + 1)
			st.add_index(k + n)
			st.add_index(k + 1)
			st.add_index(k + n + 1)
			st.add_index(k + n)
	st.generate_normals()
	var mi := MeshInstance3D.new()
	mi.mesh = st.commit()
	var c := cor
	if c.v > 0.66:
		c = Color.from_hsv(c.h, minf(c.s * 1.15, 1.0), 0.66)
	var mat := Toon.material_novo(c * 0.92, 0.0, Color(0.5, 0.56, 0.74))
	mat.set_shader_parameter("brilho_borda", 0.0)
	mat.set_shader_parameter("manchas", 0.45)
	mi.material_override = mat
	add_child(mi)
	# 5) colisão
	var corpo := StaticBody3D.new()
	var cs := CollisionShape3D.new()
	var hm := HeightMapShape3D.new()
	hm.map_width = n
	hm.map_depth = n
	hm.map_data = alturas
	cs.shape = hm
	cs.scale = Vector3(CELULA, 1.0, CELULA)
	corpo.add_child(cs)
	add_child(corpo)

func altura(x: float, z: float) -> float:
	if n == 0:
		return 0.0
	var fx := (x + meio) / CELULA
	var fz := (z + meio) / CELULA
	if fx < 0.0 or fz < 0.0 or fx >= n - 1 or fz >= n - 1:
		return 0.0
	var i := int(fx)
	var j := int(fz)
	var tx := fx - i
	var tz := fz - j
	var k := j * n + i
	var h0 := lerpf(alturas[k], alturas[k + 1], tx)
	var h1 := lerpf(alturas[k + n], alturas[k + n + 1], tx)
	return lerpf(h0, h1, tz)
