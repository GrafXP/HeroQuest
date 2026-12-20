shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;

uniform vec4 pigment : source_color = vec4(1.0);
uniform float polish = 0.0;
uniform float glow = 0.0;
uniform float softness = 0.0;

void fragment() {
	ALBEDO = pigment.rgb;
	// Cool bounce in cloth folds, warmer fill on the face. Keep the eyes
	// and crystal inlays legible even on the unlit side of the character.
	float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
	vec3 fill = mix(vec3(0.36, 0.38, 0.53), vec3(0.53, 0.64, 0.77), up * 0.5 + 0.5);
	fill = mix(fill, vec3(0.84, 0.68, 0.68), softness);
	float grazing = 1.0 - max(dot(NORMAL, VIEW), 0.0);
	float rim = smoothstep(0.64, 0.92, grazing) * smoothstep(-0.55, 0.55, up);
	EMISSION = ALBEDO * (fill + glow) + rim * (0.12 + 0.3 * polish) * vec3(0.88, 0.96, 1.0);
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float band = smoothstep(-0.04, 0.08 + 0.23 * softness, ndl);
	float sun = band * 0.48 + 0.16 * smoothstep(0.55, 0.7, ndl);
	vec3 light_color = LIGHT_COLOR * ATTENUATION / PI;
	DIFFUSE_LIGHT += ALBEDO * light_color * sun;
	// A wide reflection and a smaller sharp glint on the metal bevels.
	float spec = max(dot(normalize(VIEW + LIGHT), NORMAL), 0.0);
	float shine = 0.24 * smoothstep(0.79, 0.85, spec) + 1.18 * smoothstep(0.95, 0.97, spec);
	SPECULAR_LIGHT += light_color * mix(ALBEDO, vec3(1.0), 0.38) * (shine * polish * band);
}
