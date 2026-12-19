// Orthographic projection of a ruled Mobius strip. The marker in
// SceneMathematics.cs follows this same parametrization for two turns.
uniform vec2 jitter;
uniform float sampleWeight;
const float scale=111.;
const float edge=.396;
vec3 frame(float t,float s){
    float u=.5*t+.17;
    float r=1.+s*cos(u);
    float x=r*cos(t),y=r*sin(t),z=s*sin(u);
    return vec3(rot(-.285)*vec2(x,.60*y+.80*z),-.80*y+.60*z)*scale;
}
float det(vec2 a,vec2 b){return a.x*b.y-a.y*b.x;}
float fine(float v,float freq,float pixels){return abs(fract(v*freq+.5)-.5)*pixels/freq;}
vec4 ribbon(vec2 p,float t,float s){
    vec3 f=frame(t,s);
    vec3 du=(frame(t+.002,s)-frame(t-.002,s))/.004;
    vec3 dv=frame(t,1.)-frame(t,0.);
    float area=abs(det(du.xy,dv.xy));
    float u=area/max(1.,length(dv.xy)),v=area/max(1.,length(du.xy));
    float a=abs(normalize(cross(du,dv)).z);
    float h=abs(s)/edge;
    float w=t/tau;
    float fil=fine(s,12./edge,v);
    float rib=fine(w,136.,u*tau);
    float d=(1.-h)*edge*v;
    float fade=smoothstep(1.,32.,v);
    float fold=smoothstep(.07,.71,a);
    vec3 lavender=vec3(.53,.19,1.);
    vec3 cyan=vec3(.045,.63,1.);
    vec3 color=mix(lavender,cyan,.5+.5*cos(2.*t-1.17));
    color=mix(color,vec3(1.,.164,.635),.68*pow(.5+.5*sin(t*3.3+1.4),4.));
    vec3 core=vec3(.014,.006,.049)+color*(.055+.085*sq(sin(t*3.+h*2.)));
    float strands=(.42*bell(fil/.134)+.30*bell(rib/.094))*fade;
    float narrow=bell(fine(s,3./edge,v)/.18);
    float grid=(strands+.29*narrow*fade)*(.77+.34*fold);
    float light=bell((d-2.67)/.176)+.42*bell((d-3.9)/.13);
    float contour=(.31*bell(d/3.2)+3.8*bell(d/.534))*fade;
    vec3 fringe=mix(vec3(1.,.59,.28),white,.64+.31*cos(t*2.+.85));
    vec3 col=core*fold+color*grid;
    col+=color*bell((a-.062)/.105)*.75;
    col+=(color*.54+fringe*.44)*(contour+.64*light);
    col+=color*pow(sat(1.-a),3.)*.24;
    float node=length(vec2(rib,fine(s,4./edge,v)));
    float spark=bell(node/.301)*fade*pow(.5+.5*sin(9.*t+h*3.7),2.);
    col+=vec3(1.,.83,.7)*spark*.86;
    return vec4(col,.81);
}
vec3 surface(vec2 p,vec3 sky){
    float dt=tau/104.;
    float left=0.;
    vec3 first=frame(0.,0.),axis=frame(0.,1.)-first;
    float prev=det(p-first.xy,axis.xy);
    vec4 nearLayer=vec4(0.),rear=vec4(0.);
    float depth=-1000.;
    for(int i=1;i<=104;i++){
        float right=float(i)*dt;
        vec3 c=frame(right,0.),e=frame(right,1.)-c;
        float next=det(p-c.xy,e.xy);
        if(prev*next<0.){
            float t=left+dt*prev/(prev-next);
            for(int j=0;j<2;j++){
                vec2 C=frame(t,0.).xy,E=frame(t,1.).xy-C;
                vec2 C1=frame(t+.0005,0.).xy,E1=frame(t+.0005,1.).xy-C1;
                float f=det(p-C,E),df=det(p-C1,E1)-f;
                if(abs(df)>.0001)t-=.0005*f/df;
            }
            vec3 origin=frame(t,0.),axis=frame(t,1.)-origin;
            float s=dot(p-origin.xy,axis.xy)/dot(axis.xy,axis.xy);
            if(abs(s)<edge&&length(p-origin.xy-s*axis.xy)<.03){
                float z=origin.z+s*axis.z;
                vec4 l=ribbon(p,t,s);
                if(z>depth){rear=nearLayer;nearLayer=l;depth=z;}
                else rear=l;
            }
        }
        left=right;prev=next;
    }
    return nearLayer.rgb+(1.-nearLayer.a)*(rear.rgb+(1.-rear.a)*sky);
}
vec3 construction(vec2 q){
    float r=length(q),t=atan(q.y,q.x)/tau;
    float l=stroke((r-116.)/270.,.00049)+stroke((r-119.)/270.,.00027);
    l+=stroke((r-83.)/270.,.00031)+stroke((r-52.)/270.,.00031);
    l+=stroke(tick(t,180.)*r/270.,.00034)*step(abs(r-121.),tick(t,36.)<.002?3.8:1.1);
    float polar=stroke(tick(t,24.)*r/270.,.00029);
    float grid=bell(fine(q.x,.05,1.)/.109)+bell(fine(q.y,.05,1.)/.109);
    vec3 c=vec3(.21,.36,.85)*(.21*l+.076*polar+.064*grid)*bell(r/187.);
    for(int k=0;k<12;k++){
        vec2 a=116.*rot(tau*float(k)/12.)[0];
        vec2 b=116.*rot(tau*float(k+5)/12.)[0];
        float h=sat(dot(q-a,b-a)/dot(b-a,b-a));
        c+=vec3(.72,.54,1.)*.079*bell(length(q-mix(a,b,h))/.19);
        c+=beacon((q-a)/270.,vec3(.86,.72,1.),.00123,.58);
    }
    return c;
}
void main(){
    vec2 p=(gl_FragCoord.xy+jitter-.5*res)/res.y;
    vec2 q=p*270.;
    vec3 sky=clouds(p+vec2(.23,.06)).brg*vec3(.59,.25,1.37);
    sky+=stars(p,96.,.39,3.)*.7+stars(p+.164,20.,.94,1.)*.68;
    sky+=vec3(.057,.033,.24)*bell(length(q)/92.);
    sky+=vec3(.044,.03,.16)*bell(length(q-vec2(-102.,-22.))/98.);
    vec2 streak=rot(-.62)*p;
    float d=(streak.y+.044*sin(streak.x*6.)+.066);
    float dust=fb(vec3(streak*vec2(6.,24.),.44),6);
    sky+=bell(d/.162)*dust*dust*(vec3(.3,.071,.51)+stars(p*.81,217.,.44,2.).brg);
    sky+=construction(q);
    vec3 col=surface(q,sky);
    frag=vec4(clamp(col,0.,12.)*sampleWeight,1.);
}
