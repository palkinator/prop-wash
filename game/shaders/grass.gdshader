// Everything low that grows: blades, stalks, weeds, flowers. View lays patches around the camera; here each plant finds its height on the ground,
// bends in the wind and under the drone, and shrinks away at its own distance, so nothing pops up.
shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
#ifdef STRIP
render_mode specular_disabled;
#ifndef PLAIN
render_mode alpha_to_coverage;
#endif
#endif
#ifdef FAR
render_mode shadows_disabled; // far enough for the shade computed at start
#endif
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D land : filter_linear, repeat_disable;   // height, height of the grass, sun, under trees
uniform sampler2D tint : filter_linear, repeat_disable;
uniform sampler2D yard : filter_linear, repeat_disable;
uniform sampler2D sward : filter_linear_mipmap, repeat_enable; // STRIP: many blades in one picture instead of single ones
uniform float reach = 12.0;     // no plant is further away than this
uniform float inner = 0.0;      // and none closer than this
uniform float patchy = 0.0;     // 0 everywhere .. 1 only in some places
uniform vec2 cut = vec2(0.0);   // which part of the noise decides that
uniform float stiff = 1.0;
uniform float wild = 0.0;       // 1: does not grow where it is worn or in the wood; -1: grows only in the wood
varying vec3 alb;
varying vec3 vn;
varying vec3 vup;
varying vec3 blade;
varying vec3 info;              // height along the blade, sun, how shiny

varying float away;   // depth, for the shade
void vertex() {
	mat3 m = mat3(MODEL_MATRIX); vec3 root = (MODEL_MATRIX*vec4(CUSTOM0.x, 0.0, CUSTOM0.y, 1.0)).xyz; vec2 p = root.xz; float luck = CUSTOM0.w, s = 0.0; vec4 h = vec4(CUSTOM0.z, floor(luck/4096.0)/63.0, mod(floor(luck/64.0), 64.0)/63.0, mod(luck, 64.0)/63.0); h.w = fract(h.w + root.x*0.37 + root.z*0.71);
	float d = distance(root, wash_eye.xyz), last = reach*mix(0.38, 1.0, h.x), grow = 1.0 - smoothstep(last*0.86, last, d); if (inner > 0.0) grow *= smoothstep(inner*(0.72 + 0.2*h.x), inner*(0.84 + 0.2*h.x), d); // most plants of a patch drop out here, before anything is looked up
	vec4 l4; if (grow > 0.0) {
		l4 = textureLod(land, p/840.0 + 0.5, 0.0); vec2 y = max(abs(p.x), abs(p.y)) < 127.0 ? textureLod(yard, p/256.0 + 0.5, 0.0).rg : vec2(1.0, 0.0); float tall = l4.g*y.r*mix(0.70, 1.25, h.y); root.y = l4.r;
		if (patchy > 0.0) { float w = textureLod(noise, p/31.0 + cut, 0.0).g*0.6 + textureLod(noise, p/6.1 + cut.yx, 0.0).r*0.4; if (h.z > smoothstep(0.42 + 0.12*patchy, 0.74, w)*1.3) grow = 0.0; tall = mix(tall, 0.17*mix(0.7, 1.2, h.y)*step(0.06, tall), 0.6); }
		if (wild > 0.0) grow *= smoothstep(0.55, 0.8, y.r)*(1.0 - smoothstep(0.2, 0.5, l4.a)); else if (wild < 0.0) { float w = textureLod(noise, p/19.0, 0.0).r; grow *= smoothstep(0.40, 0.62, l4.a)*smoothstep(0.02, 0.14, w - 0.62*h.z + 0.12); tall = mix(0.3, 0.8, h.y)*(0.4 + w); } s = grow*tall;
	}
	if (s < 0.008) { VERTEX = vec3(0.0, 0.0, 10.0); alb = vec3(0.0); vn = vec3(0.0, 0.0, 1.0); vup = vn; info = vec3(0.0); }
	else {
		vec3 o = m*(VERTEX*vec3(0.45 + 2.6*s, s, 0.45 + 2.6*s)), side = m*TANGENT, n = m*NORMAL; float t = UV.y, dc = distance(root, CAMERA_POSITION_WORLD);
#ifdef STRIP
		vec2 to = normalize(CAMERA_POSITION_WORLD.xz - root.xz + 0.001); float turn = (h.y - 0.5)*1.5, ct = cos(turn), st = sin(turn); side = vec3(to.y*ct - to.x*st, 0.0, -to.x*ct - to.y*st); n = vec3(-side.z, 0.0, side.x); o = side*VERTEX.x + vec3(0.0, VERTEX.y*s*1.12, 0.0);
#else
		o += side*(UV.x*max(0.0, dc*wash_px*0.55 - UV2.x)); // never thinner than a pixel, otherwise it glitters
#endif
		vec2 q = p - wash_drift.xy; vec2 g2 = textureLod(noise, q/37.0, 0.0).rg; float g = g2.r*0.65 + g2.g*0.35, wind = wash_wind.z, ph = h.w*40.0 + UV2.y*6.0;
		vec2 b = wash_wind.xy*(min(0.9, 0.05 + 0.085*wind)*(g*2.0 - 0.45)) + vec2(sin(wash_drift.z*(5.0 + 3.0*h.w) + ph), cos(wash_drift.z*(4.3 + 3.0*h.y) + ph*1.3))*(0.010 + 0.016*wind); b *= stiff;
		vec3 e = root - wash_drone.xyz; float r = length(e.xz), R = 0.22 + 0.50*max(-e.y, 0.0), hit = wash_drone.w*exp(-r*r/(R*R*3.2))*smoothstep(0.0, 0.10, r); // downwash: out from under the drone
		b += e.xz/max(r, 0.02)*hit*(1.15 + 0.40*sin(wash_drift.z*46.0 + ph + r*14.0)); float l = length(b); b *= min(1.0, 0.96/max(l, 0.001)); l = min(l, 0.96);
		float k = t*sqrt(t); o.xz += b*k*o.y; o.y *= 1.0 - k*(1.0 - sqrt(1.0 - l*l)); vec3 w = root + o; w.y -= 0.01;
		VERTEX = (VIEW_MATRIX*vec4(w, 1.0)).xyz; vn = (VIEW_MATRIX*vec4(n + vec3(b.x, 0.0, b.y)*t*0.5, 0.0)).xyz; vup = VIEW_MATRIX[1].xyz;
		vec4 m4 = textureLod(tint, p/840.0 + 0.5, 0.0); vec3 v = m4.rgb*m4.rgb*0.5; float dry = m4.a;
#ifndef STRIP
		v = mix(v, vec3(0.215, 0.180, 0.082), step(0.90 - 0.45*dry, fract(h.w*7.0 + UV2.y))*0.5); // some blades have dried up
		v *= mix(vec3(0.80, 0.90, 0.95), vec3(1.25, 1.12, 0.95), fract(h.y*5.0 + UV2.y*3.0));
#endif
	 v *= mix(0.55, 1.22, t); v = mix(v, v*vec3(1.22, 1.08, 0.85), t*t*0.35);
		v = mix(v, vec3(0.036, 0.055, 0.016), smoothstep(0.3, 0.8, l4.a)*(wild < 0.0 ? 0.45 : 0.75)); alb = mix(v, COLOR.rgb*COLOR.rgb*mix(0.8, 1.2, h.y), COLOR.a); info = vec3(t, l4.b, 1.0 - COLOR.a);
	}
	NORMAL = vn;
}
void fragment() {
	away = -VERTEX.z; vec3 ink = alb;
#ifdef STRIP
	vec4 k = texture(sward, vec2(UV.x, 1.0 - UV.y)); ALPHA = k.a; ALPHA_SCISSOR_THRESHOLD = 0.45;
#ifndef PLAIN
	ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV*512.0;
#endif
	 ink *= k.rgb*2.5;
#endif
	ALBEDO = ink; vec3 n = normalize(vn); if (dot(n, VIEW) < 0.0) n = -n; NORMAL = normalize(n*0.55 + vup*0.75);
#ifdef STRIP
	n = normalize(vup + n*0.35 + vec3((k.g - 0.5)*1.5, 0.0, 0.0));
#endif
	blade = n; AO = mix(0.30, 0.95, info.x); ROUGHNESS = 0.55; SPECULAR = 0.35*info.z;
}
void light() {
#ifdef FAR
	float s = info.y,
#else
	float s = sun_shade(ATTENUATION, info.y, away),
#endif
	 f = dot(blade, LIGHT), up = max(dot(normalize(vup), LIGHT), 0.0);
	DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*grass_light(up, max(f, 0.0) + 0.55*max(-f, 0.0), info.x, dot(VIEW, LIGHT), ALBEDO);
	float g = max(dot(blade, normalize(VIEW + LIGHT)), 0.0); g *= g; g *= g; g *= g; SPECULAR_LIGHT += LIGHT_COLOR/PI*s*g*g*0.055*info.z*info.x;
}
