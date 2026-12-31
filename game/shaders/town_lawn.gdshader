// Lawns of the park and the yards, below the standing blades; the light is that of the meadow (ground.gdshader).
shader_type spatial;
render_mode specular_disabled;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D turf : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D shade : filter_linear, repeat_disable;
varying vec3 wp; varying float bake; varying float tuft; varying float away;
void vertex() { wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	away = -VERTEX.z; vec2 p = wp.xz, q = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8))*p; float d = length(VERTEX); vec4 c = texture(noise, p/13.7), e = texture(noise, q/3.1), g = texture(noise, p/47.0), lm = texture(shade, p/640.0 + 0.5);
	vec4 t = mix(texture(turf, p/2.4), texture(turf, q/2.9 + 0.37), smoothstep(0.42, 0.58, e.r*0.6 + c.g*0.4)); float close = 1.0 - smoothstep(12.0, 70.0, d); vec3 col = mix(vec3(0.060, 0.098, 0.022), vec3(0.125, 0.135, 0.045), smoothstep(0.35, 0.68, g.r*0.6 + c.r*0.4)); col *= mix(vec3(1.0), t.rgb*2.0, 0.85*close + 0.15)*mix(1.0, 0.62 + 0.62*t.a, close)*(0.86 + 0.28*e.g);
	float bare = smoothstep(0.58, 0.72, c.g*0.6 + e.r*0.4); col = mix(col, vec3(0.135, 0.105, 0.068)*(0.55 + 0.9*t.a), bare*0.55); bake = lm.r; tuft = mix(0.74, 0.35 + 0.75*t.a, close); AO = mix(0.80, 0.30 + 0.75*t.a, close)*mix(0.15, 1.0, lm.g); ALBEDO = col; ROUGHNESS = 1.0;
	vec2 u = vec2(wp.x + 10.0, -wp.z - 80.0); if (abs(u.x) < 32.0 && abs(u.y) < 32.0) { float g2 = max(1.0 - smoothstep(1.25, 1.55, abs(u.y - 0.4*u.x)*0.928 + (e.g - 0.5)*0.4), 1.0 - smoothstep(5.6, 5.9, length(u) + (e.g - 0.5)*0.4)); vec4 st = texture(noise, p*3.7); ALBEDO = mix(ALBEDO, mix(vec3(0.21, 0.175, 0.125), vec3(0.30, 0.255, 0.19), c.r)*(0.55 + 0.75*st.b), g2); tuft = mix(tuft, 1.0, g2); AO = mix(AO, mix(0.15, 1.0, lm.g), g2); } // gravel paths of the park, the same numbers as in ViewCityGround.cs
	NORMAL = normalize(NORMAL + (VIEW_MATRIX*vec4((e.g - 0.5)*0.35, 0.0, (c.g - 0.5)*0.35, 0.0)).xyz);
}
void light() { float up = max(dot(NORMAL, LIGHT), 0.0), s = sun_shade(ATTENUATION, bake, away); DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*grass_light(up, up*0.85 + 0.12, tuft, dot(VIEW, LIGHT), ALBEDO); }
