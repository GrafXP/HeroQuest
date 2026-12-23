// Small wings that beat. UV.x is the distance from the body.
shader_type spatial;
render_mode cull_disabled, shadows_disabled, specular_disabled;
global uniform vec3 day_fill;

void vertex() {
	float beat = sin(TIME * 23. + float(INSTANCE_ID) * 1.7) * .95 + .25;
	float reach = abs(VERTEX.x);
	VERTEX.y += sin(beat) * reach;
	VERTEX.x *= cos(beat);
}

void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * .28 * day_fill;
	ROUGHNESS = 1.;
}
