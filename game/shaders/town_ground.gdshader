// Streets, squares and yards. SORT comes with each piece: 0 roadway with its markings, 1 pavement, 2 small setts, 4 gravel, 5 old asphalt of a yard, 6 slabs of the quays, 7 earth of the building site, 8 kerb, 9 floor of the hall, 10 slabs of the square, 11 floor of the foundry, 12 its yard
shader_type spatial;
#include "res://game/shaders/town.gdshaderinc"
uniform sampler2D shade : filter_linear, repeat_disable; // 640 m: r sun, g open sky
uniform float sx[6];
uniform float sy[5];
varying flat float sort;
void vertex() { sort = CUSTOM0.x; wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }

float slab(vec2 p, vec2 k, float joint, vec2 w, float shift, out float one) { float row = floor(p.y/k.y), q = p.x + row*shift*k.x; one = hash21(vec2(floor(q/k.x), row)); return max(comb(q, k.x, joint, w.x), comb(p.y, k.y, joint, w.y)); }

void fragment() {
	away = -VERTEX.z; inset = 1.0; shine = 0.0; vec2 p = vec2(wp.x, -wp.z), w2 = max(fwidth(p), vec2(1e-4)); float w = max(w2.x, w2.y), near = 1.0 - smoothstep(0.012, 0.07, w), h = 0.0, rough = 0.92, one = 0.0, spec = 0.25; vec3 glow = vec3(0.0); vec4 lm = texture(shade, vec2(wp.x, wp.z)/640.0 + 0.5); bake = lm.r; float sky = lm.g; vec3 c; int k = int(sort + 0.5);
	vec4 n0 = texture(noise, p/41.0), n1 = texture(noise, p/7.9), n2 = texture(noise, mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8))*p/1.21), n3 = texture(noise, p*3.7);
	if (k == 0) {
		float dx = 999.0, dy = 999.0; for (int i = 0; i < 6; i++) { float a = p.x - sx[i]; if (abs(a) < abs(dx)) dx = a; } for (int i = 0; i < 5; i++) { float b = p.y - sy[i]; if (abs(b) < abs(dy)) dy = b; }
		c = mix(vec3(0.060, 0.060, 0.063), vec3(0.092, 0.090, 0.087), n1.r)*(0.80 + 0.40*n3.g)*(0.86 + 0.28*n0.g); h = n3.g*0.003;
		bool px = abs(dx) < 5.0, py = abs(dy) < 5.0; float l = px ? dx : dy, along = px ? abs(dy) : abs(dx), run = px ? p.y : p.x, wl = px ? w2.x : w2.y, wr = px ? w2.y : w2.x; bool rail = !px && abs(p.y - 120.0) < 6.0;
		float patch_ = step(0.80, hash21(floor(vec2(run/5.5, l/2.2)) + (px ? 3.0 : 9.0)))*step(0.25, fract(run/5.5))*step(0.2, fract(l/2.2)); if (!(px && py)) c *= 1.0 - 0.22*patch_; // mended places
		float crack = smoothstep(0.86, 0.93, texture(noise, p/5.3).a)*smoothstep(0.45, 0.6, n0.r); c *= 1.0 - 0.45*crack*near; h -= 0.004*crack;
		if (!(px && py)) {
			c *= 1.0 + 0.10*(exp(-pow((abs(abs(l) - 1.7) - 0.8)*2.6, 2.0))) - 0.10*exp(-pow((abs(l) - 1.7)*2.5, 2.0)); // where the wheels run it is polished, between them oil
			float side = px ? -l : l, m = 0.0, wide = px ? 1.0 : 1.0;
			if (!rail) { float dash = along > 24.0 ? comb(run, 6.0, 3.0, wr) : step(10.0, along); m = max(m, span(l, -0.06, 0.06, wl)*dash*step(10.4, along));
				float same = px ? -dx*dy : dx*dy; m = max(m, span(along, 9.95, 10.40, wr)*step(0.0, same)*span(abs(l), 0.12, side > 0.0 ? 2.9 : 4.7, wl)); } // stop line in front of the crossing, on the right
			if (along > 13.0) { m = max(m, span(side, 2.90, 3.00, wl)); m = max(m, comb(run + 182.8, 6.4, 0.10, wr)*span(side, 2.9, 5.0, wl)); m = max(m, span(-side, 3.45, 3.55, wl)*comb(run, 2.0, 1.0, wr)); }
			m = max(m, span(along, 5.7, 8.5, wr)*comb(l + 5.0 - 0.25, 1.0, 0.5, wl)*step(abs(l), 4.8)); // crossing
			float worn = smoothstep(0.30, 0.52, n2.g*0.6 + n1.g*0.4 + 0.06); c = mix(c, vec3(0.50, 0.49, 0.46)*(0.85 + 0.3*n3.r), m*mix(0.45, 0.92, worn)); h += m*0.002;
			float g = span(abs(l), 4.62, 5.1, wl); c *= 1.0 - 0.30*g*(0.5 + n1.g); // gutter
			float cell = floor(run/23.0), at = (cell + 0.3 + 0.4*h11(cell + (px ? dx : dy)*0.0 + 5.0))*23.0; vec2 q = vec2(run - at, l - 0.95); float r = length(q); if (r < 0.40) { float ring = span(r, 0.31, 0.36, w), lid = span(r, -1.0, 0.31, w), rib = comb(q.x + q.y, 0.07, 0.035, w); c = mix(c, vec3(0.055, 0.050, 0.046)*(1.0 - 0.5*rib*near), lid); c = mix(c, vec3(0.03), ring); h -= 0.004*rib*lid; }
		} else c *= 0.95;
	} else if (k == 1) { float j = slab(p, vec2(0.50, 0.50), 0.010, w2, 0.5, one); c = mix(vec3(0.235, 0.225, 0.205), vec3(0.290, 0.280, 0.262), one*near + 0.5*(1.0 - near))*(0.84 + 0.30*n1.r)*(0.90 + 0.2*n2.g); c *= 1.0 - 0.45*j; h = -0.006*j + (one - 0.5)*0.0015 + n3.g*0.001; c = mix(c, vec3(0.10), 0.16*smoothstep(0.80, 0.86, texture(noise, p/3.1).b)*smoothstep(0.45, 0.6, n0.g)); }
	else if (k == 2) { float j = slab(p + (n2.rg - 0.5)*0.03, vec2(0.17, 0.125), 0.022, w2, 0.5, one); c = mix(vec3(0.125, 0.120, 0.115), vec3(0.250, 0.235, 0.215), one*near + 0.5*(1.0 - near))*(0.82 + 0.35*n1.r); c = mix(c, vec3(0.075, 0.075, 0.055), 0.85*j); vec2 f = abs(fract(vec2((p.x + floor(p.y/0.125)*0.085)/0.17, p.y/0.125)) - 0.5); h = 0.012*(1.0 - smoothstep(0.25, 0.5, max(f.x, f.y))); rough = 0.75; spec = 0.35; }
	else if (k == 4) { c = mix(vec3(0.24, 0.20, 0.145), vec3(0.34, 0.29, 0.215), n1.r)*(0.55 + 0.75*n3.b)*(0.85 + 0.3*n2.g); h = n3.b*0.008; }
	else if (k == 5) { c = mix(vec3(0.105, 0.103, 0.100), vec3(0.160, 0.155, 0.148), n1.r)*(0.78 + 0.44*n3.g)*(0.82 + 0.36*n0.g); float crack = smoothstep(0.84, 0.92, texture(noise, p/4.1).a); c = mix(c, vec3(0.045, 0.055, 0.025), 0.7*crack*near); h = n3.g*0.003 - 0.005*crack; }
	else if (k == 6) { float j = slab(p, vec2(1.10, 0.62), 0.014, w2, 0.37, one); c = mix(vec3(0.225, 0.205, 0.175), vec3(0.330, 0.305, 0.265), one*near + 0.5*(1.0 - near))*(0.80 + 0.38*n1.r)*(0.88 + 0.24*n2.g); c = mix(c, vec3(0.085, 0.090, 0.055), 0.75*j); h = -0.010*j + (one - 0.5)*0.004 + n3.g*0.002; }
	else if (k == 7) { c = mix(vec3(0.150, 0.115, 0.078), vec3(0.235, 0.190, 0.135), n1.r)*(0.65 + 0.6*n3.g); float track = comb(p.y + 1.5*n0.r*6.0, 7.0, 0.5, w2.y)*comb(p.x, 0.16, 0.08, w2.x); track *= step(abs(p.x - 70.0), 33.0)*step(abs(abs(p.y) - 80.0), 33.0); /* lorries only on the building site */ c *= 1.0 - 0.3*track; h = n2.g*0.05 + n3.b*0.01 - 0.02*track; }
	else if (k == 8) { float j = comb(p.x*step(0.5, abs(NORMAL.x)*0.0 + 1.0) + p.y, 1.0, 0.012, max(w2.x + w2.y, 1e-4)); c = vec3(0.30, 0.29, 0.275)*(0.78 + 0.4*n2.g)*(1.0 - 0.6*j); h = n3.g*0.002; }
	else if (k == 9) { float j = slab(p, vec2(0.60, 0.60), 0.006, w2, 0.0, one); float dark = mod(floor(p.x/0.6) + floor(p.y/0.6), 2.0); c = mix(vec3(0.25, 0.235, 0.205), vec3(0.105, 0.085, 0.070), dark*near + 0.5*(1.0 - near))*(0.86 + 0.26*n2.g)*(0.9 + 0.2*n1.r); c *= 1.0 - 0.4*j; rough = 0.42; spec = 0.4; }
	else if (k == 11) { float j = slab(p, vec2(4.0, 4.0), 0.03, w2, 0.0, one), wide = texture(noise, p/17.0).r, crack = smoothstep(0.83, 0.92, texture(noise, p/3.3).a), oil = smoothstep(0.60, 0.74, texture(noise, p/5.7 + 0.3).g), rust = smoothstep(0.60, 0.76, n1.b), deep = wide*0.72 + n1.r*0.28, damp_ = smoothstep(0.59, 0.66, deep + 0.05*n2.g), pool = smoothstep(0.632, 0.640, deep); c = mix(vec3(0.150, 0.142, 0.128), vec3(0.265, 0.252, 0.225), n1.r*0.6 + n0.g*0.4)*(0.72 + 0.52*n2.g)*(0.85 + 0.3*n3.g); c = mix(c, vec3(0.055, 0.050, 0.045), 0.65*oil); c = mix(c, vec3(0.16, 0.085, 0.045), 0.35*rust); c *= 1.0 - 0.55*max(j, crack*near); h = n3.g*0.002 - 0.006*max(j, crack); c *= 1.0 - 0.5*damp_; c = mix(c, vec3(0.020, 0.019, 0.017), 0.85*pool); h *= 1.0 - pool; rough = mix(0.90, 0.60, damp_); spec = mix(0.25, 0.12, pool);
		if (pool > 0.0) { vec3 r = (INV_VIEW_MATRIX*vec4(reflect(-VIEW, vec3((VIEW_MATRIX*vec4(0.0, 1.0, 0.0, 0.0)).xyz)), 0.0)).xyz; float f = mix(0.03, 1.0, pow(1.0 - clamp(r.y, 0.0, 1.0), 5.0)); vec2 q = p + vec2(r.x, -r.z)*(15.2/max(r.y, 0.02)); bool nave = abs(q.y + 170.0) < 8.0 && q.x > 122.0 && q.x < 186.0; float open = nave ? max(step(138.0, q.x)*step(q.x, 146.0)*step(-172.6, q.y), max(step(170.0, q.x)*step(q.x, 178.0)*step(q.y, -170.0), 0.35*step(abs(q.y + 170.0), 2.6))) : 0.0; glow = (heaven(r)*open + vec3(0.050, 0.047, 0.040)*(1.0 - open))*f*pool; } }
	else if (k == 12) { float j = slab(p, vec2(3.0, 2.2), 0.05, w2, 0.5, one), crack = smoothstep(0.80, 0.90, texture(noise, p/4.3).a), weed = max(j*smoothstep(0.35, 0.6, n1.g), crack)*smoothstep(0.30, 0.55, n0.r) + smoothstep(0.62, 0.72, n0.g*0.6 + n1.r*0.4); c = mix(vec3(0.185, 0.178, 0.160), vec3(0.265, 0.255, 0.230), one*near*0.6 + 0.4*n1.r)*(0.70 + 0.50*n2.g)*(0.86 + 0.28*n3.g); c *= 1.0 - 0.6*j; c = mix(c, mix(vec3(0.050, 0.070, 0.022), vec3(0.115, 0.115, 0.045), n2.r)*(0.6 + 0.8*n3.b), clamp(weed, 0.0, 1.0)*0.9); h = n3.g*0.003 - 0.012*j + 0.03*weed*n3.b; }
	else { vec2 q = p; float band = max(comb(p.x + 0.3, 6.0, 0.6, w2.x), comb(p.y + 0.3, 6.0, 0.6, w2.y)), j = slab(p, vec2(0.90, 0.60), 0.010, w2, 0.5, one); vec3 pale = mix(vec3(0.270, 0.255, 0.225), vec3(0.350, 0.330, 0.295), one*near + 0.5*(1.0 - near)); float j2 = slab(p, vec2(0.20, 0.20), 0.018, w2, 0.5, one); c = mix(pale, mix(vec3(0.130, 0.122, 0.115), vec3(0.20, 0.188, 0.175), one), band)*(0.80 + 0.38*n1.r)*(0.90 + 0.2*n2.g); j = mix(j, j2, band); c *= 1.0 - 0.5*j; h = -0.007*j + n3.g*0.001; c = mix(c, vec3(0.10), 0.14*smoothstep(0.80, 0.86, texture(noise, p/3.1).b)*smoothstep(0.45, 0.6, n0.g)); rough = 0.8; spec = 0.35; }
	float damp = smoothstep(0.60, 0.72, n0.r*0.7 + n1.r*0.3)*step(float(k), 6.5)*0.35; c *= 1.0 - damp*0.5; rough = mix(rough, 0.45, damp); // morning damp in hollows
	vec3 n = normalize(NORMAL); vec3 rough_ = bump(n, VERTEX, h*near); if (near > 0.0) n = rough_; if (k != 7 && k != 4 && k != 11) c *= mix(0.70, 1.0, smoothstep(0.35, 0.75, sky)); // dirt gathers along walls
	ALBEDO = c; NORMAL = n; ROUGHNESS = rough; SPECULAR = spec; EMISSION = glow; AO = mix(k == 11 ? 0.42 : 0.28, 1.0, sky); AO_LIGHT_AFFECT = 0.0;
}
