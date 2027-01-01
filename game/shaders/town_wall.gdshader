// Fronts of the houses. Windows are not modelled: every pixel follows its line of sight into the recess of the window, so that reveals, frames and rooms move as they should when one flies past.
// Variants: OLD plaster, FLATS panels, GLASS curtain wall, BRICK works and warehouses, PLAIN_WALL podium, CHURCH. A window is always whole: the bays are counted from the width of the wall.
shader_type spatial;
#include "res://game/shaders/town.gdshaderinc"
varying flat vec4 a;   // width of the wall, number of bays, height of the first row, height of a row
varying flat vec4 b;   // number of rows, random number, sort: 0 upper floors, 1 ground floor on a street, 2 ground floor on a yard, 3 gable, 4 blank; top of the wall
varying flat vec4 ink;
varying vec3 tx;       // to the right along the wall, seen from outside

void vertex() { a = CUSTOM0; b = CUSTOM1; ink = COLOR; tx = (VIEW_MATRIX*vec4(cross(vec3(0.0, 1.0, 0.0), NORMAL), 0.0)).xyz; wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }

float lines(vec2 q, vec2 h, vec2 at, float t, float w) { return max(span(q.x, at.x - t, at.x + t, w), span(q.y, at.y - t, at.y + t, w)); }

void fragment() {
	away = -VERTEX.z; vec2 uv = UV; vec4 lm = texture(lamp, UV2); bake = lm.r; inset = 1.0; shine = 0.0; float sky = lm.g;
	vec3 N = normalize(NORMAL), T = normalize(tx), B = normalize(cross(N, T)); vec3 e = vec3(dot(VIEW, T), dot(VIEW, B), max(dot(VIEW, N), 0.06)), s = (VIEW_MATRIX*vec4(wash_sun, 0.0)).xyz; s = vec3(dot(s, T), dot(s, B), dot(s, N));
	float w = max(fwidth(uv.x), fwidth(uv.y)), wx = max(fwidth(uv.x), 1e-4), wy = max(fwidth(uv.y), 1e-4), near = 1.0 - smoothstep(0.02, 0.10, w), seed = b.y; int sort = int(b.z + 0.5);
	vec4 n1 = texture(noise, uv/vec2(7.3, 9.1) + seed), n2 = texture(noise, uv/1.13 + seed*3.0), n3 = texture(noise, vec2(uv.x/1.1, uv.y/17.0) + seed*7.0); float grit = texture(noise, uv*4.7 + seed).g - 0.5;
	vec3 c = ink.rgb*ink.rgb; float rough = 0.9, spec = 0.3, relief = 0.0, hole = 0.0, glass = 0.0; vec3 look = vec3(0.0), nn = vec3(0.0, 0.0, 1.0), glow = vec3(0.0); float deep = 0.0;
	float bays = a.y, bw = a.x/max(bays, 1.0), i = clamp(floor(uv.x/bw), 0.0, max(bays - 1.0, 0.0)), x = uv.x - (i + 0.5)*bw, row = floor((uv.y - a.z)/a.w), y = uv.y - a.z - row*a.w; bool in_ = bays > 0.5 && row >= 0.0 && row < b.x;
	float r1 = hash21(vec2(i + seed*91.0, row + seed*17.0)), r2 = fract(r1*57.31), r3 = fract(r1*913.7);
	vec2 mid = vec2(0.0), half_ = vec2(0.0); float d = 0.16; int kind = 0; // kind of opening: 0 window, 1 shop, 2 door, 3 gate or shutter, 4 glazed loggia, 5 lancet, 6 pane of the curtain wall, 7 works window

#if defined(OLD)
	if (in_ && sort == 0) { half_ = vec2(min(0.56, bw*0.30), 0.86); mid = vec2(0.0, 0.88 + 0.86); }
	else if (in_ && sort == 1) { if (r1 < 0.24) { kind = 2; half_ = vec2(0.62, 1.42); mid.y = 1.43; d = 0.30; } else { kind = 1; half_ = vec2(bw*0.5 - 0.42, 1.28); mid.y = 0.46 + 1.28; d = 0.22; } }
	else if (in_ && sort == 2) { if (r1 < 0.16) { kind = 2; half_ = vec2(0.58, 1.25); mid.y = 1.26; d = 0.24; } else { half_ = vec2(min(0.56, bw*0.30), 0.80); mid = vec2(0.0, 1.10 + 0.80); } }
	else if (sort == 3) { float k = clamp(floor((uv.x - 0.5*a.x)/1.7 + 0.5), -1.0, 1.0); x = uv.x - 0.5*a.x - k*1.7; y = uv.y - a.z; half_ = vec2(0.36, 0.52); mid.y = 0.62 + 0.52; r1 = h11(k + seed*40.0); in_ = true; }
	c *= 0.90 + 0.16*n1.r + 0.08*n2.g; relief = n2.g*0.0014 + n1.g*0.002 + grit*0.0016*near; c *= 1.0 + 0.16*grit*near;
	float worn = smoothstep(0.62, 0.72, n1.g*0.55 + n1.r*0.45 + 0.10*smoothstep(1.6, 0.0, uv.y)); c = mix(c, vec3(0.34, 0.30, 0.25)*(0.8 + 0.4*n2.g), worn*0.35); relief -= worn*0.004;
	c *= 1.0 - 0.09*smoothstep(0.45, 0.75, n3.g)*smoothstep(0.0, 6.0, uv.y); // streaks of rain
	if (sort != 3) { float base = span(uv.y, -1.0, 0.75, wy); c = mix(c, vec3(0.20, 0.19, 0.18)*(0.8 + 0.4*n2.r), base*0.85); }
	if (sort == 1 && seed > 0.35) { float j = comb(uv.y - 0.75, 0.42, 0.03, wy)*step(0.75, uv.y)*step(uv.y, 4.2); c *= 1.0 - 0.35*j; relief -= 0.012*j; } // rusticated ground floor
	if (in_ && kind == 0) { // plaster band round the window, a cornice over it in some houses
		vec2 q = abs(vec2(x, y) - mid) - half_; float band = span(max(q.x, q.y), -0.5, 0.13, w), trim = band; if (seed > 0.45 && sort == 0) trim = max(trim, span(abs(x), -0.1, half_.x + 0.22, wx)*span(y - mid.y - half_.y, 0.16, 0.30, wy)); c = mix(c, mix(c*1.25, vec3(0.62, 0.60, 0.55), 0.6), trim*0.8); relief += 0.02*trim;
		c *= 1.0 - 0.35*span(abs(x), -0.1, half_.x + 0.20, wx)*smoothstep(0.55, 0.0, mid.y - half_.y - 0.10 - y)*step(y, mid.y - half_.y - 0.10)*(0.4 + n3.g); // dirt below the sill
	}
#elif defined(FLATS)
	float col = mod(i + floor(seed*3.0), 3.0); bool side = a.x < 16.0; float jx = comb(uv.x + 0.012, bw, 0.024, wx), jy = comb(uv.y - a.z + 0.012, a.w, 0.024, wy); vec2 pid = vec2(i, row);
	if (in_ && sort == 0) { if (side) { if (abs(i + 0.5 - bays*0.5) < 1.0) { half_ = vec2(0.42, 0.62); mid.y = 0.95 + 0.62; } } else if (col < 0.5) { kind = 4; half_ = vec2(bw*0.5 - 0.10, 1.32); mid.y = 0.12 + 1.32; d = 1.15; } else { half_ = vec2(min(1.02, bw*0.36), 0.70); mid.y = 0.86 + 0.70; d = 0.12; } }
	else if (in_ && sort > 0 && !side) { if (mod(i + floor(seed*3.0), 6.0) < 0.5) { kind = 2; half_ = vec2(0.95, 1.22); mid.y = 1.24; d = 0.5; } else { half_ = vec2(0.55, 0.26); mid.y = 2.05; } }
	c *= 0.93 + 0.10*hash21(pid + seed) + 0.10*(n1.r - 0.5) + 0.06*n2.g; float stripe = !side && sort == 0 && col > 1.5 ? 1.0 : 0.0; vec3 tone = seed < 0.33 ? vec3(0.42, 0.20, 0.12) : seed < 0.66 ? vec3(0.20, 0.27, 0.30) : vec3(0.44, 0.33, 0.14); c = mix(c, tone*(0.85 + 0.3*n2.g), 0.72*stripe*span(y, 0.0, 0.86, wy)); if (side) c = mix(c, tone*0.9, 0.7*span(abs(uv.x - 0.5*a.x), 1.9, 2.5, wx));
	c *= 1.0 - 0.45*max(jx, jy); relief = n2.g*0.0010 - 0.010*max(jx, jy); c *= (1.0 - 0.11*smoothstep(0.48, 0.75, n3.g))*(1.0 + 0.2*grit*near); if (sort > 0) c = mix(c, vec3(0.19, 0.185, 0.18)*(0.8 + 0.4*n2.g), 0.8*span(uv.y, -1.0, 1.0, wy));
#elif defined(GLASS)
	kind = 6; d = 0.07; if (in_) { half_ = vec2(bw*0.5 - 0.030, a.w*0.5 - 0.035); mid.y = a.w*0.5; } c = vec3(0.30, 0.31, 0.32)*(0.9 + 0.2*n2.g); rough = 0.35; spec = 0.6; if (sort == 1 && in_) { kind = 1; d = 0.10; if (abs(uv.x - 0.5*a.x) < 0.5*bw + 0.01) kind = 2; }
#elif defined(BRICK)
	vec2 k = vec2(0.25, 0.077); float line = floor(uv.y/k.y), odd = mod(line, 2.0)*0.5, bx = uv.x/k.x + odd; float one = hash21(vec2(floor(bx), line)); float jh = comb(uv.y, k.y, 0.012, wy), jv = comb(uv.x + odd*k.x, k.x, 0.011, wx), j = max(jh, jv), fine = 1.0 - smoothstep(0.02, 0.09, w);
	c *= mix(1.0, 0.72 + 0.52*one, fine)*(0.86 + 0.28*n1.r)*(0.9 + 0.2*n2.g); c = mix(c, vec3(0.33, 0.31, 0.28)*(0.8 + 0.3*n2.r), j*0.75); relief = -0.006*j + n2.g*0.0015 + one*0.002*fine; c = mix(c, c*vec3(0.55, 0.55, 0.58), smoothstep(0.50, 0.75, n3.g*0.6 + n1.g*0.4)*0.6);
	if (in_ && sort == 0) { kind = 7; half_ = vec2(min(1.25, bw*0.34), min(1.45, a.w*0.36)); mid.y = 0.95 + half_.y; d = 0.24; } else if (in_ && sort > 0) { if (r1 < 0.30 && bw > 3.6) { kind = 3; half_ = vec2(1.45, 1.55); mid.y = 1.56; d = 0.35; } else { kind = 7; half_ = vec2(min(1.25, bw*0.34), 1.15); mid.y = 1.15 + half_.y; d = 0.24; } } else if (sort == 3) { x = uv.x - 0.5*a.x; y = uv.y - a.z; kind = 7; half_ = vec2(0.8, 0.9); mid.y = 0.8 + 0.9; in_ = true; }
	if (bays > 0.5) { float p = span(abs(abs(x) - 0.5*bw), -1.0, 0.32, wx)*(sort == 3 ? 0.0 : 1.0), edge = span(abs(abs(x) - 0.5*bw), 0.30, 0.36, wx); c *= 1.0 - 0.35*edge*(sort == 3 ? 0.0 : 1.0); relief += 0.08*p; }
	if (in_) { vec2 q = vec2(abs(x) - half_.x, y - mid.y); float lintel = span(q.x, -9.0, 0.16, wx)*span(q.y, half_.y, half_.y + 0.24, wy); c = mix(c, vec3(0.40, 0.385, 0.36)*(0.85 + 0.3*n2.g), lintel); relief += 0.01*lintel; }
#elif defined(CHURCH)
	c *= 0.88 + 0.2*n1.r + 0.10*n2.g; relief = n2.g*0.0016 + n1.g*0.003; c *= (1.0 - 0.10*smoothstep(0.42, 0.75, n3.g))*(1.0 + 0.16*grit*near); float q0 = min(uv.x, a.x - uv.x), quoin = span(q0, -1.0, 0.45 + 0.18*step(0.5, fract(uv.y/0.8)), wx), jq = comb(uv.y, 0.40, 0.02, wy); c = mix(c, vec3(0.46, 0.42, 0.34)*(0.85 + 0.3*n2.g)*(1.0 - 0.4*jq), quoin*0.8); relief += 0.02*quoin; c = mix(c, vec3(0.30, 0.28, 0.25)*(0.8 + 0.4*n2.g), span(uv.y, -1.0, 1.1, wy)*0.9);
	if (in_) { kind = 5; half_ = vec2(min(0.75, bw*0.25), a.w*0.36); mid.y = a.w*0.50; d = 0.35; }
#else
	c *= 0.90 + 0.14*n1.r + 0.06*n2.g; float jx2 = comb(uv.x + 0.008, 1.5, 0.016, wx), jy2 = comb(uv.y + 0.3, 1.0, 0.016, wy); c *= 1.0 - 0.4*max(jx2, jy2); relief = -0.008*max(jx2, jy2); c *= 1.0 - 0.2*smoothstep(0.5, 0.75, n3.g);
	if (in_ && sort != 4) { half_ = vec2(bw*0.5 - 0.12, 0.75); mid.y = 0.95 + 0.75; d = 0.14; if (sort > 0) { kind = r1 < 0.2 ? 2 : 1; half_ = kind == 2 ? vec2(0.85, 1.25) : vec2(bw*0.5 - 0.30, 1.30); mid.y = half_.y + (kind == 2 ? 0.01 : 0.40); d = 0.2; } }
#endif

	vec2 p = vec2(x, y) - mid; if (in_ && half_.x > 0.05) {
		float ax = span(p.x, -half_.x, half_.x, wx), ay = span(p.y, -half_.y, half_.y, wy); hole = ax*ay;
#ifdef CHURCH
		{ float arch = half_.x*1.7, over = p.y - (half_.y - arch); if (over > 0.0) { float rr = length(vec2(abs(p.x) + half_.x*0.6, over)) - half_.x*1.6; hole = min(hole, clamp(0.5 - rr/w, 0.0, 1.0)); } }
#elif defined(BRICK)
		{ float over = p.y - (half_.y - 0.28); if (over > 0.0 && kind == 7) { float rr = p.x*p.x/(half_.x*half_.x)*0.28 + over - 0.28; hole = min(hole, clamp(0.5 - rr/w, 0.0, 1.0)); } }
#endif
	}
	if (hole > 0.0) {
		p = clamp(p, -half_ + 0.001, half_ - 0.001); float dd = d*(1.0 - smoothstep(0.12, 0.45, w)); if (kind == 4) dd = 0.03; vec2 q = p; float back = 1.0, in2 = dd; vec3 rn = vec3(0.0, 0.0, 1.0);
#ifndef PLAIN
		if (dd > 0.004) { vec2 k = -e.xy/e.z, sg = vec2(k.x < 0.0 ? -1.0 : 1.0, k.y < 0.0 ? -1.0 : 1.0), t = (half_*sg - p)/(sign(sg)*max(abs(k), vec2(1e-4))); float m = min(t.x, t.y); if (m < dd) { back = 0.0; in2 = m; q = p + k*m; rn = t.x < t.y ? vec3(-sg.x, 0.0, 0.0) : vec3(0.0, -sg.y, 0.0); } else q = p + k*dd; }
#endif
		float ws = w + 0.015; vec2 o = q + s.xy/max(s.z, 0.05)*in2; float sunny = s.z > 0.0 ? clamp((half_.x - abs(o.x))/ws + 0.5, 0.0, 1.0)*clamp((half_.y - o.y)/ws + 0.5, 0.0, 1.0)*clamp((half_.y + o.y)/ws + 0.5, 0.0, 1.0) : 0.0;
		vec3 frame = kind == 7 || kind == 6 ? vec3(0.045, 0.05, 0.05) : seed > 0.6 && kind != 4 ? vec3(0.13, 0.075, 0.04) : vec3(0.62, 0.62, 0.60), room = vec3(0.020, 0.020, 0.022); float bars = 0.0, sheet = 0.0; vec3 cloth = vec3(0.5); vec2 g = abs(q) - half_;
		if (kind == 0) { bars = max(span(max(g.x, g.y), -0.065, 1.0, w), span(q.x, -0.045, 0.045, wx)*step(0.35, half_.x)); 
#ifdef OLD
			bars = max(bars, span(q.y, half_.y*0.42, half_.y*0.42 + 0.07, wy)*step(0.7, half_.y));
#endif
		} else if (kind == 1) { bars = max(span(max(g.x, g.y), -0.07, 1.0, w), comb(q.x + half_.x, max(half_.x, 1.2), 0.06, wx)); }
		else if (kind == 4) { bars = max(comb(q.x + half_.x, half_.x*0.5, 0.05, wx), max(span(q.y, -0.33, -0.26, wy), span(max(g.x, g.y), -0.05, 1.0, w))); }
		else if (kind == 5) { bars = max(span(q.x, -0.06, 0.06, wx), comb(q.y + half_.y, 1.1, 0.05, wy)); frame = vec3(0.30, 0.27, 0.22); }
		else if (kind == 6) { bars = 0.0; }
		else if (kind == 7) { bars = max(max(comb(q.x + half_.x, half_.x*2.0/5.0, 0.035, wx), comb(q.y + half_.y, 0.42, 0.035, wy)), span(max(g.x, g.y), -0.06, 1.0, w)); }
		// what is behind the glass
		if (kind == 0 || kind == 4) { float part = r2*0.9, fold = 0.75 + 0.25*sin(q.x*46.0 + r1*9.0 + 2.0*sin(q.x*13.0)); sheet = r3 < 0.62 ? smoothstep(part*half_.x - 0.03, part*half_.x + 0.03, abs(q.x)) : r3 < 0.80 ? step(half_.y*(1.0 - 2.0*r2), q.y) : 0.0; cloth = mix(vec3(0.42, 0.41, 0.38), r1 < 0.3 ? vec3(0.30, 0.17, 0.10) : vec3(0.36, 0.38, 0.38), r2)*(r3 < 0.62 ? fold : 0.9 - 0.25*comb(q.y, 0.05, 0.02, wy)); }
#ifndef PLAIN
		if (back > 0.5 && (kind == 1 || kind == 6 || kind == 4 || kind == 2)) { // the room: a box behind the glass
			vec3 dir = vec3(-e.xy/e.z, 1.0); vec2 rh = kind == 6 ? vec2(bw*1.5, half_.y) : vec2(half_.x, half_.y); float cell = kind == 6 ? (mod(i, 3.0) - 1.0)*bw : 0.0, rd = kind == 4 ? 1.1 : kind == 6 ? 5.0 : 3.6; vec3 at = vec3(q.x + cell, q.y, 0.0); vec2 sg = vec2(dir.x < 0.0 ? -1.0 : 1.0, dir.y < 0.0 ? -1.0 : 1.0), t = (rh*sg - at.xy)/(sg*max(abs(dir.xy), vec2(1e-4))); float m = min(min(t.x, t.y), rd); vec3 h = at + dir*m; float dim = exp(-m*0.35)*0.5 + 0.12; float id = hash21(vec2(floor((i + (kind == 6 ? 0.0 : 0.0))/(kind == 6 ? 3.0 : 1.0)) + seed*31.0, row));
			if (m == rd) { room = kind == 4 ? ink.rgb*ink.rgb*0.55 : mix(vec3(0.16, 0.15, 0.13), vec3(0.10, 0.09, 0.08), id); if (kind == 1) { float shelf = comb(h.y + half_.y, 0.55, 0.05, 0.02), goods = hash21(vec2(floor(h.x/0.16), floor((h.y + half_.y)/0.55)) + id*9.0); room = mix(vec3(0.10, 0.07, 0.05) + 0.22*vec3(fract(goods*3.1), fract(goods*7.7), fract(goods*13.3))*step(fract((h.y + half_.y)/0.55), 0.35 + 0.5*goods), vec3(0.20, 0.17, 0.13), shelf); } if (kind == 4) { vec2 dw = abs(vec2(h.x + half_.x*0.35, h.y + 0.12)) - vec2(0.45, 1.05); if (max(dw.x, dw.y) < 0.0) room = vec3(0.03); } }
			else if (t.y < t.x) { room = dir.y > 0.0 ? vec3(0.34, 0.34, 0.32) : vec3(0.10, 0.085, 0.07); if (dir.y > 0.0 && kind != 4) { vec2 lp = fract(vec2(h.x/1.5, h.z/1.8)) - 0.5; float on = step(max(abs(lp.x)*0.5, abs(lp.y)), 0.09)*step(kind == 6 ? 0.80 : 0.35, id); glow = vec3(1.0, 0.92, 0.78)*on*0.55; } }
			else room = vec3(0.22, 0.20, 0.18); room *= dim*(kind == 4 ? 1.6 : 1.0) + (id > (kind == 6 ? 0.80 : 0.35) && kind != 4 ? 0.12 : 0.0); if (kind == 4) { sheet *= 0.0; }
		}
#endif
		if (kind == 0 && r1 < 0.07) glow = vec3(1.0, 0.62, 0.28)*0.16*(0.5 + 0.5*sheet); // somebody is up already
		if (kind == 2) { vec2 dg = vec2(abs(q.x), q.y); float leaf_ = max(span(max(g.x, g.y), -0.09, 1.0, w), span(q.x, -0.02, 0.02, wx)), low = 1.0 - span(q.y, half_.y*0.38, half_.y - 0.10, wy); vec3 wood = seed < 0.3 ? vec3(0.055, 0.11, 0.08) : seed < 0.7 ? vec3(0.15, 0.075, 0.035) : vec3(0.06, 0.08, 0.13);
#ifdef GLASS
			low = 0.0; wood = vec3(0.05);
#endif
			vec2 pn = abs(vec2(abs(q.x) - half_.x*0.5, mod(q.y + half_.y, 0.72) - 0.36)) - vec2(half_.x*0.30, 0.25); float cut = span(max(pn.x, pn.y), -0.03, 0.0, w); wood *= (0.8 + 0.4*texture(noise, q*vec2(6.0, 0.6) + seed).g)*(1.0 - 0.45*cut); bars = max(leaf_, low); frame = wood; }
		if (kind == 3) { float slat = comb(q.y, 0.11, 0.018, wy); bars = 1.0; frame = mix(seed < 0.5 ? vec3(0.10, 0.16, 0.14) : vec3(0.20, 0.21, 0.22), vec3(0.17, 0.08, 0.04), 0.5*smoothstep(0.5, 0.7, n1.g))*(1.0 - 0.5*slat); }
		if (kind == 4) { float sill = span(q.y, -9.0, -0.30, wy); vec3 tone2 = seed < 0.33 ? vec3(0.40, 0.21, 0.13) : seed < 0.66 ? vec3(0.24, 0.31, 0.34) : vec3(0.42, 0.34, 0.17); frame = mix(frame, tone2*(0.85 + 0.25*n2.g), sill*(1.0 - comb(q.x + half_.x, half_.x*0.5, 0.05, wx)*0.35)); bars = max(bars, sill); }
#ifdef GLASS
		if (kind == 6) { float sp = span(q.y, -9.0, -half_.y + 0.85, wy); room = mix(room, vec3(0.045, 0.055, 0.060), sp); glow *= 1.0 - sp; float blind = step(0.72, r1)*step(half_.y*(1.0 - 1.6*r2), q.y)*(1.0 - sp); room = mix(room, vec3(0.17, 0.17, 0.16), blind); glow *= 1.0 - blind; room *= vec3(0.62, 0.78, 0.80); glow *= vec3(0.75, 0.9, 0.85); }
#endif
		vec3 inside = mix(room, cloth*0.55, sheet*0.8); float pane = (1.0 - bars)*back; look = mix(mix(c*1.05 + 0.02, frame, back), inside, pane); glow *= pane; glass = pane*hole; deep = in2; inset = mix(1.0, sunny*mix(1.0, 0.35, pane), hole); nn = normalize(mix(vec3(0.0, 0.0, 1.0), rn, hole*(1.0 - back))); 
		float rim = min(half_.x - abs(q.x), half_.y - abs(q.y)); if (back > 0.5) sky *= mix(1.0, 0.45 + 0.55*smoothstep(0.0, 0.35, rim), hole*near); else sky *= mix(1.0, 0.75 - 0.4*in2/max(dd, 0.01), hole);
		c = mix(c, look, hole); relief *= 1.0 - hole; rough = mix(rough, mix(0.6, 0.05, pane), hole);
	}
	vec3 n = N; vec3 rough_ = bump(N, VERTEX, relief*near); if (near > 0.0) n = rough_; if (hole > 0.0) n = normalize(mix(n, T*nn.x + B*nn.y + N*nn.z, hole));
	c *= mix(0.72, 1.0, smoothstep(0.0, 0.5, uv.y + 0.2*n2.r)); // splashes and dirt at the foot
	if (glass > 0.01) { // every pane hangs a little differently
		vec2 tilt = (vec2(r2, r3) - 0.5)*0.010 + (n2.rg - 0.5)*0.004; 
#ifdef GLASS
		tilt = (vec2(hash21(vec2(i, row) + 3.0), hash21(vec2(i, row) + 9.0)) - 0.5)*0.0045 + (n1.rg - 0.5)*0.006;
#endif
		vec3 gn = normalize(N + T*tilt.x + B*tilt.y), r = reflect(-VIEW, gn); vec3 wr = (INV_VIEW_MATRIX*vec4(r, 0.0)).xyz; float f = pow(1.0 - clamp(dot(gn, VIEW), 0.0, 1.0), 5.0);
#ifdef GLASS
		f = mix(0.26, 1.0, f);
#else
		f = mix(0.09, 0.9, f);
#endif
		vec3 m = mirror(wp, wr); glow += m*f*glass; c *= 1.0 - f*glass; shine = glass > 0.5 ? 900.0 : 0.0; spec *= 1.0 - glass; }
	ALBEDO = c; NORMAL = n; ROUGHNESS = rough; SPECULAR = spec; EMISSION = glow; AO = mix(0.26, 1.0, sky); AO_LIGHT_AFFECT = 0.0;
}
