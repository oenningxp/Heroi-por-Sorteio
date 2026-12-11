extends RefCounted
## Cria materiais no estilo anime (toon + contorno).

const SHADER_TOON = preload("res://shaders/toon.gdshader")
const SHADER_CONTORNO = preload("res://shaders/contorno.gdshader")

static func material(cor: Color, contorno: float = 0.02, cor_sombra: Color = Color(0.52, 0.48, 0.7), vento: float = 0.0, vento_base: float = 0.0) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = SHADER_TOON
	m.set_shader_parameter("cor", cor)
	m.set_shader_parameter("cor_sombra", cor_sombra)
	m.set_shader_parameter("vento", vento)
	m.set_shader_parameter("vento_base", vento_base)
	if contorno > 0.0:
		var c := ShaderMaterial.new()
		c.shader = SHADER_CONTORNO
		c.set_shader_parameter("espessura", contorno)
		c.set_shader_parameter("vento", vento)
		c.set_shader_parameter("vento_base", vento_base)
		m.next_pass = c
	return m
