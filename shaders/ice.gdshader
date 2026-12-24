// Ice as thick as a wall: pale where it is thin, deep blue where one looks into it, with streaks along the way it froze.
shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/brush.gdshaderinc"
global uniform vec3 day_fill;
uniform vec4 deep : source_color = vec4(.24, .47, .62, 1.);
uniform vec4 pale : source_color = vec4(.80, .92, .96, 1.);
// 1: the streaks run down. 0: a frozen floor, with cracks.
uniform float falls = 1.;
// Something in it burns.
uniform vec4 heart : source_color = vec4(.54, .45, .91, 1.);
uniform float glow = 0.;
// 0 frozen through, 1 melted away. It goes in holes, from thin places to thick ones.
uniform float melt = 0.;
varying vec3 world;
varying vec3 face;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	face = normalize(mat3(MODEL_MATRIX) * NORMAL);
	VERTEX -= NORMAL * .16 * melt;
}

void fragment() {
	if (melt > 0. && brush(world.xy * 2.1 + world.zz * 1.7) * .62 + brush(world.zy * 5.3 + world.xx * 3.1) * .38 < melt * 1.05 - .04) discard;
	float rim = pow(1. - clamp(abs(dot(NORMAL, VIEW)), 0., 1.), 2.);
	float near = 1. - smoothstep(20., 90., distance(CAMERA_POSITION_WORLD, world));
	float along = world.x * .74 + world.z * .67;
	float streak = brush(vec2(along * 2.2, world.y * .22)) * .6 + brush(vec2(along * 7.5 + 3., world.y * .5)) * .4;
	vec2 q = world.xz * .33;
	float a = brush(q + 7.), b = brush(q * 2.3 + 1.7);
	float crack = 1. - smoothstep(.0, .035, abs(a - .5)) * smoothstep(.0, .05, abs(b - .47));
	float light = mix(.30 + .55 * crack * near + .22 * b, streak, falls);
	light = clamp(light * mix(.7, 1., near) + .42 * rim + .16 * max(0., face.y), 0., 1.);
	vec3 paint = mix(deep.rgb, pale.rgb, smoothstep(.18, .86, light)) * COLOR.rgb;
	ALBEDO = mix(paint, heart.rgb, clamp(glow * .22, 0., .75) * (1. - rim));
	EMISSION = paint * .10 * day_fill + heart.rgb * glow * (.35 + .65 * (1. - rim)) * .5;
	ROUGHNESS = 1.;
}
