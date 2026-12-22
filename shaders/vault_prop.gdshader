// Cel-shaded props that sit in the room's light, unlike hero.gdshader's constant fill.
shader_type spatial;
render_mode specular_disabled;
global uniform float vault_wake;
global uniform vec3 day_fill;
uniform vec4 pigment : source_color = vec4(1.);
uniform float polish = 0.;
uniform float glow = 0.;       // constant emission
uniform float wake_glow = 0.;  // extra emission once the vault wakes
uniform float fill = .12;      // keeps the shaded side readable
uniform float sway = 0.;

void vertex() {
	if (sway > 0.) {
		vec3 p = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
		VERTEX.xy += sway * vec2(sin(TIME * 1.3 + p.x * 2. + p.y), .6 * sin(TIME * 1.7 + p.z * 2.)) * max(0., VERTEX.z);
	}
}
void fragment() {
	ALBEDO = pigment.rgb;
	float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).y;
	float rim = smoothstep(.68, .94, 1. - max(dot(NORMAL, VIEW), 0.));
	EMISSION = pigment.rgb * (fill * (.8 + .4 * up) * day_fill + glow + wake_glow * vault_wake) + rim * .05 * vec3(.6, .85, 1.) * day_fill;
	float horizon = reflect(-VIEW, NORMAL).y;
	EMISSION += polish * pigment.rgb * .22 * smoothstep(.2, .34, horizon) * day_fill;
	ROUGHNESS = 1.;
}
void light() {
	float ndl = dot(NORMAL, LIGHT);
	float band = .8 * smoothstep(-.02, .1, ndl) + .2 * smoothstep(.5, .62, ndl);
	vec3 lit = LIGHT_COLOR * ATTENUATION / PI;
	DIFFUSE_LIGHT += ALBEDO * lit * band;
	float spec = max(dot(normalize(VIEW + LIGHT), NORMAL), 0.);
	SPECULAR_LIGHT += lit * mix(ALBEDO, vec3(1.), .4) * polish * smoothstep(.9, .94, spec) * band;
}
