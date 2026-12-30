// Painted once, long before the game starts (Main --paint), into a picture of the whole sky: air (Rayleigh, Mie, ozone) and clouds followed step by step through the volume.
// x: direction around, 0..1 from +X towards +Z (Godot); y: height, see el(). rgb light, a how much of the sun gets through the clouds.
shader_type canvas_item;
render_mode blend_disabled, unshaded;
uniform vec3 sun = vec3(0.4, 0.46, -0.77);
uniform float cover = 0.45;
uniform vec2 band = vec2(0.0, 1.0); // which rows are painted now: one strip per frame, so that no graphics card is busy for too long
const float R0 = 6360.0, R1 = 6440.0, BASE = 1.25, TOP = 2.5; // km
const vec3 RAY = vec3(5.8e-3, 13.5e-3, 33.1e-3), OZ = vec3(0.65e-3, 1.88e-3, 0.085e-3); const float MIE = 5.5e-3;

vec3 h3(vec3 p) { p = fract(p*vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx)*p.zyx)*2.0 - 1.0; }
float gn(vec3 p) { vec3 i = floor(p), f = fract(p), u = f*f*f*(f*(f*6.0 - 15.0) + 10.0);
	return mix(mix(mix(dot(h3(i), f), dot(h3(i + vec3(1,0,0)), f - vec3(1,0,0)), u.x), mix(dot(h3(i + vec3(0,1,0)), f - vec3(0,1,0)), dot(h3(i + vec3(1,1,0)), f - vec3(1,1,0)), u.x), u.y),
		mix(mix(dot(h3(i + vec3(0,0,1)), f - vec3(0,0,1)), dot(h3(i + vec3(1,0,1)), f - vec3(1,0,1)), u.x), mix(dot(h3(i + vec3(0,1,1)), f - vec3(0,1,1)), dot(h3(i + vec3(1,1,1)), f - vec3(1,1,1)), u.x), u.y), u.z); }
float billow(vec3 p, int n) { float s = 0.0, a = 0.5, w = 0.0; for (int i = 0; i < n; i++) { s += a*(1.0 - 2.2*abs(gn(p))); w += a; a *= 0.52; p = p*2.03 + 7.1; } return s/w; }
float soft(vec3 p, int n) { float s = 0.0, a = 0.5; for (int i = 0; i < n; i++) { s += a*gn(p); a *= 0.5; p = p*2.03 + 3.7; } return s; }

float ball(vec3 o, vec3 d, float r) { float b = dot(o, d), c = dot(o, o) - r*r, h = b*b - c; return h < 0.0 ? -1.0 : -b + sqrt(h); }
vec3 depth_to(vec3 p, vec3 d) { float t = ball(p, d, R1), s = 0.0, m = 0.0, o = 0.0; for (int i = 0; i < 8; i++) { float h = length(p + d*(t*(float(i) + 0.5)/8.0)) - R0; s += exp(-h/8.0); m += exp(-h/1.2); o += max(0.0, 1.0 - abs(h - 25.0)/15.0); } return (RAY*s + MIE*1.1*m + OZ*o)*t/8.0; }
vec3 air(vec3 d, float len, out vec3 through) {
	vec3 o = vec3(0.0, R0 + 0.4, 0.0); float t = min(len, ball(o, d, R1)), mu = dot(d, sun); vec3 sum = vec3(0.0), tau = vec3(0.0);
	float g = 0.76, pr = 0.0597*(1.0 + mu*mu), pm = 0.1194*(1.0 - g*g)*(1.0 + mu*mu)/((2.0 + g*g)*pow(1.0 + g*g - 2.0*g*mu, 1.5)), was = 0.0;
	for (int i = 0; i < 24; i++) { float e = t*pow((float(i) + 1.0)/24.0, 2.0), dt = e - was; vec3 p = o + d*(was + dt*0.5); was = e; float h = length(p) - R0; vec3 sr = RAY*exp(-h/8.0)*dt; float sm = MIE*exp(-h/1.2)*dt;
		tau += sr + sm*1.1 + OZ*max(0.0, 1.0 - abs(h - 25.0)/15.0)*dt; vec3 a = exp(-tau - depth_to(p, sun)); sum += a*(sr*pr + sm*pm) + exp(-tau)*(sr*0.022 + sm*0.016); } // the last part stands in for light scattered more than once
	through = exp(-tau); return sum*20.0;
}

// heaps side by side: height of the tallest round top above this place, 0..1
float domes(vec2 p) { vec2 i = floor(p), f = fract(p); float m = 0.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); vec3 h = h3(vec3(i + g, 5.0))*0.5 + 0.5; vec2 r = g + h.xy - f; float R = 0.45 + 0.55*h.z; m = max(m, (R*R - dot(r, r))*(0.5 + 0.5*h.z)); } return pow(m, 0.80); }
float dens(vec3 p, int fine) {
	float h = (length(p + vec3(0.0, R0, 0.0)) - R0 - BASE)/(TOP - BASE); if (h < 0.0 || h > 1.0) return 0.0;
	vec2 q = p.xz + vec2(23.7, 11.3); float c = soft(vec3(q*0.40, 1.3), 3)*1.15 + soft(vec3(q*1.3, 4.1), 2)*0.40 + cover - 0.5; // where a cloud stands, and how strong it has grown
	vec3 s = sun*((BASE + 0.4)/sun.y); c -= 0.6*exp(-dot(p.xz - s.xz, p.xz - s.xz)/1.3); if (c < -0.02) return c; // keep the sun free. A negative answer tells how far away from a cloud this is
	vec3 w = vec3(gn(p*2.3), gn(p*2.3 + 5.1), gn(p*2.3 + 9.3))*0.30 + vec3(gn(p*6.1), gn(p*6.1 + 5.1)*0.7, gn(p*6.1 + 9.3))*0.11; q += w.xz; h += w.y*0.5; // the walls bulge, towers lean over
	float grown = pow(clamp((c + 0.02 + 0.10*gn(p*3.1 + 2.2) + 0.05*gn(p*7.3))/0.27, 0.0, 1.0), 0.72)*1.08, top = grown*(0.13 + 0.46*domes(q*0.80) + 0.32*domes(q*2.1 + 3.0)), low = smoothstep(-0.01, 0.05, h); if (h > top + 0.12*grown + 0.10) return (top - h)*0.35; if (h < top - 0.24) return low; // deep inside or well above: no detail needed
	top += grown*(fine > 2 ? 0.17*domes(q*5.2 + 7.0) : 0.05); float up = smoothstep(0.0, 0.15, h), b = billow(p*vec3(3.4, 3.8, 3.4) + w*3.0, max(fine - 1, 2)), x = (top - h)*5.5 - 0.10 + (b - 0.55)*1.5*up;
	if (fine > 3 && x > -0.2 && x < 1.0) x -= (1.0 - max(x, 0.0))*(0.25 + 1.1*soft(p*5.5 + w*5.0, 3) + 1.4*soft(p*15.0 + w*9.0, 5))*(0.35 + 0.65*up); // the edge frays
	return clamp(x*1.5, 0.0, 1.0)*low;
}
float hash_(vec2 p) { return fract(sin(dot(floor(p*vec2(6144.0, 1536.0)), vec2(12.9898, 78.233)))*43758.5453); }
float hg(float m, float g) { return 0.0796*(1.0 - g*g)/pow(1.0 + g*g - 2.0*g*m, 1.5); }

void fragment() {
	if (UV.y < band.x || UV.y >= band.y) discard;
	float t = 1.0 - UV.y, el = radians(-1.5 + 91.5*pow(t, 1.6)), az = UV.x*TAU; vec3 d = vec3(cos(el)*cos(az), sin(el), cos(el)*sin(az)), thru, dummy;
	vec3 up = normalize(vec3(d.x, max(d.y, 0.004), d.z)), sky = air(up, 1e5, thru), col = vec3(0.0); float left = 1.0, mu = dot(d, sun);
	vec3 sunc = exp(-depth_to(vec3(0.0, R0 + 1.6, 0.0), sun))*20.0;
	if (d.y > 0.012) {
		vec3 o = vec3(0.0, R0 + 0.4, 0.0); float t0 = ball(o, d, R0 + BASE), t1 = min(ball(o, d, R0 + TOP), t0 + 16.0), fine = 0.011 + t0*0.0008, rough = fine*2.4, s = t0 + rough*hash_(UV); float mean = 0.0, w = 0.0; int empty = 9;
		float ph = mix(hg(mu, 0.70), hg(mu, -0.15), 0.45) + 0.10*hg(mu, 0.95);
		for (int i = 0; i < 900 && left > 0.012 && s < t1; i++) { // long steps through clear air, short ones inside a cloud
			vec3 p = d*s + vec3(0.0, 0.4, 0.0); float a = dens(p, s < 9.0 ? 6 : 5); if (a <= 0.0) { empty++; s += empty > 6 ? max(rough, -a*0.55) : fine; continue; } if (empty > 6) { empty = 0; s -= rough*0.95; continue; } empty = 0;
			float od = 0.0, st = 0.040; vec3 q = p; for (int k = 0; k < 4; k++) { q += sun*st; od += max(dens(q, k < 2 ? 4 : 2), 0.0)*st; st *= 2.1; }
			float h = clamp((p.y - BASE)/(TOP - BASE), 0.0, 1.0), k = 42.0; vec3 lit = sunc*(exp(-od*k)*ph + 0.50*exp(-od*k*0.22)*0.0796 + 0.36*exp(-od*k*0.05)*0.0796)*2.7*(1.0 - 0.5*exp(-a*6.0));
			vec3 amb = mix(vec3(0.27, 0.29, 0.29), vec3(0.34, 0.46, 0.66), 0.2 + 0.8*h)*1.2; float e = exp(-a*k*fine), g = left*(1.0 - e); col += g*(lit + amb); mean += g*s; w += g; left *= e; s += fine;
		}
		if (w > 0.0) { float dist = mean/w; vec3 near = air(up, dist, dummy); vec3 th = exp(-(RAY*0.8 + MIE*0.7)*dist*1.3); col = col*th + (1.0 - left)*near*1.0; } // the air in front of the cloud
		float fade = smoothstep(0.012, 0.05, d.y); col *= fade; left = mix(1.0, left, fade);
		// thin high ice clouds
		float hi = ball(o, d, R0 + 8.5); vec2 c = (d*hi).xz; float ci = smoothstep(0.02, 0.5, soft(vec3(c.x*0.055 + soft(vec3(c*0.06, 2.0), 2)*1.4, c.y*0.12, 9.0), 6) + 0.06)*0.22*smoothstep(0.05, 0.3, d.y); sky = mix(sky, sunc*(0.05 + 0.35*hg(mu, 0.6)) + vec3(0.25, 0.32, 0.42), ci);
	}
	COLOR = vec4(sky*left + col, left);
}
