// Drops, spray and rings on the water. Dark at night like everything else.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
global uniform vec3 day_fill;

void fragment() {
	ALBEDO = COLOR.rgb * vec3(.84, .96, .97) * mix(day_fill, vec3(1.), .12);
	ALPHA = COLOR.a * .85;
}
