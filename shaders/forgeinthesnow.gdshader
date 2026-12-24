// Walls and floors of the Forge in the Snow. Everything is drawn in world space, so pieces line up across rooms.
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

// Hoar frost on the cold side of the house, soot on the hot one. x: frost, y: soot.
vec2 weather(vec3 w) {
	float above = smoothstep(-2.5, .5, w.y), under = 1. - above;
	float cold = above * smoothstep(-9., -15., w.z) * smoothstep(-6., 1., w.x);
	float hot = above * smoothstep(9., 15., w.z) * smoothstep(-6., 1., w.x) + .55 * under;
	return clamp(vec2(cold, hot), 0., 1.);
}

void fragment() {
	vec3 n = normalize(face), m = abs(n);
	int skin = int(COLOR.a * 10. + .5);
	vec3 tint = COLOR.rgb;
	vec2 p = m.y > .65 ? world.xz : (m.x > m.z ? world.zy : world.xy);
	float h = world.y - UV.x, tall = UV.y;
	float aa = fwidth(p.x) + fwidth(p.y) + .002;
	float tone = brush(p * .8), chips = brush(p * vec2(10., 16.)), stain = brush(p * vec2(.6, .2) + 7.);
	vec2 air = weather(world);
	vec3 c = tint;
	const vec3 COPPER = vec3(.52, .21, .075), SOOT = vec3(.022, .018, .022), FROST = vec3(.66, .78, .9), GLOW = vec3(.9, .28, .05);

	if (skin <= 1) {
		vec3 rock = stonework(p, tint, vec2(1.3, .62));
		if (skin == 0) {
			// Basalt as high as a man, then whitewash that has seen a lot of smoke, and a copper band between them.
			float dado = 1.9;
			vec3 b = courses(p, vec2(.92, .95), .5);
			vec3 basalt = vec3(.105, .098, .125) * (.72 + .36 * b.z + .18 * brush(p * 1.3) + .1 * chips) * (1. + .5 * b.y - .6 * b.x);
			vec3 lime = tint * (.70 + .14 * tone + .06 * chips) * (.8 + .2 * smoothstep(.2, .65, stain));
			// Smoke has crept up behind the pipes.
			float smoke = smoothstep(.35, .95, brush(vec2(p.x * .5, p.y * .13 + 4.)) + .3 * (h - dado) / max(1., tall - dado) + .25 * air.y);
			lime = mix(lime, lime * vec3(.38, .34, .36), smoke * (.55 + .4 * air.y));
			c = mix(basalt, lime, smoothstep(dado, dado + aa, h));
			c = mix(rock * vec3(.42, .4, .48), c, smoothstep(-.02, .0, h));
			// The band: copper, and on it a row of points that look down.
			float band = smoothstep(dado, dado + aa, h) * (1. - smoothstep(dado + .4, dado + .4 + aa, h));
			float at = p.x / .5;
			vec2 q = vec2(abs(fract(at) - .5), (h - dado) / .4);
			float point = step(q.x, .24 * smoothstep(.08, .5, q.y)) * step(q.y, .5) + step(q.x, .05) * step(.5, q.y) * step(q.y, .86);
			vec3 trim = mix(COPPER * (.7 + .4 * chips), vec3(.10, .08, .13), point);
			c = mix(c, trim, band);
			c = mix(c, COPPER * .5, max(line(h, dado + .01, .02, aa), line(h, dado + .39, .02, aa)));
			for (float r = 0.; r < 1.5; r += 1.) c *= 1. - .5 * step(0., h - dado) * line(fract(p.x / 2.5 + .5 * r), .5, .0, .0);
		} else c = rock * mix(vec3(1.), vec3(.6, .55, .58), .6 * air.y);
		// Frost grows from the floor and the corners, in needles.
		float needles = brush(vec2(p.x * 7., p.y * 1.6)) * .6 + brush(p * vec2(23., 6.)) * .4;
		float reach = air.x * (1.15 - .12 * h) + .25 * air.x * brush(p * .6 + 3.);
		c = mix(c, FROST * (.7 + .3 * chips), .85 * smoothstep(.55, .8, needles * .5 + reach * .7) * step(-.02, h));
		c *= .6 + .4 * smoothstep(-.1, 1.4, h);
		c *= .62 + .38 * smoothstep(0., 2.6, tall - h);
	} else if (skin == 2) {
		// Flagstones; near the ovens cinders lie in their joints.
		vec3 b = courses(p, vec2(1.45, 1.1), .5);
		c *= .66 + .34 * b.z + .14 * tone + .07 * chips;
		c *= 1. + .16 * b.y - .64 * b.x;
		c = mix(c, SOOT * 2., .5 * air.y * smoothstep(.45, .8, brush(p * .7 + 2.)));
		c = mix(c, FROST * (.72 + .28 * chips), .8 * air.x * smoothstep(.42, .72, brush(p * .42 + 9.) + .22 * brush(p * 4.) - .12));
	} else if (skin == 3 || skin == 4) {
		vec2 q = skin == 3 ? p : p.yx;
		float row = floor(q.y / .34), end = fract((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4) * 3.4;
		float gap = min(min(fract(q.y / .34), 1. - fract(q.y / .34)) * .34, min(end, 3.4 - end));
		float grain = brush(vec2(q.x * 1.2, q.y * 30.)) * .6 + .4 * brush(vec2(q.x * 3., q.y * 70.));
		c *= .62 + .26 * hash(vec2(row, floor((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4))) + .22 * grain;
		c *= 1. - .7 * (1. - smoothstep(.008, .014 + aa, gap));
	} else if (skin == 5) {
		// A vault black with smoke, and the arches of brick that still show through it.
		vec3 b = courses(p, vec2(.62, .24), .5);
		vec3 brick = vec3(.2, .085, .06) * (.6 + .5 * b.z + .2 * chips) * (1. - .6 * b.x);
		float black = smoothstep(.2, .7, brush(p * .34 + 5.) + .2 * chips);
		c = mix(brick, SOOT * (1. + tone), .5 + .45 * black);
		c = mix(c, FROST * .5, .6 * air.x * smoothstep(.4, .75, brush(p * .5 + 2.)));
	} else if (skin == 6) {
		// Living rock with pale ledges: the one wall that can be climbed.
		vec2 q = vec2(world.x + world.z, world.y);
		float vein = brush(q * vec2(3.1, 5.)) + .36 * brush(q * 14.);
		float strata = q.y * 1.35 + .22 * sin(q.x * 1.4) + .5 * tone + .05 * vein, shelf = fract(strata);
		c *= .6 + .32 * hash(vec2(floor(strata), 3.)) + .22 * tone + .12 * chips;
		c *= .66 + .4 * smoothstep(.0, .14, shelf);
	} else {
		// Snow that has blown in: soft, with blue hollows.
		float a = brush(p * .55), b = brush(p * 2.1 + 5.), d = brush(p * vec2(26., 24.));
		c = mix(vec3(.42, .56, .78), vec3(.84, .9, .98), smoothstep(.2, .75, a * .6 + b * .4));
		c *= .84 + .16 * d;
	}
	ALBEDO = c;
	ROUGHNESS = 1.;
}
