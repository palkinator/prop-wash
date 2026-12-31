// A beam of sunlight in dusty air: thin layers, brighter the more they are seen from the side, gone close to the camera.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying flat vec4 k; varying vec3 wp;
void vertex() { k = COLOR; wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float edge = 1.0 - smoothstep(0.45, 1.0, abs(UV.x)), run = UV.y*k.y*60.0, end = smoothstep(0.0, 0.8, run)*exp(-run/26.0), side = abs(dot(normalize(NORMAL), VIEW)), close = smoothstep(0.8, 5.0, -VERTEX.z);
	float dust = 0.55 + 0.9*texture(noise, vec2(UV.x*0.35 + wp.y*0.02, run*0.045) + wash_drift.z*vec2(0.004, 0.006)).r; ALBEDO = vec3(1.0, 0.86, 0.62)*0.085*k.x*edge*end*smoothstep(0.05, 0.6, side)*close*dust; ALPHA = 1.0;
}
