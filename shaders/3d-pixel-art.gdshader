// 3D Pixel Art post-process shader.
// Source: https://godotshaders.com/shader/3d-pixel-art/
// Original author: ekkochambers
// License for shader code: GNU GPL v3.
//
// Adapted for this project as a fullscreen quad shader by writing clip-space
// POSITION in vertex().
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform sampler2D screentex : hint_screen_texture, filter_nearest;
uniform int pixelation_level : hint_range(1, 16, 1) = 2;
uniform float crush : hint_range(0.25, 8.0, 0.05) = 1.75;

void vertex() {
	POSITION = vec4(VERTEX, 1.0);
}

void fragment() {
	int pixel = max(pixelation_level, 1) * 2;

	vec2 pixel_uv = vec2(
		float(int(FRAGCOORD.x) % pixel),
		float(int(FRAGCOORD.y) % pixel)
	);

	pixel_uv.x = FRAGCOORD.x + floor(float(pixel) / 2.0 - pixel_uv.x);
	pixel_uv.y = FRAGCOORD.y + floor(float(pixel) / 2.0 - pixel_uv.y);

	vec4 screen = texture(screentex, pixel_uv / VIEWPORT_SIZE);
	float greyscale = max(screen.r, max(screen.g, screen.b));

	float low_color = floor(greyscale * crush) / crush;
	float high_color = ceil(greyscale * crush) / crush;

	float low_diff = abs(low_color - greyscale);
	float high_diff = abs(high_color - greyscale);
	float color_check = min(low_diff, high_diff);
	float dither = color_check - greyscale;

	ALBEDO = clamp(screen.rgb + vec3(dither), vec3(0.0), vec3(1.0));
	ALPHA = 1.0;
}
