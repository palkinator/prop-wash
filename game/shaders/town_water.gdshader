// The canal: small waves that wander with the slow current, the quays and the sky in them, murky green below.
shader_type spatial;
#include "res://game/shaders/town.gdshaderinc"
uniform sampler2D shade : filter_linear, repeat_disable;
void vertex() { wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
float swell(vec2 p, float t) { return texture(noise, p/vec2(4.6, 3.1) + vec2(t*0.022, t*0.011)).r*0.030 + texture(noise, p/vec2(1.35, 1.05) - vec2(t*0.031, -t*0.052)).r*0.009 + texture(noise, p/0.42 + vec2(t*0.09, t*0.06)).g*0.0016; }
void fragment() {
	away = -VERTEX.z; inset = 1.0; vec4 lm = texture(shade, wp.xz/640.0 + 0.5); bake = abs(wp.x) < 318.0 ? lm.r : 1.0; float t = wash_drift.z, wind = 0.8 + 0.12*wash_wind.z, e = 0.05 + 0.4*max(fwidth(wp.x), fwidth(wp.z)); vec2 p = wp.xz; float h = swell(p, t), hx = swell(p + vec2(e, 0.0), t), hz = swell(p + vec2(0.0, e), t);
	vec3 n = normalize(vec3(-(hx - h)/e*wind, 1.0, -(hz - h)/e*wind)), v = normalize((INV_VIEW_MATRIX*vec4(VIEW, 0.0)).xyz), r = reflect(-v, n); r.y = abs(r.y); float f = 0.02 + 0.98*pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 5.0); float edge = smoothstep(8.0, 6.5, abs(wp.z - 110.0));
	vec3 deep = mix(vec3(0.030, 0.036, 0.022), vec3(0.020, 0.034, 0.028), edge)*(0.7 + 0.5*texture(noise, p/17.0 + t*0.004).r); vec4 leaf_ = texture(noise, p/3.3 + vec2(t*0.006, 0.0)); float weed = smoothstep(0.80, 0.86, leaf_.b)*smoothstep(0.55, 0.65, texture(noise, p/23.0).r)*(1.0 - edge*0.6);
	ALBEDO = mix(deep, vec3(0.10, 0.085, 0.030), weed); EMISSION = mirror(wp + vec3(0.0, 0.05, 0.0), r)*f*(1.0 - weed); NORMAL = normalize((VIEW_MATRIX*vec4(n, 0.0)).xyz); ROUGHNESS = 1.0; SPECULAR = 0.0; shine = 260.0*(1.0 - weed); AO = 0.75;
}
