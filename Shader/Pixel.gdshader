// The 8-bit look for the low-resolution view (640x360, blown up 2x in square pixels): every pixel is
// snapped to a fixed palette of 32 colours, with a 4x4 ordered (Bayer) dither so in-between
// shades become checker patterns, the way old consoles faked colours they could not show.
// The palette is warm and natural - earth, foliage, sky, skin, night - so the mountain, the family
// and the day-night light all land on it.
shader_type canvas_item;

uniform float strength : hint_range(0.0, 1.0) = 0.15;  // 0 = original colours, 1 = full palette; light touch (15 %) so the art stays clear
uniform float dither : hint_range(0.0, 1.0) = 0.5;     // how much in-between shades checker
uniform float pixel_size = 1.0;                        // bigger = chunkier pixels (in view pixels)

const vec3 PALETTE[32] = vec3[](
	vec3(0.059, 0.051, 0.078), vec3(0.169, 0.129, 0.204), vec3(0.290, 0.231, 0.322), vec3(0.431, 0.353, 0.420),
	vec3(0.227, 0.141, 0.094), vec3(0.369, 0.231, 0.141), vec3(0.541, 0.353, 0.200), vec3(0.725, 0.510, 0.290),
	vec3(0.890, 0.698, 0.486), vec3(0.961, 0.843, 0.659), vec3(0.118, 0.227, 0.149), vec3(0.184, 0.369, 0.180),
	vec3(0.310, 0.541, 0.208), vec3(0.525, 0.722, 0.290), vec3(0.776, 0.867, 0.431), vec3(0.071, 0.141, 0.247),
	vec3(0.141, 0.278, 0.478), vec3(0.247, 0.455, 0.710), vec3(0.475, 0.690, 0.902), vec3(0.765, 0.886, 0.961),
	vec3(0.420, 0.122, 0.165), vec3(0.702, 0.227, 0.227), vec3(0.878, 0.439, 0.290), vec3(0.949, 0.647, 0.255),
	vec3(0.969, 0.863, 0.435), vec3(0.898, 0.561, 0.690), vec3(0.361, 0.373, 0.420), vec3(0.557, 0.573, 0.627),
	vec3(0.769, 0.780, 0.812), vec3(1.000, 1.000, 1.000), vec3(0.478, 0.302, 0.494), vec3(0.235, 0.431, 0.431));

const float BAYER[16] = float[](
	0.0, 8.0, 2.0, 10.0,
	12.0, 4.0, 14.0, 6.0,
	3.0, 11.0, 1.0, 9.0,
	15.0, 7.0, 13.0, 5.0);

vec3 nearest(vec3 c) {
	vec3 best = PALETTE[0];
	float bestD = 1e9;
	for (int i = 0; i < 32; i++) {
		vec3 d = (c - PALETTE[i]) * vec3(0.30, 0.59, 0.11);   // weighted like the eye sees
		float dist = dot(d, d) + dot(c - PALETTE[i], c - PALETTE[i]) * 0.15;
		if (dist < bestD) { bestD = dist; best = PALETTE[i]; }
	}
	return best;
}

void fragment() {
	vec2 texel = TEXTURE_PIXEL_SIZE * max(pixel_size, 1.0);
	vec2 uv = (floor(UV / texel) + 0.5) * texel;
	vec3 c = texture(TEXTURE, uv).rgb;

	ivec2 p = ivec2(floor(UV / texel)) % 4;
	float threshold = (BAYER[p.y * 4 + p.x] + 0.5) / 16.0 - 0.5;
	vec3 q = nearest(clamp(c + threshold * dither * 0.12, 0.0, 1.0));
	COLOR = vec4(mix(c, q, strength), 1.0);
}
