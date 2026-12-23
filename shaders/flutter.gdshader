shader_type spatial;
render_mode cull_disabled, shadows_disabled, specular_disabled;
global uniform vec3 day_fill;

void vertex() {
	bool dart = COLOR.a < .5;
	if (dart) VERTEX.xz = UV2 * .001;
	if (UV.x >= 0.) {
		float phase = float(INSTANCE_ID) * 1.71;
		float beat = dart ? .31 * sin(TIME * 67. + phase - VERTEX.z * 85.)
		                  : .29 + .96 * sin(TIME * (23. + 2. * cos(phase)) + phase - VERTEX.z * 5.);
		VERTEX.y += sin(beat) * abs(VERTEX.x);
		NORMAL = vec3(-sign(VERTEX.x) * sin(beat), cos(beat), 0.);
		VERTEX.x *= cos(beat);
	}
}

void fragment() {
	vec3 ink = pow(COLOR.rgb, vec3(2.2));
	vec3 edge = vec3(.025, .015, .042);
	bool dart = COLOR.a < .5;
	if (UV.x < 0.) {
		ink = dart ? mix(edge, ink, .58 * step(.32, UV.y)) : edge;
	} else {
		// The vein number is interpolated from zero at the centre of each fan.
		float vein = UV.y / max(.001, UV.x);
		float spoke = abs(fract(vein) - .5);
		float fine = 1. - smoothstep(.08, .42, fwidth(UV.x));
		float border = smoothstep(dart ? .90 : .69, .94, UV.x);
		if (dart) ink = mix(ink, vec3(.82, .98, 1.), .64 - .56 * UV.x);
		ink = mix(ink, edge, (border + (1. - border) * .44 * smoothstep(.40, .5, spoke)) * fine);
		if (!dart) {
			float spot = length(vec2((UV.x - .84) * 2.6, spoke));
			ink = mix(ink, vec3(1., .89, .61), (1. - smoothstep(.12, .22, spot)) * fine);
		}
	}
	ALBEDO = ink;
	EMISSION = ink * .6 * day_fill;
	ROUGHNESS = 1.;
}
