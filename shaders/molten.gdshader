// Iron on its way from white hot to cold. heat: 1 liquid, 0 a dark casting. It loses its glow from the outside in.
// fill: how far it has run along "way", from "start" over "span" metres.
shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
#include "res://shaders/brush.gdshaderinc"
uniform float heat = 0.;
uniform float fill = 1.;
uniform vec3 way = vec3(1., 0., 0.);
uniform float start = 0.;
uniform float span = 1.;
uniform vec4 iron : source_color = vec4(.27, .26, .3, 1.);
varying vec3 world;
varying vec3 local;
varying vec3 face;

void vertex() {
	local = VERTEX;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	face = normalize(mat3(MODEL_MATRIX) * NORMAL);
}

void fragment() {
	float at = (dot(local, way) - start) / span;
	float edge = fill * 1.04 - at + .03 * (brush(world.xz * 3.) - .5);
	if (edge < 0.) discard;
	vec2 p = abs(face.y) > .5 ? world.xz : vec2(world.x + world.z, world.y);
	vec2 flow = p - way.xz * TIME * .55 * heat;
	float slow = brush(flow * 1.1), fine = brush(flow * 3.7 + 5.);
	// A crust drifts on the liquid. On the casting only pits and seams of it are left.
	float crust = smoothstep(.50, .66, slow * .65 + fine * .35 + (1. - heat) * .7);
	float left = clamp(heat * 1.5 - crust * .85, 0., 1.);
	float front = smoothstep(.12, 0., edge) * step(fill, .995);
	left = max(left, front * step(.05, heat));
	vec3 cold = iron.rgb * (.72 + .34 * brush(p * 2.3) + .16 * brush(p * vec2(11., 13.)));
	vec3 hot = mix(vec3(.75, .07, .01), vec3(1., .34, .04), smoothstep(.0, .5, left));
	hot = mix(hot, vec3(1., .78, .30), smoothstep(.55, 1., left));
	ALBEDO = mix(cold, hot, smoothstep(.02, .3, left));
	EMISSION = hot * left * 2.1 + vec3(.6, .06, .01) * smoothstep(0., .35, heat) * .25;
	METALLIC = .35 * (1. - left);
	ROUGHNESS = .55 + .35 * left;
}
