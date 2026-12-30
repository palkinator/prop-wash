shader_type spatial;
render_mode world_vertex_coords;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2DArray look : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 ink = vec3(0.1);
uniform float tall = 10.0;
varying flat vec4 inst;
varying vec3 info; // sky, layer, height
varying vec3 wp;
varying float away;   // depth, for the shade
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; float k = length(MODEL_MATRIX[1].xyz), h = clamp((VERTEX.y - root.y)/(tall*k), 0.0, 1.0), wind = wash_wind.z; float g = textureLod(noise, (VERTEX.xz - wash_drift.xy)/47.0, 0.0).r; vec2 push = wash_wind.xy*wind*(g*1.5 - 0.35);
	VERTEX.xz += push*0.016*h*h*tall*k*0.35 + push*0.014*COLOR.b; inst = INSTANCE_CUSTOM; info = vec3(COLOR.g, floor(COLOR.a*16.0 + 0.5), h); wp = VERTEX - root;
}
void fragment() {
	away = -VERTEX.z;
	float n = ign(FRAGCOORD.xy); if (inst.x > 0.0 ? n > inst.x : n <= -inst.x) discard;
	vec2 e = vec2(1.0/512.0, 0.0); vec4 t = texture(look, vec3(UV, info.y)); float hx = texture(look, vec3(UV + e, info.y)).a - t.a, hy = texture(look, vec3(UV + e.yx, info.y)).a - t.a;
	vec3 lng = normalize(TANGENT), rnd = normalize(cross(NORMAL, lng)); NORMAL = normalize(NORMAL - rnd*hx*2.6 - lng*hy*1.6);
	vec4 m = texture(noise, wp.xz*0.21 + wp.y*0.13); float moss = smoothstep(0.50, 0.68, m.r + 0.22*(1.0 - smoothstep(0.0, 1.6, wp.y)) - 0.10)*(1.0 - 0.6*t.a);
	ALBEDO = mix(ink*t.rgb*2.0*(0.8 + 0.4*m.g), vec3(0.060, 0.078, 0.026), moss*0.65); AO = info.x*(0.35 + 0.65*t.a)*mix(0.45, 1.0, mix(inst.y, inst.z, info.z)*0.5 + 0.5*info.z); ROUGHNESS = 0.92; SPECULAR = 0.2;
}
void light() {
	float s = sun_shade(ATTENUATION, mix(inst.y, inst.z, info.z)*smoothstep(0.15, 0.6, info.x), away); DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*max(dot(NORMAL, LIGHT), 0.0);
}
