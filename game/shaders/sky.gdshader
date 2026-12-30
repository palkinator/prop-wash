// The finished sky: the picture made by skybake, plus the sun itself. Into the ambient light goes the sky above and the lit meadow below.
shader_type sky;
render_mode use_debanding;
uniform sampler2D pano : filter_linear, repeat_enable;
uniform vec3 sun = vec3(0.4, 0.46, -0.77);
uniform vec3 below : source_color = vec3(0.30, 0.31, 0.16);
uniform float gain = 0.5;
uniform float ready = 0.0; // until the picture is painted: plain blue, paler towards the horizon
void sky() {
	vec3 d = EYEDIR; float el = degrees(asin(clamp(d.y, -1.0, 1.0))), t = pow(clamp((el + 1.5)/91.5, 0.0, 1.0), 1.0/1.6);
	vec4 s = texture(pano, vec2(atan(d.z, d.x)/TAU, clamp(1.0 - t, 0.0005, 0.9995))); // atan jumps only where repeat makes both sides equal
	if (ready < 0.5) s = vec4(mix(vec3(0.95, 1.05, 1.15), vec3(0.16, 0.30, 0.62), pow(clamp(EYEDIR.y, 0.0, 1.0), 0.45)), 1.0);
	vec3 c = s.rgb*gain;
	if (AT_CUBEMAP_PASS) c = mix(c, below*0.55, smoothstep(0.01, -0.06, d.y));
	else { float m = acos(clamp(dot(d, sun), -1.0, 1.0)); c += s.a*vec3(1.0, 0.90, 0.74)*(90.0*smoothstep(0.0066, 0.0046, m) + 3.0*exp(-m*60.0) + 0.55*exp(-m*14.0) + 0.10*exp(-m*4.5)); }
	COLOR = c;
}
