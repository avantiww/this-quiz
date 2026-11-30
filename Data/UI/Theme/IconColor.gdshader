shader_type canvas_item;

uniform vec4 new_color : source_color = vec4(0.231, 0.247, 0.302, 1.0);

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	COLOR = vec4(new_color.rgb, tex.a);
}