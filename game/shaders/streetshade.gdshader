// The dark ground under a vehicle: keeps it from floating where the shadow map does not reach, and close by where little light of the sky gets in.
shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
void fragment() { vec2 q = max(abs(UV*2.0 - 1.0) - 0.62, vec2(0.0))/0.38; float r = 1.0 - clamp(length(q), 0.0, 1.0); ALBEDO = vec3(0.008, 0.009, 0.012); ALPHA = 0.72*r*r*(3.0 - 2.0*r); }
