// Sea, lake and rivers: flat colour bands, moving foam lines and a few glints.
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_opaque, shadows_disabled;
uniform int kind = 0; // 0 sea, 1 lake, 2 river (UV.x = metres downstream, UV.y = across, COLOR.r = fall, COLOR.g = edge of a free fall)
uniform sampler2D ground : filter_linear, repeat_disable; // height of the ground
uniform sampler2D land_c : filter_linear, repeat_disable; // red: distance to the shore
uniform vec2 land_size = vec2(1217., 1025.);
uniform vec3 sink; // x, z, radius: no sea under the dead ground
varying vec3 world;

void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
#include "res://shaders/brush.gdshaderinc"
void fragment() {
	vec2 at = (world.xz + .5) / land_size;
	bool inside = all(greaterThan(at, vec2(0.))) && all(lessThan(at, vec2(1.)));
	if (kind == 0 && distance(world.xz, sink.xy) < sink.z) discard;
	float depth = world.y - (inside ? texture(ground, at).r : -13.);
	float shore = inside ? texture(land_c, at).r * 51. : 51.;
	float far = distance(CAMERA_POSITION_WORLD, world);
	float near = 1. - smoothstep(60., 220., far), broad = 1. - smoothstep(250., 700., far);
	vec2 p = world.xz;
	float swell = mix(.5, brush(p * .11 + vec2(TIME * .16, TIME * .09)), broad);
	float ripple = mix(.5, brush(p * vec2(.9, 1.5) + vec2(-TIME * .55, TIME * .34)), near);

	vec3 shallow = kind == 0 ? vec3(.16, .60, .56) : vec3(.17, .52, .50), deep = kind == 0 ? vec3(.012, .165, .31) : vec3(.03, .20, .28);
	float bands = depth + 1.4 * (swell - .5);
	float k = .5 * smoothstep(.2, 2.6, bands) + .3 * smoothstep(3.6, 4.4, bands) + .2 * smoothstep(8., 9.5, bands);
	vec3 col = mix(shallow, deep, k);
	col *= .92 + .16 * swell;
	float clear = smoothstep(.02, 2.2, depth);
	float foam = 0., torn = 1.;
	if (kind == 0) {
		// Waves that roll in: thin white lines, one behind the other.
		float phase = shore * .115 + TIME * .13 + .35 * (swell - .5);
		float crest = smoothstep(.90, .955, fract(phase)) * (1. - smoothstep(.985, 1., fract(phase)));
		foam = crest * (1. - smoothstep(6., 34., shore)) * smoothstep(.22, .5, ripple + .25 * swell) * step(.001, 51. - shore);
		foam = max(foam, 1. - smoothstep(.10, .24, depth + .10 * sin(TIME * .8 + swell * 9.) + .16 * (ripple - .5)));
	} else if (kind == 1) {
		foam = .8 * (1. - smoothstep(.06, .15, depth + .08 * (ripple - .5)));
	} else {
		float s = UV.x - TIME * mix(2.2, 6., COLOR.r);
		float streak = brush(vec2(s * mix(.55, .3, COLOR.r), UV.y * 7.)) * .65 + brush(vec2(s * 1.5, UV.y * 15.)) * .35;
		float edge = smoothstep(.30, .5, abs(UV.y - .5));
		// Close by, falling water parts into strands.
		streak = mix(streak, brush(vec2(s * .42, UV.y * 46.)) * .55 + brush(vec2(s * .9 + 5., UV.y * 110.)) * .3 + streak * .3, COLOR.r * (1. - smoothstep(12., 60., far)));
		foam = smoothstep(.70 - .32 * COLOR.r, .78 - .28 * COLOR.r, streak + .16 * edge) * mix(.5, 1., COLOR.r);
		// Green grows towards the edges of a free fall: there the sheet frays into drops.
		torn = 1. - smoothstep(.0, .22, smoothstep(.35, 1.05, COLOR.g) - streak);
		clear = max(clear, .45 + .5 * COLOR.r);
		col = mix(shallow, deep, .5 * smoothstep(.1, 1.6, depth));
	}
	// The sky in the water, stronger towards the horizon.
	float graze = pow(1. - clamp(abs(dot(normalize(VIEW), normalize(NORMAL))), 0., 1.), 4.);
	col = mix(col, vec3(.36, .68, .86), .62 * graze);
	float glint = smoothstep(.84, .90, ripple * .62 + brush(p * 3.1 - TIME * .7) * .42) * near * (1. - .6 * graze);
	col = mix(col, vec3(.86, .97, .95), max(foam * .92, glint * .35));
	NORMAL = normalize(mat3(VIEW_MATRIX) * vec3(.10 * (ripple - .5), 1., .10 * (swell - .5)));
	ALBEDO = col;
	ALPHA = clamp(max(max(.50 + .5 * clear, graze), foam), 0., 1.) * smoothstep(-.02, .05, depth) * torn;
	ROUGHNESS = 1.;
}
