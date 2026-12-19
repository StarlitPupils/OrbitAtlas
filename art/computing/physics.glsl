// An atom drawn at astronomical scale. The orbital ellipses are projected
// exactly as in ScenePhysics.cs. Coordinates are in 480 by 270 stage units.
uniform vec2 jitter;
uniform float sampleWeight;
const vec3 amber=vec3(1.,.31,.056),violet=vec3(.36,.23,1.);
vec3 orbit(vec2 p,vec2 radii,float angle,vec3 tint){
    vec2 q=rot(-angle)*p/radii;
    float d=abs(length(q)-1.)*length(q)/max(length(q/radii),.0001);
    float a=atan(q.y,q.x);
    float power=.8+.2*cos(a*3.+angle);
    float line=bell(d/.34)*1.71+.28*bell(d/1.21)+.062*bell(d/4.);
    float side=bell((d-2.)/.083)*smoothstep(.55,1.,cos(a*4.));
    return (tint*(.78*line+.58*side)+white*bell(d/.17)*.82)*power;
}
vec3 spiral(vec2 p){
    vec2 q=rot(.42)*p/vec2(155.,72.);
    float r=length(q);
    vec2 turn=rot(2.85*log(r+.065))*q;
    float arms=atan(turn.y,turn.x);
    float f=fb(vec3(turn*4.,8.3),7);
    float a=cos(arms*3.+f*5.5);
    float b=fb(vec3(turn*17.,3.2),6);
    float m=smoothstep(.21,.88,b+.21*a)*smoothstep(.14,.63,f);
    float gas=exp2(-r*r*1.26)*m;
    vec3 dust=mix(vec3(.026,.22,.59),vec3(.43,.064,.185),smoothstep(.31,.77,f));
    vec3 disk=gas*(dust*1.25+vec3(.12,.49,.86)*sq(a)*b);
    disk+=gas*stars(p/270.,183.,.65,1.)*2.;
    return disk;
}
vec3 planet(vec2 p,float radius,vec3 light,vec3 atm,vec3 sky){
    p/=radius;
    float r=length(p);
    vec3 n=vec3(p,sqrt(max(0.,1.-r*r)));
    float a=sat(dot(normalize(n),normalize(light)));
    float h=abs(r-1.)*radius;
    vec3 outc=sky+atm*(.6*bell(h/1.35)+.24*bell(h/5.)+.13*bell(h/13.))*a;
    if(r>1.01)return outc;
    float cloud=fb(n*9.,7);
    float bands=fb(n*vec3(47.,44.,5.)+cloud,5);
    vec3 land=mix(vec3(.015,.049,.116),vec3(.42,.46,.6),smoothstep(.39,.71,cloud));
    vec3 col=vec3(.002,.004,.016)+land*(.02+1.6*a)*bands;
    col+=atm*(.55*bell(h/4.)+2.3*bell(h/.87))*a;
    col+=amber*pow(sat((bands-.53)*4.),4.)*.4*(1.-a)*smoothstep(.4,.58,cloud);
    return mix(col,outc,smoothstep(.999,1.002,r));
}
vec3 plasma(vec2 p,vec3 space){
    float r=length(p),h=r-29.;
    vec3 n=vec3(p/29.,sqrt(sat(1.-sq(r/29.))));
    float f=fb(n*2.8,6);
    float gran=fb(n*11.+3.4*f,7);
    float pores=fb(n*43.+gran,5);
    float threads=bell((gran-.55)/.069);
    vec3 red=vec3(.96,.061,.004);
    vec3 sun=mix(red,vec3(1.,.55,.12),sat(1.9*gran-.55));
    sun*=(.46+3.*sq(pores)+.71*threads)*(.34+.94*n.z);
    sun+=vec3(.72,.54,.21)*pow(sat(1.45*f-.25),4.);
    vec3 ray=vec3(normalize(p)*9.,.044*h);
    float plume=fb(ray+fb(ray*1.8,5)*1.2,6);
    float streamer=fb(ray*vec3(8.,8.,.31),5);
    sun*=vec3(1.,.60,.37);
    float halo=exp2(-abs(h)*(.16+.82*(1.-plume)));
    float tips=bell((h-3.*plume-1.)/1.46)*bell((gran-.58)/.078);
    vec3 col=mix(sun,space+red*(halo*1.46+tips*1.61),smoothstep(-.4,.28,h));
    col+=amber*(.64*bell(h/4.)+.17*bell(h/11.)+2.9*bell(h/.68));
    col+=vec3(1.,.81,.42)*bell((h+.47)/.78)*1.51;
    col+=amber*bell(h/21.)*(.13+.49*sq(streamer)*plume);
    return col;
}
void main(){
    vec2 p=(gl_FragCoord.xy+jitter-.5*res)/res.y;
    vec2 q=p*270.+vec2(8.,1.);
    vec3 sky=clouds(p+vec2(.14,-.032))*.86+.42*spiral(q);
    sky+=stars(p,116.,.43,3.)+.64*stars(p+.154,26.,1.,2.);
    sky+=vec3(.021,.068,.18)*bell(length(q-vec2(123.,-44.))/84.);
    sky+=vec3(.18,.029,.006)*bell(length(q+vec2(71.,-37.))/70.);
    sky=planet(q+vec2(167.,76.),22.,vec3(.96,.44,-.38),vec3(.98,.54,.21),sky);
    sky=planet(q-vec2(248.,303.),222.,vec3(-.48,-.7,-.76),blue,sky);
    sky+=beacon((q-vec2(173.,94.))/270.,vec3(.35,.77,1.),.0036,3.);
    sky+=beacon((q+vec2(147.,67.))/270.,vec3(1.,.54,.22),.0021,1.9);
    sky+=orbit(q,vec2(164.,42.),-.18,vec3(.12,.65,1.));
    sky+=orbit(q,vec2(138.,43.),.94,vec3(1.,.47,.16));
    sky+=orbit(q,vec2(138.,44.),-.98,vec3(.36,.42,1.));
    sky+=amber*bell(length(q)/63.)*.094;
    vec3 col=plasma(q,sky);
    frag=vec4(clamp(col,0.,12.)*sampleWeight,1.);
}
