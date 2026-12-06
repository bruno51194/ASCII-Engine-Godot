shader_type canvas_item;
render_mode unshaded;

uniform sampler2D glyph_atlas : filter_nearest, repeat_disable;
uniform vec2 atlas_slots;
varying vec2 slot;

void vertex() {
    slot = round(INSTANCE_CUSTOM.rg * 255.0);
}

void fragment() {
    vec2 slot_pixels = vec2(textureSize(glyph_atlas, 0)) / atlas_slots;
    vec2 local_uv = (vec2(0.5) + UV * (slot_pixels - 1.0)) / slot_pixels;
    float ink = texture(glyph_atlas, (slot + local_uv) / atlas_slots).a;
    COLOR.a *= ink;
}
