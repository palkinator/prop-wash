// Shared by everything that grows. Set by View every frame as global shader parameters; Godot axes, linear colours.
global uniform vec3 wash_sun;     // towards the sun
global uniform vec4 wash_wind;    // xy direction (x, z), z speed in m/s
global uniform vec4 wash_drift;   // xy how far the wind has travelled, z seconds
global uniform vec4 wash_drone;   // xyz position, w strength of the downwash on the ground 0..1
global uniform vec4 wash_eye;     // xyz middle of the detailed area, w how many times the picture is enlarged compared with the FPV camera
global uniform vec4 wash_far;     // x shadows start to fade, y shadows end, z trees change to flat pictures from, w to
global uniform float wash_px;     // width of a pixel at 1 m

float hash21(vec2 p) { vec3 q = fract(vec3(p.xyx)*0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y)*q.z); }
// interleaved gradient noise: even spread for fading by leaving pixels out
float ign(vec2 p) { return fract(52.9829189*fract(dot(p, vec2(0.06711056, 0.00583715)))); }
// beyond the reach of the shadow map the shade computed at start takes over. Godot fades its own one out to full sun over the same metres: what it
// has added there is taken off again. The product of both let a quarter of the sun through in the middle of them, a bright ring that went with the camera
float sun_shade(float shadow, float baked, float depth) { return clamp(shadow - (1.0 - baked)*smoothstep(wash_far.x, wash_far.y, depth), 0.0, 1.0); }

// Sunlight on grass. Not a surface but many thin blades: lit from behind they glow, and with the sun in the back one sees few shadows.
// up: how much the sun looks down on the ground, face: at the blade itself, h: 0 root .. 1 tip
vec3 grass_light(float up, float face, float h, float toSun, vec3 albedo) {
	float deep = mix(0.30, 1.0, h); float back = max(-toSun, 0.0), glow = back*back*back;
	return vec3((0.55*up + 0.50*face)*deep*(1.0 + 0.35*max(toSun, 0.0))) + vec3(1.25, 1.15, 0.45)*(glow*0.95*deep*(0.45 + 0.55*up));
}
