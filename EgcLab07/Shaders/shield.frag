#version 330 core

in vec3 vColor;
in vec2 vUV;
in vec3 vLocalPos;

uniform bool uShowUV;
uniform float uTime;
uniform float uShieldAlpha;    // 0.0 = oprit, 1.0 = pornit (animat lin cu Tween)
uniform float uBandFreq;       // frecventa benzilor de energie
uniform float uShieldSpeed;    // viteza benzilor de energie
uniform float uFlash;          // puls la lovitura pe scut
uniform vec3 uShieldColor;     // culoarea de baza a scutului

out vec4 FragColor;

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    if (uShieldAlpha <= 0.001) discard;

    // Benzi de energie animate pe verticala / sfera
    float coord = vLocalPos.y * uBandFreq - uTime * uShieldSpeed;
    float wave = 0.5 + 0.5 * sin(6.2831853 * coord);
    float band = smoothstep(0.35, 0.95, wave);

    // Grila hexagonala / energetica subtila din coordonatele UV
    vec2 gridUV = fract(vUV * vec2(18.0, 9.0));
    vec2 distEdge = min(gridUV, 1.0 - gridUV);
    float hexLine = 1.0 - smoothstep(0.03, 0.08, min(distEdge.x, distEdge.y));

    vec3 col = mix(uShieldColor * 0.55, uShieldColor * 1.35 + vec3(0.25), band);
    col += uShieldColor * 0.35 * hexLine;
    col = mix(col, vec3(1.0, 0.95, 0.85), uFlash * 0.65);

    // Transparenta variabila: mai intensa pe benzile de energie si la margini (fresnel simplu)
    float alpha = (0.18 + 0.42 * band + 0.15 * hexLine + 0.25 * uFlash) * uShieldAlpha;
    alpha = clamp(alpha, 0.0, 0.92);

    FragColor = vec4(col * vColor, alpha);
}
