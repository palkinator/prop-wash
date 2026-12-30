// Soft dark spot on the ground under a leg or a bale; the grass grows through it.
shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
void fragment() { vec2 q = max(abs(UV) - 0.25, vec2(0.0))/0.75; float r = 1.0 - clamp(length(q), 0.0, 1.0); ALBEDO = vec3(0.010, 0.012, 0.006); ALPHA = 0.55*r*r; }
