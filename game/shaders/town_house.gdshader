// Houses beyond the solid ones: a box with a gable or flat roof, windows only as a pattern. One call for all of them. UV.x of the mesh: 1 roof; INSTANCE_CUSTOM: colour of the roof, random number
shader_type spatial;
#include "res://game/shaders/wash.gdshaderinc"
varying vec3 q; varying flat vec3 wall; varying flat vec4 inst; varying flat float roof; varying flat vec3 face;
void vertex() { if (INSTANCE_CUSTOM.a > 1.4) { VERTEX.y = min(VERTEX.y, 1.0); if (UV.x > 0.5) NORMAL = vec3(0.0, 1.0, 0.0); } /* flat roof */ vec3 k = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); q = VERTEX*k; wall = COLOR.rgb*COLOR.rgb; inst = INSTANCE_CUSTOM; roof = UV.x; face = NORMAL; NORMAL = normalize(NORMAL/(k*k)); /* the instance multiplies by k once more */ }
float span(float x, float a, float b, float w) { return clamp((min(x + 0.5*w, b) - max(x - 0.5*w, a))/w, 0.0, 1.0); }
void fragment() {
	vec3 c = wall; if (roof > 0.5) c = inst.rgb*inst.rgb*(0.9 + 0.2*fract(inst.a*7.0)); else { float u = abs(face.x) > 0.5 ? q.z : q.x, wx = max(fwidth(u), 1e-3), wy = max(fwidth(q.y), 1e-3), x = mod(u, 3.1) - 1.55, y = mod(q.y - 0.4, 3.0); c = mix(c, vec3(0.045, 0.05, 0.055), mix(span(abs(x), -1.0, 0.55, min(wx, 1.2)), 0.36, smoothstep(0.8, 2.0, wx))*mix(span(y, 0.9, 2.4, min(wy, 1.2)), 0.5, smoothstep(0.8, 2.0, wy))*0.85*step(q.y, 60.0)); c *= mix(0.75, 1.0, smoothstep(0.0, 5.0, q.y)); }
	ALBEDO = c; ROUGHNESS = 0.9; SPECULAR = 0.25; AO = roof > 0.5 ? 1.0 : 0.72; AO_LIGHT_AFFECT = 0.0;
}
void light() { DIFFUSE_LIGHT += LIGHT_COLOR/PI*max(dot(NORMAL, LIGHT), 0.0); }
