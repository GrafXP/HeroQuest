// Things that hang in the way of the camera. They dissolve in a fine grid when it comes close.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
uniform vec4 pigment : source_color = vec4(1.);
uniform float glow = 0.;

void fragment() {
	float far = -VERTEX.z;
	const mat4 grid = mat4(vec4(0., 8., 2., 10.), vec4(12., 4., 14., 6.), vec4(3., 11., 1., 9.), vec4(15., 7., 13., 5.));
	ivec2 p = ivec2(FRAGCOORD.xy) % ivec2(4);
	if ((grid[p.x][p.y] + .5) / 16. > smoothstep(1.1, 3.6, far)) discard;
	ALBEDO = COLOR.rgb * pigment.rgb;
	EMISSION = pigment.rgb * glow;
	ROUGHNESS = 1.;
}
