shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, shadows_disabled;
#include "res://shaders/hero_paint.gdshaderinc"

// First-person arms: squeezed against the near plane so they never cut into nearby walls.
void vertex() {
	POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.);
	POSITION.z = mix(POSITION.z, POSITION.w, .92);
}
