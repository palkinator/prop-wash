// Spray paint on the walls of the foundry (ViewSpray.cs): the picture lies 4 mm in front of the wall and knows what it is painted on, so joints, waves and loose plaster go on under the paint.
shader_type spatial;
render_mode blend_mix, depth_draw_never;
#include "res://game/shaders/town.gdshaderinc"
uniform sampler2D spray : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying flat vec4 a; // place in the picture with all of them
varying flat vec4 b; // corner on the wall and size, metres
varying flat vec4 k; // r*8: 0 brick, 1 plaster, 2 steel, 3 concrete; g: age, b: upper floor, a: how much of it is left
void vertex() { a = CUSTOM0; b = CUSTOM1; k = COLOR; wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	away = -VERTEX.z; vec4 lm = texture(lamp, UV2); bake = lm.r; inset = 1.0; shine = 0.0; float sky = lm.g, w = max(fwidth(UV.x), fwidth(UV.y)), wx = max(fwidth(UV.x), 1e-4), wy = max(fwidth(UV.y), 1e-4), near = 1.0 - smoothstep(0.015, 0.08, w), kind = floor(k.r*8.0 + 0.5), h = 0.0, rough = 0.55; vec2 uv = UV, at = (uv - b.xy)/b.zw; vec3 n = normalize(NORMAL);
	vec4 p = texture(spray, a.xy + vec2(at.x, 1.0 - at.y)*a.zw), n1 = texture(noise, uv/8.7 + 0.37), n2 = texture(noise, uv/1.3 + 1.11), n3 = texture(noise, uv/0.42); vec3 c = p.rgb; float left = p.a*k.a, dust = texture(noise, vec2(uv.x/1.4, uv.y/12.0) + 0.7).g;
	if (kind < 0.5) { // the same courses as LOOK 10 in town.gdshader
		vec2 q = vec2(0.25, 0.077); float line = floor(uv.y/q.y), odd = mod(line, 2.0)*0.5, one = hash21(vec2(floor(uv.x/q.x + odd), line)), j = max(comb(uv.y, q.y, 0.012, wy), comb(uv.x + odd*q.x, q.x, 0.011, wx)); h = -0.006*j - 0.02*step(0.985, one)*(1.0 - j)*near; c *= mix(1.0, 0.86 + 0.24*one, near); left *= 1.0 - (0.30 + 0.35*k.g)*j*smoothstep(0.25, 0.65, n3.g + 0.15) - 0.8*step(0.985, one)*near; left *= 1.0 - k.g*0.75*smoothstep(0.50, 0.68, n2.g*0.6 + n3.r*0.4); rough = 0.8;
	} else if (kind < 1.5) { // where the plaster of LOOK 11 has come off, old paint went with it
		float z = k.b > 0.5 && wp.y > 4.25 ? wp.y - 4.4 : wp.y, worn = texture(noise, uv/6.3 + 0.1).g*0.55 + texture(noise, uv/2.1 + 0.6).r*0.30 + n2.g*0.15, large = texture(noise, uv/19.0 + 0.33).r + 0.10*smoothstep(1.6, 0.0, z), lim = 0.60 - 0.42*(large - 0.5), bare = smoothstep(lim - 0.012, lim + 0.004 + w*0.5, worn); left *= 1.0 - bare*mix(0.25, 1.0, smoothstep(0.15, 0.45, k.g)); left *= 1.0 - k.g*0.6*smoothstep(0.55, 0.70, n3.g*0.5 + n2.r*0.5); h = 0.012*(1.0 - bare) + n2.g*0.001; rough = 0.6; dust = texture(noise, vec2(uv.x/1.2, uv.y/9.0) + 0.7).g;
	} else if (kind < 2.5) { float chip = smoothstep(0.575, 0.590, texture(noise, uv/2.3 + 0.37).g*0.55 + n2.g*0.30 + n1.b*0.15); left *= 1.0 - 0.9*chip; rough = 0.45; }
	else { left *= 1.0 - k.g*smoothstep(0.40, 0.62, n2.g*0.55 + n3.g*0.45); h = n2.g*0.002; rough = 0.85; }
	c *= (0.86 + 0.22*n1.r)*(1.0 - 0.34*smoothstep(0.45, 0.75, dust)); c = mix(c, vec3(dot(c, vec3(0.3, 0.55, 0.15)))*vec3(1.05, 1.0, 0.92), 0.10 + 0.28*k.g); c = mix(c, vec3(0.055, 0.050, 0.042), 0.35*smoothstep(0.9, 0.1, wp.y)*n2.g*step(kind, 2.5)); // sooty, bleached, splashed at the foot
	vec3 rough_ = bump(n, VERTEX, h*near); if (near > 0.0) n = rough_; ALBEDO = c; NORMAL = n; ROUGHNESS = rough; SPECULAR = 0.3; AO = mix(0.44, 1.0, sky); AO_LIGHT_AFFECT = 0.0; ALPHA = clamp(left, 0.0, 1.0);
}
