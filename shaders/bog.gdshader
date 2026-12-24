// The bog of the Grey Moor: cushions of moss, and between them black water with the sky in it. The picture says
// where it holds (red) and where it is black (green). Around the hero the blanket is drawn down.
shader_type spatial;
render_mode specular_disabled;
uniform sampler2D map : filter_linear, repeat_disable;
uniform vec4 frame;              // where the picture begins, and its size in metres
uniform vec3 foot;               // x, z of the hero, and how deep the feet are
global uniform vec4 day_sky;
global uniform vec3 day_fill;
varying vec3 world;
varying float swell;
#include "res://shaders/brush.gdshaderinc"

float hump(vec2 p, vec2 m) {
	float h = (brush(p * .62) - .5) * .30 + (brush(p * 1.9 + 7.) - .5) * .13;
	return mix(h, -.06, m.y) + .07 * m.x;
}

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	vec2 p = world.xz, m = texture(map, (p - frame.xy) / frame.zw).rg;
	const float e = .35;
	float h = hump(p, m);
	float x = hump(p + vec2(e, 0.), texture(map, (p + vec2(e, 0.) - frame.xy) / frame.zw).rg) - h, z = hump(p + vec2(0., e), texture(map, (p + vec2(0., e) - frame.xy) / frame.zw).rg) - h;
	vec2 off = p - foot.xy;
	float dip = foot.z * .62 * exp(-dot(off, off) * .62);
	VERTEX.y += h - dip;
	world.y += h - dip;
	swell = h;
	NORMAL = normalize(vec3(-x / e - off.x * dip * .9, 1., -z / e - off.y * dip * .9));
}

void fragment() {
	vec2 p = world.xz, m = texture(map, (p - frame.xy) / frame.zw).rg;
	float far = distance(CAMERA_POSITION_WORLD, world), fine = 1. - smoothstep(18., 60., far);
	float tone = brush(p * 1.5), hue = brush(p * .19 + 3.), chips = mix(.5, brush(p * vec2(11., 17.)), fine);
	// Green, ochre and the red that only grows where it is wet.
	vec3 moss = mix(vec3(.105, .175, .035), vec3(.30, .30, .065), smoothstep(.25, .85, hue + .3 * tone));
	moss = mix(moss, vec3(.33, .085, .055), .85 * smoothstep(.56, .78, brush(p * .33 + 11.) + .16 * (tone - .5)));
	moss *= .72 + .34 * tone + .22 * (chips - .5);
	// Wet hollows between the cushions.
	float hollow = smoothstep(.02, -.11, swell + .05 * (tone - .5));
	moss *= 1. - .62 * hollow;
	vec3 straw = mix(vec3(.46, .42, .21), vec3(.62, .58, .36), tone);
	vec3 col = mix(moss, straw, smoothstep(.15, .8, m.x + .25 * (tone - .5)) * .8);
	// Black water. The sky lies in it, and a rim of bright green around it.
	float edge = m.y + .34 * (brush(p * 1.3 + 5.) - .5);
	float open = smoothstep(.48, .56, edge);
	col = mix(col, vec3(.30, .42, .06) * (.7 + .5 * tone), smoothstep(.24, .4, edge) * (1. - open) * .8);
	float graze = pow(1. - clamp(abs(dot(normalize(VIEW), normalize((VIEW_MATRIX * vec4(0., 1., 0., 0.)).xyz))), 0., 1.), 3.);
	float ripple = brush(p * vec2(.8, 1.4) + vec2(TIME * .05, -TIME * .03));
	vec3 deep = mix(vec3(.010, .012, .013), vec3(.34, .47, .56) * mix(.10, 1., day_sky.w), .12 + .7 * graze) * (.86 + .28 * ripple);
	// Sometimes a bubble comes up.
	vec2 cell = floor(p * .8), at = fract(p * .8) - .5 - .5 * (vec2(hash(cell), hash(cell + 9.1)) - .5);
	float beat = fract(TIME * .21 + hash(cell + 4.7)), ring = beat * .42;
	deep += .22 * fine * step(.62, hash(cell + 2.3)) * smoothstep(.035, .0, abs(length(at) - ring)) * (1. - beat) * step(beat, .8);
	col = mix(col, deep, open);
	ALBEDO = mix(col, vec3(0.), open);
	EMISSION = deep * open;
	ROUGHNESS = 1.;
}
