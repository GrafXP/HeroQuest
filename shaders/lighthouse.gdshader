// Walls and floors of the Lighthouse below the sea. Everything is drawn in world space, so pieces line up across rooms.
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
	const vec3 GOLD = vec3(.62, .4, .13), DEEP = vec3(.028, .1, .17), SEA = vec3(.06, .28, .33), INK = vec3(.02, .045, .07), SALT = vec3(.8, .82, .78);

	if (skin <= 1) {
		// 0: glazed tiles up to the shoulder, salt-white plaster above them. 1: stone all the way up.
		vec3 rock = stonework(p, tint, vec2(1.35, .64));
		if (skin == 0) {
			float dado = 1.62;
			vec3 lime = tint * (.84 + .13 * tone + .07 * chips) * (.84 + .16 * smoothstep(.2, .65, stain));
			// Tiles, two hands wide. Every one a little different, some of them blind or gone.
			vec2 g = p / .36, id = floor(g), q = fract(g) - .5;
			float joint = max(abs(q.x), abs(q.y)), one = hash(id + 3.);
			vec3 tile = mix(DEEP, SEA, .25 + .6 * one) * (.8 + .4 * brush(p * 7.));
			// A quarter wave on each, turned at random.
			float turned = floor(hash(id) * 4.);
			vec2 w = turned < 1. ? q : turned < 2. ? vec2(-q.y, q.x) : turned < 3. ? -q : vec2(q.y, -q.x);
			float arc = abs(length(w + .5) - .5);
			// Far away the pattern would only flicker: it fades into the mean of its colours.
			float near = 1. - smoothstep(.035, .13, aa);
			tile = mix(mix(DEEP, SEA, .6) * .95, tile, .35 + .65 * near);
			tile = mix(tile, SALT * .7, (1. - smoothstep(.035, .05 + aa * 2., arc)) * step(.35, one) * .6 * near);
			tile *= 1. - .6 * smoothstep(.455, .47 + aa, joint) * near;
			tile = mix(tile, rock * .6, step(.955, hash(id + 11.)) * near);
			// Nobody has ever tiled a pit.
			tile = mix(rock * vec3(.42, .52, .56), tile, smoothstep(-.02, .0, h));
			c = mix(tile, lime, smoothstep(dado, dado + aa, h));
			// A gilt line, and waves that run around the house at the height of the eyes.
			float band = smoothstep(dado, dado + aa, h) * (1. - smoothstep(dado + .44, dado + .44 + aa, h));
			float x = p.x / .9, y = (h - dado) / .44, crest = .42 + .22 * sin(x * 6.2832) + .07 * sin(x * 12.566 + 1.);
			vec3 sea = mix(DEEP * .8, SEA, smoothstep(crest, crest + .06, y));
			sea = mix(sea, SALT * .8, line(y, crest, .05, aa * 2.));
			sea = mix(sea, SALT * .55, line(y, crest - .22, .025, aa * 2.) * .6);
			c = mix(c, sea * (.85 + .3 * chips), band);
			c = mix(c, GOLD, max(line(h, dado + .015, .022, aa), line(h, dado + .43, .022, aa)));
			if (tall > 6.) c = mix(c, DEEP * 1.6, line(h, tall - 1.1, .08, aa) * .8);
			// Salt has crept out of the plaster.
			float crust = brush(p * vec2(.55, .4) + 5.) * .75 + .3 * brush(p * 3.1);
			c = mix(c, SALT * (.8 + .25 * chips), .75 * smoothstep(.74, .82, crust + .05 * chips) * smoothstep(dado, dado + 1., h));
		} else {
			c = rock;
		}
		// Contact shade at both ends, soot under the ceiling, damp at the foot.
		c *= .6 + .4 * smoothstep(-.1, 1.3, h);
		c *= .62 + .38 * smoothstep(0., 2.6, tall - h);
		c = mix(c, vec3(.03, .11, .1) * (.6 + tone), .7 * step(0., h) * smoothstep(.9, 1.08, brush(vec2(p.x * 1.2, h)) + .28 * chips - h * .6));
	} else if (skin == 2) {
		// Flagstones with worn middles.
		vec3 b = courses(p, vec2(1.3, 1.05), .5);
		c *= .66 + .32 * b.z + .14 * tone + .07 * chips;
		c *= 1. + .16 * b.y - .62 * b.x;
		// Salt in the joints, and dark wet places.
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
