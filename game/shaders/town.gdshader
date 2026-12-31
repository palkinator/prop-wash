// Everything large in the city that is not a front: LOOK 0 roof tiles, 1 flat roof, 2 concrete, 3 cut stone, 4 standing seam sheet, 5 ballast with sleepers, 6 brick, 7 painted or plastered, 8 roof glazing, 9 parapet cap
shader_type spatial;
#include "res://game/shaders/town.gdshaderinc"
varying flat vec4 a;
varying flat vec4 b;
varying flat vec4 ink;
void vertex() { a = CUSTOM0; b = CUSTOM1; ink = COLOR; wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	away = -VERTEX.z; vec4 lm = texture(lamp, UV2); bake = lm.r; inset = 1.0; shine = 0.0; float sky = lm.g, w = max(fwidth(UV.x), fwidth(UV.y)), wx = max(fwidth(UV.x), 1e-4), wy = max(fwidth(UV.y), 1e-4), near = 1.0 - smoothstep(0.015, 0.08, w); vec2 uv = UV; vec3 c = ink.rgb*ink.rgb, n = normalize(NORMAL), glow = vec3(0.0); float h = 0.0, id = ink.a, rough = 0.9, spec = 0.3;
	vec4 n1 = texture(noise, uv/8.7 + id), n2 = texture(noise, uv/1.3 + id*3.0);
#if LOOK == 0 // rounded tiles in rows; a: width of the roof, length of the slope, bays, number for the roof windows
	vec2 k = vec2(0.22, 0.34); float row = floor(uv.y/k.y), xx = uv.x/k.x, col = floor(xx), one = hash21(vec2(col + id*50.0, row)); vec2 f = vec2(fract(xx), fract(uv.y/k.y)); float round_ = sqrt(max(0.0, 1.0 - pow(2.0*f.x - 1.0, 2.0))), fine = 1.0 - smoothstep(0.03, 0.12, w);
	c *= mix(1.0, 0.70 + 0.55*one, fine)*(0.78 + 0.45*n1.r); c = mix(c, vec3(0.085, 0.085, 0.060), smoothstep(0.50, 0.75, n1.g*0.6 + n2.g*0.4)*0.55); c *= mix(0.86, mix(0.45, 1.05, round_)*(0.55 + 0.45*smoothstep(0.0, 0.16, f.y)), fine); h = round_*0.030 + (1.0 - f.y)*0.022; rough = 0.8;
	float bw = a.x/max(a.z, 1.0), i = floor(uv.x/bw), pick = hash21(vec2(i + a.w*77.0, a.w*13.0)); vec2 q = abs(vec2(uv.x - (i + 0.5)*bw, uv.y - a.y*0.42)) - vec2(0.42, 0.62); float e = max(q.x, q.y); // roof windows
	if (pick < 0.42 && a.z > 0.5) { float out_ = span(e, -9.0, 0.10, w), pane = span(e, -9.0, 0.0, w); c = mix(c, vec3(0.10, 0.10, 0.10), out_); if (e > 0.0) h = mix(h, 0.10, out_); else h = 0.06; if (pane > 0.0) { vec3 r = (INV_VIEW_MATRIX*vec4(reflect(-VIEW, n), 0.0)).xyz; float fr = mix(0.10, 0.9, pow(1.0 - clamp(dot(n, VIEW), 0.0, 1.0), 5.0)); c = mix(c, vec3(0.03), pane); glow = heaven(r)*fr*pane; shine = 700.0*pane; } }
#elif LOOK == 1 // roofing felt in lanes of 1 m, gravel in places, puddles that have dried
	float seam = comb(uv.x, 1.0, 0.05, wx), cross_ = comb(uv.y + floor(uv.x)*2.7, 7.5, 0.06, wy), stones = texture(noise, uv*2.3).b, dry = smoothstep(0.45, 0.62, n1.r); c *= (0.80 + 0.35*n1.g)*(0.85 + 0.3*n2.g); if (id > 0.5) { c = mix(c, vec3(0.27, 0.26, 0.24)*(0.45 + 0.9*stones), 0.8); h = stones*0.02; } else { c *= 1.0 - 0.28*max(seam, cross_); h = 0.006*max(seam, cross_) + n2.g*0.002; } c = mix(c, c*1.35 + 0.01, dry*0.4); vec2 e = vec2(a.x, a.y); float rim = min(min(uv.x, e.x - uv.x), min(uv.y, e.y - uv.y)); c *= mix(0.62, 1.0, smoothstep(0.0, 1.1, rim + n1.g*0.4));
#elif LOOK == 2 // concrete: boards or panels, holes of the ties, stains
	float px = comb(uv.x, 2.4, 0.012, wx), py = comb(uv.y, 1.2, 0.012, wy); vec2 t = abs(vec2(mod(uv.x, 1.2) - 0.6, mod(uv.y, 1.2) - 0.6)); float hole = (1.0 - smoothstep(0.012, 0.02, length(t)))*near*(1.0 - b.x), drip = texture(noise, vec2(uv.x/1.9, uv.y/14.0) + id*7.0).g; c *= (0.84 + 0.30*n1.r)*(0.90 + 0.20*n2.g); c *= 1.0 - 0.30*max(px, py)*(1.0 - b.x) - 0.5*hole; c *= 1.0 - 0.18*smoothstep(0.45, 0.75, b.x > 0.5 ? n1.g : drip); h = -0.004*max(px, py)*(1.0 - b.x) - 0.01*hole + n2.g*0.0015;
	if (a.x > 0.5 && b.x > 0.5 && dot(NORMAL, (VIEW_MATRIX*vec4(0.0, 1.0, 0.0, 0.0)).xyz) > 0.5) { float bay = comb(wp.x + 108.0, 2.5, 0.10, max(fwidth(wp.x), 1e-4)), aisle = abs(mod(-wp.z - 52.0, 14.0) - 7.0); c = mix(c, vec3(0.55), bay*step(4.0, aisle)*0.75*smoothstep(0.30, 0.45, n2.g + 0.1)); c = mix(c, vec3(0.05), 0.22*smoothstep(0.62, 0.75, n1.b)*smoothstep(0.50, 0.62, texture(noise, uv/19.0).r)*smoothstep(4.0, 5.0, aisle)); } // parking bays, oil
#elif LOOK == 3 // cut stone in courses of 0.4 m
	float row = floor(uv.y/0.40), off = hash21(vec2(row, 3.0)), len = 0.75 + 0.5*hash21(vec2(row, 8.0)), jx = comb(uv.x + off*len, len, 0.014, wx), jy = comb(uv.y, 0.40, 0.014, wy), one = hash21(vec2(floor((uv.x + off*len)/len), row)); if (b.x > 0.5) jy = comb(uv.y, 1.5, 0.014, wy); c *= mix(1.0, 0.74 + 0.5*one, near*0.6 + 0.4*(1.0 - smoothstep(0.1, 0.4, w)))*(0.80 + 0.35*n1.r)*(0.80 + 0.4*n2.g); c = mix(c, vec3(0.10, 0.095, 0.085), 0.8*max(jx, jy)); h = -0.012*max(jx, jy) + n2.g*0.008; float wet = smoothstep(-3.0, -3.8, wp.y + (n1.g - 0.5)*0.9); c = mix(c, c*vec3(0.32, 0.38, 0.28), wet); c = mix(c, vec3(0.10, 0.12, 0.05), 0.4*smoothstep(0.55, 0.75, n1.g)*step(wp.y, 0.1)); rough = mix(0.9, 0.4, wet);
#elif LOOK == 4 // sheet with standing seams every 0.55 m
	float e = mod(uv.x, 0.55), seam = comb(uv.x, 0.55, 0.035, wx); c *= (0.82 + 0.3*n1.r)*(0.94 + 0.12*n2.g)*mix(1.0, 0.92 + 0.16*hash21(vec2(floor(uv.x/0.55), id)), near); c *= 1.0 - 0.3*comb(uv.x - 0.035, 0.55, 0.04, wx) + 0.2*seam; h = 0.03*seam; rough = 0.5; spec = 0.5; c = mix(c, vec3(0.16, 0.08, 0.04), 0.35*smoothstep(0.60, 0.78, n1.g*0.6 + n2.r*0.4));
#elif LOOK == 5 // ballast; the track runs along x in the middle, sleepers every 0.6 m
	float stones = texture(noise, uv*1.9).b, big = texture(noise, uv*1.1 + 0.3).b, v = uv.y - 4.2; c = vec3(0.21, 0.19, 0.17)*(0.35 + 0.95*stones)*(0.7 + 0.5*n1.r); h = 0.05*stones; float sl = comb(uv.x, 0.6, 0.25, wx)*span(abs(v), -1.0, 1.25, wy); c = mix(c, vec3(0.30, 0.29, 0.27)*(0.8 + 0.4*n2.g), sl); h = mix(h, 0.05, sl); c = mix(c, c*vec3(0.75, 0.58, 0.45), exp(-pow((abs(v) - 0.72)*2.2, 2.0))*0.7);
#elif LOOK == 6
	vec2 k = vec2(0.25, 0.077); float line = floor(uv.y/k.y), odd = mod(line, 2.0)*0.5; float one = hash21(vec2(floor(uv.x/k.x + odd), line)), j = max(comb(uv.y, k.y, 0.012, wy), comb(uv.x + odd*k.x, k.x, 0.011, wx)); c *= mix(1.0, 0.72 + 0.52*one, near)*(0.8 + 0.35*n1.r); c = mix(c, vec3(0.33, 0.31, 0.28), j*0.7); h = -0.006*j; c = mix(c, vec3(0.05), smoothstep(b.w - 3.0, b.w, uv.y)*0.5*b.z);
#elif LOOK == 7
	c *= (0.88 + 0.2*n1.r)*(0.95 + 0.1*n2.g); h = n2.g*0.0012; c *= 1.0 - 0.18*smoothstep(0.5, 0.75, texture(noise, vec2(uv.x/1.9, uv.y/14.0) + id*7.0).g);
#elif LOOK == 8 // glazing in bars; seen from below the sky shines through
	float bars = max(comb(uv.x, 0.75, 0.05, wx), comb(uv.y, 2.1, 0.06, wy)); vec3 r = (INV_VIEW_MATRIX*vec4(reflect(-VIEW, n), 0.0)).xyz, thr = (INV_VIEW_MATRIX*vec4(-VIEW, 0.0)).xyz; float f = mix(0.12, 0.9, pow(1.0 - clamp(dot(n, VIEW), 0.0, 1.0), 5.0)); if (b.y > 0.5) { c = mix(vec3(0.02), vec3(0.10, 0.14, 0.12), bars); glow = heaven(normalize(thr + vec3(0.0, 0.25, 0.0)))*0.55*vec3(0.88, 0.95, 0.92)*(0.75 + 0.35*n1.r)*(1.0 - bars); } else { c = mix(vec3(0.05, 0.06, 0.06), vec3(0.12, 0.16, 0.14), bars); glow = heaven(r)*f*(1.0 - bars); shine = 500.0*(1.0 - bars); }
#else
	c *= (0.85 + 0.25*n1.r)*(0.92 + 0.16*n2.g); c *= 1.0 - 0.35*comb(uv.x, 2.0, 0.015, wx); rough = 0.6;
#endif
	float under = -dot(n, (VIEW_MATRIX*vec4(0.0, 1.0, 0.0, 0.0)).xyz); if (under > 0.5) glow += c*vec3(0.20, 0.185, 0.16)*(0.25 + 0.75*sky); // ceilings get what the sunny ground throws back
	if (near > 0.0) n = bump(n, VERTEX, h*near); ALBEDO = c; NORMAL = n; ROUGHNESS = rough; SPECULAR = spec; EMISSION = glow; AO = mix(0.32, 1.0, sky); AO_LIGHT_AFFECT = 0.0;
}
