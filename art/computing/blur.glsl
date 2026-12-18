#version 430
uniform vec2 res;
uniform sampler2D src;
out vec4 frag;
void main(){
    vec2 u=gl_FragCoord.xy/res;
    vec3 col=vec3(0.);
    for(int i=-1;i<=1;++i)for(int j=-1;j<=1;++j){
        float k=(i==0?.5:.25)*(j==0?.5:.25);
        col+=k*texture(src,u+vec2(i,j)*.74/res).rgb;
    }
    frag=vec4(col,1.);
}
