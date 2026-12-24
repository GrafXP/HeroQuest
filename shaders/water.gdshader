// Sea, lake and rivers: flat colour bands, moving foam lines and a few glints.
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_opaque, shadows_disabled;
uniform int kind = 0; // 0 sea, 1 lake, 2 river (UV.x = metres downstream, UV.y = across, COLOR.r = fall, COLOR.g = edge of a free fall)
uniform sampler2D ground : filter_linear, repeat_disable; // height of the ground
uniform sampler2D land_c : filter_linear, repeat_disable; // red: distance to the shore
uniform vec2 land_size = vec2(1217., 1025.);
uniform vec2 corner; // where the maps begin, and metres from one point of them to the next
uniform float grain = 1.;
global uniform vec4 swimmer; // x, z, how much of the hero is in the water (0 to 1), size of the foam around the body
uniform vec2 impact; // centre of a plunge pool, zero on other sheets
uniform vec3 sink; // x, z, radius: no sea under the dead ground
uniform bool basin_on = false; // no sea where another water stands on its own: a picture of it, and its frame
uniform sampler2D basin : filter_linear, repeat_disable;
uniform vec4 basin_frame;
uniform sampler2D behind : hint_depth_texture, filter_nearest, repeat_disable;
global uniform vec4 day_sky;
global uniform vec3 day_moon;
global uniform vec3 day_sun;
global uniform vec3 day_fill;
varying vec3 world;

void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
#include "res://shaders/brush.gdshaderinc"
void fragment() {
	vec2 at = ((world.xz - corner) / grain + .5) / land_size;
	bool inside = all(greaterThan(at, vec2(0.))) && all(lessThan(at, vec2(1.)));
	if (kind == 0 && distance(world.xz, sink.xy) < sink.z) discard;
	if (kind == 0 && basin_on) {
		vec2 q = (world.xz - basin_frame.xy) / basin_frame.zw;
		if (all(greaterThan(q, vec2(0.))) && all(lessThan(q, vec2(1.))) && texture(basin, q).r > .5) discard;
	}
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
	// How far below the surface that lies which one sees here: the ground, a fish, the legs of a swimmer.
	vec4 back = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2. - 1., texture(behind, SCREEN_UV).r, 1.);
	float seen = world.y - (INV_VIEW_MATRIX * vec4(back.xyz / back.w, 1.)).y;
	seen = seen < .0 ? depth : min(depth, seen);
	float clear = smoothstep(.02, 2.2, mix(depth, seen, 1. - smoothstep(35., 60., far)));
	float foam = 0., torn = 1.;
	if (kind == 0) {
		// Waves that roll in: thin white lines, one behind the other.
		float phase = shore * .115 + TIME * .13 + .35 * (swell - .5);
		float crest = smoothstep(.90, .955, fract(phase)) * (1. - smoothstep(.985, 1., fract(phase)));
		foam = crest * (1. - smoothstep(6., 34., shore)) * smoothstep(.22, .5, ripple + .25 * swell) * step(.001, 51. - shore);
		foam = max(foam, 1. - smoothstep(.10, .24, depth + .10 * sin(TIME * .8 + swell * 9.) + .16 * (ripple - .5)));
	} else if (kind == 1) {
		foam = .8 * (1. - smoothstep(.06, .15, depth + .08 * (ripple - .5)));
		if (impact.x > 0.) {
			float ring = length(p - impact) + .65 * ripple + .58 * swell;
			float wave = smoothstep(.64, .92, sin(5.8 * ring - TIME * 5.));
			float churn = 1. - smoothstep(1.7, 4.7, ring);
			foam = max(foam, (.34 + ripple) * churn + wave * (.31 + .46 * ripple) * (1. - smoothstep(3., 6.9, ring)));
			foam = min(foam, 1.);
			col *= vec3(.55, .74, .85);
		}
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
	// Around a body the water foams a little, and one can look into it.
	float body = distance(world.xz, swimmer.xy) + .22 * (ripple - .5);
	foam = max(foam, swimmer.z * .62 * smoothstep(.10, .03, abs(body - swimmer.w)) * smoothstep(.3, .6, ripple + .12));
	float window = swimmer.z * (1. - smoothstep(.5, 1.9, body)) * mix(1., .45, smoothstep(1.5, 5., depth));
	// The sky in the water, stronger towards the horizon.
	float graze = pow(1. - clamp(abs(dot(normalize(VIEW), normalize(NORMAL))), 0., 1.), 4.);
	col = mix(col, vec3(.36, .68, .86), .62 * graze);
	float glint = smoothstep(.84, .90, ripple * .62 + brush(p * 3.1 - TIME * .7) * .42) * near * (1. - .6 * graze);
	col = mix(col, vec3(.86, .97, .95), max(foam * .92, glint * .35));
	NORMAL = normalize(mat3(VIEW_MATRIX) * vec3(.10 * (ripple - .5), 1., .10 * (swell - .5)));
	float night = day_sky.x, warmth = day_sky.y;
	if (night + warmth > .001) {
		// A path across the wave crests, broken up by the ripples. Vertical falls catch no reflection.
		float still = kind == 2 ? 1. - COLOR.r : 1.;
		vec3 ray = normalize(world - CAMERA_POSITION_WORLD);
		vec2 across = normalize(ray.xz + .0001);
		vec2 lunar = normalize(day_moon.xz + .0001), solar = normalize(day_sun.xz + .0001);
		float moon = max(0., dot(across, lunar));
		float sun = max(0., dot(across, solar));
		float trail = smoothstep(.945, 1., moon + (swell - .5) * .046);
		float strip = smoothstep(.48, .64, ripple * .73 + swell * .27);
		// Keep the short crests fixed in the water as the camera swings round.
		vec2 axis = warmth > night ? solar : lunar;
		float ridge = brush(vec2(dot(p, axis) * 3.8 - TIME, dot(p, vec2(-axis.y, axis.x)) * .8));
		strip *= mix(1., .23 + .77 * smoothstep(.4, .65, ridge), near);
		float silver = 1.32 * night * smoothstep(.02, .32, day_moon.y) * trail * trail
			* (1. - smoothstep(.05, .75, abs(ray.y + day_moon.y * .6)));
		float gold = warmth * pow(sun, 10.) * (1. - smoothstep(.05, .55, abs(ray.y)));
		col *= mix(vec3(1.), vec3(.48, .36, .4), night * (1. - .63 * foam));
		EMISSION = (silver * vec3(.92, 1.05, 1.03) + gold * vec3(1.8, .59, .17))
			* (.12 + strip + .43 * glint) * day_fill * still * broad;
	}
	ALBEDO = col;
	ALPHA = clamp(max(max((.50 + .5 * clear) * (1. - .25 * window) * (1. - .5 * smoothstep(.12, .45, depth - seen)), graze * (1. - .75 * window)), foam), 0., 1.) * smoothstep(-.02, .05, depth) * torn;
	// The distant sea disappears into the same band of haze as the sky.
	if (kind == 0) ALPHA *= 1. - max(night, warmth) * smoothstep(650., 1800., far);
	ROUGHNESS = 1.;
}
