// Twigs of a tree. Every leaf has its own direction: lit from the front it reflects, lit from behind it glows; the crown as a whole gives the soft shading.
// The normal of a corner is the direction in which it sees most of the sky (TreeArt.Sky).
shader_type spatial;
#ifdef PLAIN
render_mode cull_disabled, world_vertex_coords;
#else
render_mode cull_disabled, world_vertex_coords, alpha_to_coverage;
#endif
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2DArray look : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2DArray form : filter_linear_mipmap, repeat_disable;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 tint = vec3(0.1);
uniform float tall = 10.0;
uniform float glow = 1.0;
varying flat float layer;
varying flat vec4 inst;     // x which pixels to draw while changing over, y z shade of the neighbours below and above, w colour
varying vec3 soft;          // direction of the open sky
varying vec4 info;          // sky, number, height, -
varying float thin;
varying vec3 leafn;

varying float away;   // depth, for the shade
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; float k = length(MODEL_MATRIX[1].xyz), h = clamp((VERTEX.y - root.y)/(tall*k), 0.0, 1.0), sway = COLOR.b, wind = wash_wind.z, t = wash_drift.z;
	float g = textureLod(noise, (VERTEX.xz - wash_drift.xy)/47.0, 0.0).r; vec2 push = wash_wind.xy*wind*(g*1.5 - 0.35);
	VERTEX.xz += push*0.016*h*h*tall*k*0.35 + push*0.014*sway; // the tree leans, twigs give way more
	VERTEX += sin(vec3(4.1, 5.3, 4.7)*t*(0.8 + 0.5*COLOR.r) + COLOR.r*50.0 + VERTEX.zxy*2.1)*sway*UV.y*0.0 + sin(vec3(3.7, 6.1, 4.3)*t + COLOR.r*50.0 + VERTEX.zxy*1.7)*sway*(0.004 + 0.007*wind);
	layer = floor(COLOR.a*16.0 + 0.5); inst = INSTANCE_CUSTOM; soft = (VIEW_MATRIX*vec4(NORMAL, 0.0)).xyz; info = vec4(COLOR.g, COLOR.r, h, 0.0);
}
void fragment() {
	away = -VERTEX.z;
	float n = ign(FRAGCOORD.xy); if (inst.x > 0.0 ? n > inst.x : n <= -inst.x) discard;
	vec4 t = texture(look, vec3(UV, layer), -0.6); ALPHA = t.a; ALPHA_SCISSOR_THRESHOLD = 0.5;
#ifndef PLAIN
	ALPHA_ANTIALIASING_EDGE = 0.25; ALPHA_TEXTURE_COORDINATE = UV*1024.0;
#endif
	vec4 f = texture(form, vec3(UV, layer)); vec2 tilt = (f.xy*2.0 - 1.0)*1.15; vec3 geo = normalize(cross(dFdx(VERTEX), dFdy(VERTEX))); if (dot(geo, VIEW) < 0.0) geo = -geo; vec3 side = normalize(TANGENT), up = cross(geo, side);
	leafn = normalize(geo + side*tilt.x + up*tilt.y); vec3 o = normalize(soft); NORMAL = normalize(o*0.75 + leafn*0.5);
	vec3 hue = mix(vec3(0.82, 0.92, 1.05), vec3(1.22, 1.10, 0.85), info.y)*mix(vec3(0.84, 0.90, 0.90), vec3(1.18, 1.10, 1.02), inst.w)*mix(vec3(0.94), vec3(1.10, 1.05, 0.95), fract(f.a*7.3));
	ALBEDO = tint*t.rgb*2.0*hue; thin = f.b; AO = info.x*mix(0.45, 1.0, mix(inst.y, inst.z, info.z)*0.5 + 0.5*info.z); ROUGHNESS = 0.5; SPECULAR = 0.25;
}
void light() {
	vec3 ln = normalize(leafn), o = normalize(soft); float f = dot(ln, LIGHT), w = dot(o, LIGHT), whole = clamp(w*0.75 + 0.42, 0.0, 1.0), own = whole*smoothstep(-0.55, 0.35, w)*mix(0.35, 1.0, info.x);
	float s = sun_shade(ATTENUATION, mix(inst.y, inst.z, smoothstep(0.25, 0.9, info.z))*own*1.15, away), front = max(f, 0.0)*0.75 + 0.22*whole, back = max(-f, 0.0)*0.8 + 0.12;
	float toward = max(-dot(VIEW, LIGHT), 0.0); DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*(vec3(front) + vec3(1.35, 1.30, 0.38)*(back*thin*glow*(0.55 + 0.75*toward*toward)));
	float g = max(dot(ln, normalize(VIEW + LIGHT)), 0.0); g *= g; g *= g; g *= g; g *= g; SPECULAR_LIGHT += LIGHT_COLOR/PI*s*g*0.05*step(0.0, f);
}
