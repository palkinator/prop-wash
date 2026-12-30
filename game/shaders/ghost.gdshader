// The player's own best run: only a thin shape, brighter where the surface turns away.
shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
instance uniform float strength = 1.0;
void fragment() { float f = 1.0 - abs(dot(normalize(NORMAL), VIEW)); ALBEDO = mix(vec3(0.62, 0.80, 0.86), vec3(1.0, 1.15, 1.2), f); ALPHA = (0.13 + 0.42*f*f)*strength; }
