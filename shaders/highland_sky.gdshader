shader_type sky;

float hash(vec2 p) {
	vec3 p3 = fract(p.xyx * vec3(.13,.137,.119));
	p3 += dot(p3, p3.yzx + 31.32);
	return fract((p3.x + p3.y) * p3.z);
}
float cloud(vec2 p) {
	vec2 a = floor(p);
	vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
	return mix(mix(hash(a),hash(a+vec2(1,0)),t.x),mix(hash(a+vec2(0,1)),hash(a+1.),t.x),t.y);
}
void sky() {
	vec3 d = EYEDIR;
	float h = max(d.y,0.);
	float sun = max(0.,dot(d,LIGHT0_DIRECTION));
	vec3 col = mix(vec3(.86,1.12,1.22),vec3(.13,.59,1.04),smoothstep(-.08,.32,h));
	col = mix(col,vec3(.035,.19,.57), smoothstep(.18,.95,h));
	vec2 p = d.xz / max(h+.045,.04) * vec2(.72,.89);
	float n = .58 * cloud(p) + .26 * cloud(p*2.27) + .115 * cloud(p*5.6) + .045 * cloud(p*15.);
	float flecks = smoothstep(.51,.56,n) * smoothstep(.01,.12,h);
	vec3 cloud_color = mix(vec3(.82,1.,1.23),vec3(1.7,1.65,1.5),
							smoothstep(.56,.63,n+.09*cloud(p+vec2(.18,.3))));
	col = mix(col,cloud_color,flecks);
	COLOR = col + vec3(1.,.87,.58) * (.38*pow(sun,12.)+1.8*pow(sun,230.)+8.*smoothstep(.9996,.9997,sun));
}
