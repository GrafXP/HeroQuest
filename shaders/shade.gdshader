// Somebody who is not there: the outline of the hero, made of dark water. It fills from the feet up.
// It is drawn through a fine grid instead of being mixed in, so that nobody sees its insides.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform float there = 1.;
uniform float tall = 1.8;
uniform vec4 body : source_color = vec4(.10, .085, .22, 1.);
uniform vec4 rim : source_color = vec4(.66, .60, 1., 1.);
varying vec3 local;

void vertex() {
	local = VERTEX;
	float t = TIME * 1.7 + VERTEX.y * 5.;
	VERTEX += NORMAL * .018 * sin(t) + vec3(sin(t * .7), 0., cos(t * .9)) * .012 * VERTEX.y;
}

void fragment() {
	float h = local.y / tall;
	float drift = brush(vec2(local.x + local.z, local.y * .7 - TIME * .35) * 3.4);
	float line = there * 1.25 - h - .16 * drift;
	if (line < 0.) discard;
	float edge = pow(1. - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0., 1.), 1.8);
	float seam = smoothstep(.09, 0., line) * step(there, .98);
	float left = clamp(.5 + .5 * edge + .3 * (drift - .5) - .16 * h, 0., 1.) * smoothstep(0., .12, there);
	const mat4 grid = mat4(vec4(0., 8., 2., 10.), vec4(12., 4., 14., 6.), vec4(3., 11., 1., 9.), vec4(15., 7., 13., 5.));
	ivec2 p = ivec2(FRAGCOORD.xy) % ivec2(4);
	if ((grid[p.x][p.y] + .5) / 16. > left) discard;
	ALBEDO = mix(body.rgb * (.7 + .8 * drift), rim.rgb, clamp(edge * .95 + seam, 0., 1.));
}
