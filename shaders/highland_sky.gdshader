// The sky over the highlands and the island, by day, at dusk and at night. The times of day come from
// DayNight.cs as global values. Without them it is a clear afternoon under the first light of the scene.
shader_type sky;
global uniform vec3 day_sun;
global uniform vec3 day_moon;
global uniform vec4 day_sky; // night, glow at the horizon, drift of the clouds, daylight

float hash(vec2 p) {
	vec3 p3 = fract(p.xyx * vec3(.13,.137,.119));
	p3 += dot(p3, p3.yzx + 31.32);
	return fract((p3.x + p3.y) * p3.z);
}
float cloud(vec2 p) {
	vec2 a = floor(p);
	vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
	return mix(mix(hash(a),hash(a+vec2(1,0)),t.x),mix(hash(a+vec2(0,1)),hash(a+1.),t.x),t.y);
}
// Stars on the six sides of a cube, so that they keep their size everywhere.
float stars(vec3 d, float cells, float share) {
	vec3 a = abs(d);
	vec3 q = a.x > a.y && a.x > a.z ? vec3(d.yz / a.x, 1. + step(0., d.x)) : a.y > a.z ? vec3(d.xz / a.y, 3. + step(0., d.y)) : vec3(d.xy / a.z, 5. + step(0., d.z));
	vec2 p = q.xy * cells;
	vec2 cell = floor(p) + q.z * 71.;
	float luck = hash(cell);
	if (luck > share) return 0.;
	vec2 at = vec2(hash(cell + 3.7), hash(cell + 9.1)) * .7 + .15;
	float size = mix(.05, .13, hash(cell + 17.3));
	return (1. - smoothstep(size * .4, size, distance(fract(p), at))) * mix(.35, 1.3, hash(cell + 5.9));
}
void sky() {
	vec3 d = EYEDIR;
	float h = max(d.y,0.), night = day_sky.x, glow = day_sky.y, light = mix(.16, 1., day_sky.w);
	vec3 to_sun = dot(day_sun, day_sun) > .1 ? day_sun : LIGHT0_DIRECTION;
	float sun = max(0.,dot(d,to_sun));
	vec3 col = mix(vec3(.86,1.12,1.22),vec3(.13,.59,1.04),smoothstep(-.08,.32,h));
	col = mix(col,vec3(.035,.19,.57), smoothstep(.18,.95,h));
	col *= light;
	// Dusk: warm along the horizon, most of all where the sun is, and violet above.
	float side = dot(normalize(d.xz + 1e-4), normalize(to_sun.xz + 1e-4)) * .5 + .5;
	vec3 evening = mix(mix(vec3(.18,.29,.57), vec3(1.75,.57,.14), side * side), vec3(.26,.20,.50), smoothstep(-.02,.34,h));
	evening = mix(evening, vec3(.045,.08,.27), smoothstep(.2,.9,h)) * mix(.62, 1., day_sky.w);
	col = mix(col, evening, glow * .92);
	vec3 dark = mix(vec3(.034,.078,.19), vec3(.0075,.017,.062), smoothstep(-.02,.55,h));
	col = mix(col, dark, night * (1. - .75 * glow));

	vec2 p = d.xz / max(h+.045,.04) * vec2(.72,.89) + vec2(day_sky.z, day_sky.z * .6);
	float n = .58 * cloud(p) + .26 * cloud(p*2.27) + .115 * cloud(p*5.6) + .045 * cloud(p*15.);
	float flecks = smoothstep(.51,.56,n) * smoothstep(.01,.12,h);
	vec3 cloud_color = mix(vec3(.82,1.,1.23),vec3(1.7,1.65,1.5),
							smoothstep(.56,.63,n+.09*cloud(p+vec2(.18,.3)))) * light;
	cloud_color = mix(cloud_color, mix(vec3(.26,.26,.51), vec3(1.75,.78,.42), (.26 + .74 * smoothstep(.55,.63,n)) * side * side) * mix(.5, 1., day_sky.w), glow * .9);
	float moonlit = dot(day_moon, day_moon) > .1 ? max(0., dot(d, day_moon)) : 0.;
	vec3 veil = mix(vec3(.018,.034,.085), vec3(.10,.15,.28), smoothstep(.56,.65,n) * (.3 + .7 * pow(moonlit, 3.)));
	cloud_color = mix(cloud_color, veil, night * (1. - .75 * glow));

	if (night > .01) {
		// A pale band of small stars crosses the sky from the Sink to the peaks.
		float band = 1. - smoothstep(.0, .34, abs(dot(d, normalize(vec3(.62,.35,-.42)))));
		float some = stars(d, 26., .34) + .75 * stars(d.zxy, 60., .22 + .3 * band) + .5 * band * stars(d.yzx, 120., .45);
		col += vec3(.80,.90,1.15) * some * night * smoothstep(.0,.22,h) * (1. - .8 * glow);
		col += vec3(.035,.045,.085) * band * night * (.6 + .4 * cloud(d.xz * 6. + d.y * 4.)) * smoothstep(.02,.3,h);
	}
	col = mix(col,cloud_color,flecks * mix(1., .8, night));
	float disc = smoothstep(.9996,.9997,sun) * smoothstep(-.05,.0,to_sun.y);
	vec3 warm = mix(vec3(1.,.87,.58), vec3(1.,.50,.17), glow);
	float day = 1. - night;
	col += warm * (.38*pow(sun,12.) * mix(1., 1.35, glow) + 1.8*pow(sun,230.) + 8.*disc) * day;
	if (moonlit > 0.) {
		// The moon: a pale disc with a few dark seas.
		vec3 r = normalize(cross(day_moon, vec3(0.,1.,0.)));
		vec2 q = vec2(dot(d, r), dot(d, cross(r, day_moon))) / .040;
		float edge = 1. - smoothstep(.93, 1., length(q));
		float seas = smoothstep(.45,.62, .7 * cloud(q * 1.9 + 7.) + .3 * cloud(q * 4.3 + 2.));
		vec3 face = mix(vec3(1.55,1.6,1.5), vec3(.86,.98,1.12), seas) * (.72 + .28 * sqrt(max(0., 1. - dot(q,q))));
		float up = smoothstep(-.02,.06,day_moon.y) * smoothstep(.15,.6,night);
		col = mix(col, face, step(.5, moonlit) * edge * up * (1. - .55 * flecks));
		col += vec3(.33,.46,.78) * (.10 * pow(moonlit, 24.) + .22 * pow(moonlit, 420.)) * up;
	}
	COLOR = col;
}
