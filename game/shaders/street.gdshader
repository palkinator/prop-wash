// Vehicles and everything that stands in the streets, also the things of the games. One material for all: UV2.x says what a face is made of, UV2.y how open it is to the sky, INSTANCE_CUSTOM: x colour of the body (index), y state (traffic light, brake lamps), z sun from far away 0..1, w random number.
shader_type spatial;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 body[32];
varying vec3 ink;
varying flat int what;
varying flat vec4 inst;

// number plates: two letters, three digits, two letters of 3 by 5 points; made up from the random number, none of them is a real one
const int glyph[22] = int[22](31599, 11415, 29671, 29647, 23497, 31183, 31215, 29257, 31727, 31695, 11245, 23533, 23469, 18727, 24429, 31015, 31143, 31716, 29842, 23407, 23213, 29351);
float sign_at(vec2 p, float seed) { // p 0..1
	float x = p.x*9.6 - 0.35, i = floor(x); vec2 q = vec2(fract(x)*1.35, (p.y - 0.17)/0.66); if (i < 0.0 || i > 8.0 || i == 2.0 || i == 6.0 || q.x > 1.0 || q.y < 0.0 || q.y > 1.0) return 0.0;
	bool digit = i > 2.5 && i < 5.5; int k = int(hash21(vec2(i*7.3 + 1.0, floor(seed*977.0)))*(digit ? 9.99 : 11.99)) + (digit ? 0 : 10), bit = min(int(q.x*3.0), 2) + 3*int((1.0 - q.y)*4.999); return float((glyph[k] >> (14 - bit)) & 1);
}
vec3 bump(vec3 n, vec3 v, float h) { vec3 dx = dFdx(v), dy = dFdy(v), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a); return normalize(abs(det)*n - sign(det)*(dFdx(h)*a + dFdy(h)*b)); }

void vertex() {
	what = int(UV2.x + 0.5); inst = INSTANCE_CUSTOM; ink = COLOR.rgb*COLOR.rgb; if (what == 2) ink = body[int(inst.x + 0.5)]*COLOR.rgb;
	if (what == 5) { float t = wash_drift.z, d = min(1.2, -VERTEX.y); if (d > 0.0) { float a = 0.05 + 0.03*wash_wind.z; VERTEX.x += d*a*(sin(t*1.7 + VERTEX.z*1.3 + inst.w*9.0) + 0.5*sin(t*3.9 + VERTEX.z*4.0 + VERTEX.y*3.0)); } } // washing swings on its line
}
void fragment() {
	vec3 c = ink, n = NORMAL; vec2 q = UV; ROUGHNESS = 0.6; SPECULAR = 0.4;
	if (what == 2 && inst.y < -0.5) { ROUGHNESS = inst.x > 24.5 ? 0.22 : 0.10; METALLIC = inst.x > 24.5 ? 0.9 : 0.0; SPECULAR = 0.7; BACKLIGHT = c*0.7; EMISSION = c*0.10; } // the skin of a balloon lets some light through
	else if (what == 2) { vec4 t = texture(noise, q*0.6 + inst.w); c *= 0.97 + 0.06*t.r; float dirt = smoothstep(0.62, 0.20, (INV_VIEW_MATRIX*vec4(VERTEX, 1.0)).y)*0.35*(0.5 + t.g); c = mix(c, vec3(0.13, 0.115, 0.095), dirt); ROUGHNESS = mix(0.24, 0.7, dirt*2.0); SPECULAR = 0.6; METALLIC = 0.15; } // lacquer, dusty near the road
	else if (what == 8) { c *= 0.7; ROUGHNESS = 0.04; SPECULAR = 0.9; } // glass
	else if (what == 1) { vec4 t = texture(noise, q*vec2(2.0, 9.0)); METALLIC = 0.8; ROUGHNESS = 0.36 + 0.25*t.g; c *= 0.9 + 0.2*t.r; }
	else if (what == 3) { vec4 a = texture(noise, vec2(q.x*0.22 + COLOR.a, q.y*5.3)), b = texture(noise, vec2(q.x*0.9, q.y*19.0 + COLOR.a)); c *= (0.60 + 0.5*a.g + 0.35*b.g)*(0.85 + 0.3*COLOR.a); ROUGHNESS = 0.85; SPECULAR = 0.25; n = bump(n, VERTEX, a.g*0.0015 + b.g*0.0012); }
	else if (what == 4 || what == 5) { vec4 a = texture(noise, q*vec2(0.55, 1.3) + COLOR.a); c *= 0.88 + 0.24*a.r; ROUGHNESS = 0.8; SPECULAR = 0.2; n = bump(n, VERTEX, a.r*0.012); BACKLIGHT = c*0.45; }
	else if (what == 6) { float on = sign_at(q, inst.w); c = mix(vec3(0.72), vec3(0.015), on); if (q.x < 0.035) c = vec3(0.02, 0.06, 0.35); ROUGHNESS = 0.45; }
	else if (what == 7) { vec4 t = texture(noise, q*6.0); c *= 0.85 + 0.3*t.g; ROUGHNESS = 0.75; SPECULAR = 0.3; }
	else if (what == 9) { EMISSION = ink*1.6; ROUGHNESS = 0.4; }
	else if (what == 10) { float s = inst.y, on; if (ink.b > 0.5) { on = s; c = vec3(0.30, 0.012, 0.008); EMISSION = vec3(1.6, 0.06, 0.03)*(0.12 + on); } // brake lamp
		else { on = ink.g < 0.05 ? float(s < 0.5) : ink.r > 0.5 ? float(abs(s - 2.0) < 0.5) + float(s > 2.5)*step(0.5, fract(wash_drift.z*0.8)) : float(abs(s - 1.0) < 0.5); c = ink*0.10; EMISSION = ink*3.2*on; } ROUGHNESS = 0.25; }
	else { vec4 t = texture(noise, q*1.7 + COLOR.a); c *= 0.92 + 0.16*t.g; ROUGHNESS = 0.5 + 0.2*t.r; }
	c *= mix(1.0, mix(0.34, 1.0, inst.z), smoothstep(wash_far.x, wash_far.y, -VERTEX.z)); // beyond the shadow map: whether the houses let the sun through
	ALBEDO = c; NORMAL = n; AO = UV2.y; AO_LIGHT_AFFECT = 0.25;
}
