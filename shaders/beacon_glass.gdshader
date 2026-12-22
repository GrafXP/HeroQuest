// Faceted lens and silvered glass. The unlit lamp catches the sky, the sea and the dark rafters.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
global uniform vec3 day_fill;

void fragment() {
	vec3 ray = mat3(INV_VIEW_MATRIX) * reflect(-VIEW, NORMAL);
	float sky = smoothstep(-.08, .01, ray.y) - .77 * smoothstep(.44, .52, ray.y);
	float rim = 1. - smoothstep(.12, .62, abs(dot(NORMAL, VIEW)));
	float glint = 1. - smoothstep(.035, .085, abs(ray.x - .43 * ray.y - .31));
	ALBEDO = COLOR.rgb * .56;
	EMISSION = COLOR.rgb * (.10 + sky * .53) + vec3(.68, .95, 1.) * (.24 * rim + .52 * glint);
	EMISSION *= day_fill;
}
