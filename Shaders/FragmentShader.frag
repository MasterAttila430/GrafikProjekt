#version 330 core
out vec4 FragColor;

uniform vec3 uLightColor;
uniform vec3 uLightPosition;
uniform vec3 uViewPos;
uniform float uShininess;

uniform sampler2D uTexture;

uniform bool isSkybox;

// igaz, ha az objektumnak van texturaja (pl. a kisbusz)
uniform bool hasTexture;

in vec4 outCol;
in vec3 outNormal;
in vec3 outFragPosition;
in vec2 outTexture;

void main()
{
    if (isSkybox){
        vec4 textureColor = texture(uTexture, outTexture);
        FragColor = vec4(textureColor.rgb, 0);
    }
    else{
        // erosebb feny, hogy jobban latszodjanak a szinek
        float ambientStrenght = 0.4;
        vec3 ambientLight = ambientStrenght * uLightColor;

        float diffuseStrength = 0.6;
        vec3 norm = normalize(outNormal);
        vec3 lightDirection = normalize(uLightPosition - outFragPosition);
        float diff = max(dot(norm, lightDirection), 0);
        vec3 diffuseLight = diffuseStrength*diff*uLightColor;

        float specularStrength = 0.5;
        vec3 viewDir = normalize(uViewPos - outFragPosition);
        vec3 reflectDir = reflect(-lightDirection, norm);
        float spec = pow(max(dot(viewDir, reflectDir), 0.0), uShininess);
        vec3 specularLight = specularStrength * spec * uLightColor * max(0, dot(viewDir, norm))/dot(viewDir, norm);

        // a felulet szine: a texturabol, ha van, kulonben a csucs szine
        vec3 baseColor = outCol.rgb;
        if (hasTexture)
            baseColor = texture(uTexture, outTexture).rgb;

        vec3 result  = (ambientLight+diffuseLight+specularLight)*baseColor;

        FragColor = vec4(result, outCol.a);
    }
}