// Walls and floors of the Overgrown Crypt. Everything is drawn in world space, so pieces line up across rooms.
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

float ridge(vec2 q) {
	const float D = .08;
	float f = brush(q);
	vec2 g = vec2(brush(q + vec2(D, 0.)) - f, brush(q + vec2(0., D)) - f) / D;
	return abs(f - .5) / (length(g) + .22);
}

// Flat brown branches, painted by hand: thin where the ridges of two soft noises are.
float branches(vec2 p, float wide) {
	vec2 q = p + .5 * vec2(brush(p * 1.3 + 3.), brush(p * 1.3 + 9.));
	float aa = fwidth(p.x) + fwidth(p.y);
	// Metres to the ridge, so that a branch keeps its thickness where the noise is flat.
	float a = ridge(q * .5) / .5, b = ridge(q * 1.15 + 7.) / 1.15;
	return max(1. - smoothstep(.055 * wide, .07 * wide + aa, a), .85 * (1. - smoothstep(.026 * wide, .036 * wide + aa, b)) * smoothstep(.9, .3, a));
}

void fragment() {
	vec3 n = normalize(face), m = abs(n);
	int skin = int(COLOR.a * 10. + .5);
	vec3 tint = COLOR.rgb;
	vec2 p = m.y > .65 ? world.xz : (m.x > m.z ? world.zy : world.xy);
	float h = world.y - UV.x, tall = UV.y;
	float aa = fwidth(p.x) + fwidth(p.y) + .002;
	float tone = brush(p * .8), chips = brush(p * vec2(10., 16.)), stain = brush(p * vec2(.6, .2) + 7.);
	vec3 c = tint;
	const vec3 GOLD = vec3(.62, .38, .11), RED = vec3(.36, .055, .035), LEAF = vec3(.13, .2, .055), MOSS = vec3(.11, .17, .045), INK = vec3(.02, .022, .02), BARK = vec3(.13, .075, .045);

	if (skin <= 1) {
		// 0: big pale stones below, whitewash above, and a painted band between them. 1: rough stone all the way up.
		vec3 rock = stonework(p, tint, vec2(1.15, .56));
		if (skin == 0) {
			float dado = 1.62;
			vec3 lime = tint * (.84 + .12 * tone + .06 * chips) * (.84 + .16 * smoothstep(.2, .65, stain));
			vec3 b = courses(p, vec2(1.7, .81), .5);
			vec3 stone = vec3(.3, .27, .19) * (.74 + .3 * b.z + .16 * brush(p * 1.3) + .08 * chips) * (1. + .2 * b.y - .62 * b.x);
			c = mix(stone, lime, smoothstep(dado, dado + aa, h));
			c = mix(rock * vec3(.6, .6, .5), c, smoothstep(-.02, .0, h));
			// The band: red, with a row of leaves between two lines of gold. Every fifth one is another leaf.
			float band = smoothstep(dado, dado + aa, h) * (1. - smoothstep(dado + .44, dado + .44 + aa, h));
			float at = p.x / .42, id = floor(at);
			vec2 q = vec2(fract(at) - .5, (h - dado) / .44 - .5);
			q.x = abs(q.x + q.y * .5 * (mod(id, 2.) * 2. - 1.));
			float kind = mod(id, 5.), lobes = kind < 1. ? .06 * sin(q.y * 34.) : kind < 2. ? .05 * sign(sin(q.y * 26.)) : 0.;
			float leaf = 1. - smoothstep(.0, .03 + aa * 2., q.x - (.2 + lobes) * sqrt(max(0., 1. - pow(q.y / .36, 2.))));
			vec3 trim = mix(RED * (.8 + .4 * chips), vec3(.6, .53, .36) * (.8 + .3 * chips), leaf * step(abs(q.y), .36));
			c = mix(c, trim, band);
			c = mix(c, GOLD, max(line(h, dado + .015, .02, aa), line(h, dado + .425, .02, aa)));
			// Brown roots have found their way through the whitewash, from above.
			float reach = smoothstep(.0, .75, (h - dado) / max(1., tall - dado) + .5 * brush(vec2(p.x * .45, 3.)) - .35);
			float r = branches(vec2(p.x, p.y * .6), 1.1) * reach * step(dado + .44, h);
			c = mix(c, BARK * (.7 + .5 * chips), .85 * r);
			if (tall > 6.) c = mix(c, RED * .9, line(h, tall - .9, .09, aa) * .8);
		} else {
			c = rock;
		}
		// Moss climbs up from the floor, and more of it where it is damp.
		float damp = brush(p * vec2(.5, .42) + 5.) * .75 + .3 * brush(p * 3.1);
		c = mix(c, MOSS * (.7 + .6 * chips), .75 * smoothstep(.7, .8, damp + .05 * chips) * (1. - smoothstep(1.2, 4., h)) * smoothstep(-.02, 0., h));
		c *= .62 + .38 * smoothstep(-.1, 1.2, h);
		c *= .66 + .34 * smoothstep(0., 2.4, tall - h);
		c = mix(c, MOSS * (.5 + tone), .8 * step(0., h) * smoothstep(.86, 1.02, brush(vec2(p.x * 1.2, h)) + .28 * chips - h * .7));
	} else if (skin == 2) {
		// Flagstones with worn middles, and moss in the joints.
		vec3 b = courses(p, vec2(1.3, 1.05), .5);
		c *= .68 + .32 * b.z + .14 * tone + .07 * chips;
		c *= 1. + .16 * b.y - .62 * b.x;
		float green = smoothstep(.42, .66, brush(p * .6 + 2.));
		c = mix(c, MOSS * (.8 + .6 * chips), max(.9 * b.x * green, .55 * smoothstep(.72, .86, brush(p * .5 + 11.) + .1 * chips)));
	} else if (skin == 3 || skin == 4) {
		// Planks along x or along z.
		vec2 q = skin == 3 ? p : p.yx;
		float row = floor(q.y / .34), end = fract((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4) * 3.4;
		float gap = min(min(fract(q.y / .34), 1. - fract(q.y / .34)) * .34, min(end, 3.4 - end));
		float grain = brush(vec2(q.x * 1.2, q.y * 30.)) * .6 + .4 * brush(vec2(q.x * 3., q.y * 70.));
		c *= .7 + .26 * hash(vec2(row, floor((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4))) + .22 * grain;
		c *= 1. - .7 * (1. - smoothstep(.008, .014 + aa, gap));
	} else if (skin == 5) {
		// The ceiling is white, and the roots spread over it like the crown of a tree against the sky.
		vec3 white = vec3(.62, .58, .46) * (.82 + .14 * tone + .06 * chips);
		float r = branches(p, 1.5);
		c = mix(white, BARK * (.75 + .5 * chips), .92 * r);
		float leaves = smoothstep(.72, .76, brush(p * 5.3 + 4.)) * smoothstep(.5, .62, brush(p * .9 + 31.));
		c = mix(c, LEAF * (.8 + .7 * brush(p * 9.)), .8 * leaves);
	} else if (skin == 6) {
		// Living rock with pale ledges: the one wall that can be climbed.
		vec2 q = vec2(world.x + world.z, world.y);
		float vein = brush(q * vec2(3.1, 5.)) + .36 * brush(q * 14.);
		float strata = q.y * 1.35 + .22 * sin(q.x * 1.4) + .5 * tone + .05 * vein, shelf = fract(strata);
		c *= .6 + .32 * hash(vec2(floor(strata), 3.)) + .22 * tone + .12 * chips;
		c *= .66 + .4 * smoothstep(.0, .14, shelf);
	} else {
		// Moss: soft heaps, darker between them, with small pale tips.
		float a = brush(p * 3.4), b = brush(p * vec2(17., 19.) + 5.), d = brush(p * .7 + 13.);
		c *= .55 + .4 * a + .22 * b + .2 * d;
		c = mix(c, c * vec3(1.5, 1.45, .9), smoothstep(.76, .9, b) * smoothstep(.4, .7, a));
		c = mix(c, BARK * .8, .6 * smoothstep(.66, .8, brush(p * 1.6 + 21.)) * smoothstep(.5, .7, b));
	}
	ALBEDO = c;
	ROUGHNESS = 1.;
}
