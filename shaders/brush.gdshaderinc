// Soft, stable brush strokes shared by the island surfaces.
float hash(vec2 p) {
	vec3 a = fract(p.xyx * vec3(.113, .121, .097));
	a += dot(a, a.yzx + 19.19);
	return fract((a.x + a.y) * a.z);
}
float brush(vec2 p) {
	vec2 a = floor(p), u = smoothstep(vec2(0.), vec2(1.), fract(p));
	return mix(mix(hash(a), hash(a + vec2(1, 0)), u.x), mix(hash(a + vec2(0, 1)), hash(a + 1.), u.x), u.y);
}
