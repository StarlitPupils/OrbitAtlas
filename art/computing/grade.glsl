#version 430
uniform vec2 res;
uniform sampler2D src,glow1,glow2,glow3,glow4,glow5,glow6,noiseTex;
out vec4 frag;
vec3 film(vec3 x){
    return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);
}
void main(){
    vec2 uv=gl_FragCoord.xy/res;
    vec2 off=(uv-.5);
    vec2 lens=off*dot(off,off)*.0016;
    vec3 c=texture(src,uv).rgb;
    c.r=texture(src,uv+lens).r;
    c.b=texture(src,uv-lens).b;
    vec3 glow=.11*texture(glow1,uv).rgb+.13*texture(glow2,uv).rgb+.15*texture(glow3,uv).rgb
             +.19*texture(glow4,uv).rgb+.21*texture(glow5,uv).rgb+.21*texture(glow6,uv).rgb;
    c=c*.86+.31*glow;
    c*=1.13-.92*dot(off,off);
    c=pow(film(c),vec3(.46));
    c+=vec3(.006,.011,.025);
    c+=(texture(noiseTex,gl_FragCoord.xy/1024.).x-.5)*.013;
    frag=vec4(c,1.);
}
