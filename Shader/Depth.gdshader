// Depth looks for the trees and bushes on the mountain: farther ones go grey and sink into the mist,
// near ones in the foreground can sit in shade. Applied per sprite through a shared material.
shader_type canvas_item;

uniform vec4 fog_color : source_color = vec4(0.72, 0.77, 0.84, 1.0);   // set each frame from the sky's haze
uniform float fog : hint_range(0.0, 1.0) = 0.0;     // how far toward the mist colour
uniform float grey : hint_range(0.0, 1.0) = 0.0;    // how much colour is drained
uniform float shade : hint_range(0.0, 1.0) = 0.0;   // how much darker (out of the light)

void fragment() {
	vec4 c = COLOR;                                   // the texture colour times the sprite's modulate
	float l = dot(c.rgb, vec3(0.30, 0.59, 0.11));
	c.rgb = mix(c.rgb, vec3(l), grey);
	c.rgb *= 1.0 - shade;
	c.rgb = mix(c.rgb, fog_color.rgb, fog);
	COLOR = c;
}
