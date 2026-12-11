extends RefCounted
## Cria materiais no estilo anime (toon + contorno).

const SHADER_TOON = preload("res://shaders/toon.gdshader")
const SHADER_CONTORNO = preload("res://shaders/contorno.gdshader")

static var _cache := {}

## Materiais iguais são compartilhados (menos trocas de material na placa de vídeo).
## Quem for mexer nos parâmetros depois deve usar material_novo().
static func material(cor: Color, contorno: float = 0.02, cor_sombra: Color = Color(0.52, 0.48, 0.7), vento: float = 0.0, vento_base: float = 0.0) -> ShaderMaterial:
	var k := "%s|%.3f|%s|%.3f|%.2f" % [cor.to_html(), contorno, cor_sombra.to_html(), vento, vento_base]
	if _cache.has(k):
		return _cache[k]
	var m := material_novo(cor, contorno, cor_sombra, vento, vento_base)
	_cache[k] = m
	return m

static func material_novo(cor: Color, contorno: float = 0.02, cor_sombra: Color = Color(0.52, 0.48, 0.7), vento: float = 0.0, vento_base: float = 0.0) -> ShaderMaterial:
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
	var k := "t|%s|%s|%.2f|%.3f" % [cor.to_html(), str(textura.get_rid().get_id()) if textura else "", escala, contorno]
	if _cache.has(k):
		return _cache[k]
	var m := material_novo(cor, contorno)
	_cache[k] = m
	if textura:
		m.set_shader_parameter("textura", textura)
		m.set_shader_parameter("usar_textura", 1.0)
		m.set_shader_parameter("escala_tex", escala)
	return m
