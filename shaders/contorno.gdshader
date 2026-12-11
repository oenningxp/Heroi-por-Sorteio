// Contorno escuro em volta dos modelos (segunda passada, faces invertidas).
shader_type spatial;
render_mode unshaded, cull_front;

uniform vec4 cor_contorno : source_color = vec4(0.17, 0.12, 0.2, 1.0);
uniform float espessura = 0.02;
global uniform float contorno_global;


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
	VERTEX += NORMAL * espessura * contorno_global;
}

void fragment() {
	ALBEDO = cor_contorno.rgb;
}
