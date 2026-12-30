// Propeller. BLUR: the disc that a turning propeller leaves on a picture; otherwise the blades, cut off where they have broken.
shader_type spatial;
#ifdef BLUR
render_mode cull_disabled, shadows_disabled, depth_draw_never;
#else
render_mode cull_disabled;
#endif
#include "res://game/shaders/wash.gdshaderinc"
#ifdef MANY
uniform float whole = 1.0;
uniform float speed = 1.0;
uniform float turn = 0.0;
#else
instance uniform float whole = 1.0;  // 1 complete .. 0 gone
instance uniform float speed = 0.0;  // 0 blades to be seen .. 1 only the disc
instance uniform float turn = 0.0;
#endif
uniform vec3 ink : source_color = vec3(0.62, 0.65, 0.67);
const float R = 0.0635;
varying vec3 at;
varying float piece;
void vertex() { at = VERTEX; piece = COLOR.a; }
void fragment() {
	float r = length(at.xz), a = atan(at.z, at.x), left = mix(0.0085, R, clamp(whole, 0.0, 1.0)); vec3 n = normalize(NORMAL); if (!FRONT_FACING) n = -n;
#ifdef BLUR
	float u = clamp((r - 0.0055)/(R - 0.0055), 0.0, 1.0), chord = mix(0.0085, 0.0148, smoothstep(0.0, 0.5, u))*mix(1.0, 0.62, smoothstep(0.55, 1.0, u)), cover = 3.0*chord*0.92/(6.2832*max(r, 0.006));
	float beat = 0.80 + 0.35*pow(0.5 + 0.5*cos(3.0*(a - turn)), 2.0); // the exposure is short, the three blades still show a little
	if (r > left || r < 0.006) discard; ALBEDO = ink*1.1; ALPHA = clamp(cover*0.42*beat*speed*mix(0.35, 1.0, smoothstep(0.02, 0.22, abs(dot(n, VIEW))))*smoothstep(R, R*0.965, r + R - left), 0.0, 0.55); ROUGHNESS = 0.55; SPECULAR = 0.25; NORMAL = n;
#else
	if (ign(FRAGCOORD.xy) < speed) discard; if (whole < 0.999 && r > left*(0.80 + 0.36*piece) + 0.0022*sin(at.x*2100.0 + piece*9.0) + 0.0015*sin(at.z*3700.0)) discard;
	ALBEDO = ink; BACKLIGHT = ink*0.55; ROUGHNESS = 0.26; SPECULAR = 0.5; NORMAL = n; // glossy polycarbonate, a little light comes through
#endif
}
