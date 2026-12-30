// Only for the shadow map: each clump throws the shadow of one bunch of leaves that faces the sun. Corner points: middle of the clump, uv which corner, COLOR.b half the size/4 m.
shader_type spatial;
render_mode cull_disabled, unshaded, world_vertex_coords;
#include "res://game/shaders/wash.gdshaderinc"
uniform sampler2DArray look : filter_linear_mipmap, repeat_disable;
varying vec2 at;
void vertex() {
	float k = length(MODEL_MATRIX[1].xyz)*COLOR.b*4.0, a = COLOR.r*6.28; vec3 x = normalize(cross(vec3(0.0, 1.0, 0.0), wash_sun)), y = cross(wash_sun, x); vec2 c = UV*2.0 - 1.0; c = vec2(c.x*cos(a) - c.y*sin(a), c.x*sin(a) + c.y*cos(a));
	VERTEX += (x*c.x + y*c.y)*k; NORMAL = wash_sun; at = UV;
}
void fragment() { ALPHA = texture(look, vec3(at, 3.0)).a; ALPHA_SCISSOR_THRESHOLD = 0.5; }
