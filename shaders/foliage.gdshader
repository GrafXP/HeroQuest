// Trees, bushes and rocks of the island. Colours are baked per vertex like in valley.gdshader, A stores
// the wind weight. The two lowest nonzero values mark stone and its upward-facing cap.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/brush.gdshaderinc"
// Leaves closer to the camera than this thin out, so that a treetop never covers the hero.
uniform vec2 clearing = vec2(2.6, 6.);
// Position of the camera, also while the shadows are drawn. See Plants.cs.
uniform vec3 eye;
// Distances between which this level of detail fades in (x, y; negative: always there) and out (z, w).
instance uniform vec4 span = vec4(-1., -1., 1e9, 1e9);
// 1 if nothing follows: then the plant shrinks instead. 2 if what follows casts no shadow: then the shadow shrinks.
instance uniform float last = 0.;
global uniform vec4 day_sky;
varying float gap;
varying vec3 pos;
varying flat float weight;
void vertex() {
	// The next level grows out of the middle of this one, then this one folds up inside of it.
	float far = distance(eye, MODEL_MATRIX[3].xyz);
	float enter = span.y > 0. ? clamp((far - span.x) / (span.y - span.x), 0., 1.) : 1.;
	float leave = clamp((far - span.z) / max(span.w - span.z, 1.), 0., 1.);
	if (enter <= 0. || leave >= 1.) VERTEX = vec3(0.);
	else if (last > .5 && (last < 1.5 || IN_SHADOW_PASS)) VERTEX = (VERTEX + CUSTOM0.xyz * (1. - smoothstep(0., .55, enter))) * (1. - smoothstep(0., 1., leave));
	else VERTEX += CUSTOM0.xyz * max(1. - smoothstep(0., .55, enter), smoothstep(.45, 1., leave));
	vec3 p = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	pos = p;
	weight = COLOR.a;
	gap = 1e3;
	if (COLOR.a > .001) {
		COLOR.rgb *= INSTANCE_CUSTOM.rgb;
		if (COLOR.a < .01) {
			if (COLOR.a > .006) {
				float moss = smoothstep(.35, .86, NORMAL.y) * smoothstep(0., .95, INSTANCE_CUSTOM.g);
				COLOR.rgb = mix(COLOR.rgb, vec3(.21, .32, .063), moss * .61);
			}
			COLOR.rgb = mix(COLOR.rgb, vec3(.83, .91, .99), INSTANCE_CUSTOM.a * smoothstep(.21, .73, NORMAL.y));
			COLOR.a = 0.;
		} else {
			// Only branches high enough to hide the camera thin out. Keep the foreground undergrowth.
			if (INSTANCE_CUSTOM.a > .5) gap = distance(CAMERA_POSITION_WORLD, p);
			float sun = clamp(.35 + .45 * NORMAL.y + .2 * sin(p.x * 1.9 + p.z * 1.4), 0., 1.);
			COLOR.rgb *= mix(vec3(.72, .88, 1.06), vec3(1.23, 1.1, .84), sun);
			float value = dot(COLOR.rgb, vec3(.27, .59, .14));
			COLOR.rgb = mix(COLOR.rgb, value * vec3(.46, .64, .62), .57 * day_sky.x);
		}
	}
	VERTEX.xz += vec2(.098, .076) * COLOR.a * sin(p.x * .76 + p.y * 1.9 + p.z * .43 - TIME * 3.12);
}
void fragment() {
	float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(.06711056, .00583715))));
	if (smoothstep(clearing.x, clearing.y, gap) < grain) discard;
	ALBEDO = COLOR.rgb * (.96 + .04 * float(FRONT_FACING));
	// Keep the marks attached to the surface before the wind moves it.
	float near = 1. - smoothstep(18., 64., distance(CAMERA_POSITION_WORLD, pos));
	if (near > 0.) {
		vec2 plane = vec2(pos.x + pos.z * .71, pos.y - pos.z * .62);
		if (weight > .01) {
			float leaf = brush(plane * vec2(5.3, 8.6)) * .74 + brush(plane * 2.4) * .26;
			ALBEDO *= 1. + near * (.22 * smoothstep(.64, .74, leaf) - .19 * (1. - smoothstep(.28, .36, leaf)));
		} else {
			vec2 scale = weight > 0. ? vec2(4., 7.) : vec2(18., 2.);
			float mark = brush(plane * scale);
			ALBEDO *= 1. + near * (.32 * (mark - .5) - .12 * (1. - smoothstep(.17, .24, mark)));
		}
	}
}
