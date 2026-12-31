// Marks of light: outlines of gates, rings, boxes, arrows, lights and trails of the other drones. Every instance is one stroke or one face, all in a single call.
// Stroke: MODEL_MATRIX column 0 from end to end, column 3 one end. Face: columns 0 and 1 are the half sides, column 3 the middle. INSTANCE_CUSTOM: x kind (0 stroke, 1 face, 2 round light turned to the camera, 3 round face, 4 glow: a round light that fades out to its edge), y least half width as a share of the distance, z how much shows through things in front, w extra length at both ends (stroke), softness (face)
shader_type spatial;
#ifdef THROUGH
render_mode unshaded, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled, fog_disabled, depth_test_disabled;
#else
render_mode unshaded, cull_disabled, skip_vertex_transform, depth_draw_never, shadows_disabled, fog_disabled;
#endif
varying flat vec4 ink;
varying flat vec4 inst;
varying vec2 at;
void vertex() {
	inst = INSTANCE_CUSTOM; ink = COLOR; at = VERTEX.xy; vec3 a = MODEL_MATRIX[3].xyz, x = MODEL_MATRIX[0].xyz, y = MODEL_MATRIX[1].xyz, w;
#ifdef THROUGH
	ink.a *= inst.z;
#endif
	if (inst.x < 0.5) { // stroke: always turned to the camera, never thinner than can be seen
		vec3 p = a + x*(VERTEX.x*0.5 + 0.5), d = normalize(x), to = p - CAMERA_POSITION_WORLD, side = cross(d, to); float l = length(side), wide = max(length(y), length(to)*inst.y); side = l > 1e-5 ? side/l : normalize(cross(d, vec3(0.31, 0.77, 0.55))); w = p + side*(VERTEX.y*wide) + d*(VERTEX.x*wide*inst.w);
	} else if (inst.x < 1.5 || (inst.x > 2.5 && inst.x < 3.5)) w = a + x*VERTEX.x + y*VERTEX.y; // face
	else { float r = max(length(y), length(a - CAMERA_POSITION_WORLD)*inst.y); w = a + (INV_VIEW_MATRIX[0].xyz*VERTEX.x + INV_VIEW_MATRIX[1].xyz*VERTEX.y)*r; } // round light
	if (ink.a < 0.004) VERTEX = vec3(0.0, 0.0, 10.0); else VERTEX = (VIEW_MATRIX*vec4(w, 1.0)).xyz; NORMAL = vec3(0.0, 0.0, 1.0);
}
void fragment() {
	float a = ink.a, core = 1.0;
	if (inst.x < 0.5) { float v = abs(at.y), e = fwidth(at.y); core = 1.0 - smoothstep(0.60 - e, 0.60 + e, v); a *= mix(0.62, 1.0, core)*(1.0 - smoothstep(1.0 - 1.2*e, 1.0, v)); }
	else if (inst.x < 1.5) a *= mix(1.0, clamp(1.0 - 0.5*(at.y + 1.0), 0.0, 1.0), inst.w); // fades out upwards
	else if (inst.x > 3.5) { float k = max(0.0, 1.0 - length(at)); a *= k*k*(0.35 + 0.65*k); }
	else if (inst.x > 2.5) { float r = length(at), e = fwidth(r); a *= 1.0 - smoothstep(1.0 - 1.5*e, 1.0, r); }
	else { float r = length(at), e = fwidth(r); core = 1.0 - smoothstep(0.66 - e, 0.66 + e, r); a *= mix(0.60, 1.0, core)*(1.0 - smoothstep(1.0 - 1.5*e, 1.0, r)); }
	ALBEDO = mix(vec3(0.012, 0.020, 0.024), ink.rgb, core); ALPHA = a;
}
