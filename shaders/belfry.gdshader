// Masonry of the Hourless Belfry: pale ashlar, a blind arcade above door height and a checkered
// floor. World space like vault.gdshader. The inlays glow in the colour of the ruling hour.
shader_type spatial;
render_mode specular_disabled;
global uniform float vault_wake;
global uniform vec4 hour_tint : source_color;
uniform vec4 base_color : source_color = vec4(.62, .57, .48, 1.);
uniform int surface = 0; // 0 wall, 1 floor, 2 ceiling, 3 climbable rock
instance uniform float level = 0.0;  // floor height of the room
instance uniform float tall = 7.0;   // room height
varying vec3 world;
varying vec3 face;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	face = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}
float hash(vec2 p) {
	vec3 a = fract(p.xyx * vec3(.113, .121, .097));
	a += dot(a, a.yzx + 19.19);
	return fract((a.x + a.y) * a.z);
}
float brush(vec2 p) {
	vec2 a = floor(p), u = smoothstep(vec2(0.), vec2(1.), fract(p));
	return mix(mix(hash(a), hash(a + vec2(1, 0)), u.x), mix(hash(a + vec2(0, 1)), hash(a + 1.), u.x), u.y);
}
// Masonry courses: x = joint shadow, y = bevel, z = per-block tone
vec3 blocks(vec2 p, vec2 size, float shift) {
	vec2 q = p / size;
	q.x += shift * mod(floor(q.y), 2.);
	vec2 d = (.5 - abs(fract(q) - .5)) * size;
	float seam = min(d.x, d.y), aa = max(.003, fwidth(p.x) + fwidth(p.y));
	return vec3(1. - smoothstep(.012, .014 + aa, seam), 1. - smoothstep(.05, .06 + aa, seam), hash(floor(q)));
}
float ring(float d, float r, float w, float aa) {
	return 1. - smoothstep(w, w + aa, abs(d - r));
}
void fragment() {
	vec3 n = abs(normalize(face));
	bool flat_top = n.y > .65;
	vec2 p = flat_top ? world.xz : (n.x > n.z ? world.zy : world.xy);
	float tone = brush(p * .8), chips = brush(p * vec2(13., 17.)), stain = brush(p * vec2(.6, .16) + 3.);
	vec3 c = base_color.rgb;
	const vec3 brass = vec3(.60, .39, .13), night = vec3(.07, .06, .12);
	float glow = 0.;
	if (surface == 3) {
		// Rough living rock with pale ledges: the one wall you can climb.
		p = vec2(world.x + world.z, world.y);
		float vein = brush(p * vec2(3.1, 5.)) + .36 * brush(p * 14.);
		float strata = p.y * 1.25 + .22 * sin(p.x * 1.4) + .5 * tone + .05 * vein;
		float shelf = fract(strata);
		c *= .62 + .3 * hash(vec2(floor(strata), 3.)) + .2 * tone + .12 * chips;
		c *= .72 + .28 * smoothstep(.0, .12, shelf);
		c = mix(c, vec3(.24, .2, .13) * (.6 + .8 * vein), smoothstep(.98, 1.16, vein + .25 * tone));
	} else if (flat_top) {
		if (surface == 1) {
			// Checkered flags, laid diagonally, with a brass rosette every six metres.
			vec2 q = vec2(p.x + p.y, p.x - p.y) * .7071;
			vec3 b = blocks(q, vec2(1.5), 0.);
			vec2 cell = floor(q / 1.5);
			float dark = mod(cell.x + cell.y, 2.);
			c *= .72 + .2 * b.z + .14 * tone + .07 * chips;
			c = mix(c, c * vec3(.50, .47, .60), dark * .85);
			c *= 1. + .16 * b.y - .7 * b.x;
			vec2 m = (fract(p / 6. + .5) - .5) * 6.;
			float d = length(m), aa = fwidth(p.x) + fwidth(p.y), a = atan(m.y, m.x);
			float line = max(ring(d, .92, .035, aa), ring(d, .7, .02, aa));
			c = mix(c, night, (1. - smoothstep(.92, .92 + aa, d)) * .75);
			c = mix(c, brass, line);
			float petal = abs(fract(a / TAU * 8.) - .5) * 2.;
			float mark = (1. - smoothstep(.34, .42, petal + .25 * smoothstep(.2, .66, d))) * step(.2, d) * (1. - smoothstep(.58, .6 + aa, d));
			glow = mark * .55;
			c = mix(c, base_color.rgb, mark * .7);
		} else {
			// Coffered vault.
			vec2 q = (fract(p / 3.) - .5) * 3.;
			float edge = 1.5 - max(abs(q.x), abs(q.y)), aa = fwidth(p.x) + fwidth(p.y);
			c *= .55 + .2 * tone + .06 * chips;
			c *= .55 + .45 * (1. - smoothstep(.22, .24 + aa, edge));
			c = mix(c, brass * .7, ring(edge, .3, .025, aa));
		}
	} else {
		float h = world.y - level;
		vec3 b = blocks(vec2(p.x, h), h < 1. && h > 0. ? vec2(2., 1.) : vec2(1.2, .6), .5);
		c *= .72 + .2 * b.z + .16 * tone + .07 * chips;
		c *= 1. + .2 * b.y - .66 * b.x;
		c *= .8 + .2 * smoothstep(.2, .7, stain);
		float aa = fwidth(h) + .002;
		// Dark plinth under a brass line.
		c = mix(c, c * vec3(.52, .50, .64), (1. - smoothstep(1., 1. + aa, h)) * step(-.01, h));
		c = mix(c, brass, smoothstep(1., 1. + aa, h) * (1. - smoothstep(1.07, 1.07 + aa, h)));
		// A blind arcade of narrow pointed windows above door height. Tall rooms repeat it at every gallery.
		float f = h - 5.1 - (tall > 16. ? 9. * floor(max(0., h - 4.8) / 9.) : 0.);
		if (tall > 6.4 && f > -.1 && f < 2.1 && h < tall - .6) {
			float x = (fract(p.x / 1.2) - .5) * 1.2, wide = fwidth(p.x) + .004;
			float top = 1.05 + .62 * (1. - pow(abs(x) / .36, 1.6));   // pointed head
			float inside = (1. - smoothstep(.34, .34 + wide, abs(x))) * smoothstep(.1, .1 + aa, f) * (1. - smoothstep(top, top + aa * 2., f));
			float frame = (1. - smoothstep(.42, .42 + wide, abs(x))) * smoothstep(.0, aa, f) * (1. - smoothstep(top + .1, top + .1 + aa * 2., f)) - inside;
			c = mix(c, base_color.rgb * 1.12 * (.85 + .15 * tone), clamp(frame, 0., 1.));
			c = mix(c, night * (.7 + .5 * tone), inside);
			float lancet = (1. - smoothstep(.05, .05 + wide, abs(x))) * smoothstep(.3, .34, f) * (1. - smoothstep(1.15, 1.2, f));
			lancet += 1. - smoothstep(.08, .08 + wide, length(vec2(x, f - 1.36)));
			glow = inside * clamp(lancet, 0., 1.);
		}
		c = mix(c, brass, step(6.4, tall) * smoothstep(-.16, -.16 + aa, f) * (1. - smoothstep(-.09, -.09 + aa, f)));
		// Contact shade at both ends of the wall, soot at the foot.
		c *= .56 + .44 * (h < 0. ? 1. : smoothstep(0., 1.6, h));
		c *= .5 + .5 * smoothstep(0., 2.4, tall - h);
	}
	// Below the room's floor lies a pit: let it swallow the light.
	c *= mix(.07, 1., smoothstep(-11., -.6, world.y - level));
	ALBEDO = c;
	EMISSION = hour_tint.rgb * glow * (.25 + 1.1 * vault_wake);
	ROUGHNESS = 1.;
}
