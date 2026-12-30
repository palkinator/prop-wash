// Everything built by people. MAT is the number of the material as in enum Mat (Mesh.cs); View makes one copy per material.
shader_type spatial;
#ifdef CLOTH
render_mode cull_disabled;
#endif
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable; // r soft, g finer, b cells, a crests
varying vec3 ink;

vec3 bump(vec3 n, vec3 v, float h) { vec3 dx = dFdx(v), dy = dFdy(v), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a); return normalize(abs(det)*n - sign(det)*(dFdx(h)*a + dFdy(h)*b)); } // h in metres

void vertex() {
	ink = COLOR.rgb*COLOR.rgb;
#ifdef CLOTH
	float x = UV.x, w = wash_wind.z, ph = MODEL_MATRIX[3].x, t = wash_drift.z, a = min(0.16, 0.012 + 0.022*w)*smoothstep(0.0, 0.7, x); // waves run from the pole outwards
	float k = 9.0, f = 3.0 + 1.6*w, s = x*k + UV.y*2.1 - t*f + ph; VERTEX.z += a*(sin(s) + 0.45*sin(s*1.9 + UV.y*4.0 + 1.0)); VERTEX.x -= a*a*k*k*x*0.12; NORMAL = normalize(vec3(-a*k*(cos(s) + 0.8*cos(s*1.9 + UV.y*4.0 + 1.0)), -a*2.1*cos(s), 1.0));
#endif
}

void fragment() {
	vec2 q = UV; float r = COLOR.a; vec3 c = ink, n = NORMAL; ROUGHNESS = 0.6; SPECULAR = 0.4; float open = UV2.x;
#if MAT == 0 // paint, plastic
	vec4 t = texture(noise, q*3.1); c *= 0.94 + 0.12*t.g; ROUGHNESS = 0.42 + 0.2*t.r; n = bump(n, VERTEX, t.g*0.0003);
#elif MAT == 1 // metal
	vec4 t = texture(noise, q*vec2(2.0, 9.0)); METALLIC = 0.85; ROUGHNESS = 0.34 + 0.25*t.g; c *= 0.9 + 0.2*t.r;
#elif MAT == 2 // carbon fibre, twill of 2 mm
	vec2 g = q/0.002, id = floor(g), f = fract(g) - 0.5; float over = step(mod(id.x + id.y, 4.0), 1.5), fade = 1.0 - smoothstep(0.35, 1.1, max(fwidth(g.x), fwidth(g.y)));
	float across = over > 0.5 ? f.y : f.x, sheen = mix(0.5, over, fade); c = vec3(0.012, 0.013, 0.014) + vec3(0.016)*sheen; ROUGHNESS = mix(0.36, 0.28 + 0.16*over, fade); n = bump(n, VERTEX, -across*across*0.0005*fade); SPECULAR = 0.55;
#elif MAT == 3 // weathered wood, grain along u
	vec4 a = texture(noise, vec2(q.x*0.22 + r, q.y*5.3)), b = texture(noise, vec2(q.x*0.9, q.y*19.0 + r)), d = texture(noise, q*0.7 + r); float crack = smoothstep(0.80, 0.93, b.a)*smoothstep(0.35, 0.6, a.g), knot = smoothstep(0.87, 0.95, texture(noise, vec2(q.x*0.9 + r*5.0, q.y*2.6)).b);
	c = mix(c, vec3(dot(c, vec3(0.33)))*1.35, 0.25 + 0.45*d.r)*(0.55 + 0.5*a.g + 0.45*b.g)*(0.80 + 0.4*r)*(1.0 - 0.72*crack)*(1.0 - 0.5*knot); n = bump(n, VERTEX, (a.g*0.0015 + b.g*0.0016 - crack*0.004)); ROUGHNESS = 0.88; SPECULAR = 0.25;
#elif MAT == 4 // fabric: weave close by, folds further off
	vec2 g = q/0.0016; float fade = 1.0 - smoothstep(0.3, 1.0, max(fwidth(g.x), fwidth(g.y))); vec4 a = texture(noise, q*vec2(0.55, 1.3) + r), b = texture(noise, q*1.7 + r);
	c *= (0.92 + 0.16*a.r)*(1.0 + 0.10*fade*sin(g.x*6.28)*sin(g.y*6.28)); n = bump(n, VERTEX, a.r*0.014 + b.r*0.004); ROUGHNESS = 0.72; SPECULAR = 0.35;
#ifdef CLOTH
	BACKLIGHT = c*0.55; if (!FRONT_FACING) n = -n;
#endif
#elif MAT == 5 // straw: many stalks in slightly different directions
	vec4 a = texture(noise, mat2(vec2(0.98, 0.2), vec2(-0.2, 0.98))*q*vec2(1.7, 13.0)), b = texture(noise, mat2(vec2(0.88, -0.47), vec2(0.47, 0.88))*q*vec2(2.3, 17.0) + 0.4), e = texture(noise, mat2(vec2(0.77, 0.64), vec2(-0.64, 0.77))*q*vec2(3.0, 21.0) + 0.7), d = texture(noise, q*1.1 + r); float pick = texture(noise, q*4.3 + r).g, h = pick < 0.46 ? a.g : pick < 0.54 ? b.g : e.g, k = smoothstep(0.34, 0.66, h*0.75 + d.g*0.25);
	c *= mix(0.38, 1.35, k)*(0.80 + 0.4*d.r); c = mix(c, c*vec3(0.80, 0.86, 0.92), smoothstep(0.5, 0.7, d.g)*0.6); n = bump(n, VERTEX, h*0.010 + d.g*0.04); AO = mix(0.45, 1.0, k); ROUGHNESS = 0.8; SPECULAR = 0.3;
#elif MAT == 10 // end of a round bale: the straw lies in a spiral, uv from the middle
	float l = length(q), w = atan(q.y, q.x)/6.2832, s = l/0.066 - w + (texture(noise, q*0.8 + r).r - 0.5)*2.2, band = fract(s); vec4 a = texture(noise, vec2(w*9.0 + floor(s)*0.37, l*22.0)), b = texture(noise, q*7.0), d = texture(noise, q*1.3 + r); float h = a.g*0.6 + b.g*0.4 - (0.10 + 0.35*texture(noise, q*1.9).g)*(1.0 - smoothstep(0.0, 0.30, min(band, 1.0 - band))), k = smoothstep(0.10, 0.70, h);
	c *= mix(0.30, 1.35, k)*(0.80 + 0.4*d.r)*mix(vec3(0.78, 0.80, 0.84), vec3(1.0), smoothstep(0.25, 0.6, d.g)); n = bump(n, VERTEX, h*0.018); AO = mix(0.4, 1.0, k); ROUGHNESS = 0.85; SPECULAR = 0.25;
#elif MAT == 6 // painted sheet with rust
	vec4 a = texture(noise, q*0.45 + r), b = texture(noise, q*vec2(0.6, 4.0)); float rust = smoothstep(0.50, 0.66, a.g*0.7 + b.r*0.42 - 0.02); c = mix(c*(0.75 + 0.5*b.g), vec3(0.17, 0.075, 0.032)*(0.6 + 0.8*b.g), rust*0.75); ROUGHNESS = mix(0.45, 0.9, rust); METALLIC = 0.25*(1.0 - rust); n = bump(n, VERTEX, b.g*0.0006);
#elif MAT == 7 // rubber, soft plastic, shrink wrap
	vec4 t = texture(noise, q*9.0); c *= 0.9 + 0.2*t.g; ROUGHNESS = 0.62 + 0.2*t.r; SPECULAR = 0.35;
#elif MAT == 8 // glass
	ROUGHNESS = 0.05; SPECULAR = 0.7;
#elif MAT == 9 // lamps
	EMISSION = ink*2.2; ROUGHNESS = 0.4;
#endif
	c *= mix(1.0, mix(0.32, 1.0, UV2.y), smoothstep(wash_far.x, wash_far.y, -VERTEX.z)); // beyond the shadow map the shade computed at start
	ALBEDO = c; NORMAL = n; AO *= open; AO_LIGHT_AFFECT = 0.0;
}
