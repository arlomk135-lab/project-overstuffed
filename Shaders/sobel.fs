#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;     // Screen width and height
uniform float edgeThickness; // e.g., 1.5 or 2.0
uniform float threshold;     // Sensitivity (e.g., 0.15)
uniform vec4 outlineColor;   // Usually black or very dark purple/navy for anime vibes

out vec4 finalColor;

// Helper to get pixel brightness
float getLuminance(vec3 color) {
    return dot(color, vec3(0.299, 0.587, 0.114));
}

void main() {
    vec2 texel = (1.0 / resolution) * edgeThickness;
 vec3 tl = texture(texture0, fragTexCoord + vec2(-texel.x,  texel.y)).rgb;
vec3 t  = texture(texture0, fragTexCoord + vec2( 0.0,      texel.y)).rgb;
vec3 tr = texture(texture0, fragTexCoord + vec2( texel.x,  texel.y)).rgb;
vec3 l  = texture(texture0, fragTexCoord + vec2(-texel.x,  0.0)).rgb;
vec3 r  = texture(texture0, fragTexCoord + vec2( texel.x,  0.0)).rgb;
vec3 bl = texture(texture0, fragTexCoord + vec2(-texel.x, -texel.y)).rgb;
vec3 b  = texture(texture0, fragTexCoord + vec2( 0.0,     -texel.y)).rgb;
vec3 br = texture(texture0, fragTexCoord + vec2( texel.x, -texel.y)).rgb;

vec3 gx = -tl - 2.0 * l - bl + tr + 2.0 * r + br;
vec3 gy = -tl - 2.0 * t - tr + bl + 2.0 * b + br;
float edge = length(sqrt(gx * gx + gy * gy));

       vec4 baseColor = texture(texture0, fragTexCoord);

    // Draw crisp ink line if edge strength crosses threshold
    if (edge > threshold) {
        finalColor = outlineColor;
    } else {
        finalColor = baseColor;
    }
}

