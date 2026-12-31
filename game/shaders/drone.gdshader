// What only the drones are made of. KIND: 0 varnished plywood, 1 foam, 2 printed plastic, 3 clear wings with veins. View makes one copy per kind.
shader_type spatial;
#if KIND == 3
render_mode cull_disabled, shadows_disabled;
#endif
uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable; // r soft, g finer, b cells, a crests
varying vec3 ink;
varying vec3 at;  // in the frame of the drone, Godot axes: y up
varying vec3 out_;
vec3 bump(vec3 n, vec3 v, float h) { vec3 dx = dFdx(v), dy = dFdy(v), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a); return normalize(abs(det)*n - sign(det)*(dFdx(h)*a + dFdy(h)*b)); } // h in metres
void vertex() { ink = COLOR.rgb*COLOR.rgb; at = VERTEX; out_ = NORMAL; }
void fragment() {
	vec3 c = ink, n = NORMAL; float r = COLOR.a; SPECULAR = 0.5;
#if KIND == 0 // grain along u; on the edge one sees the layers, every other one across the grain; UV2.y = 0: a board on edge
	float edge = smoothstep(0.75, 0.55, abs(normalize(out_).y))*step(0.5, UV2.y), l = at.y/0.00055, fine = 1.0 - smoothstep(0.35, 0.9, fwidth(l)), layer = mix(0.5, smoothstep(0.35, 0.65, abs(fract(l*0.5) - 0.5)*2.0), fine);
	vec4 a = texture(noise, vec2(UV.x*2.2 + r, UV.y*31.0)), b = texture(noise, vec2(UV.x*6.0 + r, UV.y*130.0)), d = texture(noise, UV*4.0 + r); float ring = 0.5 + 0.5*sin((UV.y*900.0 + a.r*26.0 + d.r*9.0)); // years, cut flat
	vec3 face = c*(0.72 + 0.34*a.g + 0.22*b.g)*mix(0.86, 1.06, ring); face = mix(face, face*vec3(1.05, 0.92, 0.78), d.r*0.6); vec3 side = c*mix(vec3(0.46, 0.40, 0.36), vec3(1.05, 1.0, 0.92), layer)*(0.8 + 0.4*b.g);
	c = mix(face, side, edge); ROUGHNESS = mix(0.38 + 0.12*b.g, 0.68, edge); n = bump(n, VERTEX, b.g*0.00004); SPECULAR = 0.35;
#elif KIND == 1 // closed cells of a fraction of a millimetre
	vec4 a = texture(noise, UV*90.0 + r), b = texture(noise, UV*3.0 + r); float near = 1.0 - smoothstep(0.00012, 0.0005, fwidth(UV.x) + fwidth(UV.y)); c *= (0.90 + 0.2*b.r)*(1.0 - 0.16*near*smoothstep(0.35, 0.80, a.b)); n = bump(n, VERTEX, -a.b*0.00005*near); ROUGHNESS = 0.94; SPECULAR = 0.2;
#elif KIND == 2 // lines of a quarter of a millimetre lie on top of each other, slightly shiny
	float l = at.y/0.00028, near = 1.0 - smoothstep(0.3, 0.8, fwidth(l)), f = fract(l) - 0.5; vec4 a = texture(noise, UV*5.0 + r); c *= 0.95 + 0.1*a.r; n = bump(n, VERTEX, -f*f*0.00011*near*(1.0 - abs(normalize(out_).y)*0.6)); ROUGHNESS = 0.40 + 0.12*a.g; SPECULAR = 0.5;
#else // UV: u along the wing, v across
	float vein = 0.0; ROUGHNESS = 0.12; SPECULAR = 0.7; if (!FRONT_FACING) n = -n; c *= 0.8; ALPHA = 0.34 + 0.4*pow(1.0 - abs(dot(normalize(n), VIEW)), 2.0);
#endif
	ALBEDO = c; NORMAL = n; AO *= UV2.x; AO_LIGHT_AFFECT = 0.0;
}
