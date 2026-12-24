// Pale roots that grow along their own length and draw back again. UV.x says when a ring of a strand is reached, from
// 0 to 1, UV.y how thick it is there, UV2.x tells the strands apart.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform float grown = 1.;
uniform float shiver = 0.;
uniform float lit = 0.;
varying vec2 at;

void vertex() {
	float left = grown * 1.22 - UV.x, seed = UV2.x;
	VERTEX -= NORMAL * UV.y * (1. - smoothstep(0., .2, left));
	// The young end is still looking for its way.
	float young = (1. - smoothstep(0., .35, left)) * step(grown, .995);
	VERTEX += vec3(sin(TIME * 2.1 + seed), cos(TIME * 1.7 + seed * 2.), sin(TIME * 2.6 + seed * 3.)) * .13 * young;
	VERTEX += vec3(sin(TIME * 33. + seed * 9.), sin(TIME * 29. + seed * 5.), cos(TIME * 37. + seed * 7.)) * shiver * (.25 + UV.x);
	at = vec2(UV.x * 34., seed);
}

void fragment() {
	float rings = brush(vec2(at.x * 2.6, at.y * 7.)), fine = brush(vec2(at.x * 11., at.y * 13. + UV.y));
	ALBEDO = COLOR.rgb * (.8 + .22 * rings + .1 * fine);
	EMISSION = COLOR.rgb * vec3(1., .9, .66) * lit * .35;
	ROUGHNESS = 1.;
}
