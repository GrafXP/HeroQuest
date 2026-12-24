// Walls and floors of the deep under the land. Everything is drawn in world space, so pieces line up across rooms.
// COLOR.rgb is the tint, COLOR.a the skin (see Mason.Skin, in tenths), UV the floor height and the height of the room.
shader_type spatial;
render_mode specular_schlick_ggx;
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
	float seam = min(d.x, d.y) + .012 * (brush(p * 5.3) - .5), aa = max(.003, fwidth(p.x) + fwidth(p.y));
	return vec3(1. - smoothstep(.016, .02 + aa, seam), 1. - smoothstep(.045, .06 + aa, seam), hash(floor(q)));
}

vec3 stonework(vec2 p, vec3 tint, vec2 size) {
	vec3 b = courses(p, size, .5);
	vec3 c = tint * (.70 + .3 * b.z + .16 * brush(p * 1.1) + .08 * brush(p * vec2(9., 17.)));
	return c * (1. + .22 * b.y - .66 * b.x);
}

float line(float at, float where, float wide, float aa) { return 1. - smoothstep(wide, wide + aa, abs(at - where)); }

// West of the hollow it is wet and green, east of it dry and burnt. x: water, y: heat.
vec2 weather(vec3 w) {
	float upper = smoothstep(-12., -9., w.y);
	return vec2(upper * smoothstep(-17., -23., w.x), upper * smoothstep(17., 23., w.x));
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
	float shine = 0.;
	const vec3 BRONZE = vec3(.40, .22, .075), SLIME = vec3(.05, .10, .085), SOOT = vec3(.05, .032, .034), PALE = vec3(.42, .40, .52);
	vec3 five[5] = vec3[5](vec3(.035, .45, .38), vec3(.27, .52, .06), vec3(.80, .29, .04), vec3(.62, .065, .042), vec3(.25, .17, .80));

	if (skin <= 1) {
		vec3 rock = stonework(p, tint, vec2(1.7, .84));
		if (skin == 0) {
			// Large dressed blocks, a dark foot as high as a knee, and at the height of a hand five thin lines, one from every warden.
			vec3 b = courses(p, vec2(2.2, 1.1), .5);
			c = tint * (.62 + .22 * b.z + .22 * tone + .08 * chips) * (1. + .26 * b.y - .7 * b.x);
			// Panels: here and there a block carries a shallow oval, like a shut eye.
			vec2 q = p / vec2(2.2, 1.1);
			float row = floor(q.y);
			q.x += .5 * mod(row, 2.) + .31 * hash(vec2(row, 5.));
			if (hash(floor(q) + 3.) > .8 && h > 3.) {
				vec2 e = (fract(q) - .5) * vec2(2.2, 1.1);
				float lid = abs(e.y + .1 * (1. - e.x * e.x * 2.6)), in_ = step(abs(e.x), .62);
				c *= 1. - .5 * in_ * (1. - smoothstep(.014, .02 + aa, lid));
				c *= 1. + .35 * in_ * (1. - smoothstep(.014, .02 + aa, abs(lid - .035)));
			}
			c = mix(tint * vec3(.26, .24, .34), c, smoothstep(.55, .6 + aa, h));
			c = mix(c, BRONZE * (.7 + .5 * chips), line(h, .6, .035, aa));
			for (int i = 0; i < 5; i++) {
				float worn = smoothstep(.34, .56, brush(vec2(p.x * .55 + float(i) * 7., 3.)) + .2 * chips);
				c = mix(c, five[i] * (.5 + .3 * tone), .8 * worn * line(h, 1.66 + .1 * float(i), .017, aa));
			}
		} else c = rock;
		// Water that has run down for a very long time, and a crust where it dries.
		float run = smoothstep(.58, .86, brush(vec2(p.x * 1.3, p.y * .09 + 2.)));
		float wet = run * (.55 + .45 * air.x) * step(-.02, h) * (1. - .8 * air.y);
		c *= 1. - .42 * wet;
		c = mix(c, PALE * (.7 + .4 * chips), .16 * smoothstep(.0, .3, run) * (1. - smoothstep(.3, .9, run)) * smoothstep(.4, .9, stain));
		c = mix(c, SLIME * (.7 + .6 * chips), .8 * air.x * smoothstep(.45, .8, brush(p * .7 + 4.) + .5 * (1. - smoothstep(0., 1.6, h))));
		c = mix(c, SOOT * (1. + chips), .6 * air.y * smoothstep(.45, .85, brush(vec2(p.x * .5, p.y * .13 + 4.)) + .25 * h / max(1., tall)));
		shine = .55 * wet;
		c *= .6 + .4 * smoothstep(-.1, 1.4, h);
		c *= .55 + .45 * smoothstep(0., 3.4, tall - h);
	} else if (skin == 2) {
		// Large flags, worn in the middle, with puddles that never dry in the low ones.
		vec3 b = courses(p, vec2(1.7, 1.7), .5);
		c *= .62 + .34 * b.z + .16 * tone + .07 * chips;
		c *= 1. + .18 * b.y - .66 * b.x;
		float pool = smoothstep(.60, .68, brush(p * .33 + 11.) + .12 * tone) * (1. - .85 * air.y);
		c = mix(c, c * vec3(.42, .44, .56), pool);
		shine = pool;
		c = mix(c, SLIME, .5 * air.x * smoothstep(.5, .8, brush(p * .9 + 2.)));
		c = mix(c, SOOT * 1.6, .5 * air.y * smoothstep(.45, .8, brush(p * .7 + 2.)));
	} else if (skin == 3 || skin == 4) {
		vec2 q = skin == 3 ? p : p.yx;
		float row = floor(q.y / .34), end = fract((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4) * 3.4;
		float gap = min(min(fract(q.y / .34), 1. - fract(q.y / .34)) * .34, min(end, 3.4 - end));
		float grain = brush(vec2(q.x * 1.2, q.y * 30.)) * .6 + .4 * brush(vec2(q.x * 3., q.y * 70.));
		c *= .62 + .26 * hash(vec2(row, floor((q.x + 3.7 * hash(vec2(row, 1.))) / 3.4))) + .22 * grain;
		c *= 1. - .7 * (1. - smoothstep(.008, .014 + aa, gap));
	} else if (skin == 5) {
		// Living rock overhead, dark, with veins of the five colours that run together.
		float vein = abs(brush(p * .23 + 3.) - .5) * 2.;
		float ridge = brush(p * vec2(1.4, .9)) * .6 + .4 * brush(p * 4.7 + 5.);
		c = vec3(.036, .032, .066) * (.55 + .9 * ridge);
		c = mix(c, five[int(floor(hash(floor(p / 9.)) * 4.99))] * .16, smoothstep(.09, .02, vein) * smoothstep(.35, .7, chips));
	} else if (skin == 6) {
		// Living rock with pale ledges: the one wall that can be climbed.
		vec2 q = vec2(world.x + world.z, world.y);
		float vein = brush(q * vec2(3.1, 5.)) + .36 * brush(q * 14.);
		float strata = q.y * 1.35 + .22 * sin(q.x * 1.4) + .5 * tone + .05 * vein, shelf = fract(strata);
		c *= vec3(.86, .84, 1.) * (.6 + .32 * hash(vec2(floor(strata), 3.)) + .22 * tone + .12 * chips);
		c *= .66 + .4 * smoothstep(.0, .14, shelf);
	} else {
		// Earth that nothing has grown in: crumbs, and the marks of a rake.
		float rake = .5 + .5 * sin(p.y * 17. + 1.4 * brush(p * .7) * 6.);
		c = tint * (.55 + .3 * tone + .2 * brush(p * vec2(26., 24.)) + .12 * rake);
		c = mix(c, c * .6, smoothstep(.55, .8, brush(p * .45 + 8.)));
	}
	ALBEDO = c;
	ROUGHNESS = mix(1., .16, shine);
	SPECULAR = mix(.0, .5, shine);
}
