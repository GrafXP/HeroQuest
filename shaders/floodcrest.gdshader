// The front of the flood in the court: the bands of the mill water, rolled up into a wave with foam on its lip.
shader_type spatial;
render_mode specular_disabled, cull_disabled, shadows_disabled;
#include "res://shaders/brush.gdshaderinc"
varying float high;

void vertex() {
	// U runs along the wave, V over its back: 0 is its foot in front, .5 the lip, 1 its foot behind.
	high = VERTEX.y;
	VERTEX.y *= 1. + .16 * sin(UV.x * 24. + TIME * 5.) + .08 * sin(UV.x * 61. - TIME * 9.);
}

void fragment() {
	vec2 q = vec2(UV.x * 30., UV.y * 7. - TIME * 2.6);
	float bands = .6 * brush(q * vec2(.5, .8)) + .4 * brush(q * vec2(1.7, 2.3) + 7.);
	vec3 col = mix(vec3(.02, .13, .14), vec3(.07, .33, .32), smoothstep(.36, .44, bands) * .6 + smoothstep(.58, .66, bands) * .4);
	float strand = brush(q * vec2(3.4, .5) + 2.) * .6 + brush(q * vec2(7., 1.1)) * .4;
	float lip = smoothstep(.62, .92, high + .3 * (strand - .5));
	float foot = 1. - smoothstep(.02, .2, high + .16 * (bands - .5));
	float foam = clamp(max(max(lip, foot), smoothstep(.62, .68, strand) * .8), 0., 1.);
	col = mix(col, vec3(.72, .85, .81), foam);
	ALBEDO = col;
	EMISSION = col * .3;
	ROUGHNESS = .35;
}
