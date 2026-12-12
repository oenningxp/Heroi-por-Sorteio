// Sombreamento estilo anime (cel shading): luz e sombra em faixas, sombra puxada pro lilás.
shader_type spatial;

uniform vec4 cor : source_color = vec4(1.0);
uniform vec3 cor_sombra : source_color = vec3(0.62, 0.58, 0.78);
uniform float limiar : hint_range(0.0, 1.0) = 0.45;
uniform float suavidade : hint_range(0.0, 0.5) = 0.04;
uniform float brilho_borda : hint_range(0.0, 1.0) = 0.18;


uniform sampler2D textura : source_color, filter_linear_mipmap, repeat_enable;
uniform float usar_textura = 0.0;
uniform float escala_tex = 0.5;
uniform float manchas = 0.0;   // variação de tom no chão (manchas de grama/terra)
varying vec3 pos_mundo;
varying vec3 normal_mundo;

uniform float vento = 0.0;
uniform float vento_base = 0.0;

vec3 balanco(vec3 v, mat4 modelo, float t) {
	if (vento <= 0.0) {
		return v;
	}
	vec3 w = (modelo * vec4(v, 1.0)).xyz;
	float k = max(v.y - vento_base, 0.0);
	v.x += sin(t * 1.6 + w.x * 0.35 + w.z * 0.25) * vento * k;
	v.z += cos(t * 1.3 + w.z * 0.3 + w.x * 0.1) * vento * 0.6 * k;
	return v;
}

void vertex() {
	VERTEX = balanco(VERTEX, MODEL_MATRIX, TIME);
	pos_mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	normal_mundo = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float _h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float _ruido(vec2 p) {
	vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(_h(i), _h(i + vec2(1, 0)), f.x), mix(_h(i + vec2(0, 1)), _h(i + vec2(1, 1)), f.x), f.y);
}

void fragment() {
	ALBEDO = cor.rgb;
	if (usar_textura > 1.5) {
		ALBEDO = cor.rgb * texture(textura, UV).rgb;
	} else if (usar_textura > 0.5) {
		vec3 b = pow(abs(normal_mundo), vec3(4.0));
		b /= (b.x + b.y + b.z);
		vec3 p = pos_mundo * escala_tex;
		vec3 t = texture(textura, p.zy).rgb * b.x + texture(textura, p.xz).rgb * b.y + texture(textura, p.xy).rgb * b.z;
		ALBEDO = cor.rgb * mix(vec3(1.0), t * 1.25, 0.85);
	}
	if (manchas > 0.0) {
		float n = _ruido(pos_mundo.xz * 0.07) * 0.6 + _ruido(pos_mundo.xz * 0.31) * 0.4;
		ALBEDO *= 1.0 + (n - 0.5) * manchas;
	}
	float borda = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	EMISSION = cor.rgb * borda * brilho_borda;
	// sem reflexo do céu (no chão em ângulo raso ele deixava tudo branco-azulado)
	SPECULAR = 0.0;
	ROUGHNESS = 1.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT) * 0.5 + 0.5;
	float luz = smoothstep(limiar - suavidade, limiar + suavidade, ndl);
	float sombra = LIGHT_IS_DIRECTIONAL ? smoothstep(0.3, 0.6, ATTENUATION) : 1.0;
	float fator = LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION;
	DIFFUSE_LIGHT += mix(cor_sombra, vec3(1.0), luz * sombra) * fator * LIGHT_COLOR / PI;
}
