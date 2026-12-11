#version 330 core

// Tema, varianta A: o scena de noapte. Iluminare Phong / Blinn-Phong calculata in FRAGMENT shader,
// in world space (vertex shaderul este phong.vert: trimite pozitia si normala in world space).
//   luna     = lumina DIRECTIONALA: aceeasi directie peste tot, fara atenuare (uMoonDir = directia in care merge lumina);
//   felinare = 4 lumini PUNCTIFORME, cu atenuare; pozitiile si intensitatile vin ca tablouri de uniforme;
//   lanterna = lumina SPOT, legata de camera: lumineaza doar in interiorul unui con, cu marginea neteda.
// uEmission = lumina proprie a suprafetei (ferestrele caselor); 0 pentru restul obiectelor.

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uViewPos;
uniform bool uBlinn;           // uniforma cadrului (tasta B): Phong sau Blinn-Phong

uniform vec3 uAmbient;
uniform vec3 uEmission;

uniform vec3 uMoonDir;         // directia in care MERGE lumina lunii (de la luna spre scena)
uniform vec3 uMoonColor;
uniform float uMoonStrength;

#define LAMPS 4
uniform vec3 uLampPos[LAMPS];
uniform float uLampPower[LAMPS];   // 0 = stins, 1 = aprins (Tween din C#)
uniform vec3 uLampColor;

uniform vec3 uSpotPos;
uniform vec3 uSpotDir;
uniform float uSpotPower;
uniform float uSpotAngle;          // grade: jumatatea deschiderii conului (unghiul exterior)

uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

// Contributia unei lumini: difuza + speculara. L = directia SPRE lumina (de la fragment),
// "light" = culoarea ei inmultita cu intensitatea (si cu atenuarea, daca este cazul).
vec3 shade(vec3 N, vec3 V, vec3 L, vec3 light)
{
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)   // in umbra nu exista reflexie speculara
    {
        if (uBlinn)
        {
            vec3 H = normalize(L + V);
            specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
        }
        else
        {
            vec3 R = reflect(-L, N);
            specular = pow(max(dot(R, V), 0.0), uShininess);
        }
    }
    return (diffuse * vBase + uKs * specular) * light;
}

// Atenuarea felinarelor: 1 / (kc + kl * d + kq * d * d)
float lampAttenuation(float d)
{
    return 1.0 / (1.0 + 0.09 * d + 0.032 * d * d);
}

void main()
{
    vec3 N = normalize(vNormal);            // dupa interpolare normala nu mai are lungimea 1
    vec3 V = normalize(uViewPos - vWorldPos);

    // Ambientala (lumina slaba, difuza, a cerului de noapte) + lumina proprie.
    vec3 color = uAmbient * vBase + uEmission * vBase;

    // 1. Luna: directionala, fara atenuare. L = normalize(-uMoonDir).
    color += shade(N, V, normalize(-uMoonDir), uMoonColor * uMoonStrength);

    // 2. Felinarele: punctiforme, cu atenuare.
    for (int i = 0; i < LAMPS; i++)
    {
        vec3 toLamp = uLampPos[i] - vWorldPos;
        float d = max(length(toLamp), 0.001);
        color += shade(N, V, toLamp / d, uLampColor * (1.6 * uLampPower[i] * lampAttenuation(d)));
    }

    // 3. Lanterna: spot. Directia de la lumina spre fragment este -L; conul este dat de
    //    smoothstep(cos(unghi exterior), cos(unghi interior), dot(-L, directia spotului)).
    vec3 toSpot = uSpotPos - vWorldPos;
    float ds = max(length(toSpot), 0.001);
    vec3 Ls = toSpot / ds;
    float cosTheta = dot(-Ls, normalize(uSpotDir));
    float outerCos = cos(radians(uSpotAngle));
    float innerCos = cos(radians(uSpotAngle * 0.75));
    float cone = smoothstep(outerCos, innerCos, cosTheta);
    color += shade(N, V, Ls, vec3(1.0, 0.97, 0.9) * (3.0 * uSpotPower * cone / (1.0 + 0.02 * ds * ds)));

    FragColor = vec4(color, 1.0);
}
