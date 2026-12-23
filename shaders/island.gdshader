// The ground of the island. Regions, paths, sand and snow come from the maps of tools/gen_world.py,
// rock shows wherever the ground is steep. The strokes match the test meadow (proto_grid.gdshader).
shader_type spatial;
render_mode specular_disabled;
uniform sampler2D land_a : filter_linear, repeat_disable; // moor, wood, peaks, dead ground
uniform sampler2D land_b : filter_linear, repeat_disable; // path, sand, snow, grass
uniform sampler2D land_c : filter_linear, repeat_disable; // distance to the shore, shade of trees, cliffs, region
uniform vec2 land_size = vec2(1217., 1025.);
// Between these two distances the points move to where the next coarser net has them. See Ground.cs.
uniform vec3 eye;
instance uniform vec2 morph = vec2(1e9, 2e9);
varying vec3 world;
varying vec3 up;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	float later = smoothstep(morph.x, morph.y, distance(eye.xz, world.xz));
	VERTEX.y += CUSTOM0.x * later;
	world.y += CUSTOM0.x * later;
	vec3 turned = vec3(CUSTOM0.y, sqrt(max(0., 1. - dot(CUSTOM0.yz, CUSTOM0.yz))), CUSTOM0.z);
	NORMAL = normalize(mix(NORMAL, turned, later));
	up = NORMAL;
}
#include "res://shaders/brush.gdshaderinc"
// Distance to the nearest border between the plates of cracked ground.
float crack(vec2 p) {
	vec2 cell = floor(p);
	float first = 9., second = 9.;
	for (int j = -1; j <= 1; j++)
		for (int i = -1; i <= 1; i++) {
			vec2 c = cell + vec2(float(i), float(j));
			float d = distance(p, c + .5 + .42 * (2. * vec2(hash(c), hash(c + 37.7)) - 1.));
			second = min(second, max(first, d));
			first = min(first, d);
		}
	return second - first;
}
void fragment() {
	vec2 at = (world.xz + .5) / land_size;
	vec4 a = texture(land_a, at), b = texture(land_b, at), c = texture(land_c, at);
	float far = distance(CAMERA_POSITION_WORLD, world);
	// Fine strokes fade out before they get smaller than a pixel.
	float fine = 1. - smoothstep(25., 90., far), broad = 1. - smoothstep(120., 420., far);
	vec2 p = world.xz;
	float tone = mix(.5, brush(p * 1.48), broad);
	float chips = mix(.5, brush(p * vec2(12., 21.)), fine);
	// From far away the small drifts would look like camouflage: only the large ones stay.
	float hue = mix(.34 + .4 * brush(p * .03 + 1.7), brush(p * .22), .25 + .75 * broad) + .24 * tone;
	float drift = brush(p * .021 + 7.3);

	vec3 lawn = mix(vec3(.067, .264, .062), vec3(.309, .57, .082), smoothstep(.2, 1.02, hue * .8 + .28 * drift));
	lawn = mix(lawn, vec3(.36, .47, .10), .34 * smoothstep(.55, .95, drift));
	vec3 heath = mix(vec3(.17, .185, .065), vec3(.36, .29, .125), smoothstep(.2, 1., hue));
	heath = mix(heath, vec3(.27, .13, .17), .5 * smoothstep(.62, .9, brush(p * .11 + 3.1)));
	vec3 forest = mix(vec3(.035, .135, .045), vec3(.13, .30, .055), smoothstep(.2, 1.1, hue));
	vec3 alpine = mix(vec3(.13, .22, .10), vec3(.33, .37, .17), smoothstep(.2, 1., hue));
	vec3 ash = mix(vec3(.105, .066, .070), vec3(.25, .165, .135), smoothstep(.1, 1.1, hue));
	vec3 col = mix(lawn, forest, a.g);
	col = mix(col, heath, a.r);
	col = mix(col, alpine, smoothstep(.1, .7, a.b));
	col = mix(col, ash, smoothstep(.15, .75, a.a + .5 * (brush(p * .16) - .5) + .1 * (tone - .5)));
	col *= .83 + .16 * tone + .13 * step(.55, tone) * broad * (1. - a.a) + .08 * chips;
	if (a.a > .3) {
		// The dead ground is torn like a dry lake, wider towards the pit.
		float gap = crack(p * .17 + .12 * brush(p * .7)) + .02 * (chips - .5);
		float wide = mix(.015, .075, a.a * a.a) * (.4 + .9 * drift);
		col *= 1. - .55 * (1. - smoothstep(wide * .5, wide, gap)) * smoothstep(.4, .85, a.a) * broad;
	}
	col *= 1. - .34 * c.g;
	// Between the blades near the eye the ground is darker than a meadow seen as a whole.
	col *= mix(1., mix(.80, 1.06, smoothstep(18., 44., far)), b.a);
	float worn = smoothstep(.30, .62, b.r + .34 * (tone - .5) + .1 * (chips - .5));
	float grit = smoothstep(.68, .81, chips) - smoothstep(.72, .85, 1. - chips);
	col = mix(col, mix(vec3(.60, .40, .205), vec3(.33, .245, .215), a.a) * (.73 + .36 * tone + .14 * chips + .16 * grit) * mix(vec3(1.), vec3(.8, .84, .92), a.r), worn);
	float shore = smoothstep(.34, .62, b.g + .24 * (tone - .5));
	col = mix(col, vec3(.86, .70, .43) * (.86 + .16 * tone + .08 * chips) * mix(1., .72, 1. - smoothstep(-.1, .55, world.y)), shore);

	// Rock: slabs with pale ledges, like the climbing hill.
	vec3 facet = normalize(cross(dFdy(world), dFdx(world)));
	facet *= sign(facet.y + 1e-4);
	float lie = mix(up.y, facet.y, .5) + .10 * (tone - .5);
	float steep = 1. - smoothstep(.60, .78, lie);
	vec2 q = vec2(world.x + .72 * world.z, world.y);
	float vein = mix(.55, brush(q * vec2(3.7, 6.)) + brush(q * 16.) * .36, fine);
	float strata = q.y + 1.33 * sin(q.x * .13) + .21 * sin(q.x * 1.2) + .49 * tone + .041 * vein;
	// Buckled strata in the broken ground. Slide the seams sideways where slabs split.
	float broken = smoothstep(.42, .95, a.a) * steep;
	if (broken > .01) {
		float fault = brush(q * vec2(.083, .027) + world.z * .044);
		strata += broken * (5.2 * fault + 1.7 * smoothstep(.49, .55, fault) + .55 * vein);
		q.x += broken * (.26 * q.y + brush(q * .18));
	}
	float trace = fract(strata * .62);
	float shelf = smoothstep(.02, .10, trace) * (1. - smoothstep(.9, .99, trace));
	float layer = hash(vec2(floor(strata * .62), 1.));
	vec3 rock = mix(vec3(.40, .355, .275), vec3(.27, .285, .30), max(a.b, a.r * .7));
	rock = mix(rock, vec3(.17, .115, .135), smoothstep(.2, .8, a.a));
	rock *= .70 + mix(.14, .30 * layer, broad) + .26 * tone + .095 * chips;
	float seam = abs(fract(q.x * mix(.13, .34, layer) + 3.7 * layer + .5 * brush(q * .3) + .058 * vein) - .5);
	float cleft = brush(q * vec2(.26, .065));
	rock *= mix(.88, .78 + .26 * shelf, broad * (.45 + .55 * cleft)) * mix(1., .78 + .22 * smoothstep(0., .02, seam), fine);
	rock *= .82 + .35 * smoothstep(.15, .83, cleft);
	rock *= .9 + .13 * vein;
	rock *= 1. + broken * (.38 * (cleft - .6) - .35 * (1. - smoothstep(.0, .052, seam)));
	rock = mix(rock, col * .8, smoothstep(.80, 1.05, up.y + .29 * vein + .36 * tone) * (1. - a.a));
	col = mix(col, rock, steep);
	col = mix(col, vec3(.80, .88, .97) * (.93 + .08 * tone), smoothstep(.30, .60, b.b + .2 * (tone - .5)) * smoothstep(.30, .52, lie + .22 * (brush(p * .16) - .5)));

	NORMAL = normalize(mat3(VIEW_MATRIX) * normalize(mix(up, facet, steep * mix(.45, .8, broad))));
	ALBEDO = col;
	ROUGHNESS = 1.;
}
