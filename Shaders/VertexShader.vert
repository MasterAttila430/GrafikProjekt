#version 330 core
layout (location = 0) in vec3 vPos;
layout (location = 1) in vec4 vCol;
layout (location = 2) in vec3 vNormal;
layout (location = 3) in vec2 vTexture;

uniform mat4 uModel;
uniform mat3 uNormal;
uniform mat4 uView;
uniform mat4 uProjection;

uniform bool isSkybox;

out vec4 outCol;
out vec3 outNormal;
out vec3 outFragPosition;
out vec2 outTexture;
        
void main()
{
	outCol = vCol;
    outNormal = uNormal*vNormal;
    outTexture = vTexture;
    outFragPosition = vec3(uModel*vec4(vPos, 1.0));
    if (isSkybox){
        gl_Position = (uProjection*uView*uModel*vec4(vPos.x, vPos.y, vPos.z, 1.0)).xyww;
    }
    else{
        gl_Position = uProjection*uView*uModel*vec4(vPos.x, vPos.y, vPos.z, 1.0);
    }
}