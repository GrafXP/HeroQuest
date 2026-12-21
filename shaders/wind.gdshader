// Streaks racing along a ribbon. UV.x = metres along the path, UV.y = across, COLOR.a = strength.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec4 tint : source_color = vec4(.45, 1., .93, 1.);
uniform float speed = 9.;
uniform float reach = 1000.; // the front of the stream
uniform float power = 1.;

void fragment() {
	float s = UV.x - TIME * speed;
	float dash = smoothstep(.25, .75, sin(s * 1.9 + UV.y * 1.4) * .5 + .5) * .7 + .3;
	float body = 1. - abs(UV.y * 2. - 1.);
	float front = 1. - smoothstep(reach - 1.2, reach, UV.x);
	ALBEDO = tint.rgb;
	ALPHA = clamp(body * dash * front * COLOR.a * power, 0., 1.);
}
