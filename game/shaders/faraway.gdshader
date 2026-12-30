// A tree far away: a flat picture turned to the camera, mixed from the two nearest of eight sides, with the directions of its surface so that it is lit like the others.
shader_type spatial;
#ifdef PLAIN
render_mode cull_disabled, shadows_disabled, specular_disabled, skip_vertex_transform;
#else
render_mode cull_disabled, shadows_disabled, specular_disabled, skip_vertex_transform, alpha_to_coverage;
#endif
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2DArray look : filter_linear_mipmap, repeat_disable;
uniform sampler2DArray form : filter_linear_mipmap, repeat_disable;
varying flat vec4 pick;  // the two pictures, how much of the second, which pixels to draw
varying flat vec4 inst;
varying flat mat3 card;
varying vec3 open;
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; float span = MODEL_MATRIX[0].x; vec3 mid = root + vec3(0.0, 0.45*span, 0.0), to = CAMERA_POSITION_WORLD - mid; float d = length(to), show = clamp(1.0 - (d/wash_eye.w - wash_far.z)/(wash_far.w - wash_far.z), 0.0, 1.0); inst = INSTANCE_CUSTOM;
	if (show >= 1.0) { VERTEX = vec3(0.0, 0.0, 10.0); pick = vec4(0.0); card = mat3(1.0); }
	else {
		vec2 h = to.xz/max(length(to.xz), 0.01); float tip = atan(to.y, length(to.xz))*0.6; vec3 a = vec3(h.x, 0.0, h.y), right = vec3(h.y, 0.0, -h.x), up = vec3(0.0, cos(tip), 0.0) - a*sin(tip); vec3 w = mid + right*(VERTEX.x*span) + up*((VERTEX.y - 0.45)*span);
		float kind = floor(inst.x), side = fract((atan(-h.y, h.x) - fract(inst.x)*TAU/0.999)/TAU + 2.0)*8.0; pick = vec4(kind*8.0 + mod(floor(side), 8.0), kind*8.0 + mod(floor(side) + 1.0, 8.0), smoothstep(0.30, 0.70, fract(side)), clamp(show*2.0 - 1.0, 0.0, 1.0)); // complete before the real tree starts to go
		VERTEX = (VIEW_MATRIX*vec4(w, 1.0)).xyz; card = mat3(VIEW_MATRIX)*mat3(right, vec3(0.0, 1.0, 0.0), a);
	}
	NORMAL = card[2];
}
void fragment() {
	if (ign(FRAGCOORD.xy) <= pick.w) discard;
	// Between two sides both pictures lie on top of each other: an average would keep only what they have in common, bare rings of a spruce.
	vec4 c = texture(look, vec3(UV, pick.x), -0.7), d = texture(look, vec3(UV, pick.y), -0.7); float n = ign(FRAGCOORD.yx + 17.0), u = c.a*step(n, 2.0 - 2.0*pick.z), v = d.a*step(n, 2.0*pick.z - 0.001), k = v/max(u + v, 0.001); vec4 f = mix(texture(form, vec3(UV, pick.x)), texture(form, vec3(UV, pick.y)), k); c = vec4(mix(c.rgb, d.rgb, k), max(u, v));
	ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = 0.5;
#ifndef PLAIN
	ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV*192.0;
#endif
	open = normalize(card*(f.xyz*2.0 - 1.0)); NORMAL = open; float h = 1.0 - UV.y; ALBEDO = pow(c.rgb, vec3(2.2))*mix(vec3(0.84, 0.90, 0.90), vec3(1.18, 1.10, 1.02), inst.w); AO = f.a*mix(0.45, 1.0, mix(inst.y, inst.z, h)*0.5 + 0.5*h); open *= f.a; ROUGHNESS = 1.0;
}
void light() {
	float sky = length(open), w = dot(open/max(sky, 0.01), LIGHT), whole = clamp(w*0.75 + 0.42, 0.0, 1.0), own = whole*smoothstep(-0.55, 0.35, w)*mix(0.35, 1.0, sky), toward = max(-dot(VIEW, LIGHT), 0.0);
	DIFFUSE_LIGHT += LIGHT_COLOR/PI*mix(inst.y, inst.z, smoothstep(0.25, 0.9, 1.0 - UV.y))*own*1.15*(vec3(0.33 + 0.22*whole) + vec3(1.35, 1.30, 0.38)*0.30*(0.55 + 0.75*toward*toward));
}
