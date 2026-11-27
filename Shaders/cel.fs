#version 330
in vec3 fragNormal;
in vec4 fragColor;

uniform vec3 lightDir;
uniform vec4 colDiffuse;

out vec4 finalColor;

void main() {
    float diff = dot(normalize(fragNormal), normalize(lightDir));

    float shade = 1.0;
    if (diff > 0.5) {
        shade = 1.0;
      } else if (diff > 0.0) {
          shade = 0.72;
        } else {
            shade = 0.42;
          }
          vec3 shadowTint = mix(vec3(0.80,0.80,1.05), vec3 (1.0), shade);
          vec4 baseColor = fragColor * colDiffuse;

          finalColor = vec4(baseColor.rgb * shade * shadowTint, baseColor.a);
  }
