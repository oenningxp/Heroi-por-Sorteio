// Sombreamento estilo anime (cel shading): luz e sombra em faixas, sombra puxada pro lilás.
shader_type spatial;

uniform vec4 cor : source_color = vec4(1.0);
uniform vec3 cor_sombra : source_color = vec3(0.62, 0.58, 0.78);
uniform float limiar : hint_range(0.0, 1.0) = 0.45;
uniform float suavidade : hint_range(0.0, 0.5) = 0.04;
uniform float brilho_borda : hint_range(0.0, 1.0) = 0.18;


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
}

void fragment() {
	ALBEDO = cor.rgb;
	float borda = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	EMISSION = cor.rgb * borda * brilho_borda;
}

void light() {
	float ndl = dot(NORMAL, LIGHT) * 0.5 + 0.5;
	float luz = smoothstep(limiar - suavidade, limiar + suavidade, ndl);
	float sombra = LIGHT_IS_DIRECTIONAL ? smoothstep(0.3, 0.6, ATTENUATION) : 1.0;
	float fator = LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION;
	DIFFUSE_LIGHT += mix(cor_sombra, vec3(1.0), luz * sombra) * fator * LIGHT_COLOR / PI;
}
