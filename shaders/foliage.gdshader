// Trees, bushes and rocks of the island. Colours are baked per vertex like in valley.gdshader, A stores
// the wind weight; whatever bends in the wind also takes the tint of its instance.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
// Leaves closer to the camera than this thin out, so that a treetop never covers the hero.
uniform vec2 clearing = vec2(2.6, 6.);
varying float gap;
void vertex() {
	vec3 p = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	gap = 1e3;
	if (COLOR.a > .001) {
		COLOR.rgb *= INSTANCE_CUSTOM.rgb;
		gap = distance(CAMERA_POSITION_WORLD, p);
	}
	VERTEX.xz += vec2(.098, .076) * COLOR.a * sin(p.x * .76 + p.y * 1.9 + p.z * .43 - TIME * 3.12);
}
void fragment() {
	float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(.06711056, .00583715))));
	if (smoothstep(clearing.x, clearing.y, gap) < grain) discard;
	ALBEDO = COLOR.rgb * (.96 + .04 * float(FRONT_FACING));
}
