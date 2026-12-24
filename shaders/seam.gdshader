// The white line that runs over the floor before a root comes up. UV.x runs along it from 0 to 1, UV.y across it.
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform float run = 0.;
uniform float fade = 1.;
uniform vec3 tint : source_color = vec3(1., .96, .86);
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
void fragment() {
	float edge = abs(UV.y - .5) * 2., crack = brush(world.xz * 5.) * .6 + brush(world.xz * 17.) * .4;
	float body = 1. - smoothstep(.25 + .5 * crack, .4 + .5 * crack, edge);
	float tip = smoothstep(run, run - .05, UV.x), front = exp(-pow((UV.x - run) * 26., 2.));
	ALBEDO = tint * (1. + .8 * front);
	ALPHA = clamp((body * .85 + .12 * (1. - edge)) * tip + front * (1. - edge), 0., 1.) * fade;
}
