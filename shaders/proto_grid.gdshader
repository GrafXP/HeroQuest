// Prototype surface: toon-lit base color with a world-space 1 m grid (major line every 5 m)
// and a faint checker, so distances and heights are readable in the test room.
shader_type spatial;
render_mode diffuse_toon, specular_toon;

uniform vec4 base_color : source_color = vec4(0.45, 0.62, 0.36, 1.0);
uniform vec4 line_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float line_strength = 0.18;
uniform float cell_size = 1.0;
uniform float major_every = 5.0;
uniform float line_width = 0.025;
uniform float checker_strength = 0.06;
uniform float roughness = 0.85;

varying vec3 world_pos;
varying vec3 world_normal;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float grid_line(vec2 p, float cell, float width) {
	vec2 d = abs(fract(p / cell + 0.5) - 0.5) * cell;
	vec2 aa = fwidth(p) * 1.2;
	vec2 l = 1.0 - smoothstep(vec2(width) - aa, vec2(width) + aa, d);
	return max(l.x, l.y);
}

void fragment() {
	vec3 n = abs(world_normal);
	vec2 uv = n.y > 0.577 ? world_pos.xz : (n.x > n.z ? world_pos.zy : world_pos.xy);
	vec2 cell_id = floor(uv / cell_size);
	float checker = mod(cell_id.x + cell_id.y, 2.0);
	vec3 col = base_color.rgb * (1.0 - checker * checker_strength);
	float minor = grid_line(uv, cell_size, line_width);
	float major = grid_line(uv, cell_size * major_every, line_width * 1.8);
	col = mix(col, line_color.rgb, max(minor * line_strength, major * line_strength * 1.8));
	ALBEDO = col;
	ROUGHNESS = roughness;
}
