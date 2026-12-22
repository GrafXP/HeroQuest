shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/brush.gdshaderinc"
// A stores wind weight. All colours are baked per vertex in linear space.
global uniform vec3 day_fill;
uniform bool meadow = false;
uniform bool weathered = false;
uniform bool bulb = false;
varying vec3 world;
void vertex(){
	vec3 p = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
	world = p;
	float wave = sin(p.x*.86+p.z*.37-TIME*2.35)+.44*sin(p.z*1.6+p.x*.41-TIME*3.8);
	if(meadow){
		float d = distance(CAMERA_POSITION_WORLD,p);
		VERTEX *= (1.-smoothstep(24.,36.,d));
		VERTEX += (inverse(mat3(MODEL_MATRIX))*vec3(.07,.0,.03))*wave*COLOR.a;
		NORMAL = vec3(0.,1.,0.);
		COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	} else {
		float ripple = sin(p.x*.76+p.y*1.9+p.z*.43-TIME*3.12);
		VERTEX.xz += vec2(.098,.076)*COLOR.a*ripple;
	}
}
void fragment(){
	ALBEDO = COLOR.rgb;
	if(meadow) {
		NORMAL = mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
		EMISSION = COLOR.rgb*.04*day_fill;
	} else {
		ALBEDO *= .96+.04*float(FRONT_FACING);
		if (bulb) {
			// Violet light escapes through the pale seams between the lobes.
			EMISSION = vec3(.58, .28, 1.) * smoothstep(.21, .54, COLOR.r) * day_fill;
		}
		if (weathered) {
			vec2 plane = vec2(world.x + .73 * world.z, world.y + .53 * world.z);
			float near = 1. - smoothstep(18., 65., distance(CAMERA_POSITION_WORLD, world));
			float patch = brush(plane * 2.6) + .36 * brush(plane * vec2(17., 24.));
			ALBEDO *= 1. + near * (.25 * (patch - .68) + .08 * smoothstep(.94, 1., patch)
				- .11 * (1. - smoothstep(.34, .4, patch)));
		}
	}
}
