#version 330 core

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform float uHealth;         // 0.0 .. 1.0 (viata curenta)
uniform float uGhostHealth;    // 0.0 .. 1.0 (urma / viata anterioara)
uniform int uSegments;         // numarul de segmente
uniform float uFlash;          // 0.0 .. 1.0 (efect de lovitura)
uniform float uAspect;         // raportul latime / inaltime al dreptunghiului

out vec4 FragColor;

// Distanta cu semn pana la un dreptunghi cu colturi rotunjite (centrat in origine)
float sdRoundedBox(vec2 p, vec2 b, float r)
{
    vec2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    // Coordonate centrate, corectate pentru aspect ratio ca colturile rotunjite sa fie circulare
    vec2 p = (vUV - 0.5) * vec2(uAspect, 1.0);
    vec2 halfSize = vec2(0.5 * uAspect, 0.5);
    float radius = 0.22;

    float dOuter = sdRoundedBox(p, halfSize, radius);
    float borderThickness = 0.06;
    float dInner = sdRoundedBox(p, halfSize - borderThickness, max(0.0, radius - borderThickness));

    // Antialiasing pe margini cu fwidth / smoothstep
    float aa = max(fwidth(dOuter), 0.004);
    float outerMask = 1.0 - smoothstep(-aa, aa, dOuter);
    float innerMask = 1.0 - smoothstep(-aa, aa, dInner);

    if (outerMask <= 0.001) discard;

    // Coordonata normalizata in interiorul barei [0, 1]
    float innerWidth = uAspect - 2.0 * borderThickness;
    float t = clamp((p.x + 0.5 * innerWidth) / max(innerWidth, 0.001), 0.0, 1.0);

    // Separatoare intre segmente
    float segMask = 1.0;
    if (uSegments > 1)
    {
        float segPos = fract(t * float(uSegments));
        float distToSep = min(segPos, 1.0 - segPos);
        float sepWidth = 0.035 * float(uSegments) / uAspect;
        float sepAA = max(fwidth(t * float(uSegments)), 0.01);
        segMask = smoothstep(sepWidth - sepAA, sepWidth + sepAA, distToSep);
    }

    // Culoarea vietii: rosu (<0.25) -> galben (~0.5) -> verde (>0.75) cu smoothstep
    vec3 colRed = vec3(0.92, 0.18, 0.16);
    vec3 colYellow = vec3(0.98, 0.78, 0.15);
    vec3 colGreen = vec3(0.20, 0.85, 0.35);

    vec3 healthCol = mix(colRed, colYellow, smoothstep(0.15, 0.50, uHealth));
    healthCol = mix(healthCol, colGreen, smoothstep(0.50, 0.85, uHealth));

    // Sub 25%, bara pulseaza
    if (uHealth < 0.25 && uHealth > 0.0)
    {
        float pulse = 0.5 + 0.5 * sin(uTime * 10.0);
        healthCol = mix(healthCol, vec3(1.0, 0.45, 0.40), 0.55 * pulse);
    }

    // Masca pentru viata curenta si urma (ghost)
    float healthAA = max(fwidth(t), 0.003);
    float fillMask = 1.0 - smoothstep(uHealth - healthAA, uHealth + healthAA, t);
    float ghostMask = 1.0 - smoothstep(uGhostHealth - healthAA, uGhostHealth + healthAA, t);

    // Culoarea fundalului interior, a urmei si a barei pline
    vec3 bgCol = vec3(0.10, 0.11, 0.14);
    vec3 ghostCol = vec3(0.95, 0.85, 0.65);

    vec3 innerCol = bgCol;
    innerCol = mix(innerCol, ghostCol, ghostMask * segMask);
    innerCol = mix(innerCol, healthCol, fillMask * segMask);

    // Efect de flash la lovitura
    innerCol = mix(innerCol, vec3(1.0, 1.0, 1.0), uFlash * 0.75 * max(fillMask, ghostMask));

    // Rama metalica intunecata
    vec3 borderCol = vec3(0.18, 0.20, 0.25);
    vec3 finalCol = mix(borderCol, innerCol, innerMask);

    FragColor = vec4(finalCol, outerMask);
}
