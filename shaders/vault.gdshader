// Masonry of the Breathless Vault. Everything is drawn in world space, so blocks line up
// across neighbouring boxes. vault_wake (0..1) lights the carved wind lines as the vault revives.
shader_type spatial;
render_mode specular_disabled;
global uniform float vault_wake;
uniform vec4 base_color : source_color = vec4(.55, .6, .6, 1.);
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
	return vec3(1. - smoothstep(.014, .016 + aa, seam), 1. - smoothstep(.04, .05 + aa, seam), hash(floor(q)));
}
void fragment() {
	vec3 n = abs(normalize(face));
	bool flat_top = n.y > .65;
	vec2 p = flat_top ? world.xz : (n.x > n.z ? world.zy : world.xy);
	float tone = brush(p * .9), chips = brush(p * vec2(11., 19.)), stain = brush(p * vec2(.55, .18) + 7.);
	vec3 c = base_color.rgb;
	float glow = 0.;
	if (surface == 3) {
		// Rough living rock with pale ledges: the one wall you can climb.
		p = vec2(world.x + world.z, world.y);
		float vein = brush(p * vec2(3.1, 5.)) + .36 * brush(p * 14.);
		float strata = p.y * 1.25 + .22 * sin(p.x * 1.4) + .5 * tone + .05 * vein;
		float shelf = fract(strata);
		c *= .62 + .3 * hash(vec2(floor(strata), 3.)) + .2 * tone + .12 * chips;
		c *= .72 + .28 * smoothstep(.0, .12, shelf);
		c = mix(c, vec3(.13, .27, .08) * (.6 + .8 * vein), smoothstep(.98, 1.16, vein + .25 * tone));
	} else if (flat_top) {
		vec3 b = blocks(p, surface == 1 ? vec2(2.) : vec2(3., 1.5), surface == 1 ? 0. : .5);
		c *= .74 + .2 * b.z + .15 * tone + .07 * chips;
		c *= 1. + .2 * b.y - .72 * b.x;
		if (surface == 1) {
			// A small gilt diamond where every other flagstone corner meets.
			vec2 q = abs(fract(p / 4. + .5) - .5) * 4.;
			float gem = q.x + q.y, aa = fwidth(p.x) + fwidth(p.y);
			c = mix(c, vec3(.55, .36, .13), 1. - smoothstep(.2, .2 + aa, gem));
			c = mix(c, vec3(.05, .16, .16), 1. - smoothstep(.13, .13 + aa, gem));
			c = mix(c, vec3(.08, .17, .07) * (.7 + tone), .55 * smoothstep(.72, .9, brush(p * .5) + .2 * chips));
		} else {
			c *= .7;
		}
	} else {
		float h = world.y - level;
		vec3 b = blocks(vec2(p.x, h), h < .8 && h > 0. ? vec2(2.4, .8) : vec2(1.6, .8), .5);
		c *= .7 + .22 * b.z + .17 * tone + .08 * chips;
		c *= 1. + .24 * b.y - .74 * b.x;
		c *= .82 + .18 * smoothstep(.2, .7, stain);
		float aa = fwidth(h);
		// Dark plinth under a gilt line.
		c = mix(c, c * vec3(.5, .62, .7), (1. - smoothstep(.8, .8 + aa, h)) * step(-.01, h));
		c = mix(c, vec3(.62, .4, .14), smoothstep(.8, .8 + aa, h) * (1. - smoothstep(.87, .87 + aa, h)));
		// Frieze above door height: a running wind scroll that wakes with the vault.
		// Tall rooms repeat it at gallery height.
		float f = h - 4.72 - (tall > 16. && h > 9. ? 9. : 0.);
		float band = smoothstep(-.02, .0, f) * (1. - smoothstep(.62, .64, f));
		if (band > 0. && tall > 5.5 && h < tall - .5) {
			vec2 s = vec2(fract(p.x / 1.6) - .5, (f - .31) / 1.6);
			float r = length(s), a = atan(s.y, s.x);
			float coil = abs(fract(r * 9.5 - a / 6.28318 + (mod(floor(p.x / 1.6), 2.) - .5)) - .5);
			float line = (1. - smoothstep(.13, .13 + fwidth(r) * 9.5 + .02, coil)) * (1. - smoothstep(.17, .18, r));
			float edge = min(abs(f - .04), abs(f - .58));
			vec3 inlay = mix(vec3(.05, .13, .15), vec3(.62, .4, .14), 1. - smoothstep(.016, .02 + aa, edge));
			c = mix(c, inlay, band);
			glow = line * band;
			c = mix(c, vec3(.12, .5, .45), glow);
		}
		// Contact shade at both ends of the wall, damp moss at the foot.
		c *= .58 + .42 * (h < 0. ? 1. : smoothstep(0., 1.5, h));
		c *= .5 + .5 * smoothstep(0., 2.2, tall - h);
		c = mix(c, vec3(.1, .21, .08) * (.6 + tone), step(0., h) * .8 * smoothstep(.86, 1.05, brush(vec2(p.x * 1.3, h * 1.1)) + .3 * chips - h * .32));
	}
	// Below the room's floor lies a pit: let it swallow the light.
	c *= mix(.07, 1., smoothstep(-11., -.6, world.y - level));
	ALBEDO = c;
	EMISSION = vec3(.1, .95, .78) * glow * (.1 + 1.5 * vault_wake);
	ROUGHNESS = 1.;
}
