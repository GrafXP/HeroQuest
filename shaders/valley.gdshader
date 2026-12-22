shader_type spatial;
render_mode cull_disabled, specular_disabled;
// A stores wind weight. All colours are baked per vertex in linear space.
uniform bool meadow = false;
uniform bool tinted = false; // instances bring a colour for their leaves
void vertex(){
	vec3 p = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
	float wave = sin(p.x*.86+p.z*.37-TIME*2.35)+.44*sin(p.z*1.6+p.x*.41-TIME*3.8);
	if(meadow){
		float d = distance(CAMERA_POSITION_WORLD,p);
		VERTEX *= (1.-smoothstep(24.,36.,d));
		VERTEX += (inverse(mat3(MODEL_MATRIX))*vec3(.07,.0,.03))*wave*COLOR.a;
		NORMAL = vec3(0.,1.,0.);
		COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	} else {
		if(tinted && COLOR.a>.001) COLOR.rgb *= INSTANCE_CUSTOM.rgb;
		float ripple = sin(p.x*.76+p.y*1.9+p.z*.43-TIME*3.12);
		VERTEX.xz += vec2(.098,.076)*COLOR.a*ripple;
	}
}
void fragment(){
	ALBEDO = COLOR.rgb;
	if(meadow) {
		NORMAL = mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
		EMISSION = COLOR.rgb*.04;
	} else {
		ALBEDO *= .96+.04*float(FRONT_FACING);
	}
}
