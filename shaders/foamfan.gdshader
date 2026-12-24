// Foam on the floor before a flood: it creeps outwards, and fills up while the water gathers.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://shaders/brush.gdshaderinc"
uniform float rise : hint_range(0., 1.) = 0.;

void fragment() {
	float r = UV.x, side = abs(UV.y * 2. - 1.);
	float ripple = brush(vec2(UV.y * 26., r * 1.4 - TIME * 3.4)), fine = brush(vec2(UV.y * 70., r * 3. - TIME * 5.));
	float reach = mix(4.6, 16.5, smoothstep(0., .8, rise));
	float body = smoothstep(.72 - .34 * rise, .8 - .3 * rise, ripple * .65 + fine * .35) * step(r, reach);
	float rim = smoothstep(.93, .985, side);
	float front = smoothstep(.55, .0, abs(r - reach)) * step(.02, rise);
	vec3 col = mix(vec3(.3, .55, .55), vec3(.86, .95, .9), max(body, rim));
	ALBEDO = col;
	ALPHA = clamp(max(max(body * .8, rim * .9), front * .8) + .16, 0., .92) * smoothstep(0., .08, rise);
}
