// Cel shading of the hero and the creatures, shared by hero.gdshader and viewmodel.gdshader.
global uniform vec3 day_fill; // white by day and in dungeons, dark blue at night
#ifdef WILDLIFE
#define pigment COLOR
// Keep the broad metal reflection off the pupils. They carry their own catchlights.
#define polish (UV.x <= 1.0 ? min(UV.x, .16) : 0.0)
#define glow max(0.0, UV.x - 1.0)
const float softness = .32;
const float hair = 0.;
const bool studio_light = false;
#else
instance uniform bool studio_light : instance_index(0) = false;
// 1 while the lens is so close that one has to look through him. Dots, not glass: only what lies in front is drawn.
instance uniform float veil : hint_range(0., 1.), instance_index(1) = 0.;
uniform vec4 pigment : source_color = vec4(1.0);
uniform float polish = 0.0;
uniform float glow = 0.0;
uniform float softness = 0.0;
uniform float hair = 0.0;
#endif

void fragment() {
#ifndef WILDLIFE
	if (veil > 0. && fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(.06711056, .00583715)))) < veil) discard;
#endif
	ALBEDO = pigment.rgb;
	vec3 bounce = studio_light ? vec3(1.0) : day_fill;
	// Cool bounce in cloth folds, warmer fill on the face. Keep the eyes
	// and crystal inlays legible even on the unlit side of the character.
	float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
	vec3 fill = mix(vec3(0.29, 0.32, 0.49), vec3(0.57, 0.65, 0.84), up * 0.5 + 0.5);
	fill = mix(fill, vec3(0.84, 0.68, 0.68), softness);
	float grazing = 1.0 - max(dot(NORMAL, VIEW), 0.0);
	float rim = smoothstep(0.64, 0.92, grazing) * smoothstep(-0.55, 0.55, up);
	EMISSION = ALBEDO * (fill * bounce + glow) + rim * (0.155 + 0.34 * polish) * vec3(0.84, 0.95, 1.0) * mix(vec3(1.0), bounce, 0.7);
	// Warm ribbon of reflected light where the crown curves toward the sky.
	float sheen = 1.-smoothstep(.042,.146,abs(up-.42+.12*grazing));
	EMISSION += hair*sheen*vec3(.133,.044,.014) * bounce;
	float horizon = reflect(-VIEW,NORMAL).y;
	EMISSION += polish * ALBEDO * (.18*smoothstep(.25,.37,horizon)
		+.34*(1.-smoothstep(.015,.09,abs(horizon+.16)))) * bounce;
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
