shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;

// The skinned mesh carries all its paint. UV.x above 1 marks luminous details.
#define WILDLIFE
#include "res://shaders/hero_paint.gdshaderinc"

// RGB varies the coat. A selects the duck family's plumage (1 hen, 2 duckling).
instance uniform vec4 coat = vec4(1., 1., 1., 0.);

void vertex() {
	COLOR.rgb *= mix(vec3(1.), coat.rgb, clamp(UV.y, 0., 1.));
	if (coat.a > .5 && UV.y > 1.5) {
		vec3 cheek = coat.a < 1.5 ? vec3(.50, .30, .13) : vec3(.95, .61, .16);
		COLOR.rgb = UV.y < 2.5 ? cheek : vec3(.115, .055, .024);
	}
}
