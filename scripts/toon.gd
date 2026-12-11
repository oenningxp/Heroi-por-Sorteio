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

## Mesmo material, com uma textura da vila projetada no mundo (pedra, madeira, reboco).
static func material_textura(cor: Color, textura: Texture2D, escala: float = 0.5, contorno: float = 0.02) -> ShaderMaterial:
	var m := material(cor, contorno)
	if textura:
		m.set_shader_parameter("textura", textura)
		m.set_shader_parameter("usar_textura", 1.0)
		m.set_shader_parameter("escala_tex", escala)
	return m
