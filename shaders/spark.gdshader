// A firefly: a small bright core in a soft halo that always faces the viewer. Its size is its brightness.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled;

varying float lit;

void vertex() {
	lit = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
	VERTEX.xy *= .58 + .42 * sqrt(lit);
}

void fragment() {
	float far = length(UV - .5) * 2.;
	float halo = pow(max(0., 1. - far), 3.2);
	float core = 1. - smoothstep(.052, .14, far);
	vec3 ink = pow(COLOR.rgb, vec3(2.2));
	ALBEDO = (ink * halo * .84 + vec3(1., .96, .56) * core * 2.1) * min(lit, 1.);
}
