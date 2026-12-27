shader_type canvas_item;
// The picture of the island (tools/gen_map.py). Where the hero has not been yet, there is only the drawing in brown ink.

/** One point per square of Chronicle.Walked. */
uniform sampler2D walked : filter_linear, repeat_disable;
/** Which part of the whole picture this piece is, 0..1. */
uniform vec2 from = vec2(0.0);
uniform vec2 part = vec2(1.0);

float dice(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float cloud(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(dice(i), dice(i + vec2(1, 0)), f.x), mix(dice(i + vec2(0, 1)), dice(i + vec2(1, 1)), f.x), f.y);
}

void fragment() {
	vec3 paint = texture(TEXTURE, UV).rgb;
	vec2 at = from + UV * part;
	vec2 metres = at * vec2(1320.0, 1120.0);
	float rim = cloud(metres / 14.0) * 0.6 + cloud(metres / 5.0) * 0.4 - 0.5;
	float known = smoothstep(0.36, 0.60, texture(walked, at).r + rim * 0.42);
	float light = dot(paint, vec3(0.3, 0.59, 0.11));
	vec3 paper = mix(vec3(0.28, 0.215, 0.15), vec3(0.90, 0.825, 0.66), smoothstep(0.05, 0.95, light));
	COLOR.rgb = mix(paper, paint, known);
	COLOR.a = 1.0;
}
