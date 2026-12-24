// Walls and floors of the Drowned Mill. Everything is drawn in world space, so pieces line up across rooms.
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
	const vec3 GOLD = vec3(.62, .38, .11), TAR = vec3(.045, .032, .026), AMBER = vec3(.5, .22, .05), SLIME = vec3(.05, .1, .045), INK = vec3(.02, .025, .025), SALT = vec3(.5, .5, .42);

	if (skin <= 1) {
		// 0: tarred boards up to the shoulder, limewash with the marks of old floods above them. 1: river stone all the way up.
		vec3 rock = stonework(p, tint, vec2(1.15, .56));
		if (skin == 0) {
			float dado = 1.7;
			vec3 lime = tint * (.8 + .14 * tone + .07 * chips) * (.8 + .2 * smoothstep(.2, .65, stain));
			// Upright boards, each with a tone of its own.
			float at = p.x / .31, id = floor(at), gap = min(fract(at), 1. - fract(at)) * .31;
			float grain = brush(vec2(p.x * 30., p.y * 1.4)) * .6 + .4 * brush(vec2(p.x * 80., p.y * 3.));
			vec3 board = mix(TAR, vec3(.16, .095, .055), .35 + .5 * hash(vec2(id, 2.))) * (.7 + .5 * grain);
			board *= 1. - .75 * (1. - smoothstep(.008, .016 + aa, gap));
			board = mix(board, INK, 1. - smoothstep(.014, .018 + aa, length(vec2(gap - .1, mod(h, .78) - .39))));
			board = mix(rock * vec3(.55, .55, .5), board, smoothstep(-.02, .0, h));
			c = mix(board, lime, smoothstep(dado, dado + aa, h));
			// A rope runs around the house at the height of the eyes, between two bands of amber.
			float band = smoothstep(dado, dado + aa, h) * (1. - smoothstep(dado + .4, dado + .4 + aa, h));
			float x = p.x / .26, y = (h - dado) / .4 - .5;
			float lay = abs(fract(x + y * 1.5) - .5) * 2.;
			vec3 rope = mix(vec3(.32, .22, .1), vec3(.55, .42, .22), smoothstep(.15, .5, lay)) * (.8 + .4 * chips);
			vec3 trim = mix(AMBER * (.8 + .4 * chips), rope, 1. - smoothstep(.24, .26 + aa * 2., abs(y)));
			c = mix(c, trim, band);
			c = mix(c, GOLD, max(line(h, dado + .01, .018, aa), line(h, dado + .39, .018, aa)));
			if (tall > 6.) c = mix(c, TAR * 2.2, line(h, tall - 1.1, .1, aa) * .85);
			// Every flood has left a line. The older ones are paler.
			for (float k = 0.; k < 4.; k++) {
				float mark = 2.7 + k * 1.15 + .22 * (brush(vec2(p.x * .35, k * 7.)) - .5) + .05 * brush(vec2(p.x * 3., k));
				float below = smoothstep(mark - .5, mark, h) * (1. - smoothstep(mark, mark + .02 + aa, h));
				c = mix(c, c * vec3(.62, .52, .36), below * (.5 - .09 * k) * step(dado + .4, h));
			}
			float moss = brush(p * vec2(.5, .42) + 5.) * .75 + .3 * brush(p * 3.1);
			c = mix(c, SLIME * (.8 + .5 * chips), .55 * smoothstep(.72, .82, moss + .05 * chips) * (1. - smoothstep(2., 4.4, h)) * smoothstep(-.02, 0., h));
		} else {
			c = rock;
		}
		// Contact shade at both ends, soot under the ceiling, damp at the foot.
		c *= .6 + .4 * smoothstep(-.1, 1.3, h);
		c *= .62 + .38 * smoothstep(0., 2.6, tall - h);
		c = mix(c, vec3(.05, .09, .035) * (.6 + tone), .7 * step(0., h) * smoothstep(.9, 1.08, brush(vec2(p.x * 1.2, h)) + .28 * chips - h * .6));
	} else if (skin == 2) {
		// Flagstones with worn middles.
		vec3 b = courses(p, vec2(1.3, 1.05), .5);
		c *= .66 + .32 * b.z + .14 * tone + .07 * chips;
		c *= 1. + .16 * b.y - .62 * b.x;
		// Silt in the joints, and dark wet places.
		c = mix(c, SALT * .55, .5 * b.x * smoothstep(.45, .7, brush(p * .7 + 2.)));
		c *= 1. - .3 * smoothstep(.62, .74, brush(p * .45));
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
		// Cork: dark grains and crumbs in warm brown.
		float a = brush(p * 21.), b = brush(p * vec2(34., 29.) + 5.);
		c *= .6 + .35 * a + .25 * b + .15 * tone;
		c = mix(c, INK, .55 * smoothstep(.74, .85, b));
	}
	ALBEDO = c;
	ROUGHNESS = 1.;
}
