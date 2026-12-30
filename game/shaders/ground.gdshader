// Ground from the pad to the horizon: turf close by, wood floor, fields and wooded hills far away.
shader_type spatial;
render_mode specular_disabled;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;   // r soft, g finer, b cells, a crests
uniform sampler2D turf : filter_linear_mipmap_anisotropic, repeat_enable;    // rgb colour around 0.5, a height; 2.4 m
uniform sampler2D land : filter_linear, repeat_disable;                      // 840 m: height, height of the grass, sun, under trees
uniform sampler2D tint : filter_linear_mipmap, repeat_disable;               // 840 m: root of twice the colour of the meadow, a dryness
uniform sampler2D shade : filter_linear_mipmap, repeat_disable;              // 840 m: how much sun gets past the trees
uniform sampler2D yard : filter_linear_mipmap, repeat_disable;   // 256 m: r grass left, g bare earth
uniform sampler2D distant : filter_linear_mipmap, repeat_disable;            // 3800 m: r wood, g kind of field, b relief, a sun
varying vec3 wp;
varying float bake;
varying float tuft;

varying float away;   // depth, for the shade
void vertex() { wp = (MODEL_MATRIX*vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	away = -VERTEX.z;
	vec2 p = wp.xz, q = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8))*p; float d = length(VERTEX), r = length(p);
	vec4 c = texture(noise, p/13.7), e = texture(noise, q/3.1), m = texture(tint, p/840.0 + 0.5);
	float near = 1.0 - smoothstep(385.0, 415.0, r); vec4 l = texture(land, p/840.0 + 0.5); float under = mix(1.0, l.a, near); vec4 y = r < 124.0 ? texture(yard, p/256.0 + 0.5) : vec4(1.0, 0.0, 0.0, 0.0);
	vec3 col = m.rgb*m.rgb*0.5;
	// turf seen from above, mixed from two cuts so that it does not repeat
	float k = smoothstep(0.42, 0.58, e.r*0.6 + c.g*0.4); vec4 t = mix(texture(turf, p/2.4), texture(turf, q/2.9 + 0.37), k); float close = 1.0 - smoothstep(12.0, 70.0, d);
	vec3 grass = col*mix(vec3(1.0), t.rgb*2.0, 0.85*close + 0.15)*mix(1.0, 0.62 + 0.62*t.a, close);
	grass *= 1.0 + 0.10*(sin(dot(p, vec2(0.5299, 1.8944)) + 2.0*c.r*0.5)*0.5)*smoothstep(12.0, 40.0, r); // the machine that cut the hay went up and down in lanes of 3.2 m
	grass *= 0.86 + 0.28*e.g;
	float stand = near*smoothstep(0.03, 0.12, l.g*y.r)*(1.0 - smoothstep(35.0, 95.0, d)); grass *= 1.0 - 0.38*stand; // between standing blades it is darker
	// worn places: short, yellowish, earth showing through
	float bare = smoothstep(0.35, 0.75, y.g + (e.r - 0.5)*0.7 + (t.a - 0.5)*0.5), worn = 1.0 - smoothstep(0.15, 0.8, y.r);
	grass = mix(grass, vec3(0.170, 0.150, 0.062)*(0.55 + 0.9*t.a), worn*0.55); vec3 earth = mix(vec3(0.105, 0.080, 0.050), vec3(0.185, 0.150, 0.098), e.g*0.7 + 0.3*c.r)*(0.55 + 0.9*t.a); grass = mix(grass, earth, bare*0.92);
	// under the trees: old leaves, moss, low green
	float floor_ = smoothstep(0.25, 0.8, under + (e.r - 0.5)*0.35); vec3 litter = mix(vec3(0.058, 0.042, 0.026), vec3(0.034, 0.047, 0.015), smoothstep(0.36, 0.56, c.r*0.5 + e.g*0.5))*(0.55 + 0.9*t.a); grass = mix(grass, litter, floor_*0.9);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX*vec4((e.g - 0.5)*0.35, 0.0, (c.g - 0.5)*0.35, 0.0)).xyz);
	tuft = mix(0.74, 0.35 + 0.75*t.a, close); AO = mix(0.80, 0.30 + 0.75*t.a, close)*mix(1.0, 0.42, floor_);
	bake = mix(1.0, texture(shade, p/840.0 + 0.5).r, near);
	if (r > 300.0) { // hills: wood as a rough canopy, fields between
		float far = smoothstep(380.0, 420.0, r); vec4 w = texture(distant, p/3800.0 + 0.5), n1 = texture(noise, p/95.0), n2 = texture(noise, q/620.0);
		float wood = smoothstep(0.40, 0.60, w.r + (n1.r - 0.5)*0.25); vec3 green = mix(vec3(0.030, 0.046, 0.013), vec3(0.052, 0.066, 0.018), n2.r)*(0.55 + 0.9*n1.b); green = mix(green, vec3(0.018, 0.032, 0.014), smoothstep(0.52, 0.62, n2.g));
		vec3 open = w.g < 0.33 ? vec3(0.090, 0.112, 0.032) : w.g < 0.62 ? vec3(0.210, 0.175, 0.085) : vec3(0.125, 0.125, 0.040); open *= 0.85 + 0.3*n2.r;
		grass = mix(grass, mix(open, green, wood), far); tuft = mix(tuft, mix(0.8, 0.55 + 0.35*n1.b, wood), far); AO = mix(AO, mix(0.85, 0.45 + 0.4*n1.b, wood), far); bake = mix(bake, w.a, far);
		NORMAL = normalize(NORMAL + (VIEW_MATRIX*vec4((n1.g - 0.5), 0.0, (texture(noise, p/95.0 + 0.31).g - 0.5), 0.0)).xyz*far*wood*1.3);
	}
	ALBEDO = grass; ROUGHNESS = 1.0;
}

void light() {
	float up = max(dot(NORMAL, LIGHT), 0.0), s = sun_shade(ATTENUATION, bake, away);
	DIFFUSE_LIGHT += LIGHT_COLOR/PI*s*grass_light(up, up*0.85 + 0.12, tuft, dot(VIEW, LIGHT), ALBEDO);
}
