// The ink line around the hero: his own shape, a little larger and seen from inside. It thins out together with him.
shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
uniform vec4 ink : source_color = vec4(.137, .098, .169, 1.);
uniform float width = .0045;
instance uniform float veil : hint_range(0., 1.), instance_index(1) = 0.;

void vertex() { VERTEX += NORMAL * width; }

void fragment() {
	if (veil > 0. && fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(.06711056, .00583715)))) < veil) discard;
	ALBEDO = ink.rgb;
}
