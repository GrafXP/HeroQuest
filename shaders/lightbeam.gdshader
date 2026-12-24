// A ray of light in salty air: brighter in its middle, with slow dust in it. The mesh is a tube along Y.
shader_type spatial;
render_mode unshaded, blend_add, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform vec3 tint : source_color = vec3(1., .96, .82);
uniform float power = 1.;
varying vec3 world;

void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }

void fragment() {
	// The rim of the tube is soft. Seen along its length the middle must not burn out.
	float middle = pow(clamp(abs(dot(normalize(NORMAL), VIEW)), 0., 1.), 1.7);
	float along = world.x + world.y + world.z;
	float dust = brush(vec2(along * 1.6 + TIME * .11, (world.x - world.z) * 3. - TIME * .23 + world.y));
	ALBEDO = tint * power * middle * (.62 + .75 * dust);
}
