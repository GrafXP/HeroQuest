// Surfaces share the course overlay, including the climbing meshes.
shader_type spatial;
render_mode specular_disabled;
uniform vec4 base_color : source_color = vec4(1.0);
uniform int surface = 0; // 0 grass, 1 ashlar, 2 rings, 3 cliff, 4 hilltop, 5 lift
uniform bool survey = false;
varying vec3 world;
varying vec3 face;
void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
	face = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}
float hash(vec2 p) {
	vec3 a = fract(p.xyx * vec3(.113,.121,.097));
	a += dot(a,a.yzx + 19.19);
	return fract((a.x+a.y)*a.z);
}
float brush(vec2 p) {
	vec2 a = floor(p), u = smoothstep(vec2(0.),vec2(1.),fract(p));
	return mix(mix(hash(a),hash(a+vec2(1,0)),u.x),mix(hash(a+vec2(0,1)),hash(a+1.),u.x),u.y);
}
float line(vec2 p, float cell) {
	vec2 d = abs(fract(p/cell+.5)-.5)*cell;
	vec2 l = 1.-smoothstep(vec2(.01),vec2(.025)+fwidth(p),d);
	return max(l.x,l.y);
}
vec3 field(vec2 p, float tone, float chips) {
	float hue = brush(p*.22)+.24*brush(p*1.7);
	vec3 lawn = mix(vec3(.067,.264,.062),vec3(.309,.57,.082),smoothstep(.22,1.,hue));
	lawn *= .83 + .16*tone + .13*step(.55,tone) + .08*chips;
	if (surface == 4) {return lawn;}
	float a = abs(p.x-1.32*sin(.21*p.y));
	float b = abs(p.y+3.2*sin(.18*p.x)+.13*p.x);
	float width = (tone-.5)*1.8 + .24*chips;
	float trail = min(min(a+max(0.,abs(p.y)-40.),b+max(0.,abs(p.x)-32.)),length(p)-1.45);
	float edge = smoothstep(.65,2.15,trail+width);
	return mix(vec3(.66,.442,.226)*(.8+.32*tone+.1*chips),lawn,edge);
}
vec3 stone(vec2 p, bool top, float chips, float tone, vec2 uv) {
	vec2 q = p / vec2(1.34,top ? .92 : .54);
	q.x += .5 * mod(floor(q.y),2.);
	vec2 d = (.5-abs(fract(q)-.5))*vec2(1.34,top ? .92 : .54);
	float seam = min(d.x,d.y);
	float aa = max(.002,fwidth(p.x)+fwidth(p.y));
	float variation = hash(floor(q));
	vec3 block = base_color.rgb*(.76+.16*variation+.18*tone+.085*chips);
	float wear = .007+.013*smoothstep(.63,.9,chips);
	float shadow = 1.-smoothstep(wear,wear+aa,seam);
	float bevel = 1.-smoothstep(.02,.029+aa,seam);
	block *= (1.+.31*bevel-.81*shadow);
	// Quoins, inset jade frieze and a gilt edge running around each dressed stone.
	vec2 border = min(uv,1.-uv);
	float trim = min(border.x,border.y);
	float tiled = smoothstep(.035,.041,trim)*(1.-smoothstep(.105,.115,trim));
	float band = smoothstep(.053,.062,trim)*(1.-smoothstep(.087,.092,trim));
	if (!top || surface==5) {
		block = mix(block,vec3(.084,.18,.164),tiled*.91);
		block = mix(block,vec3(.95,.584,.16),band*.96);
	}
	if (!top) {
		block *= .67+.33*smoothstep(0.,.65,world.y);
		float ivy = smoothstep(.75,.94,brush(world.xz*1.45)+.19*chips-.75*border.y);
		block = mix(block,vec3(.097,.205,.055)*(.72+tone),ivy);
	}
	return block;
}
void fragment() {
	vec3 n = abs(normalize(face));
	bool top = n.y > .65;
	vec2 p = top ? world.xz : (n.x>n.z ? world.zy : world.xy);
	float tone = brush(p*1.48);
	float chips = brush(p*vec2(12.,21.));
	vec3 c;
	if (surface == 0 || surface == 4) {
		c = field(world.xz,tone,chips);
	} else if (surface == 3) {
		// Fractured slate with pale sediment ledges and lichen.
		p = vec2(world.x+.72*world.z,world.y);
		float vein = brush(p*vec2(3.7,6.))+brush(p*16.)*.36;
		float strata = p.y + .21*sin(p.x*1.2)+.13*p.x+.18*tone+.026*vein;
		float trace = fract(strata*1.12);
		float shelf = smoothstep(.025,.089,trace)*(1.-smoothstep(.93,.99,trace));
		float layer = hash(vec2(floor(strata*1.12),1.));
		c = base_color.rgb*(.63+.29*layer+.26*tone+.095*chips);
		float seam = abs(fract(p.x*.83+.19*floor(strata*1.12)+.32*tone+.058*vein)-.5);
		c *= .76+.24*shelf+.17*step(.875,trace);
		c *= .74+.26*smoothstep(.0,.016,seam);
		c *= .91+.12*vein+.08*step(.86,vein);
		c = mix(c,vec3(.114,.23,.048)*(.61+.78*vein),smoothstep(.97,1.13,face.y+.29*vein+.46*tone));
	} else if (surface == 2) {
		c = base_color.rgb*(.78+.29*tone+.12*chips);
	} else {
		c = stone(p,top,chips,tone,UV);
	}
	if (survey) { c *= 1.-max(.24*line(p,1.),.48*line(p,5.)); }
	ALBEDO = c;
	ROUGHNESS = 1.;
}
