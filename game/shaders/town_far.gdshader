// The land beyond the solid houses: suburbs with their streets and gardens, then fields and the wooded hills round the valley. The canal is left open.
shader_type spatial;
render_mode specular_disabled;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D distant : filter_linear_mipmap, repeat_disable; // 3800 m: r wood, g kind of field, b -, a sun
uniform float sx[6];
uniform float sy[6];
varying vec3 wp; varying float bake; varying float tuft;
void vertex() { wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
float street(float v, float s[6]) { float d = 999.0; for (int i = 0; i < 6; i++) d = min(d, abs(v - s[i])); float u = abs(v) - 302.0; if (u > -44.0) d = min(d, abs(u - 88.0*floor(u/88.0 + 0.5))); return d; }
void fragment() {
	vec2 p = wp.xz; if (abs(wp.z - 110.0) < 9.4 && abs(wp.x) < 880.0) discard; float r = length(p); vec4 w = texture(distant, p/3800.0 + 0.5), n1 = texture(noise, p/95.0), n2 = texture(noise, p/620.0), n3 = texture(noise, p/11.0), n4 = texture(noise, p/2.3);
	float wood = smoothstep(0.40, 0.60, w.r + (n1.r - 0.5)*0.25), far = smoothstep(860.0, 940.0, r + (n1.r - 0.5)*80.0); vec3 green = mix(vec3(0.030, 0.046, 0.013), vec3(0.052, 0.066, 0.018), n2.r)*(0.55 + 0.9*n1.b); green = mix(green, vec3(0.018, 0.032, 0.014), smoothstep(0.52, 0.62, n2.g));
	vec3 open = w.g < 0.33 ? vec3(0.090, 0.112, 0.032) : w.g < 0.62 ? vec3(0.210, 0.175, 0.085) : vec3(0.125, 0.125, 0.040); open *= 0.85 + 0.3*n2.r; vec3 hill = mix(open, green, wood);
	float fw = max(fwidth(p.x), fwidth(p.y)), a = street(p.x, sx), b = street(-p.y, sy), s = min(a, b), road = 1.0 - smoothstep(5.0 - fw, 5.0 + fw, s), walk = 1.0 - smoothstep(8.0 - fw, 8.0 + fw, s); vec3 yard = mix(vec3(0.060, 0.085, 0.024), vec3(0.17, 0.155, 0.115), smoothstep(0.50, 0.58, n3.r*0.5 + n1.g*0.5))*(0.75 + 0.5*n4.g); yard = mix(yard, vec3(0.13, 0.128, 0.122), smoothstep(520.0, 380.0, max(abs(p.x), abs(p.y)))*0.7);
	vec3 town = mix(mix(yard, vec3(0.22, 0.21, 0.195), walk), vec3(0.080, 0.079, 0.080)*(0.85 + 0.3*n3.g), road); ALBEDO = mix(town, hill, far); tuft = mix(1.0, mix(0.8, 0.55 + 0.35*n1.b, wood), far); AO = mix(0.75, mix(0.85, 0.45 + 0.4*n1.b, wood), far); bake = mix(1.0, w.a, far); ROUGHNESS = 1.0;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX*vec4((n1.g - 0.5), 0.0, (texture(noise, p/95.0 + 0.31).g - 0.5), 0.0)).xyz*far*wood*1.3); tuft *= mix(-1.0, 1.0, step(0.5, far));
}
void light() { float up = max(dot(NORMAL, LIGHT), 0.0); if (tuft < 0.0) DIFFUSE_LIGHT += LIGHT_COLOR/PI*up; else DIFFUSE_LIGHT += LIGHT_COLOR/PI*bake*grass_light(up, up*0.85 + 0.12, tuft, dot(VIEW, LIGHT), ALBEDO); }
