// Shared by everything in the city that is large and flat: light worked out at the start (ViewCityLight.cs) beyond the shadow map, exact coverage of thin lines, reflections.
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;  // r soft, g finer, b cells, a crests
uniform sampler2D lamp : filter_linear, repeat_disable;                     // light map: r sun, g open sky
uniform sampler2D pano : filter_linear, repeat_enable;                      // the sky, see sky.gdshader
uniform sampler2D plan : filter_nearest, repeat_disable;                    // the town from above, 640 m: colour, height/100 m
varying float bake;    // sun from the light map
varying float inset;   // sun inside a recess, 0..1
varying float away;
varying float shine;   // exponent of the glint, 0 none
varying vec3 wp;

float h11(float p) { p = fract(p*0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
// share of a pixel of width w round x that lies between a and b: thin lines stay calm at any distance
float span(float x, float a, float b, float w) { return clamp((min(x + 0.5*w, b) - max(x - 0.5*w, a))/w, 0.0, 1.0); }
// the same for a pattern that repeats every n: lines from 0 to t
float comb(float x, float n, float t, float w) { w = min(w, n); float k = floor((x - 0.5*w)/n), y = x - k*n; return clamp((min(y + 0.5*w, t) - max(y - 0.5*w, 0.0))/w, 0.0, 1.0) + clamp((min(y + 0.5*w, n + t) - max(y - 0.5*w, n))/w, 0.0, 1.0); }
vec3 bump(vec3 n, vec3 v, float h) { vec3 dx = dFdx(v), dy = dFdy(v), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a); return normalize(abs(det)*n - sign(det)*(dFdx(h)*a + dFdy(h)*b)); } // h in metres

vec3 heaven(vec3 r) { float el = degrees(asin(clamp(r.y, 0.0, 1.0))), t = pow(clamp((el + 1.5)/91.5, 0.0, 1.0), 1.0/1.6); return textureLod(pano, vec2(atan(r.z, r.x)/TAU, clamp(1.0 - t, 0.0005, 0.9995)), 0.0).rgb*0.5; }
float roofs(vec4 h, vec3 q) { return h.a < 0.002 ? (abs(q.z - 110.0) < 8.0 ? -4.2 : -0.05) : h.a*100.0; } // height of the town at q; the water lies lower than the streets
// what a smooth surface at p shows in direction r: the houses opposite as far as the plan knows them, otherwise the sky
vec3 mirror(vec3 p, vec3 r) {
	vec3 sky = heaven(r);
#ifdef PLAIN
	return mix(vec3(0.10, 0.10, 0.09), sky, smoothstep(0.05, 0.22, r.y));
#else
#ifndef GLASS
	if (away > 160.0) return mix(vec3(0.10, 0.10, 0.09), sky, smoothstep(0.05, 0.22, r.y)); // too small to see what is in it
#endif
	if (r.y > 0.8) return sky; float t = 2.5, last = 0.0; vec4 h; bool hit = false; vec3 q;
	for (int i = 0; i < 15; i++) { q = p + r*t; h = textureLod(plan, q.xz/640.0 + 0.5, 0.0); if (q.y < roofs(h, q)) { hit = true; break; } last = t; t *= 1.36; }
	if (!hit) return r.y < 0.0 ? vec3(0.10, 0.10, 0.095) : sky;
	for (int i = 0; i < 5; i++) { float m = 0.5*(last + t); q = p + r*m; vec4 g = textureLod(plan, q.xz/640.0 + 0.5, 0.0); if (q.y < roofs(g, q)) { t = m; h = g; } else last = m; }
	q = p + r*t; float rows = 1.0 - 0.45*smoothstep(0.30, 0.36, fract(q.y/3.1))*smoothstep(0.88, 0.80, fract(q.y/3.1))*step(0.45, fract((q.x + q.z)/3.2)); return h.rgb*h.rgb*(q.y < 0.3 ? 0.35 : 0.42*rows);
#endif
}

void light() {
	float s = sun_shade(ATTENUATION, bake, away)*inset, nl = max(dot(NORMAL, LIGHT), 0.0); DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*nl;
	if (shine > 0.0) { float g = pow(max(dot(NORMAL, normalize(VIEW + LIGHT)), 0.0), shine); SPECULAR_LIGHT += LIGHT_COLOR/PI*s*nl*g*(shine + 8.0)*0.006; }
}
