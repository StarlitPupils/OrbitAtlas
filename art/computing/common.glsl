#version 430
uniform vec2 res;
uniform float phase;
uniform sampler3D volume;
uniform sampler2D noiseTex;
out vec4 frag;
const float pi=3.14159265359, tau=2.*pi;
const vec3 blue=vec3(.05,.68,1.), ice=vec3(.08,.93,1.), gold=vec3(1.,.46,.14);
const vec3 white=vec3(.88,.97,1.);
const vec3 black=vec3(.002,.004,.01);
float sat(float n) { return clamp(n, 0., 1.); }
float sq(float n){return n*n;}
float bell(float n){return exp2(-n*n);}
float noise3(vec3 p){return textureLod(volume,p/128.,0.).x;}
vec4 hash2(vec2 p){return textureLod(noiseTex,(mod(p,1024.)+.5)/1024.,0.);}
float n2(vec2 p){return textureLod(noiseTex,(p+.5)/1024.,0.).x;}
mat2 rot(float a) {return mat2(cos(a),sin(a),-sin(a),cos(a));}
float fb(vec3 p,int n) {
    float a=.5,b=0.;
    for(int i=0;i<n;++i){
        b+=a*noise3(p);
        p=p.zxy*2.09+vec3(.27,6.17,1.1);
        p.xy=mat2(.8,-.6,.6,.8)*p.xy;
        a*=.515;
    }
    return b;
}
float widthPx() {return 1./res.y;}
float stroke(float d,float w) {
    float s=.72/res.y;
    return smoothstep(-s,s,w-abs(d));
}
float tick(float u,float count) {return abs(fract(u*count+.5)-.5)*tau/count;}
vec2 centerBH;
float radiusBH;
float pulse, focus;
