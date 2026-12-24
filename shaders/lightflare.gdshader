// The bright spot where a ray meets something. A quad that always faces the eye.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 tint : source_color = vec3(1., .94, .78);

void vertex() {
	float size = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size, INV_VIEW_MATRIX[2] * size, MODEL_MATRIX[3]);
	// A little towards the eye, so that no wall cuts it in half.
	POSITION = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.) + vec4(0., 0., .35, 0.));
}

void fragment() {
	vec2 p = UV * 2. - 1.;
	float r = length(p), a = atan(p.y, p.x);
	float core = exp(-r * r * 26.), halo = exp(-r * 4.6) * (1. - smoothstep(.7, 1., r));
	float rays = pow(abs(cos(a * 3. + .4)), 18.) * exp(-r * 5.) * .5;
	ALBEDO = tint * (1.3 * core + .55 * halo + rays) * (.93 + .07 * sin(TIME * 7.));
}
