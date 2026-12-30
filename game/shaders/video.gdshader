shader_type canvas_item;
// The picture as it arrives in the goggles: wide lens, then the radio link. kind 0 clean, 1 digital, 2 analog.
uniform sampler2D view : filter_linear;
uniform int kind = 0;
uniform float bend = 1.0;       // lens: r = tan(bend*angle)/bend; 1 = straight lines stay straight, smaller = more like a real wide lens
uniform float edge = 1.0;       // r at the left and right border
uniform float source = 1.0;     // tangent of half the angle that was rendered
uniform float aspect = 1.78;
uniform float signal = 1.0;     // 1 strong .. 0 lost
uniform float jello = 0.0;      // rolling shutter wobble from a shaking frame, share of the picture width
uniform float lines = 900.0;
uniform float clock = 0.0;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx)*vec3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y)*q.z); }
float wave(float x, float seed) { float i = floor(x), f = fract(x); f = f*f*(3.0 - 2.0*f); return mix(hash(vec2(i, seed)), hash(vec2(i + 1.0, seed)), f); }
vec3 look(vec2 uv) {
	vec2 p = (uv*2.0 - 1.0)*vec2(1.0, 1.0/aspect);
	if (bend < 0.999) { float r = length(p)*edge, a = atan(r*bend)/bend; p *= r < 1e-4 ? edge/source : tan(min(a, 1.5))/(r/edge)/source; }
	return texture(view, p*vec2(0.5, 0.5*aspect) + 0.5).rgb;
}
void fragment() {
	vec2 uv = UV; float bad = 1.0 - signal, t = floor(clock*30.0);
	uv.x += jello*sin(uv.y*38.0 + clock*160.0);
	vec3 c;
	if (kind == 2) {
		float row = floor(uv.y*480.0), tear = smoothstep(0.45, 1.0, bad), roll = wave(uv.y*6.0 + clock*9.0, 1.0);
		uv.x += (hash(vec2(row, t)) - 0.5)*(0.0008 + 0.02*bad*bad) + tear*0.16*pow(roll, 9.0)*sign(hash(vec2(t, 3.0)) - 0.5);
		uv.y = (row + 0.5)/480.0; float px = 1.0/640.0;
		vec3 a = look(uv - vec2(px*0.7, 0.0)), b = look(uv + vec2(px*0.7, 0.0)), wide = (look(uv + vec2(px*2.5, 0.0)) + look(uv + vec2(px*5.0, 0.0)) + look(uv - vec2(px*2.0, 0.0)))/3.0;
		float y = dot((a + b)*0.5, vec3(0.299, 0.587, 0.114)) + dot(a - b, vec3(-0.18)); // sharpness edge of an analog camera
		vec3 chroma = wide - dot(wide, vec3(0.299, 0.587, 0.114)); float fade = 1.0 - smoothstep(0.55, 0.95, bad);
		float n = hash(vec2(floor(uv.x*720.0), row) + vec2(t*7.31, t*3.17)) - 0.5, dash = step(1.0 - 0.10*bad*bad, hash(vec2(floor(uv.x*60.0 + hash(vec2(row, t))*60.0), row + t*13.0)));
		c = vec3(y*0.96 + 0.02) + chroma*0.92*fade; c += n*(0.045 + 0.75*bad*bad) + dash*0.5*bad; c = mix(c, vec3(hash(vec2(floor(uv.x*500.0), row) + t)), smoothstep(0.86, 1.0, bad)*0.85);
		c *= 0.95 + 0.05*cos(UV.y*480.0*6.28318);
	} else if (kind == 1) {
		float lost = smoothstep(0.35, 1.0, bad), s = mix(1.0, 26.0, lost); vec2 cell = vec2(s*aspect, s)/lines*2.0; vec2 blk = floor(uv*vec2(aspect, 1.0)*26.0);
		float out_ = step(1.0 - lost*0.35, hash(blk + floor(clock*8.0))); vec2 q = lost > 0.01 ? mix(uv, (floor(uv/cell) + 0.5)*cell, max(step(0.25, lost), out_)) : uv;
		q += out_*lost*(vec2(hash(blk + t), hash(blk - t)) - 0.5)*0.08; c = look(q); c = mix(c, vec3(dot(c, vec3(0.3, 0.6, 0.1))), 0.5*lost*out_);
		c = clamp((c - 0.5)*1.03 + 0.5, 0.0, 1.0);
	} else c = look(uv);
	vec2 v = (UV - 0.5)*vec2(1.0, 1.0/aspect); if (bend < 0.999) c *= 1.0 - 0.75*dot(v, v);
	COLOR = vec4(c, 1.0);
}
