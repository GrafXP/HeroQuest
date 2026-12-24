// Walls and floors of the Cliff Monastery. Everything is drawn in world space, so pieces line up across rooms.
// COLOR.rgb is the tint, COLOR.a the skin (see Mason.Skin, in tenths), UV the floor height and the height of the room.
shader_type spatial;
render_mode specular_disabled;
#include "res://shaders/brush.gdshaderinc"
varying vec3 world;
varying vec3 face;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	face = MODEL_NORMAL_MATRIX * NORMAL;
}

// Coursed stone: x = joint, y = lit edge, z = tone of the block
vec3 courses(vec2 p, vec2 size, float shift) {
	vec2 q = p / size;
	float row = floor(q.y);
	q.x += shift * mod(row, 2.) + .31 * hash(vec2(row, 5.));
	vec2 d = (.5 - abs(fract(q) - .5)) * size;
	// Joints are never quite straight.
	float seam = min(d.x, d.y) + .012 * (brush(p * 5.3) - .5), aa = max(.003, fwidth(p.x) + fwidth(p.y));
	return vec3(1. - smoothstep(.016, .02 + aa, seam), 1. - smoothstep(.045, .06 + aa, seam), hash(floor(q)));
}

vec3 stonework(vec2 p, vec3 tint, vec2 size) {
	vec3 b = courses(p, size, .5);
	vec3 c = tint * (.72 + .3 * b.z + .14 * brush(p * 1.1) + .08 * brush(p * vec2(9., 17.)));
	return c * (1. + .2 * b.y - .66 * b.x);
}

float line(float at, float where, float wide, float aa) { return 1. - smoothstep(wide, wide + aa, abs(at - where)); }

void fragment() {
	vec3 n = normalize(face), m = abs(n);
	int skin = int(COLOR.a * 10. + .5);
	vec3 tint = COLOR.rgb;
	vec2 p = m.y > .65 ? world.xz : (m.x > m.z ? world.zy : world.xy);
	float h = world.y - UV.x, tall = UV.y;
	float aa = fwidth(p.x) + fwidth(p.y) + .002;
	float tone = brush(p * .8), chips = brush(p * vec2(10., 16.)), stain = brush(p * vec2(.6, .2) + 7.);
	vec3 c = tint;
	const vec3 GREY = vec3(.36, .34, .29), GOLD = vec3(.62, .4, .13), TEAL = vec3(.035, .17, .165), INK = vec3(.03, .06, .08);

	if (skin <= 1) {
		// 0: a dado of grey stone, and whitewash above it that has come off here and there. 1: stone all the way up.
		vec3 rock = stonework(p, skin == 0 ? GREY : tint, vec2(1.5, .72));
		if (skin == 0) {
			float dado = 1.72;
			vec3 lime = tint * (.86 + .13 * tone + .07 * chips) * (.86 + .14 * smoothstep(.2, .65, stain));
			// Fine cracks, and bare patches that follow the courses below.
			float bare = brush(p * vec2(.42, .55) + 3.) * .7 + .3 * brush(p * 2.1);
			float gone = smoothstep(.735, .75, bare + .05 * chips);
			float lip = smoothstep(.7, .735, bare + .05 * chips) * (1. - gone);
			lime *= 1. - .22 * lip;
			c = mix(lime, rock, gone);
			c = mix(rock, c, smoothstep(dado, dado + aa, h));
			// Gilt line and teal band over the dado, a running row of little scales in it.
			float band = smoothstep(dado, dado + aa, h) * (1. - smoothstep(dado + .46, dado + .46 + aa, h));
			vec2 s = vec2(fract(p.x / 1.5) - .5, (h - dado - .23) / 1.5);
			float motif = 0.;
			motif = max(motif, line(s.x, 0., .009, aa) * step(-.1, s.y) * step(s.y, .1));
			float sway = .035 * sin(floor(p.x / 1.5) * 2.4);
			motif = max(motif, line(s.y, .085 + sway * s.x * 4., .009, aa) * step(abs(s.x), .24));
			for (float k = -1.; k < 2.; k += 2.) {
				vec2 q = s - vec2(k * .23, .085 + sway * k * .92 - .11);
				motif = max(motif, step(length(q), .07) * step(q.y, .0));
				motif = max(motif, line(q.x, 0., .005, aa) * step(0., q.y) * step(q.y, .11));
			}
			motif = max(motif, step(abs(s.x - .5 * sign(s.x)) + abs(s.y), .045));
			c = mix(c, mix(TEAL * (.8 + .4 * chips), GOLD, motif), band * .94);
			c = mix(c, GOLD, max(line(h, dado + .03, .02, aa), line(h, dado + .43, .02, aa)));
			// A second line under the ceiling.
			if (tall > 6.) c = mix(c, TEAL * 1.3, line(h, tall - 1.1, .09, aa) * .8);
		} else {
			c = rock;
		}
		// Contact shade at both ends, soot under the ceiling, damp at the foot.
		c *= .6 + .4 * smoothstep(-.1, 1.3, h);
		c *= .62 + .38 * smoothstep(0., 2.6, tall - h);
		c = mix(c, vec3(.09, .15, .06) * (.6 + tone), .7 * step(0., h) * smoothstep(.9, 1.08, brush(vec2(p.x * 1.2, h)) + .28 * chips - h * .5));
	} else if (skin == 2) {
		// Flagstones with worn middles.
		vec3 b = courses(p, vec2(1.3, 1.05), .5);
		c *= .66 + .32 * b.z + .14 * tone + .07 * chips;
		c *= 1. + .16 * b.y - .62 * b.x;
	} else if (skin == 3 || skin == 4) {
		// Planks along x or along z.
		vec2 q = skin == 3 ? p : p.yx;
		float row = floor(q.y / .34), end = fract((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4) * 3.4;
		float gap = min(min(fract(q.y / .34), 1. - fract(q.y / .34)) * .34, min(end, 3.4 - end));
		float grain = brush(vec2(q.x * 1.2, q.y * 30.)) * .6 + .4 * brush(vec2(q.x * 3., q.y * 70.));
		c *= .7 + .26 * hash(vec2(row, floor((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4))) + .22 * grain;
		c *= 1. - .7 * (1. - smoothstep(.008, .014 + aa, gap));
		// Two nails at each end.
		c = mix(c, INK, (1. - smoothstep(.016, .018 + aa, length(vec2(min(end, 3.4 - end) - .09, abs(fract(q.y / .34) - .5) * .34 - .09)))));
	} else if (skin == 5) {
		// The underside of a floor or a roof: dark boards, darker between them.
		float gap = min(fract(p.x / .5), 1. - fract(p.x / .5)) * .5;
		c *= .55 + .25 * hash(vec2(floor(p.x / .5), 2.)) + .2 * brush(vec2(p.x * 22., p.y * 1.3));
		c *= 1. - .75 * (1. - smoothstep(.012, .02 + aa, gap));
	} else if (skin == 6) {
		// Living rock with pale ledges: the one wall that can be climbed.
		vec2 q = vec2(world.x + world.z, world.y);
		float vein = brush(q * vec2(3.1, 5.)) + .36 * brush(q * 14.);
		float strata = q.y * 1.35 + .22 * sin(q.x * 1.4) + .5 * tone + .05 * vein, shelf = fract(strata);
		c *= .6 + .32 * hash(vec2(floor(strata), 3.)) + .22 * tone + .12 * chips;
		c *= .66 + .4 * smoothstep(.0, .14, shelf);
	} else {
		// Straw: short strokes in all directions.
		float a = brush(vec2(p.x * 26. + p.y * 9., p.y * 3.)), b = brush(vec2(p.y * 24. - p.x * 11., p.x * 3.5));
		c *= .62 + .3 * a + .3 * b + .2 * tone;
		c = mix(c, vec3(.9, .72, .34), .35 * smoothstep(.82, .95, max(a, b)));
	}
	ALBEDO = c;
	ROUGHNESS = 1.;
}
