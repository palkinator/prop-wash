// The little screen in the goggles, as the headset shows it: the edge fades within a few pixels, because a hard one flickers when the head moves.
shader_type canvas_item;
void fragment() {
  vec2 d = min(UV, 1.0 - UV)*vec2(1920.0, 1080.0);
  COLOR = vec4(texture(TEXTURE, UV).rgb*smoothstep(0.0, 3.0, min(d.x, d.y)), 1.0);
}
