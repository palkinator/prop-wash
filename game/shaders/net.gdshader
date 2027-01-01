// Wire netting: two families of wires crossing at right angles, 55 mm apart. Close by each wire is drawn, further off what share of a pixel they cover, so it neither flickers nor disappears.
shader_type spatial;
render_mode cull_disabled, depth_draw_never;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 ink;
void vertex() { ink = COLOR.rgb*COLOR.rgb; }
float upto(float x, float t) { return floor(x)*t + min(fract(x), t); } // how much wire there is between 0 and x
float cover(float x, float t) { float w = max(fwidth(x), 0.02); return (upto(x + 0.5*w, t) - upto(x - 0.5*w, t))/w; }
void fragment() {
	const float pitch = 0.055, thick = 0.0052/0.055; vec2 q = UV; q.x += 0.004*sin(q.y*23.0); float a = cover((q.x + q.y)*0.7071/pitch, thick), b = cover((q.x - q.y)*0.7071/pitch, thick), rows = cover(q.y/0.62 + 0.3, 0.0075);
	vec4 n = texture(noise, UV*0.55); float rust = smoothstep(0.50, 0.72, n.g*0.6 + n.r*0.45); ALBEDO = mix(ink, vec3(0.16, 0.075, 0.035), rust*0.8); ROUGHNESS = 0.55 + 0.35*rust; METALLIC = 0.35*(1.0 - rust); SPECULAR = 0.4;
	ALPHA = clamp(1.25*(1.0 - (1.0 - a)*(1.0 - b)*(1.0 - rows)), 0.0, 1.0);
}
