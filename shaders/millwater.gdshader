// Water in a race or a tank, in flat bands like the lake. It has no map of the ground: foam lies along its four walls.
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_opaque, shadows_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform vec4 box;           // x0, z0, x1, z1
uniform vec2 drift = vec2(0.); // metres it has flowed so far
uniform float race = 0.;    // m/s
uniform float lit = .16;
global uniform vec4 swimmer; // x, z, how much of the hero is in the water, size of the foam around the body
varying vec3 world;

void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }

void fragment() {
	vec2 p = world.xz, q = p - drift;
	float speed = clamp(race / 3., 0., 1.);
	float swell = brush(q * .5 + vec2(TIME * .12, -TIME * .07)), ripple = brush(q * vec2(1.6, 2.1) + vec2(TIME * .4, TIME * .27));
	float bands = .6 * swell + .4 * ripple;
	vec3 col = mix(vec3(.016, .09, .1), vec3(.05, .24, .24), smoothstep(.34, .4, bands) * .55 + smoothstep(.6, .66, bands) * .45);
	// Long strands where it runs.
	float strand = brush(q * vec2(.55, 5.) + 3.) * .6 + brush(q * vec2(1.3, 11.)) * .4;
	float foam = speed * smoothstep(.66 - .1 * speed, .72, strand);
	vec2 edge = min(p - box.xy, box.zw - p);
	float wall = min(edge.x, edge.y) + .16 * (ripple - .5) + .05 * sin(TIME * 1.3 + p.x + p.y);
	foam = max(foam, .85 * (1. - smoothstep(.1, .17, wall)));
	float body = distance(p, swimmer.xy);
	foam = max(foam, swimmer.z * smoothstep(.66, .9, sin(6. * body - TIME * 6.)) * (1. - smoothstep(.5, 1.5 + swimmer.w, body)));
	col = mix(col, vec3(.62, .74, .7), clamp(foam, 0., 1.));
	ALBEDO = col;
	EMISSION = col * lit;
	ROUGHNESS = .3;
}
